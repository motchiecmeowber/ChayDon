# Dải cỏ dưới cùng bản đồ màn hình chính (co_duoi.png): nền đúng màu cỏ của nen_ban_do.png, rải lên đó các cây,
# bụi cỏ và vệt cỏ đậm cắt ra từ chính ảnh nền (vùng gần đáy, bỏ con đường), nên nhìn đồng nhất với phần đã có.
# Chạy: python lam_co_duoi.py   (đọc/ghi Assets/_Project/Art/UI/Map)
import os
import random
from collections import deque

from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
MAP = os.path.join(HERE, "..", "..", "Assets", "_Project", "Art", "UI", "Map")
CO = (131, 171, 67)      # màu cỏ nền (màu nhiều nhất ở đáy ảnh)
NGUONG = 18              # khác màu cỏ hơn mức này là vật (cây, bụi, vệt, bóng)
VUNG = 700               # lấy vật trong 700 px dưới cùng của ảnh
CO_VAT = (400, 20000)    # bỏ vật quá nhỏ (nhiễu) và quá to (con đường)
RONG, CAO = 1080, 320    # kích thước dải
SO_VAT = 16


def tach_vat(anh):
    """Các vật trong vùng: mỗi vật là ảnh RGBA cắt sát, chỉ giữ điểm của vật (nền trong suốt)."""
    w, h = anh.size
    px = anh.load()
    la_vat = lambda p: sum((a - b) ** 2 for a, b in zip(p, CO)) > NGUONG ** 2
    da_xet = bytearray(w * h)
    vat = []
    for y in range(h):
        for x in range(w):
            if da_xet[y * w + x] or not la_vat(px[x, y]):
                continue
            hang, diem = deque([(x, y)]), []
            da_xet[y * w + x] = 1
            while hang:
                cx, cy = hang.popleft()
                diem.append((cx, cy))
                for nx, ny in ((cx + 1, cy), (cx - 1, cy), (cx, cy + 1), (cx, cy - 1)):
                    if 0 <= nx < w and 0 <= ny < h and not da_xet[ny * w + nx] and la_vat(px[nx, ny]):
                        da_xet[ny * w + nx] = 1
                        hang.append((nx, ny))
            xs, ys = [p[0] for p in diem], [p[1] for p in diem]
            x0, y0, x1, y1 = min(xs), min(ys), max(xs), max(ys)
            cham_bien = x0 == 0 or y0 == 0 or x1 == w - 1 or y1 == h - 1  # bị cắt dở
            if cham_bien or not CO_VAT[0] <= len(diem) <= CO_VAT[1]:
                continue
            cat = Image.new("RGBA", (x1 - x0 + 1, y1 - y0 + 1), (0, 0, 0, 0))
            cp = cat.load()
            for dx, dy in diem:
                cp[dx - x0, dy - y0] = (*px[dx, dy], 255)
            vat.append(cat)
    return vat


nen = Image.open(os.path.join(MAP, "nen_ban_do.png")).convert("RGB")
vat = tach_vat(nen.crop((0, nen.height - VUNG, nen.width, nen.height)))
print("VAT", len(vat))

dai = Image.new("RGBA", (RONG, CAO), (*CO, 255))
rnd = random.Random(11)
da_dat = [(280, -20, 680, 110)]  # chừa đuôi con đường (vẽ tiếp ở dưới) khỏi cây, bụi
to_nhat = sorted(vat, key=lambda v: -v.width * v.height)[:3]  # cây (vật to nhất) đặt trước để chắc chắn có
for lan in range(SO_VAT * 20):  # thử nhiều chỗ, bỏ chỗ chồng lên vật đã đặt
    if len(da_dat) > SO_VAT:
        break
    v = to_nhat[lan % 3] if len(da_dat) <= 3 else rnd.choice(vat)
    if rnd.random() < 0.5:
        v = v.transpose(Image.FLIP_LEFT_RIGHT)  # lật ngang cho đỡ lặp; bóng đổ vẫn hợp lý
    x, y = rnd.randint(0, RONG - v.width), rnd.randint(10, CAO - v.height - 5)
    o = (x - 12, y - 12, x + v.width + 12, y + v.height + 12)
    if any(o[0] < b[2] and b[0] < o[2] and o[1] < b[3] and b[1] < o[3] for b in da_dat):
        continue
    dai.alpha_composite(v, (x, y))
    da_dat.append(o)

