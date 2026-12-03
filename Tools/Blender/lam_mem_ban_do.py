# Chỉnh bản đồ low-poly 3D đang mở (Blender 4.x, chạy được cả 5.x) theo tinh thần ảnh mẫu, màn hình dọc:
#   1. Bố cục dọc, 4 điểm mốc (POI) theo đúng nhịp ảnh mẫu: điểm 1 trên lệch trái (cụm mây "?"), điểm 2 giữa trên lệch
#      phải, điểm 3 giữa dưới lệch trái, điểm 4 dưới cùng lệch phải; mỗi POI có "tổ" bụi cây low-poly ôm phía sau/cạnh.
#   2. Con đường dạo chữ S mềm (dựng lại từ đầu), đi qua 4 POI đúng nhịp, có gờ viền ấm hơn mặt đường, đầu cuối bo tròn,
#      sỏi nhỏ dời ra rìa đường và chỗ cua.
#   3. Mặt cỏ mềm: bớt nhấp nhô và bớt lốm đốm giữa các mặt tam giác, vẫn phẳng từng mặt (không smooth shading).
#   4. Cụm mây "?" có chiều sâu: nhiều khối lớn nhỏ chồng lớp, mặt dưới hơi xám, bóng mềm ở chân, đồng xu vàng "?" gọn,
#      bụi cây ôm chân mây.
#   5. Nhãn tên kiểu HUD của game dưới mỗi POI: bảng bo góc nền kem, viền mực mảnh, bóng đổ mềm, vạch nhấn vàng bên
#      trái để gắn icon; để trống chữ (chữ ghi trong Unity).
#   6. Ánh sáng dịu, bóng mềm, AO; in báo cáo từng bước.
#
# Quy tắc màu: luôn dùng màu sẵn có. Vật mới tô bằng ô màu gần nhất trong ảnh bảng màu của chính file (bảng màu asset
# và HUD của game). Chỉ những lớp tách (gờ đường, bóng đổ) mới dùng màu dẫn xuất nhẹ từ màu gốc của vùng đó.
#
# Cách chạy:
#   - Trong Blender: mở file .blend, tab Scripting, mở file này, Run Script.
#   - Dòng lệnh: blender ban_do.blend --background --python lam_mem_ban_do.py -- [--render out.png] [--save out.blend]
#     [--chi-nen]: chỉ nền (cỏ, đường, tổ bụi, mây "?"), bỏ công trình và nhãn; game ghép cảnh từng quận (màu/xám)
#     và nhãn có chữ lên trên, nên đổi trạng thái khoá không cần render lại.
import colorsys
import math
import os
import random
import sys

import bmesh
import bpy
from mathutils import Vector, kdtree

