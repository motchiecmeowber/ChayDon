# Render "cảnh nhỏ" của từng quận cho bản đồ màn hình chính (GDD 6.2, kiểu con đường đi lên như các game mobile dọc):
# một mảng cỏ low-poly bo tròn cùng tông với nền bản đồ (không có thành đất, mép được làm mờ khi ghép), trên đó là công trình đặc trưng của quận ghép từ asset của game và vài
# cây, bụi; nhìn chéo 3/4 từ phía trước, nền trong suốt.
# Chạy: blender --background --factory-startup --python ve_canh_quan.py -- <Assets/_Project/Art> <thư mục ra> [mã quận...]
import importlib.util
import math
import os
import random
import sys

import bpy
import bmesh
from mathutils import Vector, noise

args = sys.argv[sys.argv.index("--") + 1:]
ART, OUT = os.path.abspath(args[0]), os.path.abspath(args[1])
CHON = set(args[2:])
os.makedirs(OUT, exist_ok=True)

sys.argv = [sys.argv[0], "--", ART, "khong"]  # dùng lại hàm của tao_asset_lowpoly.py, không xuất model nào
spec = importlib.util.spec_from_file_location("lp", os.path.join(os.path.dirname(__file__), "tao_asset_lowpoly.py"))
lp = importlib.util.module_from_spec(spec)
spec.loader.exec_module(lp)

RES = 768
GRASS = ("la3", "la1")  # tông cỏ của nền bản đồ (ban_do_lowpoly.py)
TREES = ["Models/Pho/CayXanh_1.fbx", "Models/Pho/CayXanh_2.fbx", "Models/Pho/CayMe.fbx"]

# Mã quận: màu mặt cỏ (không dùng, cỏ theo nền), công trình (file, x, y, xoay, tỉ lệ), số cây. Mặt tiền quay về phía
# người xem như ảnh mẫu, chỉ nghiêng nhẹ về phía đường: cảnh bên trái đường (Q1) 0°, bên phải -30°
# (camera đứng lệch phải nên -15° là nhìn thẳng).
CANH = {
    "Q1": (("la3", "co"), [("Models/DiaDiem/TramKyUc.fbx", -1.0, 0.5, 0, 1.0),
                          ("Models/Pho/CaoOc_Kinh.fbx", -4.0, 5.5, 0, 0.15),
                          ("Models/XeShipper/XeShipper.fbx", 3.5, -2.5, 140, 1.0),
                          ("Models/CongVien/BonHoa.fbx", 2.6, -2.8, 0, 0.8),
                          ("Models/Pho/CotDien.fbx", -5.2, -1.5, 0, 0.8)], 7),
    "Q3": (("la3", "co"), [("Models/Pho/BietThu_Phap.fbx", 0.0, 0.5, -30, 0.55),
                          ("Models/CongVien/GheDa.fbx", -3.5, -4.0, 20, 1.0),
                          ("Models/CongVien/BonHoa.fbx", 3.5, -4.0, 0, 0.8)], 8),
    "Q5": (("tuong_vang", "via_he"), [("Models/Pho/NhaOng_3.fbx", 1.5, 4.5, -30, 0.55),
                                      ("Models/Pho/NhaOng_6.fbx", 4.5, 1.0, -30, 0.55),
                                      ("Models/Pho/DenLongChuoi.fbx", -1.5, 0.5, -30, 1.4),
                                      ("Models/Pho/DenLongChuoi.fbx", -3.5, -3.0, -30, 1.4)], 4),
}

def patch(radius, cols, seed):
    """Mảng cỏ bo tròn mép gợn, mặt tam giác nhấp nhô nhẹ."""
    rnd = random.Random(seed)
    bm = bmesh.new()
    uv = bm.loops.layers.uv.new("UVMap")
    rings, segs = 5, 28
    centre = bm.verts.new((0, 0, 0.15))
    grid = []
    for r in range(1, rings + 1):
        row = []
        for k in range(segs):
            a = 2 * math.pi * k / segs
            edge = radius * (1 + 0.12 * noise.noise(Vector((math.cos(a) * 2, math.sin(a) * 2, seed))))
            rr = edge * r / rings + (rnd.uniform(-0.25, 0.25) if r < rings else 0)
            row.append(bm.verts.new((math.cos(a) * rr, math.sin(a) * rr, rnd.uniform(0, 0.25) if r < rings else 0)))
        grid.append(row)

    def face(vs, col):
        f = bm.faces.new(vs)
        u, v = lp.cell_uv(col)
        for loop in f.loops:
            loop[uv].uv = (u, v)

    for k in range(segs):
        face((centre, grid[0][k], grid[0][(k + 1) % segs]), cols[rnd.random() < 0.18])
    for r in range(rings - 1):
        for k in range(segs):
            a, b = grid[r][k], grid[r][(k + 1) % segs]
            c, d = grid[r + 1][(k + 1) % segs], grid[r + 1][k]
            face((a, d, c), cols[rnd.random() < 0.15])
            face((a, c, b), cols[rnd.random() < 0.15])
    me = bpy.data.meshes.new("co")
    bm.normal_update()
    bm.to_mesh(me)
    bm.free()
    o = bpy.data.objects.new("co", me)
    bpy.context.scene.collection.objects.link(o)
    o.data.materials.append(lp.pal_mat())
    return o


def canh(code):
    _, marks, trees = CANH[code]
    cols = GRASS  # cùng hai tông cỏ với nền bản đồ, để cảnh liền với nền
    lp.reset()
    radius = 8.5
    patch(radius, cols, hash(code) % 100)
    for f, x, y, rz, s in marks:
        lp.place(f, (x, y, 0.2), rz, s)
    rnd = random.Random(len(code))
    for k in range(trees):  # cây quanh mép phía sau và hai bên, để công trình lộ ra phía trước
        a = math.radians(10 + 160 * k / max(1, trees - 1) + rnd.uniform(-10, 10))
        r = radius * rnd.uniform(0.72, 0.86)
        lp.place(rnd.choice(TREES), (math.cos(a) * r, math.sin(a) * r, 0.2), rnd.uniform(0, 360), rnd.uniform(0.8, 1.1))
    sc = bpy.context.scene
    sc.render.film_transparent = True
    path = os.path.join(OUT, f"canh_{code}.png")
    # Nhìn chéo từ phía trước bên phải, trên cao 38°; khung vuông vừa mảng cỏ và công trình
    lp.setup_render(path, (RES, RES), lp.HEX["bau_troi"], (14, -30, 26), (0.5, 1.0, 3.2), 24,
                    world_strength=0.9, sun_rot=(40, 0, -25))


for code in CANH:
    if not CHON or code in CHON:
        canh(code)
print("XONG CANH", OUT)
