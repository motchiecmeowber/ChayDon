"""Dựng hình mặt trước của 12 Thẻ Ký Ức Quận 1 từ asset low-poly của game, kiểu tranh phẳng viền đậm. Mỗi cảnh chọn theo
trang thông tin của đường trong GDD (chương 5); công trình nổi tiếng chỉ gợi dáng bằng khối đơn giản, không chép
chi tiết, không logo. Chạy (đường dẫn tuyệt đối):
blender --background --factory-startup --python tao_the_ky_uc.py -- <...>/Assets/_Project/Art <...>/Assets/_Project/Art/UI/Cards [the_LeLoi ...]"""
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
CO = "6DBA45"
NUOC = "4A90B8"
KHO = (900, 1200)     # khung dọc 3:4, phần hình chiếm 70% thẻ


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


def paint(o, hexcol):
    o.data.materials.append(mat("m_" + hexcol, hexcol))
    return o


def box(size, loc, hexcol, rz=0):
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc, rotation=(0, 0, math.radians(rz)))
    o = bpy.context.active_object
    o.scale = size
    return paint(o, hexcol)


def ground(size, loc, hexcol):
    return box(size, loc, hexcol)


def cyl(r, h, loc, hexcol, rot=(0, 0, 0), verts=20):
    bpy.ops.mesh.primitive_cylinder_add(vertices=verts, radius=r, depth=h, location=loc,
                                        rotation=tuple(math.radians(a) for a in rot))
    return paint(bpy.context.active_object, hexcol)


def chop(w, h, loc, hexcol):
    """Mái chóp bốn mặt (tháp chuông, tháp đồng hồ)."""
    bpy.ops.mesh.primitive_cone_add(vertices=4, radius1=w * 0.7071, depth=h, location=loc,
                                    rotation=(0, 0, math.radians(45)))
    return paint(bpy.context.active_object, hexcol)


def mat_dong_ho(loc, r=1.1):
    """Mặt đồng hồ quay về phía -Y."""
    cyl(r, 0.2, loc, "FBF4E6", rot=(90, 0, 0))
    box((0.12, 0.05, r * 0.8), (loc[0], loc[1] - 0.12, loc[2] + r * 0.3), VIEN)
    box((r * 0.6, 0.05, 0.12), (loc[0] + r * 0.25, loc[1] - 0.12, loc[2]), VIEN)