# ============================== CẤU HÌNH ==============================
CAU_HINH = {
    # Nhận diện vật thể theo tên (khớp đúng tên hoặc tên + hậu tố ".001"/"_..."); thiếu thì tự đoán theo đặc điểm
    "ten": {
        "co": ["co", "grass", "ground"],
        "duong": ["duong", "road", "path", "vien_duong", "dau_duong", "duong_vien"],
        "da": ["Cylinder", "da_lat", "stone", "pebble"],
        "bui": ["bui", "bush"],
        "cay": ["cay", "tree"],
        "nuoc": ["song", "bo_song", "water", "river"],
    },
    "thu_muc_model": os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "_Project", "Art"),
    "luoi_bang_mau": 8,  # ảnh bảng màu chia 8 x 8 ô
    # 4 POI, toạ độ trên khung hình (u: 0 trái -> 1 phải, v: 0 trên -> 1 dưới), theo ảnh mẫu.
    # Mỗi POI: tên nhóm, model (file trong thu_muc_model, dx, dy m, xoay độ, tỉ lệ) dùng khi file chưa có công trình đó.
    "poi": [
        {"ten": "BI_AN", "uv": (0.27, 0.24), "may": True, "model": []},
        {"ten": "Q5", "uv": (0.72, 0.45), "model": [("Models/Pho/NhaOng_3.fbx", 1.5, 3.0, -30, 0.6),
                                                    ("Models/Pho/NhaOng_6.fbx", 4.5, 0.5, -30, 0.6),
                                                    ("Models/Pho/DenLongChuoi.fbx", -1.5, -0.5, -30, 1.5)]},
        {"ten": "Q3", "uv": (0.28, 0.66), "model": [("Models/Pho/BietThu_Phap.fbx", 0.0, 0.5, -15, 0.6),
                                                    ("Models/CongVien/BonHoa.fbx", 3.5, -4.0, 0, 0.9)]},
        {"ten": "Q1", "uv": (0.72, 0.86), "model": [("Models/DiaDiem/TramKyUc.fbx", -1.0, 0.5, -15, 1.1),
                                                    ("Models/Pho/CaoOc_Kinh.fbx", -4.5, 6.0, -15, 0.17),
                                                    ("Models/XeShipper/XeShipper.fbx", 3.0, -3.0, 140, 1.1)]},
    ],
    # Đường: điểm điều khiển (u, v) — bắt đầu trước POI 4, mỗi khúc cua một điểm phía đối diện POI, ra mép trên
    "duong_uv": [(0.50, 0.97), (0.42, 0.80), (0.70, 0.62), (0.32, 0.44), (0.66, 0.24), (0.52, 0.04), (0.45, -0.05)],
    "duong_rong": 11.0,       # m
    "gor_rong": 0.6,          # gờ viền mỗi bên (m)
    "giu_z_mat_co": 0.35,     # giữ bao nhiêu phần độ nhấp nhô mặt cỏ
    "lam_min_mau": 0.5,       # trộn vertex color với láng giềng
    "bui_moi_poi": 10,
    "nhan": {"rong": 11.0, "cao": 2.6, "cach_duoi": 7.5},  # nhãn HUD (m) và khoảng cách dưới tâm POI
    "mau_hud": {"nen": (0.984, 0.957, 0.902), "muc": (0.169, 0.165, 0.2), "nhan": (1.0, 0.776, 0.063)},  # FBF4E6, 2B2A33, FFC610
}
rng = random.Random(7)
BAO_CAO = {}


def bao_cao(buoc, **so):
    BAO_CAO[buoc] = so
    print(f"[{buoc}]", ", ".join(f"{k}={v}" for k, v in so.items()))


# ============================== NHẬN DIỆN ==============================
def match(obj, key):
    n = obj.name.lower()
    return any(n == p.lower() or n.startswith(p.lower() + ".") or n.startswith(p.lower() + "_")
               for p in CAU_HINH["ten"][key])


def meshes():
    return [o for o in bpy.context.scene.objects if o.type == "MESH"]


def centre_of(obj):
    """Tâm hình học (toạ độ thế giới); nhiều vật dựng bằng script có gốc ở (0, 0, 0)."""
    corners = [obj.matrix_world @ Vector(c) for c in obj.bound_box]
    return sum(corners, Vector()) / 8


def origin_to_centre(obj):
    """Đưa gốc của vật về tâm hình học (giữ nguyên vị trí hình)."""
    c = centre_of(obj)
    local = obj.matrix_world.inverted() @ c
    obj.data.transform(__import__("mathutils").Matrix.Translation(-local))
    obj.location = c


def find_ground():
    named = [o for o in meshes() if match(o, "co")]
    if named:
        return named[0]
    flat = [o for o in meshes() if o.dimensions.z < 2 and o.dimensions.x * o.dimensions.y > 100]  # lưới phẳng rộng nhất
    return max(flat, key=lambda o: o.dimensions.x * o.dimensions.y) if flat else None


# ============================== MÀU ==============================
_px = {}


def material_image(m):
    if m and m.node_tree:
        for n in m.node_tree.nodes:
            if n.type == "TEX_IMAGE" and n.image:
                return n.image
    return None


def palette_material():
    """Material bảng màu sẵn có (có ảnh bảng màu)."""
    for o in meshes():
        for slot in o.material_slots:
            if material_image(slot.material):
                return slot.material
    return None


