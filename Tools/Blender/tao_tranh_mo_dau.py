"""Dựng 3 khung tranh mở đầu của hướng dẫn (GDD 6.2.7 bước 0) từ asset low-poly của game, kiểu tranh phẳng viền đậm
như ảnh thử Thẻ Ký Ức. Chạy (trong thư mục Tools/Blender):
blender --background --factory-startup --python tao_tranh_mo_dau.py -- ../../Assets/_Project/Art ../../Assets/_Project/Art/UI/Intro [intro_1 ...]"""
import bpy, sys, os, math
from mathutils import Vector

ARGS = sys.argv[sys.argv.index("--") + 1:]
ROOT, OUT = ARGS[0], ARGS[1]
CHON = set(ARGS[2:])
os.makedirs(OUT, exist_ok=True)

VIEN = "2B2A33"       # màu viền, trùng màu "vien" của bảng màu asset
GIAY = "F4E9D4"       # nền giấy thay cho bầu trời
VIA_HE = "D9C9B0"
DUONG = "63666B"
VACH = "FBF4E6"


def lin(h):
    r, g, b = (int(h[i:i + 2], 16) / 255 for i in (0, 2, 4))
    return tuple(c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4 for c in (r, g, b))


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def place(f, loc, rz=0, s=1.0):
    bpy.ops.import_scene.fbx(filepath=os.path.join(ROOT, "Models", f + ".fbx"))
    o = [x for x in bpy.context.selected_objects if x.parent is None][0]  # bỏ qua Empty con (điểm gắn)
    o.location = loc
    o.rotation_euler = (o.rotation_euler[0], o.rotation_euler[1], math.radians(rz))
    o.scale = (s * o.scale[0], s * o.scale[1], s * o.scale[2])
    return o


def mat(name, hexcol):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes = True
    p = m.node_tree.nodes["Principled BSDF"]
    p.inputs["Base Color"].default_value = (*lin(hexcol), 1)
    p.inputs["Roughness"].default_value = 0.9
    return m


def ground(size, loc, hexcol):
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc)
    o = bpy.context.active_object
    o.scale = size
    o.data.materials.append(mat("nen_" + hexcol, hexcol))
    return o


