# Render từng món hàng thành ảnh riêng (nền trong suốt) để màn chờ rải ngẫu nhiên quanh chữ "Chạy Đơn": ly cà phê,
# bó hoa, bánh kem, trà sữa, bình gốm từ model của game, thêm một nón bảo hiểm dựng ngay ở đây.
# Chạy: blender --background --factory-startup --python ve_mon_hang.py -- <Assets/_Project/Art> <thư mục ra>
import importlib.util
import math
import os
import sys

import bpy
from mathutils import Vector

args = sys.argv[sys.argv.index("--") + 1:]
ART, OUT = os.path.abspath(args[0]), os.path.abspath(args[1])
os.makedirs(OUT, exist_ok=True)

sys.argv = [sys.argv[0], "--", ART, "khong"]  # dùng lại hàm của tao_asset_lowpoly.py, không xuất model nào
spec = importlib.util.spec_from_file_location("lp", os.path.join(os.path.dirname(__file__), "tao_asset_lowpoly.py"))
lp = importlib.util.module_from_spec(spec)
spec.loader.exec_module(lp)

RES = 512
MON = {  # tên ảnh: file model (None: dựng trong script)
    "mon_caphe": "Models/HangHoa/CaPhe_Nguyen.fbx",
    "mon_bohoa": "Models/HangHoa/BoHoa_Nguyen.fbx",
    "mon_banhkem": "Models/HangHoa/BanhKem_Nguyen.fbx",
    "mon_trasua": "Models/HangHoa/TraSua_Nguyen.fbx",
    "mon_binhgom": "Models/HangHoa/BinhGom_Nguyen.fbx",
    "mon_non": None,
}


def mau(hex_name):
    m = bpy.data.materials.new(hex_name)
    m.use_nodes = True
    m.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (*lp.lin(lp.HEX[hex_name]), 1)
    return m


def non_bao_hiem():
    """Nón bảo hiểm nửa đầu: vỏ vàng, sọc cam, kính mực."""
    bpy.ops.mesh.primitive_uv_sphere_add(segments=12, ring_count=8, radius=0.16, location=(0, 0, 0))
    vo = bpy.context.object
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="DESELECT")
    bpy.ops.object.mode_set(mode="OBJECT")
    for v in vo.data.vertices:
        v.select = v.co.z < -0.01
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.delete(type="VERT")
    bpy.ops.object.mode_set(mode="OBJECT")
    vo.data.materials.append(mau("vang"))
    bpy.ops.mesh.primitive_cylinder_add(vertices=12, radius=0.163, depth=0.03, location=(0, 0, 0.005))
    bpy.context.object.data.materials.append(mau("cam"))
    bpy.ops.mesh.primitive_cube_add(size=1, location=(0, -0.13, 0.06))
    kinh = bpy.context.object
    kinh.scale = (0.2, 0.05, 0.07)
    kinh.rotation_euler[0] = math.radians(20)
    kinh.data.materials.append(mau("vien"))
    for o in bpy.context.scene.objects:
        if o.type == "MESH":
            o.data.polygons.foreach_set("use_smooth", [False] * len(o.data.polygons))


CHON = set(args[2:])  # chỉ render các món này (trống: tất cả)

for ten, f in MON.items():
    if CHON and ten not in CHON:
        continue
    lp.reset()
    if f:
        lp.place(f, (0, 0, 0), 25, 1.0)
    else:
        non_bao_hiem()
    pts = [o.matrix_world @ Vector(c) for o in bpy.context.scene.objects if o.type == "MESH" for c in o.bound_box]
    lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    tam, co = (lo + hi) / 2, max(hi - lo)
    if not f:
        co *= 0.4  # khung bao của nửa cầu còn tính phần đã xoá, thu lại cho vừa nón
    sc = bpy.context.scene
    sc.render.film_transparent = True
    sc.view_settings.exposure = 0.6
    # Nhìn chéo từ trước, hơi cao; khung vừa món hàng
    lp.setup_render(os.path.join(OUT, ten + ".png"), (RES, RES), lp.HEX["bau_troi"],
                    tuple(tam + Vector((co * 1.2, -co * 3.0, co * 1.6))), tuple(tam), co * 1.45,
                    world_strength=1.5, sun_rot=(40, 0, -30))
print("XONG MON HANG", OUT)