def pixels(img):
    if img.name not in _px:
        _px[img.name] = (img.size[0], img.size[1], list(img.pixels))
    return _px[img.name]


def sample(img, u, v):
    w, h, px = pixels(img)
    x, y = min(w - 1, max(0, int((u % 1.0) * w))), min(h - 1, max(0, int((v % 1.0) * h)))
    k = (y * w + x) * 4
    return Vector(px[k:k + 3])


def to_linear(c):
    return Vector([x / 12.92 if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in c])


def nearest_cell(img, srgb, linear=False):
    """Ô bảng màu gần màu 'srgb' nhất (vật mới dùng đúng màu sẵn có của game); trả về UV tâm ô.
    linear=True khi màu đã ở không gian tuyến tính (lấy từ ảnh)."""
    g = CAU_HINH["luoi_bang_mau"]
    target = Vector(srgb) if linear else to_linear(srgb)
    best, uv = 1e9, (0.5, 0.5)
    for i in range(g):
        for j in range(g):
            u, v = (i + 0.5) / g, (j + 0.5) / g
            d = (sample(img, u, v) - target).length
            if d < best:
                best, uv = d, (u, v)
    return uv


def shade(c, light=0.0, sat=0.0, warm=0.0):
    h, s, v = colorsys.rgb_to_hsv(*[max(0.0, min(1.0, x)) for x in c])
    h = (h + (0.08 - h) * warm) % 1.0
    return Vector(colorsys.hsv_to_rgb(h, min(1.0, s * (1 + sat)), max(0.0, min(1.0, v * (1 + light)))))


def flat_material(name, colour, alpha=1.0):
    """Material dẫn xuất (chỉ cho lớp tách: gờ đường, bóng đổ)."""
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    p = m.node_tree.nodes["Principled BSDF"]
    p.inputs["Base Color"].default_value = (*colour, 1.0)
    p.inputs["Roughness"].default_value = 0.9
    if alpha < 1.0:
        p.inputs["Alpha"].default_value = alpha
        for attr, val in (("blend_method", "BLEND"), ("surface_render_method", "BLENDED"), ("shadow_method", "NONE")):
            if hasattr(m, attr):
                try:
                    setattr(m, attr, val)
                except TypeError:
                    pass
    return m


def paint(obj, pal, uv, faces=None):
    """Tô bằng một ô bảng màu: material bảng màu sẵn có + UV vào ô đó (toàn bộ hoặc các mặt chọn)."""
    names = [s.material.name if s.material else "" for s in obj.material_slots]
    if pal.name not in names:
        obj.data.materials.append(pal)
        names.append(pal.name)
    idx = names.index(pal.name)
    uvl = obj.data.uv_layers.active or obj.data.uv_layers.new(name="UVMap")
    for p in obj.data.polygons:
        if faces is None or p.index in faces:
            p.material_index = idx
            for li in p.loop_indices:
                uvl.data[li].uv = uv
        p.use_smooth = False


def into(group, o):
    for c in list(o.users_collection):
        c.objects.unlink(o)
    group.objects.link(o)
    return o


# ============================== KHUNG HÌNH -> MẶT ĐẤT ==============================
def screen_to_ground(u, v, z=0.0):
    """Điểm trên mặt đất (độ cao z) ứng với vị trí (u, v) trên khung hình camera."""
    sc = bpy.context.scene
    cam = sc.camera
    cd = cam.data
    aspect = sc.render.resolution_x / sc.render.resolution_y
    q = cam.matrix_world.to_quaternion()
    right, up, fwd = q @ Vector((1, 0, 0)), q @ Vector((0, 1, 0)), q @ Vector((0, 0, -1))
    if cd.type == "ORTHO":
        half_h = cd.ortho_scale / 2 if aspect < 1 else cd.ortho_scale / (2 * aspect)
        half_w = half_h * aspect
        origin = cam.matrix_world.translation + right * (u - 0.5) * 2 * half_w + up * (0.5 - v) * 2 * half_h
        direction = fwd
    else:
        origin = cam.matrix_world.translation
        t = math.tan(cd.angle / 2)
        direction = (fwd + right * (u - 0.5) * 2 * t * aspect + up * (0.5 - v) * 2 * t).normalized()
    return origin + direction * ((z - origin.z) / direction.z)