def duong(y, dai=160):
    """Mặt đường ba làn chạy theo trục X ở y, vỉa hè hai bên."""
    ground((dai, 9, 0.1), (0, y, 0.0), DUONG)
    for x in range(-dai // 2, dai // 2, 6):
        ground((3.0, 0.15, 0.02), (x, y - 1.5, 0.06), VACH)
        ground((3.0, 0.15, 0.02), (x, y + 1.5, 0.06), VACH)


def render(name, res, cam_loc, target, lens, sun_rot=(50, 10, -30)):
    sc = bpy.context.scene
    for eng in ("BLENDER_EEVEE_NEXT", "BLENDER_EEVEE"):
        try:
            sc.render.engine = eng
            break
        except TypeError:
            pass
    try:
        sc.eevee.taa_render_samples = 64
    except AttributeError:
        pass
    sc.view_settings.view_transform = "Standard"  # giữ đúng màu bảng màu, không nén tông
    sc.world = bpy.data.worlds.new("w")
    sc.world.use_nodes = True
    bg = sc.world.node_tree.nodes["Background"]
    bg.inputs["Color"].default_value = (*lin(GIAY), 1)
    bg.inputs["Strength"].default_value = 0.9  # sáng đều để mảng màu phẳng như tranh
    sun = bpy.data.objects.new("sun", bpy.data.lights.new("sun", "SUN"))
    sun.data.energy = 3.2
    sun.data.color = lin("FFE7A8")
    sun.data.angle = math.radians(4)
    sun.rotation_euler = [math.radians(a) for a in sun_rot]
    sc.collection.objects.link(sun)

    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
    sc.collection.objects.link(cam)
    cam.location = cam_loc
    cam.rotation_euler = (Vector(target) - Vector(cam_loc)).to_track_quat("-Z", "Y").to_euler()
    cam.data.lens = lens
    cam.data.clip_end = 1000
    sc.camera = cam

    # Viền đậm bằng Freestyle: đường bao, mép vật thể và nếp gấp lớn
    sc.render.use_freestyle = True
    sc.render.line_thickness_mode = "ABSOLUTE"
    vl = sc.view_layers[0]
    vl.use_freestyle = True
    fs = vl.freestyle_settings
    fs.crease_angle = math.radians(118)
    ls = fs.linesets[0] if fs.linesets else fs.linesets.new("vien")
    ls.select_by_visibility = True
    ls.select_silhouette = ls.select_border = ls.select_crease = True
    if ls.linestyle is None:  # cảnh trống từ factory settings chưa có kiểu nét
        ls.linestyle = bpy.data.linestyles.new("vien")
    ls.linestyle.color = lin(VIEN)
    ls.linestyle.thickness = 2.4

    sc.render.resolution_x, sc.render.resolution_y = res
    sc.render.film_transparent = False
    sc.render.filepath = os.path.join(OUT, name + ".png")
    bpy.ops.render.render(write_still=True)
    print("ANH", sc.render.filepath)


def intro_1():
    """Sài Gòn sáng sớm: Út trên chiếc xe chở hàng, phố nhà ống, cây me, vài xe máy."""
    reset()
    ground((160, 120, 0.2), (0, 20, -0.1), VIA_HE)
    duong(-6)
    for x, f in ((-24, "Pho/NhaOng_1"), (-16, "Pho/NhaOng_3"), (-8, "Pho/NhaOng_5"), (0, "Pho/NhaOng_2"),
                 (8, "Pho/NhaOng_6"), (16, "Pho/NhaOng_4"), (24, "Pho/NhaOng_7")):
        place(f, (x, 6.5, 0.05))
    for x in (-12, 4, 20):
        place("Pho/CayMe", (x, 1.2, 0.05), 25 * x)
    place("Pho/CotDien", (-4, 1.0, 0.05))
    place("XeShipper/XeShipper", (0, -7.5, 0), 90)
    place("XeShipper/ThungHang", (-0.75, -7.5, 0.9), 90)
    place("XeAI/XeMayAI_1", (7, -4.5, 0), 90)
    place("XeAI/XeSo_A1", (-9, -9, 0), 90)
    render("intro_1", (900, 900), (6, -19, 3.0), (0, 1, 4.5), 32)


def intro_2():
    """Trạm Ký Ức sau tiệm tạp hóa của Cô Ba; Út dựng xe trước trạm, Cô Ba ra đón."""
    reset()
    ground((120, 120, 0.2), (0, 10, -0.1), VIA_HE)
    duong(-8)
    place("DiaDiem/TramKyUc", (0, 5, 0.05))
    place("Pho/NhaOng_2", (-10, 6.5, 0.05))
    place("Pho/NhaOng_6", (10, 6.5, 0.05))
    place("Pho/CayMe", (-6, 0.5, 0.05), 40)
    place("XeShipper/XeShipper", (2.5, -1.5, 0.05), 160)
    place("Nguoi/BaCu", (-1.2, 0.2, 0.05), 200)
    place("Nguoi/NguoiDiBo_2", (1.4, -0.4, 0.05), 150)
    render("intro_2", (900, 900), (5, -16, 3.6), (0, 2, 3.0), 30)


def intro_3():
    """Mỗi con đường một câu chuyện: góc hẻm có cổng, biển số nhà, người dân trò chuyện dưới tán cây."""
    reset()
    ground((120, 120, 0.2), (0, 10, -0.1), VIA_HE)
    duong(-8)
    place("Hem/CongHem", (0, 1.5, 0.05), 0, 0.8)
    for x, f in ((-9, "Hem/NhaHem_1"), (-4.5, "Hem/HemQuan_CaPhe"), (4.5, "Hem/NhaHem_3"), (9, "Hem/HemTiem_TapHoa")):
        place(f, (x, 7, 0.05))
    place("DiaDiem/BienSoNha", (-3.2, 1.0, 0.05))
    place("Pho/CayMe", (11.5, 0.8, 0.05), 30)
    place("Nguoi/OngCu", (-1.6, -0.6, 0.05), 160)
    place("Nguoi/NuSinhAoDai", (1.2, -0.8, 0.05), 210)
    place("Nguoi/TreEm", (2.4, -1.4, 0.05), 190)
    render("intro_3", (900, 900), (-4, -15, 3.4), (0, 3, 3.2), 30)


CANH = {"intro_1": intro_1, "intro_2": intro_2, "intro_3": intro_3}
for ten, ham in CANH.items():
    if not CHON or ten in CHON:
        ham()
