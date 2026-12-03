# Render nền bản đồ màn hình chính (GDD 6.2: Quận 1, Quận 3, Quận 5 và một điểm bí ẩn) theo kiểu con đường đi lên
# của game mobile dọc, nét low-poly và ánh sáng như các cảnh nhỏ (ve_canh_quan.py): ảnh dọc 1080 x 2340, nhìn xuống 50° từ phía nam.
# Cỏ tam giác to ít chi tiết; con đường màu kem rất rộng, mép bo có viền, vài viên đá lát, chạy so le cạnh chỗ đặt
# cảnh của từng quận (Quận 1 dưới cùng); sau mỗi chỗ đặt cảnh là một "tổ" bụi cây xanh đậm ôm phía sau (Quận 5 có
# thêm đèn lồng); cây to xanh và hồng (hoa giấy) ở mép ảnh; một góc sông nhỏ phía trên bên phải làm điểm nhấn.
# Chỗ đặt cảnh để trống: cảnh nhỏ được ghép lên trong Unity.
# Chạy: blender --background --factory-startup --python ban_do_lowpoly.py -- <Assets/_Project/Art> <thư mục ra>
import importlib.util
import math
import os
import random
import sys

import bpy
import bmesh
from mathutils import Vector

args = sys.argv[sys.argv.index("--") + 1:]
ART, OUT = os.path.abspath(args[0]), os.path.abspath(args[1])
os.makedirs(OUT, exist_ok=True)

sys.argv = [sys.argv[0], "--", ART, "khong"]  # dùng lại hàm của tao_asset_lowpoly.py, không xuất model nào
spec = importlib.util.spec_from_file_location("lp", os.path.join(os.path.dirname(__file__), "tao_asset_lowpoly.py"))
lp = importlib.util.module_from_spec(spec)
spec.loader.exec_module(lp)

W_PX, H_PX, M_PER_PX = 1080, 2340, 0.05
ELEV = 50.0  # nhìn xuống cao hơn các cảnh một chút để các khúc cua của đường hiện rõ
SQUASH = 1.0 / math.sin(math.radians(ELEV))  # mặt đất dài hơn theo trục bắc nam để ảnh khớp toạ độ px
CELL = 2.6
rng = random.Random(6)

# Cùng toạ độ với AreaMapBuilder (px, gốc trên trái), bố cục như các game mobile dọc: 4 điểm dừng trong khoảng một
# màn hình, so le hai bên con đường chữ S (Quận 1 dưới cùng bên phải, Quận 3 trái, Quận 5 phải, điểm bí ẩn trên trái)
VI_TRI = {"Q1": (770, 1990), "Q3": (290, 1560), "Q5": (780, 1060), "BI_AN": (290, 560)}
# Đường chữ S trơn như các game mobile dọc: bắt đầu trước cảnh Quận 1, mỗi khúc cua chỉ một điểm điều khiển, đặt
# phía đối diện điểm dừng (đường ôm quanh cảnh, điểm dừng nằm ở phía lõm), rồi chạy ra mép trên
DUONG = [(560, 2110), (720, 1600), (360, 1080), (720, 560), (520, 40), (430, -200)]
SONG = [(1180, 430), (960, 300), (860, 120), (900, -100)]  # góc sông nhỏ phía trên bên phải
ROAD_W, KERB_W, RIVER_W = 250, 272, 120  # px
BUSH_COLS = {"Q5": ("la_dam", "la2")}


def catmull(points, steps=60):
    pts = [points[0]] + list(points) + [points[-1]]
    out = []
    for i in range(1, len(pts) - 2):
        p0, p1, p2, p3 = pts[i - 1], pts[i], pts[i + 1], pts[i + 2]
        for k in range(steps):
            t = k / steps
            out.append(tuple(0.5 * ((2 * p1[j]) + (-p0[j] + p2[j]) * t + (2 * p0[j] - 5 * p1[j] + 4 * p2[j] - p3[j]) * t * t
                                    + (-p0[j] + 3 * p1[j] - 3 * p2[j] + p3[j]) * t ** 3) for j in range(2)))
    out.append(points[-1])
    return out


DUONG_C, SONG_C = catmull(DUONG), catmull(SONG)


def dist(px, py, path):
    best = 1e9
    for (ax, ay), (bx, by) in zip(path, path[1:]):
        abx, aby = bx - ax, by - ay
        l2 = abx * abx + aby * aby
        t = 0 if l2 == 0 else max(0, min(1, ((px - ax) * abx + (py - ay) * aby) / l2))
        best = min(best, math.hypot(px - ax - t * abx, py - ay - t * aby))
    return best


def to_world(px, py, z=0.0):
    return Vector(((px - W_PX / 2) * M_PER_PX, -(py - H_PX / 2) * M_PER_PX * SQUASH, z))


pal = None


def mesh_from(bm, name):
    me = bpy.data.meshes.new(name)
    bm.normal_update()
    bm.to_mesh(me)
    bm.free()
    o = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(o)
    o.data.materials.append(pal)
    return o