def camera_back():
    """Hướng 'ra phía sau' trên mặt đất (xa camera)."""
    f = bpy.context.scene.camera.matrix_world.to_quaternion() @ Vector((0, 0, -1))
    f.z = 0
    return f.normalized() if f.length > 1e-4 else Vector((0, 1, 0))


# ============================== 3. MẶT CỎ ==============================
def lam_mem_co(ground):
    me = ground.data
    mean = sum(v.co.z for v in me.vertices) / len(me.vertices)
    for v in me.vertices:
        v.co.z = mean + (v.co.z - mean) * CAU_HINH["giu_z_mat_co"]
    changed = 0
    if me.color_attributes:
        attr = me.color_attributes.active_color or me.color_attributes[0]
        if attr.domain == "POINT":
            nb = {i: set() for i in range(len(me.vertices))}
            for e in me.edges:
                nb[e.vertices[0]].add(e.vertices[1])
                nb[e.vertices[1]].add(e.vertices[0])
            old = [Vector(attr.data[i].color) for i in range(len(me.vertices))]
            for i, ns in nb.items():
                if ns:
                    avg = sum((old[j] for j in ns), Vector((0, 0, 0, 0))) / len(ns)
                    attr.data[i].color = old[i].lerp(avg, CAU_HINH["lam_min_mau"])
                    changed += 1
    elif me.uv_layers:  # màu theo ô bảng màu: mặt lạc tông so với đa số láng giềng lấy ô của láng giềng
        uv = me.uv_layers.active.data
        bm = bmesh.new()
        bm.from_mesh(me)
        bm.faces.ensure_lookup_table()
        tones = [tuple(round(x, 3) for x in uv[p.loop_indices[0]].uv) for p in me.polygons]
        for f in bm.faces:
            around = [tones[n.index] for e in f.edges for n in e.link_faces if n.index != f.index]
            if around:
                top = max(set(around), key=around.count)
                if top != tones[f.index] and around.count(top) >= len(around) * 0.66:
                    for li in me.polygons[f.index].loop_indices:
                        uv[li].uv = top
                    changed += 1
        bm.free()
    for p in me.polygons:
        p.use_smooth = False
    me.update()
    bao_cao("1 co", mat_luoi=len(me.polygons), mat_doi_tong=changed)


# ============================== 1. POI ==============================
def dat_poi(pal, chi_nen=False):
    root = CAU_HINH["thu_muc_model"]
    out, imported = [], 0
    for poi in CAU_HINH["poi"]:
        centre = screen_to_ground(*poi["uv"])
        name = "POI_" + poi["ten"]
        group = bpy.data.collections.get(name) or bpy.data.collections.new(name)
        if group.name not in [c.name for c in bpy.context.scene.collection.children]:
            bpy.context.scene.collection.children.link(group)
        objs = [o for o in group.objects if o.parent is None]
        if objs:  # đã có: dời cả nhóm về đúng chỗ theo ảnh mẫu
            c = sum((centre_of(o) for o in objs), Vector()) / len(objs)
            for o in objs:
                o.location += Vector((centre.x - c.x, centre.y - c.y, 0))
        else:
            for f, dx, dy, rz, s in ([] if chi_nen else poi["model"]):
                path = os.path.join(root, f)
                if not os.path.exists(path):
                    print("  thieu model", path)
                    continue
                before = set(bpy.data.objects)
                bpy.ops.import_scene.fbx(filepath=path)
                new = list(set(bpy.data.objects) - before)
                for o in new:
                    into(group, o)
                for o in new:
                    if o.parent is None:
                        o.location = (centre.x + dx, centre.y + dy, 0.05)
                        o.rotation_euler.z = math.radians(rz)
                        o.scale = (o.scale[0] * s, o.scale[1] * s, o.scale[2] * s)
                imported += 1
            if poi.get("may"):
                may(group, centre, pal)
        out.append((poi, centre, group))
    bao_cao("2 poi", so_poi=len(out), model_nhap=imported)
    return out