# Nối liền với mép dưới ảnh nền: những gì ảnh cắt ngang ở hàng cuối được vẽ tiếp trong dải.
# - Đuôi con đường: thon dần rồi bo tròn, nửa bề ngang = n0 * sqrt(1 - y / L); độ dốc ở mép nối bằng độ thon của
#   đường trên ảnh (đo hai hàng cuối) nên không gãy, viền đường bao ngoài mặt đường.
# - Vệt cỏ đậm bị cắt (màu xanh đậm, không phải viền đường): chép tiếp phần cuối của nó xuống, lật lại.
from PIL import ImageDraw
SS = 4  # vẽ to rồi thu nhỏ cho mép mịn
MAT, VIEN = (202, 187, 148), (183, 171, 136)  # mặt đường, viền đường (đo trên ảnh)
gan = lambda q, c, r: sum((a - b) ** 2 for a, b in zip(q, c)) < r ** 2


def nhip_duong(y, mau=None):
    """Bề ngang con đường ở hàng y: cả viền (mau None) hoặc chỉ mặt đường."""
    hop = (lambda q: gan(q, MAT, 12)) if mau else (lambda q: gan(q, MAT, 30) or gan(q, VIEN, 30))
    xs = [x for x in range(nen.width) if hop(nen.getpixel((x, y)))]
    return (min(xs), max(xs)) if xs else None


day, tren = nhip_duong(nen.height - 1), nhip_duong(nen.height - 21)
mat_day = nhip_duong(nen.height - 1, MAT)
if day and tren:
    cx, n0 = (day[0] + day[1] + 1) / 2, (day[1] + 1 - day[0]) / 2
    doc = max(0.3, ((tren[1] - tren[0]) - (day[1] - day[0])) / 2 / 20)  # nửa bề ngang giảm bao nhiêu mỗi hàng
    vien = n0 - (mat_day[1] + 1 - mat_day[0]) / 2 if mat_day else 10  # bề dày viền ở mép nối, đo trên ảnh
    lop = Image.new("RGBA", (RONG * SS, CAO * SS), (0, 0, 0, 0))
    d = ImageDraw.Draw(lop)
    for mau, bot in ((VIEN, 0), (MAT, vien)):
        n, L = n0 - bot, (n0 - bot) / (2 * doc)
        trai = [(cx - n * (1 - y / L) ** 0.5, y) for y in [L * k / 40 for k in range(41)]]
        phai = [(cx + x_ - cx, y) for x_, y in reversed([(cx + n * (1 - y / L) ** 0.5, y) for _, y in trai])]
        diem = [(x * SS, (y - 1) * SS) for x, y in trai + phai]
        d.polygon(diem, fill=(*mau, 255))
    dai.alpha_composite(lop.resize((RONG, CAO), Image.LANCZOS))
for x in range(nen.width):
    q = nen.getpixel((x, nen.height - 1))
    if q[1] > q[0] + 40 and (not day or not day[0] - 14 <= x <= day[1] + 14) and not gan(q, CO, NGUONG):
        for y in range(1, 60):
            r = nen.getpixel((x, nen.height - y))
            if gan(r, CO, NGUONG):
                break
            dai.putpixel((x, y - 1), (*r, 255))
dai.convert("RGB").save(os.path.join(MAP, "co_duoi.png"))
print("XONG co_duoi.png", len(da_dat), "vat")