def paint_face(f, uv, col):
    u, v = lp.cell_uv(col)
    for loop in f.loops:
        loop[uv].uv = (u, v)


def ribbon(curve, width_px, z, col, name):
    """Dải trơn theo đường cong (đường, viền đường, sông), mặt phẳng ở độ cao z."""
    bm = bmesh.new()
    uv = bm.loops.layers.uv.new("UVMap")
    left, right = [], []
    for i, (px, py) in enumerate(curve):
        ax, ay = curve[max(0, i - 1)]
        bx, by = curve[min(len(curve) - 1, i + 1)]
        tx, ty = bx - ax, by - ay
        n = math.hypot(tx, ty) or 1
        nxp, nyp = -ty / n * width_px / 2, tx / n * width_px / 2
        left.append(bm.verts.new(to_world(px + nxp, py + nyp, z)))
        right.append(bm.verts.new(to_world(px - nxp, py - nyp, z)))
    for i in range(len(curve) - 1):
        f = bm.faces.new((left[i], right[i], right[i + 1], left[i + 1]))
        paint_face(f, uv, col)
    o = mesh_from(bm, name)
    for p in o.data.polygons:
        if p.normal.z < 0:
            p.flip()
    return o


# ---------- dựng cảnh ----------
lp.reset()
pal = lp.pal_mat()

# Cỏ: tam giác to, chênh màu nhẹ
half_w, half_h = W_PX * M_PER_PX / 2 + 6, H_PX * M_PER_PX * SQUASH / 2 + 6
nx, ny = int(2 * half_w / CELL), int(2 * half_h / CELL)
bm = bmesh.new()
uv = bm.loops.layers.uv.new("UVMap")
verts = {(ix, iy): bm.verts.new((-half_w + ix * CELL + rng.uniform(-0.6, 0.6), -half_h + iy * CELL + rng.uniform(-0.6, 0.6),
                                 rng.uniform(-0.1, 0.1)))
         for ix in range(nx + 1) for iy in range(ny + 1)}
for ix in range(nx):
    for iy in range(ny):
        a, b, c, d = verts[ix, iy], verts[ix + 1, iy], verts[ix + 1, iy + 1], verts[ix, iy + 1]
        for tri in ((a, b, c), (a, c, d)) if (ix + iy) % 2 == 0 else ((a, b, d), (b, c, d)):
            paint_face(bm.faces.new(tri), uv, "la3" if rng.random() < 0.82 else "la1")
mesh_from(bm, "co")

# Sông (điểm nhấn) và đường rộng có viền, cầu gỗ ở chỗ giao
ribbon(SONG_C, RIVER_W + 24, 0.12, "dat", "bo_song")
ribbon(SONG_C, RIVER_W, 0.16, "nuoc", "song")
road = ribbon(DUONG_C, ROAD_W, 0.26, "anh_sang", "duong")
kerb = ribbon(DUONG_C, KERB_W, 0.2, "tuong_kem", "vien_duong")
# Đường tự sáng một phần để giữ màu kem ấm như ảnh mẫu (ánh sáng cảnh làm màu kem ngả xám)
glow = pal.copy()
glow.name = "BangMau_Sang"
nodes = glow.node_tree.nodes
bsdf = nodes["Principled BSDF"]
tex = next(n for n in nodes if n.type == "TEX_IMAGE")
glow.node_tree.links.new(tex.outputs["Color"], bsdf.inputs["Emission Color"])
bsdf.inputs["Emission Strength"].default_value = 0.55
for o in (road, kerb):
    o.data.materials[0] = glow
# Đầu đường bo tròn ở chỗ bắt đầu (trước cảnh Quận 1)
for width, z, col in ((KERB_W, 0.2, "tuong_kem"), (ROAD_W, 0.26, "anh_sang")):
    w = to_world(*DUONG_C[0], z)
    cap = lp.cyl(width / 2 * M_PER_PX, 0.02, (w.x, w.y, z), col, v=32)
    cap.scale.y = SQUASH
    cap.data.materials.append(glow)
for i, (px, py) in enumerate(DUONG_C):
    if dist(px, py, SONG_C) < RIVER_W / 2 + 10 and i % 2 == 0:  # ván cầu
        p = to_world(px, py, 0.32)
        plank = lp.box((ROAD_W * M_PER_PX + 0.6, 0.5, 0.12), tuple(p), "than_cay")
        plank.data.materials.append(pal)
for _ in range(26):  # đá lát rải trên đường
    px, py = rng.choice(DUONG_C)
    px, py = px + rng.uniform(-80, 80), py + rng.uniform(-60, 60)
    if dist(px, py, DUONG_C) < ROAD_W / 2 - 25 and dist(px, py, SONG_C) > RIVER_W:
        stone = lp.cyl(rng.uniform(0.5, 0.9), 0.08, tuple(to_world(px, py, 0.3)), "be_tong", v=6)
        stone.data.materials.append(pal)