def ico(group, loc, r, scale, pal, uv_top, uv_bottom=None):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1, radius=r, location=loc)
    o = into(group, bpy.context.active_object)
    o.scale = scale
    for v in o.data.vertices:
        v.co += Vector([rng.uniform(-0.06, 0.06) * r for _ in range(3)])
    bottom = {p.index for p in o.data.polygons if p.normal.z < -0.2} if uv_bottom else None
    paint(o, pal, uv_top)
    if bottom:
        paint(o, pal, uv_bottom, bottom)
    return o


def may(group, centre, pal):
    """Cụm mây low-poly nhiều lớp có chiều sâu, bóng mềm ở chân, đồng xu vàng "?"."""
    img = material_image(pal)
    white = nearest_cell(img, (0.98, 0.96, 0.92))
    grey = nearest_cell(img, (0.80, 0.80, 0.84))
    back = camera_back()
    side = Vector((-back.y, back.x, 0))
    # lớp sau to và cao, lớp trước nhỏ và thấp: chồng lớp tạo chiều sâu
    for a, b, h, r in ((-3.5, 2.5, 3.2, 3.4), (2.8, 2.8, 3.0, 3.0), (0.0, 3.5, 4.4, 3.6), (-5.5, 0.5, 2.0, 2.4),
                       (5.2, 0.2, 2.0, 2.3), (-2.0, -1.2, 1.8, 2.6), (2.2, -1.5, 1.7, 2.4), (0.0, -2.6, 1.4, 2.0)):
        ico(group, centre + side * a + back * b + Vector((0, 0, h)), r, (1.25, 1.0, 0.8), pal, white, grey)
    shadow = ico(group, centre + back * 0.8 + Vector((0, 0, 0.06)), 6.5, (1.4, 1.0, 0.02), pal, grey)
    shadow.data.materials.clear()
    shadow.data.materials.append(flat_material("bong_may", (0.1, 0.16, 0.08), 0.28))
    cam = bpy.context.scene.camera
    coin_loc = centre + Vector((0, 0, 6.2)) - back * 3.0
    to_cam = (cam.matrix_world.translation - coin_loc).normalized()
    bpy.ops.mesh.primitive_cylinder_add(vertices=16, radius=2.0, depth=0.5, location=coin_loc)
    coin = into(group, bpy.context.active_object)
    coin.name = "dong_xu_hoi"
    coin.rotation_euler = to_cam.to_track_quat("Z", "Y").to_euler()
    paint(coin, pal, nearest_cell(img, CAU_HINH["mau_hud"]["nhan"]))
    bpy.ops.object.text_add(location=coin_loc + to_cam * 0.3)
    t = bpy.context.active_object
    t.data.body = "?"
    t.data.align_x, t.data.align_y = "CENTER", "CENTER"
    t.data.size = 2.6
    t.data.extrude = 0.12
    t.rotation_euler = coin.rotation_euler
    bpy.ops.object.convert(target="MESH")
    t = into(group, bpy.context.active_object)
    t.name = "dau_hoi"
    paint(t, pal, nearest_cell(img, CAU_HINH["mau_hud"]["muc"]))


