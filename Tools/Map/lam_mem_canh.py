# Làm mờ dần mép mảng cỏ của các cảnh nhỏ (canh_<mã>.png) để cảnh hoà vào nền bản đồ, rồi tạo bản xám
# canh_<mã>_xam.png cho quận khoá (mặt cỏ giữ màu như nền, công trình và cây chuyển xám). Chỉ nửa dưới ảnh (mặt cỏ) được làm mờ; công trình và cây phía trên giữ nét.
# Chạy sau ve_canh_quan.py: python lam_mem_canh.py <thư mục ảnh>   (mặc định Assets/_Project/Art/UI/Map)
import glob
import os
import sys

import numpy as np
from PIL import Image, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
DIR = sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, "..", "..", "Assets", "_Project", "Art", "UI", "Map")
FEATHER = 22  # px

for path in sorted(glob.glob(os.path.join(DIR, "canh_*.png"))):
    if path.endswith("_xam.png"):
        continue
    img = Image.open(path).convert("RGBA")
    a = img.split()[3]
    inner = a.point(lambda v: 255 if v > 128 else 0).filter(ImageFilter.MinFilter(FEATHER | 1))
    soft = np.asarray(inner.filter(ImageFilter.GaussianBlur(FEATHER / 2)), dtype=np.float32) / 255.0
    h = img.height
    weight = np.clip((np.arange(h, dtype=np.float32) / h - 0.45) / 0.15, 0, 1)[:, None]  # 0 ở nửa trên, 1 ở dưới
    alpha = np.asarray(a, dtype=np.float32)
    alpha = alpha * (1 - weight) + np.minimum(alpha, soft * 255) * weight
    out = np.asarray(img, dtype=np.float32).copy()
    out[..., 3] = alpha
    Image.fromarray(out.astype(np.uint8), "RGBA").save(path)
    g = out[..., :3] @ np.array([0.3, 0.59, 0.11], dtype=np.float32)
    rgb = (out[..., :3] * 0.2 + g[..., None] * 0.8) * 0.8 + 255 * 0.2
    # Mặt cỏ (xanh lá, nửa dưới ảnh) giữ màu để quận khoá vẫn liền với nền; chỉ công trình và cây chuyển xám
    r_, g_, b_ = out[..., 0], out[..., 1], out[..., 2]
    grass = ((g_ > r_ + 12) & (g_ > b_ + 12)).astype(np.float32) * weight
    grass = np.asarray(Image.fromarray((grass * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(2)), dtype=np.float32) / 255
    rgb = rgb * (1 - grass[..., None]) + out[..., :3] * grass[..., None]
    Image.fromarray(np.concatenate([rgb, out[..., 3:]], axis=2).astype(np.uint8), "RGBA").save(path[:-4] + "_xam.png")
    print("MEM", os.path.basename(path))