def pho_doc(rong=10, dai=200, y0=-20):
    """Đường chạy dọc trục Y (từ camera đi xa), vỉa hè hai bên, vạch chia làn."""
    ground((140, dai, 0.2), (0, y0 + dai / 2, -0.1), VIA_HE)
    ground((rong, dai, 0.1), (0, y0 + dai / 2, 0.0), DUONG)
    lanes = max(2, int(rong // 3.2))
    for k in range(1, lanes):
        x = -rong / 2 + k * rong / lanes
        for y in range(y0, y0 + dai, 7):
            ground((0.15, 3.0, 0.02), (x, y, 0.06), VACH)


def pho_ngang(y, dai=160):
    """Đường chạy ngang trục X ở y (nhìn từ bên kia đường)."""
    ground((dai, 9, 0.1), (0, y, 0.0), DUONG)
    for x in range(-dai // 2, dai // 2, 6):
        ground((3.0, 0.15, 0.02), (x, y - 1.5, 0.06), VACH)
        ground((3.0, 0.15, 0.02), (x, y + 1.5, 0.06), VACH)


def day_nha(x, ys, files, rz):
    for y, f in zip(ys, files):
        place(f, (x, y, 0.05), rz)


# ---------- công trình gợi dáng ----------

def cho_ben_thanh(x, y):
    """Chợ: khối dài thấp mái ngói, cổng chính có tháp đồng hồ ở giữa (gợi dáng, mặt chính quay -Y)."""
    box((34, 18, 7), (x, y + 9, 3.5), "F2D27A")
    box((34.6, 18.6, 0.8), (x, y + 9, 7.4), "C8553D")
    box((9, 3, 11), (x, y - 1, 5.5), "FBF4E6")
    box((4, 0.4, 5.5), (x, y - 2.6, 2.75), "8E5B3A")          # cửa vòm (khối tối)
    box((5, 4, 7), (x, y, 14.5), "F2D27A")                    # thân tháp
    mat_dong_ho((x, y - 2.1, 15.2), 1.5)
    chop(5.4, 4, (x, y, 20.0), "C8553D")
    for dx in (-13, 13):                                       # hai cổng phụ
        box((5, 2.5, 8.5), (x + dx, y - 0.8, 4.25), "FBF4E6")


def nha_tho(x, y):
    """Nhà thờ gạch đỏ hai tháp chuông mái chóp xám (gợi dáng, mặt chính quay -Y)."""
    box((16, 32, 13), (x, y + 16, 6.5), "C8553D")
    box((16.6, 32.6, 1.0), (x, y + 16, 13.4), "5A6378")
    for dx in (-6.5, 6.5):
        box((5.5, 5.5, 24), (x + dx, y, 12), "C8553D")
        box((5.9, 5.9, 0.6), (x + dx, y, 16), "FBF4E6")
        chop(6.0, 9, (x + dx, y, 28.5), "5A6378")
        cyl(0.18, 2.4, (x + dx, y, 34), VIEN)                  # thánh giá: trụ đứng
        box((1.4, 0.2, 0.2), (x + dx, y, 34.4), VIEN)          # và thanh ngang
    cyl(2.4, 0.3, (x, y - 0.1, 10), "FBF4E6", rot=(90, 0, 0))  # cửa sổ hoa hồng
    box((4, 0.4, 6), (x, y - 0.1, 3), "6F3A2A")


def buu_dien(x, y, rz=0):
    """Bưu điện: mặt tiền dài màu vàng kem, khối giữa cao có mái vòm và đồng hồ (gợi dáng)."""
    o = bpy.data.objects.new("bd", None)
    bpy.context.scene.collection.objects.link(o)
    parts = [box((34, 12, 10), (0, 6, 5), "F2D7B6"),
             box((34.6, 12.6, 0.7), (0, 6, 10.3), "8FB98A"),
             box((9, 13, 14), (0, 6, 7), "F2D7B6"),
             box((4, 0.4, 7), (0, -0.6, 3.5), "4F7D5B")]
    for dx in (-12, -6, 6, 12):
        parts.append(box((2.4, 0.4, 4.5), (dx, -0.1, 4.5), "4F7D5B"))
    mat_dong_ho_obj = [cyl(1.2, 0.2, (0, -0.7, 11.5), "FBF4E6", rot=(90, 0, 0))]
    bpy.ops.mesh.primitive_uv_sphere_add(radius=4.6, location=(0, 6, 14), segments=16, ring_count=8)
    dome = paint(bpy.context.active_object, "8FB98A")
    dome.scale = (1, 1, 0.6)
    for p in parts + mat_dong_ho_obj + [dome]:
        p.parent = o
    o.location = (x, y, 0)
    o.rotation_euler = (0, 0, math.radians(rz))


def gia_ve(x, y, rz=0):
    """Giá vẽ ba chân với một bức tranh nhỏ trên vỉa hè."""
    for dx, tilt in ((-0.35, 8), (0.35, -8)):
        cyl(0.04, 1.8, (x + dx, y, 0.9), "8E5B3A", rot=(0, tilt, rz))
    cyl(0.04, 1.8, (x, y + 0.4, 0.9), "8E5B3A", rot=(-12, 0, rz))
    box((1.0, 0.06, 0.8), (x, y - 0.05, 1.45), "FBF4E6", rz)
    box((0.7, 0.07, 0.25), (x, y - 0.07, 1.35), "6DBA45", rz)   # tranh: đồng xanh
    box((0.7, 0.07, 0.2), (x, y - 0.07, 1.6), "8CC0E3", rz)     # trời
    cyl(0.12, 0.08, (x + 0.2, y - 0.08, 1.62), "FFD54F", rot=(90, 0, 0))  # mặt trời


def song_va_can_cau(y_bo):
    """Mặt sông từ bờ y_bo trở ra xa, bờ kè, cần cẩu xưởng tàu và một con tàu ở xa."""
    ground((300, 260, 0.1), (0, y_bo + 130, -0.05), NUOC)
    box((300, 1.2, 0.8), (0, y_bo, 0.3), "B8B2A7")
    for cx, cy in ((30, 70), (48, 82)):                        # cần cẩu: tháp, cần dài, đối trọng, dây cáp
        box((2.2, 2.2, 30), (cx, y_bo + cy, 15), "FFC610")
        box((2.6, 2.6, 3), (cx, y_bo + cy, 31), "E7441B")
        box((26, 1.2, 1.2), (cx - 11, y_bo + cy, 32.5), "FFC610")
        box((6, 1.4, 1.4), (cx + 4, y_bo + cy, 32.5), "FFC610")
        box((2.4, 2.4, 2.4), (cx + 6, y_bo + cy, 31), "2B2A33")
        cyl(0.08, 12, (cx - 20, y_bo + cy, 26.5), "2B2A33")
    box((22, 5, 3), (-20, y_bo + 45, 1.5), "FBF4E6")
    box((8, 4, 3), (-24, y_bo + 45, 4.5), "3FA7D6")


# ---------- render ----------

def render(name, cam_loc, target, lens, sun_rot=(50, 10, -30)):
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

    sc.render.resolution_x, sc.render.resolution_y = KHO
    sc.render.film_transparent = False
    sc.render.filepath = os.path.join(OUT, name + ".png")
    bpy.ops.render.render(write_still=True)
    print("ANH", sc.render.filepath)


# ---------- 12 cảnh ----------

def the_NguyenHue():
    """Phố đi bộ: đài phun nước, đèn, ghế đá, người dạo phố; cuối đường là tòa nhà kiểu Pháp."""
    reset()
    ground((120, 220, 0.2), (0, 40, -0.1), VIA_HE)
    ground((10, 200, 0.05), (-17, 40, 0.02), DUONG)
    ground((10, 200, 0.05), (17, 40, 0.02), DUONG)
    place("Pho/ToaNha_PhapThuoc", (0, 70, 0))
    day_nha(-23, (-4, 18, 30, 44), ("Pho/TTTM_Plaza", "Pho/KhachSan_Mini", "Pho/ChungCu_Cu", "Pho/KhachSan_Mini"), 90)
    day_nha(23, (-8, 10, 32, 42), ("Pho/KhachSan_Mini", "Pho/CaoOc_Kinh", "Pho/KhachSan_Mini", "Pho/KhachSan_Mini"), -90)
    for y in (-14, 2, 18, 34, 50):
        place("CongVien/CayBang", (-11, y, 0), y * 7)
        place("CongVien/CayBang", (11, y, 0), y * 11)
    place("CongVien/DaiPhunNuoc", (0, 2, 0))
    place("CongVien/DaiPhunNuoc", (0, 30, 0))
    for y in (-8, 10, 26, 42):
        place("CongVien/DenCongVien", (-7, y, 0))
        place("CongVien/DenCongVien", (7, y, 0))
    for y in (-4, 22):
        place("CongVien/GheDa", (-5, y + 3, 0), 90)
        place("CongVien/GheDa", (5, y + 3, 0), -90)
    for (x, y, rz), f in zip(((-2.5, -12, 160), (2.2, -9, 10), (-4, 8, 200), (3.5, 12, 0), (1.2, -3, 90)),
                             ("Nguoi/NuSinhAoDai", "Nguoi/NguoiDiBo_1", "Nguoi/NguoiDiBo_2", "Nguoi/OngCu", "Nguoi/TreEm")):
        place(f, (x, y, 0), rz)
    render("the_NguyenHue", (0, -32, 4.5), (0, 30, 9), 32)


def the_LyTuTrong():
    """Bảo tàng Thành phố (Dinh Gia Long cũ) sau bãi cỏ, cây me, shipper chạy ngang."""
    reset()
    ground((160, 120, 0.2), (0, 20, -0.1), VIA_HE)
    pho_ngang(-16)
    ground((60, 26, 0.05), (0, 10, 0.03), CO)
    place("Pho/BaoTang", (0, 12, 0.06))
    for x, y, f in ((-17, 26, "Pho/CayDau_Cao"), (18, 28, "Pho/CaySao_Cao"), (-27, 16, "Pho/CaySao_Cao"),
                    (28, 18, "Pho/CayDau_Cao")):
        place(f, (x, y, 0.05), 40 * x)
    for x in (-13, 13):
        place("Pho/CayMe", (x, -8.2, 0.05), 30 * x)
    place("CongVien/HangRao_4m", (-18, -2.8, 0.05))
    place("CongVien/HangRao_4m", (18, -2.8, 0.05))
    place("XeShipper/XeShipper", (-2.5, -14.5, 0), 90)
    place("XeAI/XeMayAI_1", (5, -18, 0), 90)
    place("Nguoi/OngCu", (-10, -8.4, 0.05), -30)
    render("the_LyTuTrong", (0, -31, 3.0), (0, 8, 7.5), 30)


def the_LeLoi():
    """Đại lộ rợp cây dẫn tới chợ có tháp đồng hồ ở cuối đường."""
    reset()
    pho_doc(rong=14)
    cho_ben_thanh(0, 56)
    day_nha(-17, (-6, 6, 18, 30, 42), ("Pho/KhachSan_Mini", "Pho/NhaOng_3", "Pho/ToaNha_PhapThuoc", "Pho/NhaOng_5",
                                       "Pho/KhachSan_Mini"), 90)
    day_nha(17, (-8, 4, 16, 28, 40), ("Pho/NhaOng_2", "Pho/KhachSan_Mini", "Pho/NhaOng_6", "Pho/ChungCu_Cu",
                                      "Pho/NhaOng_1"), -90)
    for y in range(-10, 60, 11):
        place("Pho/CayDau_Cao", (-9, y, 0.05), y * 13)
        place("Pho/CayDau_Cao", (9, y + 5, 0.05), y * 7)
    for (x, y), f in zip(((-3, -4), (2.5, 6), (-1, 18), (4, 30)), ("XeAI/XeMayAI_1", "XeAI/XeSo_A1", "XeAI/XeSo_B2",
                                                                    "XeAI/XeMayAI_2")):
        place(f, (x, y, 0), 0)
    place("XeShipper/XeShipper", (1.5, -8, 0), 0)
    render("the_LeLoi", (0, -18, 3.4), (0, 50, 10), 32)


def the_DongKhoi():
    """Phố Catinat xưa: dãy khách sạn, cửa hàng kiểu Pháp, cây me, xe máy cổ."""
    reset()
    pho_doc(rong=9)
    day_nha(-13, (-6, 6, 20, 34, 48), ("Pho/ToaNha_PhapThuoc", "Pho/KhachSan_Mini", "Pho/BietThu_Phap",
                                       "Pho/KhachSan_Mini", "Pho/ToaNha_PhapThuoc"), 90)
    day_nha(13, (-4, 10, 22, 36, 50), ("Pho/KhachSan_Mini", "Pho/BietThu_Phap_2", "Pho/KhachSan_Mini",
                                       "Pho/ToaNha_PhapThuoc", "Pho/KhachSan_Mini"), -90)
    for y in range(-8, 50, 12):
        place("Pho/CayMe", (-6.5, y, 0.05), y * 9)
        place("Pho/CayMe", (6.5, y + 6, 0.05), y * 5)
    for (x, y), f in zip(((-1.5, -2), (2, 9), (-2, 20)), ("XeAI/XeSo_A1", "XeAI/XeSo_B2", "XeAI/XeMayAI_2")):
        place(f, (x, y, 0), 0)
    for (x, y, rz), f in zip(((-7.5, -6, 80), (7.2, 0, -100), (-7.8, 6, 90)),
                             ("Nguoi/NuSinhAoDai", "Nguoi/NhanVienVanPhong", "Nguoi/OngCu")):
        place(f, (x, y, 0.05), rz)
    render("the_DongKhoi", (0, -18, 3.2), (0, 40, 7), 30)


def the_HaiBaTrung():
    """Phố buôn bán sầm uất: nhà ống nhiều tầng sát nhau, biển hiệu, xe máy đông."""
    reset()
    pho_doc(rong=10)
    left = ("Pho/NhaOng_1", "Pho/NhaOng_2", "Pho/NhaOng_3", "Pho/NhaOng_4", "Pho/NhaOng_5", "Pho/NhaOng_6")
    right = ("Pho/NhaOng_7", "Pho/NhaOng_8", "Pho/NhaOng_2", "Pho/NhaOng_5", "Pho/NhaOng_1", "Pho/NhaOng_3")
    day_nha(-12.5, range(-6, 60, 8), left, 90)
    day_nha(12.5, range(-2, 60, 8), right, -90)
    for y, f in ((-4, "Pho/BienHopDen_Pho"), (8, "Pho/BienHopDen_CaPhe"), (20, "Pho/BienChuA_BanhMi")):
        place(f, (-7.2, y, 0.05), 180)
    for y, f in ((0, "Pho/BienHopDen_ComTam"), (14, "Pho/BienChuA_TraSua")):
        place(f, (7.2, y, 0.05), 0)
    for (x, y), f in zip(((-3, -3), (-0.5, 1), (2.5, -1), (3.5, 6), (-2.5, 9), (0.5, 13), (-3.5, 17), (2.8, 20)),
                         ("XeAI/XeMayAI_1", "XeAI/XeSo_A1", "XeAI/XeHaiNguoi_A1", "XeAI/XeMayAI_2", "XeAI/XeSo_B2",
                          "XeAI/XeTayGaLon_1", "XeAI/XeSo_A2", "XeAI/XeMayAI_1")):
        place(f, (x, y, 0), 0)
    render("the_HaiBaTrung", (1.5, -14, 3.4), (0, 30, 6), 30)


def the_Pasteur():
    """Tòa nhà kiểu Pháp sau hàng rào và cây cao, gợi Viện Pasteur; nhìn từ bên kia đường."""
    reset()
    ground((160, 120, 0.2), (0, 20, -0.1), VIA_HE)
    pho_ngang(-14)
    ground((50, 18, 0.05), (0, 6, 0.03), CO)
    place("Pho/ToaNha_PhapThuoc", (0, 10, 0.06))
    for x in range(-22, 23, 4):
        if abs(x) > 2:
            place("CongVien/HangRao_4m", (x, -2.6, 0.05))
    for x, y, f in ((-14, 2, "Pho/CayDau_Cao"), (14, 3, "Pho/CaySao_Cao"), (-24, 12, "Pho/CaySao_Cao"),
                    (24, 10, "Pho/CayDau_Cao")):
        place(f, (x, y, 0.05), 30 * x)
    place("Nguoi/NhanVienVanPhong", (-3.5, -5, 0.05), 200)
    place("Nguoi/HocSinh", (4, -5.4, 0.05), 160)
    place("XeAI/XeMayAI_2", (-6, -15.5, 0), 90)
    render("the_Pasteur", (0, -28, 3.0), (0, 8, 7), 30)


def the_LeDuan():
    """Đại lộ rộng rợp cây mở ra công trường: nhà thờ hai tháp chuông, bưu điện bên phải."""
    reset()
    pho_doc(rong=16)
    ground((70, 40, 0.05), (0, 62, 0.02), VIA_HE)
    nha_tho(0, 72)
    buu_dien(30, 58, -90)
    ground((12, 12, 0.06), (0, 56, 0.04), CO)
    for y in range(-12, 48, 10):
        place("Pho/CayDau_Cao", (-10.5, y, 0.05), y * 11)
        place("Pho/CaySao_Cao", (10.5, y + 5, 0.05), y * 7)
    for (x, y), f in zip(((-4, -2), (3, 8), (-1, 20)), ("XeAI/XeMayAI_1", "XeAI/XeSo_B2", "XeAI/XeTayGaLon_1")):
        place(f, (x, y, 0), 0)
    render("the_LeDuan", (-3, -22, 4.2), (0, 60, 13), 30)


def the_HamNghi():
    """Đại lộ có dải cây giữa, cao ốc hai bên; trên vỉa hè một giá vẽ (vua Hàm Nghi về sau là họa sĩ)."""
    reset()
    pho_doc(rong=18)
    ground((3, 200, 0.3), (0, 80, 0.1), CO)
    for y in range(-10, 70, 9):
        place("Pho/CayXanh_1" if y % 2 else "Pho/CayXanh_2", (0, y, 0.25), y * 17)
    day_nha(-17, (-4, 14, 32), ("Pho/CaoOc_Kinh", "Pho/KhachSan_Mini", "Pho/CaoOc_Kinh"), 90)
    day_nha(17, (0, 18, 36), ("Pho/ChungCu_Cu", "Pho/CaoOc_Kinh", "Pho/KhachSan_Mini"), -90)
    gia_ve(-11.5, -6.5, -25)
    place("Nguoi/OngCu", (-12.6, -5.8, 0.05), 120)
    for (x, y), f in zip(((-5, 4), (5, 10), (-6, 18)), ("XeAI/XeMayAI_2", "XeAI/XeSo_A1", "XeAI/XeChoHang_1")):
        place(f, (x, y, 0), 0)
    render("the_HamNghi", (-11, -13.5, 2.0), (-4, 20, 4), 28)


def the_TonDucThang():
    """Đường ven sông Sài Gòn, bờ kè, tàu, xa xa cần cẩu xưởng tàu Ba Son."""
    reset()
    ground((200, 40, 0.2), (0, -10, -0.1), VIA_HE)
    pho_ngang(-12)
    song_va_can_cau(4)
    for x in (-26, -14, 14, 26):
        place("Pho/CaySao_Cao", (x, 1.5, 0.05), x * 9)
    for x in (-18, -6, 6, 18):
        place("CongVien/GheDa", (x, 0.5, 0.05), 180)
    place("XeShipper/XeShipper", (-4, -10.5, 0), 90)
    place("XeAI/XeMayAI_1", (6, -13.5, 0), -90)
    place("Nguoi/NguoiTapTheDuc", (3, 0, 0.05), 200)
    render("the_TonDucThang", (0, -22, 4.5), (0, 40, 9), 30)


def the_TranHungDao():
    """Đại lộ dài nhiều làn, xe máy và xe chở hàng chạy về phía xa, nối trung tâm với Chợ Lớn."""
    reset()
    pho_doc(rong=22, dai=320)
    day_nha(-17, range(-6, 140, 12), ("Pho/NhaOng_1", "Pho/KhachSan_Mini", "Pho/NhaOng_4", "Pho/ChungCu_Cu",
                                      "Pho/NhaOng_6", "Pho/NhaOng_2", "Pho/KhachSan_Mini", "Pho/NhaOng_3",
                                      "Pho/NhaOng_5", "Pho/NhaOng_7", "Pho/NhaOng_8", "Pho/NhaOng_1",
                                      "Pho/NhaOng_2"), 90)
    day_nha(17, range(-2, 140, 12), ("Pho/NhaOng_5", "Pho/NhaOng_8", "Pho/ChungCu_Cu", "Pho/NhaOng_2",
                                     "Pho/KhachSan_Mini", "Pho/NhaOng_7", "Pho/NhaOng_1", "Pho/NhaOng_4",
                                     "Pho/NhaOng_6", "Pho/NhaOng_3", "Pho/KhachSan_Mini", "Pho/NhaOng_5"), -90)
    for y in range(-8, 140, 14):
        place("Pho/CotDien", (-11.5, y, 0.05))
    for (x, y), f in zip(((-8, 2), (-3, 10), (3, 6), (8, 16), (-6, 26), (1, 34), (6, 44), (-2, 60)),
                         ("XeAI/XeMayAI_1", "XeAI/XeChoHang_1", "XeAI/XeSo_A1", "XeAI/XeBaGac_1", "XeAI/XeMayAI_2",
                          "XeAI/XeSo_B2", "XeAI/XeChoHang_2", "XeAI/XeTayGaLon_1")):
        place(f, (x, y, 0), 0)
    render("the_TranHungDao", (0, -16, 4.5), (0, 120, 3), 30)


def the_PhamNguLao():
    """Một bên công viên 23 Tháng 9, bên kia phố du lịch ba lô: quán vỉa hè, ghế nhựa, khách ngồi."""
    reset()
    pho_doc(rong=9)
    ground((40, 120, 0.06), (-25, 40, 0.03), CO)
    for y in range(-6, 60, 12):
        place("CongVien/CayBang", (-11, y, 0.05), y * 9)
        place("CongVien/DenCongVien", (-7.5, y + 5, 0.05))
    place("CongVien/GheDa", (-9, 2, 0.05), 90)
    place("CongVien/GheDa", (-9, 16, 0.05), 90)
    day_nha(11, (-4, 3, 10, 17, 24, 31), ("Hem/HemQuan_CaPhe", "Hem/HemQuan_ComTam", "Hem/HemTiem_TapHoa",
                                         "Hem/HemQuan_CaPhe_MaiBang", "Hem/HemQuan_ComTam_Rong", "Hem/HemTiem_CatToc"), -90)
    for (y, f) in ((-2, "Nguoi/NguoiNgoiGhe_1"), (5, "Nguoi/NguoiNgoiGhe_2"), (12, "Nguoi/NguoiNgoiGhe_1")):
        place(f, (7.4, y, 0.05), -90)
    place("Nguoi/NguoiDiBo_5", (6.8, 1, 0.05), 180)
    place("Nguoi/NguoiGanhHang", (-6.5, 4, 0.05), 20)
    for (x, y), f in zip(((-1.5, 0), (2, 12)), ("XeAI/XeMayAI_1", "XeAI/XeSo_A1")):
        place(f, (x, y, 0), 0)
    render("the_PhamNguLao", (1, -14, 3.6), (1, 24, 3.6), 28)


def the_ThaiVanLung():
    """Con đường yên tĩnh, hàng cây cao, một tòa bệnh viện kiểu cũ (gợi tên phố Bệnh viện)."""
    reset()
    pho_doc(rong=8)
    place("Pho/BenhVien", (20, 22, 0.05), -90)
    day_nha(-12, (-4, 10, 26, 40), ("Pho/NhaTret_1", "Pho/BietThu_HienDai", "Pho/NhaO_1", "Pho/NhaTret_2"), 90)
    for y in range(-8, 56, 11):
        place("Pho/CaySao_Cao", (-6, y, 0.05), y * 13)
        place("Pho/CayDau_Cao", (6, y + 5, 0.05), y * 7)
    place("XeAI/XeSo_B2", (1.5, 8, 0), 0)
    place("Nguoi/NhanVienVanPhong", (6.8, -3, 0.05), 180)
    place("Nguoi/BaCu", (-6.8, 2, 0.05), 10)
    render("the_ThaiVanLung", (-1.5, -16, 3.2), (3, 32, 7), 28)


CANH = {f.__name__: f for f in (the_LeDuan, the_LyTuTrong, the_Pasteur, the_LeLoi, the_DongKhoi, the_NguyenHue,
                                the_HaiBaTrung, the_HamNghi, the_TonDucThang, the_TranHungDao, the_PhamNguLao,
                                the_ThaiVanLung)}
for ten, ham in CANH.items():
    if not CHON or ten in CHON:
        ham()