def to_bui(groups, pal):
    """Tổ bụi low-poly ôm nửa phía sau và hai bên mỗi POI; dùng ô màu lá của bụi/cây sẵn có."""
    img = material_image(pal)
    leaf = None
    for o in meshes():
        if (match(o, "bui") or match(o, "cay")) and o.data.uv_layers and o.data.polygons:
            top = max(o.data.polygons, key=lambda p: p.center.z)
            leaf = tuple(o.data.uv_layers.active.data[top.loop_indices[0]].uv)
            break
    leaf = leaf or nearest_cell(img, (0.24, 0.6, 0.34))
    leaf_col = sample(img, *leaf)
    # tông lá thứ hai: ô xanh gần màu lá tối hơn một chút (không lấy chính ô lá)
    g = CAU_HINH["luoi_bang_mau"]
    target = shade(leaf_col, light=-0.2)
    greens = [((i + 0.5) / g, (j + 0.5) / g) for i in range(g) for j in range(g)]
    greens = [uv for uv in greens if uv != leaf and sample(img, *uv)[1] > max(sample(img, *uv)[0], sample(img, *uv)[2])]
    dark = min(greens, key=lambda uv: (sample(img, *uv) - target).length) if greens else leaf
    back = camera_back()
    side = Vector((-back.y, back.x, 0))
    total = 0
    for poi, centre, group in groups:
        objs = [o for o in group.objects if o.type == "MESH"]
        radius = max([(centre_of(o) - centre).length + max(o.dimensions.x, o.dimensions.y) / 2 for o in objs] + [6.0])
        radius = min(radius, 11.0) + 1.5
        n = CAU_HINH["bui_moi_poi"]
        for k in range(n):
            t = math.pi * (0.05 + 0.9 * k / (n - 1))
            pos = centre + (side * math.cos(t) + back * math.sin(t)) * radius * rng.uniform(0.95, 1.1)
            s = rng.uniform(1.4, 2.1)
            b = ico(group, pos + Vector((0, 0, s * 0.55)), s, (rng.uniform(1.0, 1.3), rng.uniform(0.9, 1.2), 0.75), pal,
                    leaf if rng.random() < 0.6 else dark)
            b.name = f"bui_poi_{poi['ten']}"
            total += 1
    bao_cao("3 to bui", bui_moi=total, o_mau_la=tuple(round(x, 3) for x in leaf))


# ============================== 2. ĐƯỜNG ==============================
def catmull(pts, steps=40):
    pts = [pts[0]] + list(pts) + [pts[-1]]
    out = []
    for i in range(1, len(pts) - 2):
        p0, p1, p2, p3 = pts[i - 1], pts[i], pts[i + 1], pts[i + 2]
        for k in range(steps):
            t = k / steps
            out.append(0.5 * (2 * p1 + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t * t
                              + (-p0 + 3 * p1 - 3 * p2 + p3) * t ** 3))
    out.append(pts[-1])
    return out


def strip(name, curve, half, z, pal, uv=None, mat=None):
    """Dải phẳng theo đường cong, đầu bắt đầu bo nửa tròn; tô ô bảng màu hoặc material dẫn xuất."""
    bm = bmesh.new()
    left, right = [], []
    for i, p in enumerate(curve):
        d = curve[min(len(curve) - 1, i + 1)] - curve[max(0, i - 1)]
        d.z = 0
        d.normalize()
        n = Vector((-d.y, d.x, 0))
        left.append(bm.verts.new(Vector((p.x, p.y, z)) + n * half))
        right.append(bm.verts.new(Vector((p.x, p.y, z)) - n * half))
    for i in range(len(curve) - 1):
        bm.faces.new((left[i], right[i], right[i + 1], left[i + 1]))
    p0, d0 = curve[0], curve[1] - curve[0]
    d0.z = 0
    d0.normalize()
    n0 = Vector((-d0.y, d0.x, 0))
    c = bm.verts.new(Vector((p0.x, p0.y, z)))
    ring = [bm.verts.new(Vector((p0.x, p0.y, z)) + (n0 * math.cos(t) - d0 * math.sin(t)) * half)
            for t in [math.pi * k / 10 for k in range(11)]]
    for k in range(10):
        bm.faces.new((c, ring[k], ring[k + 1]))
    me = bpy.data.meshes.new(name)
    bm.normal_update()
    bm.to_mesh(me)
    bm.free()
    for p in me.polygons:
        if p.normal.z < 0:
            p.flip()
    o = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(o)
    if mat:
        o.data.materials.append(mat)
    else:
        paint(o, pal, uv)
    return o