def bush(x, y, s, cols):
    """Bụi cây low-poly: vài khối cầu thô chồng nhau."""
    parts = []
    for dx, dy, r in ((-0.7, 0.1, 0.75), (0.0, 0.25, 1.0), (0.75, 0.0, 0.8), (0.1, -0.3, 0.7)):
        parts.append(lp.ball(r * s, (x + dx * s, y + dy * s, r * s * 0.7), cols[rng.random() < 0.4], sub=1, jit=0.08))
    lp.gop(parts, "bui")


def tree(x, y, s, crown):
    parts = [lp.cyl(0.25 * s, 2.2 * s, (x, y, 1.1 * s), "than_cay", v=6)]
    for dx, dy, dz, r in ((0, 0, 2.9, 1.3), (-0.8, 0.2, 2.5, 0.9), (0.8, -0.1, 2.6, 1.0), (0.1, 0.3, 3.6, 0.9)):
        parts.append(lp.ball(r * s, (x + dx * s, y + dy * s, dz * s), crown[rng.random() < 0.4], sub=1, jit=0.08))
    lp.gop(parts, "cay")


# "Tổ" bụi cây ôm phía sau mỗi chỗ đặt cảnh
for code, (cx, cy) in VI_TRI.items():
    cols = BUSH_COLS.get(code, ("la_dam", "la2"))
    for k in range(9):
        ang = math.radians(15 + 150 * k / 8)
        rx, ry = 255 + rng.uniform(-15, 15), 150 + rng.uniform(-10, 10)
        px, py = cx + math.cos(ang) * rx, cy - 70 - math.sin(ang) * ry
        if dist(px, py, DUONG_C) < KERB_W / 2 + 20 or dist(px, py, SONG_C) < RIVER_W / 2 + 20:
            continue
        w = to_world(px, py)
        bush(w.x, w.y, rng.uniform(1.6, 2.2), cols)
    if code == "Q5":  # đèn lồng treo trên tổ bụi
        w = to_world(cx, cy - 230)
        lp.place("Models/Pho/DenLongChuoi.fbx", (w.x, w.y, 0.2), 0, 1.2)

# Một hai vật đặc trưng nhỏ cạnh mỗi quận, phía ngoài cảnh (xa đường), mặt quay về phía đường
DAC_TRUNG = {"Q1": [("Pho/CotDien", 0.9), ("Hem/XeMayDau_1", 1.0)], "Q3": [("CongVien/BonHoa", 1.0), ("CongVien/GheDa", 1.0)],
             "Q5": [("Hem/XeBanhMi", 1.0)]}
for code, items in DAC_TRUNG.items():
    cx, cy = VI_TRI[code]
    toward = 1 if dist(cx + 200, cy, DUONG_C) < dist(cx - 200, cy, DUONG_C) else -1
    for k, (f, s) in enumerate(items):
        px, py = cx - toward * (230 + 50 * k), cy + 60 + 70 * k  # phía ngoài cảnh, xa đường
        w = to_world(px, py)
        if dist(px, py, DUONG_C) > KERB_W / 2 + 40 and 30 < px < W_PX - 30:
            lp.place(f"Models/{f}.fbx", (w.x, w.y, 0.3), 90 * toward, s)

# Cây to xanh và hồng ở mép ảnh, so le hai bên
side = 1
for py in range(120, H_PX, 260):
    for k in range(2):
        px = (rng.uniform(10, 90) if side < 0 else rng.uniform(990, 1070)) + k * side * -60
        y = py + k * 90 + rng.uniform(-30, 30)
        if dist(px, y, DUONG_C) < KERB_W / 2 + 60 or dist(px, y, SONG_C) < RIVER_W / 2 + 30:
            continue
        if any(math.hypot(px - x, y - yy) < 300 for x, yy in VI_TRI.values()):
            continue
        w = to_world(px, y)
        pink = rng.random() < 0.35
        tree(w.x, w.y, rng.uniform(1.4, 1.9), ("hong", "nhan_do") if pink else ("la1", "la2"))
    side = -side

# Vài bụi nhỏ rải trên cỏ
for _ in range(40):
    px, py = rng.uniform(20, W_PX - 20), rng.uniform(20, H_PX - 20)
    if dist(px, py, DUONG_C) < KERB_W / 2 + 30 or dist(px, py, SONG_C) < RIVER_W / 2 + 20:
        continue
    if any(math.hypot(px - x, py - y) < 290 for x, y in VI_TRI.values()):
        continue
    w = to_world(px, py)
    bush(w.x, w.y, rng.uniform(0.7, 1.1), ("la1", "la3"))

view = Vector((0, -math.cos(math.radians(ELEV)), math.sin(math.radians(ELEV))))
lp.setup_render(os.path.join(OUT, "nen_ban_do.png"), (W_PX, H_PX), lp.HEX["bau_troi"], tuple(view * 400), (0, 0, 0),
                H_PX * M_PER_PX, world_strength=1.05, sun_rot=(40, 0, -25))
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, "_ban_do.blend"))  # để chỉnh tiếp bằng lam_mem_ban_do.py
print("XONG NEN", OUT)
