# Vẽ logo "Chạy Đơn" cho màn chờ: chữ trắng viền mực dày, khối cam đổ xuống, ghim giao hàng vàng cắm trên chữ Đ,
# vệt tốc độ bên trái, dải vàng "GIAO HÀNG KHẮP PHỐ". Dùng đúng font Baloo 2 của game và màu trong bảng màu HUD.
# Chạy: python ve_logo.py   (ghi Assets/_Project/Art/UI/Splash/logo.png)
import os

from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
ART = os.path.join(HERE, "..", "..", "Assets", "_Project", "Art")
INK, ORANGE, YEL, WHITE = (0x2B, 0x2A, 0x33, 255), (0xFF, 0x65, 0x00, 255), (0xFF, 0xC6, 0x10, 255), (255, 255, 255, 255)
W, H = 1500, 700
TEN, KHAU_HIEU = "Chạy Đơn", "GIAO HÀNG KHẮP PHỐ"
TAM = (800, 260)  # tâm chữ chính


def font(size, weight):
    f = ImageFont.truetype(os.path.join(ART, "Fonts", "Baloo2-Variable.ttf"), size)
    try:
        f.set_variation_by_axes([weight])
    except Exception:
        pass
    return f


def mask(text, f, xy, stroke=0):
    m = Image.new("L", (W, H), 0)
    ImageDraw.Draw(m).text(xy, text, font=f, anchor="mm", fill=255, stroke_width=stroke, stroke_fill=255)
    return m


F = font(290, 800)
vien, chu = mask(TEN, F, TAM, 30), mask(TEN, F, TAM)
img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
khoi = Image.new("RGBA", (W, H), (0, 0, 0, 0))
khoi.paste(ORANGE, (0, 0), vien)
img.alpha_composite(khoi, (0, 16))  # khối cam đổ xuống dưới chữ
d = ImageDraw.Draw(img)
for y, dai in ((180, 170), (250, 230), (320, 150)):  # vệt tốc độ
    d.rounded_rectangle((60 + 230 - dai, y, 290, y + 26), 13, fill=INK)
    d.rounded_rectangle((66 + 230 - dai, y + 6, 284, y + 20), 8, fill=YEL)
img.paste(INK, (0, 0), vien)
img.paste(WHITE, (0, 0), chu)

# Ghim vàng cắm trên chữ Đ
do = ImageDraw.Draw(Image.new("L", (1, 1)))
tong, truoc, toi = do.textlength(TEN, font=F), do.textlength("Chạy ", font=F), do.textlength("Chạy Đ", font=F)
px, py = TAM[0] - tong / 2 + (truoc + toi) / 2, 70


def ghim(dr, r, col):
    dr.ellipse((px - r, py - r, px + r, py + r), fill=col)
    dr.polygon([(px - r * 0.82, py + r * 0.5), (px + r * 0.82, py + r * 0.5), (px, py + r * 2.1)], fill=col)


g = Image.new("RGBA", (W, H), (0, 0, 0, 0))
gd = ImageDraw.Draw(g)
ghim(gd, 62, INK)
ghim(gd, 48, YEL)
gd.ellipse((px - 18, py - 18, px + 18, py + 18), fill=INK)
img.alpha_composite(g)

# Dải khẩu hiệu
d = ImageDraw.Draw(img)
d.rounded_rectangle((470, 458, 1210, 576), 40, fill=INK)
d.rounded_rectangle((480, 462, 1200, 562), 34, fill=YEL)
d.text((840, 510), KHAU_HIEU, font=font(62, 800), anchor="mm", fill=INK)

img = img.crop(img.getbbox())
out = os.path.join(ART, "UI", "Splash", "logo.png")
img.save(out)
print("LOGO", out, img.size)