def dung_duong(pal):
    img = material_image(pal)
    old = [o for o in meshes() if match(o, "duong") or (match(o, "da") and max(o.dimensions) > 4)]
    road_uv = None
    for o in old:  # ô màu mặt đường sẵn có
        if o.name.lower().split(".")[0] == "duong" and o.data.uv_layers and o.data.polygons:
            road_uv = tuple(o.data.uv_layers.active.data[o.data.polygons[0].loop_indices[0]].uv)
    road_uv = road_uv or nearest_cell(img, (1.0, 0.91, 0.66))
    road_col = sample(img, *road_uv)
    for o in old:
        bpy.data.objects.remove(o, do_unlink=True)
    curve = catmull([screen_to_ground(u, v) for u, v in CAU_HINH["duong_uv"]])
    half = CAU_HINH["duong_rong"] / 2
    edge_col = shade(road_col, light=-0.2, sat=0.3, warm=0.35)  # gờ ấm, đậm hơn mặt đường
    strip("duong_vien", curve, half + CAU_HINH["gor_rong"], 0.18, pal, mat=flat_material("duong_gor", edge_col))
    road = strip("duong", curve, half, 0.24, pal, uv=road_uv)
    glow = pal.copy()  # mặt đường hơi tự sáng để giữ màu kem như mẫu (ánh sáng làm kem ngả xám)
    glow.name = pal.name + "_duong"
    nodes = glow.node_tree.nodes
    tex = next(n for n in nodes if n.type == "TEX_IMAGE")
    bsdf = nodes["Principled BSDF"]
    glow.node_tree.links.new(tex.outputs["Color"], bsdf.inputs["Emission Color"])
    bsdf.inputs["Emission Strength"].default_value = 0.45
    road.data.materials[0] = glow
    # Sỏi: thu nhỏ, dời ra rìa trong của đường, dồn về chỗ cua gắt nhất
    stones = [o for o in meshes() if match(o, "da") and max(o.dimensions) < 3]
    turn = lambda i: abs((curve[i + 1] - curve[i]).normalized().cross((curve[i] - curve[i - 1]).normalized()).z)
    bends = sorted(range(1, len(curve) - 1), key=lambda i: -turn(i))[:max(1, len(stones))]
    for k, o in enumerate(stones):
        i = bends[k % len(bends)]
        d = curve[i + 1] - curve[i]
        d.z = 0
        d.normalize()
        target = curve[i] + Vector((-d.y, d.x, 0)) * (1 if k % 2 else -1) * half * rng.uniform(0.6, 0.78)
        origin_to_centre(o)  # để thu nhỏ quanh chính viên sỏi, không bị kéo về gốc toạ độ
        o.location = Vector((target.x, target.y, 0.3))
        o.scale *= 0.7
    # Cây/bụi nền đè lên đường thì dời ra ngoài
    tree = kdtree.KDTree(len(curve))
    for i, p in enumerate(curve):
        tree.insert(Vector((p.x, p.y, 0)), i)
    tree.balance()
    moved = 0
    for o in meshes():
        if (match(o, "cay") or match(o, "bui")) and not o.users_collection[0].name.startswith("POI_"):
            c = centre_of(o)
            co, _, dist = tree.find(Vector((c.x, c.y, 0)))
            if dist < half + 2.5:
                away = Vector((c.x - co.x, c.y - co.y, 0))
                away = away.normalized() if away.length > 1e-3 else Vector((1, 0, 0))
                o.location += away * (half + 3.5 - dist)
                moved += 1
    bao_cao("4 duong", diem_duong=len(curve), soi=len(stones), cay_doi_cho=moved,
            mau_go=tuple(round(x, 2) for x in edge_col))


