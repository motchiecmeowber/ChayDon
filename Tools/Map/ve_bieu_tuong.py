# Vẽ biểu tượng ứng dụng "Chạy Đơn" từ màn chờ: chữ Đ trắng viền mực, khối cam đổ xuống, ghim giao hàng vàng
# cắm trên chữ (như logo), đặt trên nền vàng có đường giao hàng nét đứt của màn chờ.
# Chạy: python ve_bieu_tuong.py   (ghi Assets/_Project/Art/UI/Icon/: icon.png, icon_tron.png, icon_nen.png, icon_chu.png)
# icon.png là biểu tượng đầy đủ; icon_nen + icon_chu là hai lớp cho biểu tượng thích ứng của Android.
import os

from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
ART = os.path.join(HERE, "..", "..", "Assets", "_Project", "Art")
INK, ORANGE, YEL, WHITE = (0x2B, 0x2A, 0x33, 255), (0xFF, 0x65, 0x00, 255), (0xFF, 0xC6, 0x10, 255), (255, 255, 255, 255)
N = 1024
OUT = os.path.join(ART, "UI", "Icon")


def font(size, weight):
    f = ImageFont.truetype(os.path.join(ART, "Fonts", "Baloo2-Variable.ttf"), size)
    try:
        f.set_variation_by_axes([weight])
    except Exception:
        pass
    return f


def nen():
    # Lấy phần giữa ảnh nền màn chờ (vàng nhạt dần, đường nét đứt), cắt vuông rồi phóng lên 1024
    bg = Image.open(os.path.join(ART, "UI", "Splash", "nen_man_cho.png")).convert("RGBA")
    w, h = bg.size
    top = (h - w) // 2
    bg = bg.crop((0, top, w, top + w)).resize((N, N), Image.LANCZOS)
    return Image.blend(bg, Image.new("RGBA", (N, N), YEL), 0.45)  # đậm màu hơn để nổi giữa các ứng dụng khác


def chu(co):
    # Chữ Đ + ghim, co = tỉ lệ so với cạnh 1024 (lớp Android cần thu vào vùng an toàn giữa ảnh)
    img = Image.new("RGBA", (N, N), (0, 0, 0, 0))
    F = font(int(760 * co), 800)
    vien_w = int(46 * co)
    tam = (N // 2, int(N * 0.5 + 120 * co))  # chữ hơi thấp xuống để chừa chỗ cho ghim

    def mask(stroke=0):
        m = Image.new("L", (N, N), 0)
        ImageDraw.Draw(m).text(tam, "Đ", font=F, anchor="mm", fill=255, stroke_width=stroke, stroke_fill=255)
        return m

    vien, ruot = mask(vien_w), mask()
    khoi = Image.new("RGBA", (N, N), (0, 0, 0, 0))
    khoi.paste(ORANGE, (0, 0), vien)
    img.alpha_composite(khoi, (0, int(26 * co)))  # khối cam đổ xuống dưới chữ
    img.paste(INK, (0, 0), vien)
    img.paste(WHITE, (0, 0), ruot)

    # Ghim vàng cắm trên đỉnh chữ
    top = vien.getbbox()[1]
    r = 118 * co
    px, py = N / 2 + 20 * co, top - r * 0.9
    g = ImageDraw.Draw(img)

    def ghim(rr, col):
        g.ellipse((px - rr, py - rr, px + rr, py + rr), fill=col)
        g.polygon([(px - rr * 0.82, py + rr * 0.5), (px + rr * 0.82, py + rr * 0.5), (px, py + rr * 2.1)], fill=col)

    ghim(r, INK)
    ghim(r - 24 * co, YEL)
    k = 36 * co
    g.ellipse((px - k, py - k, px + k, py + k), fill=INK)
    return img


def can_giua(img):
    # Dời nội dung về giữa ảnh theo khung bao
    box = img.getbbox()
    out = Image.new("RGBA", (N, N), (0, 0, 0, 0))
    out.alpha_composite(img.crop(box), ((N - (box[2] - box[0])) // 2, (N - (box[3] - box[1])) // 2))
    return out


os.makedirs(OUT, exist_ok=True)
nen_img = nen()
full = nen_img.copy()
full.alpha_composite(can_giua(chu(1.0)))
full.convert("RGB").save(os.path.join(OUT, "icon.png"))
tron = Image.new("L", (N, N), 0)
ImageDraw.Draw(tron).ellipse((0, 0, N - 1, N - 1), fill=255)
full.putalpha(tron)
full.save(os.path.join(OUT, "icon_tron.png"))  # bản tròn cho máy Android dùng biểu tượng tròn
nen_img.convert("RGB").save(os.path.join(OUT, "icon_nen.png"))
can_giua(chu(0.78)).save(os.path.join(OUT, "icon_chu.png"))  # nằm trong vùng an toàn ~66% của Android
print("ICON", OUT)