# ============================== 5. NHÃN HUD ==============================
def nhan_hud(groups, pal):
    """Bảng tên kiểu HUD dưới mỗi POI: nền kem bo góc, viền mực mảnh, bóng mềm, vạch vàng bên trái (chỗ icon)."""
    img = material_image(pal)
    hud = CAU_HINH["mau_hud"]
    uv_bg, uv_ink, uv_accent = (nearest_cell(img, hud[k]) for k in ("nen", "muc", "nhan"))
    q = bpy.context.scene.camera.matrix_world.to_quaternion()
    w, h = CAU_HINH["nhan"]["rong"], CAU_HINH["nhan"]["cao"]
    shadow_mat = flat_material("nhan_bong", (0.05, 0.08, 0.04), 0.3)
    count = 0
    for poi, centre, group in groups:
        base = centre - camera_back() * CAU_HINH["nhan"]["cach_duoi"] + Vector((0, 0, 1.6))
        for name, ww, hh, off, uv in (("nhan_bong", w + 0.3, h + 0.3, Vector((0.35, -0.35, -0.12)), None),
                                      ("nhan_vien", w + 0.36, h + 0.36, Vector((0, 0, -0.04)), uv_ink),
                                      ("nhan_nen", w, h, Vector((0, 0, 0)), uv_bg),
                                      ("nhan_vach", 0.9, h * 0.6, Vector((-w / 2 + 1.0, 0, 0.04)), uv_accent)):
            bpy.ops.mesh.primitive_plane_add(size=1)
            o = into(group, bpy.context.active_object)
            o.name = f"{name}_{poi['ten']}"
            o.scale = (ww, hh, 1)
            bpy.ops.object.transform_apply(scale=True)
            bev = o.modifiers.new("bo_goc", "BEVEL")
            bev.affect = "VERTICES"
            bev.width = min(ww, hh) * 0.35
            bev.segments = 3  # bo góc ít đoạn, hợp nét low-poly
            bpy.ops.object.modifier_apply(modifier=bev.name)
            o.rotation_euler = q.to_euler()  # quay mặt về camera như một tấm HUD
            o.location = base + q @ off
            if uv is None:
                o.data.materials.append(shadow_mat)
            else:
                paint(o, pal, uv)
            count += 1
    bao_cao("5 nhan hud", tam=count, nhan=len(groups))


# ============================== 6. ÁNH SÁNG ==============================
def anh_sang():
    sc = bpy.context.scene
    suns = [o for o in sc.objects if o.type == "LIGHT" and o.data.type == "SUN"]
    for l in suns:
        l.data.angle = math.radians(12)
        l.data.energy = min(l.data.energy, 4.0)
    if sc.world and sc.world.node_tree and "Background" in sc.world.node_tree.nodes:
        bg = sc.world.node_tree.nodes["Background"]
        bg.inputs["Strength"].default_value = max(bg.inputs["Strength"].default_value, 1.15)
    done = 0
    for attr, value in (("use_shadow_soft", True), ("use_gtao", True), ("gtao_distance", 1.5),
                        ("use_shadows", True), ("shadow_ray_count", 2), ("shadow_step_count", 8)):
        if hasattr(sc.eevee, attr):
            setattr(sc.eevee, attr, value)
            done += 1
    bao_cao("6 anh sang", mat_troi=len(suns), thiet_lap_eevee=done)


def main():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    if bpy.context.scene.camera is None:
        raise RuntimeError("Can mot camera de canh bo cuc theo khung hinh doc.")
    pal = palette_material()
    if pal is None:
        raise RuntimeError("Khong tim thay material bang mau (co anh) trong file.")
    ground = find_ground()
    if ground:
        lam_mem_co(ground)
    chi_nen = "--chi-nen" in args  # chỉ nền: không nhập công trình, không nhãn (Unity ghép cảnh và nhãn có chữ)
    groups = dat_poi(pal, chi_nen)
    dung_duong(pal)
    to_bui(groups, pal)
    if not chi_nen:
        nhan_hud(groups, pal)
    anh_sang()
    bao_cao("tong", mesh=len(meshes()), material=len(bpy.data.materials))
    if "--save" in args:
        bpy.ops.wm.save_as_mainfile(filepath=args[args.index("--save") + 1])
    if "--render" in args:
        bpy.context.scene.render.filepath = args[args.index("--render") + 1]
        bpy.ops.render.render(write_still=True)
    print("XONG LAM MEM")


if __name__ == "__main__":
    main()
