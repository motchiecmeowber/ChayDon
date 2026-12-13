# Chạy Đơn

Game runner giao hàng trên điện thoại (màn hình dọc), Nhóm 5, môn Lập trình Game CO3045, HK1 2026–2027. Người chơi là Út, shipper mới vào nghề, chạy xe máy qua phố và hẻm Sài Gòn để giao những món hàng dễ hỏng; giao xong trả lời một câu hỏi về tên con đường để nhận Thẻ Ký Ức và mở dần các quận mới.

Thiết kế đầy đủ nằm trong GDD (bản 2.0, kèm nhật ký thay đổi so với bản Assignment 01).

## Mục lục

1. [Cài và chơi bản build](#cài-và-chơi-bản-build)
2. [Cách chơi](#cách-chơi)
3. [Mở dự án Unity](#mở-dự-án-unity)
4. [Dựng lại scene và dữ liệu](#dựng-lại-scene-và-dữ-liệu)
5. [Bảng xếp hạng (Unity Gaming Services)](#bảng-xếp-hạng-unity-gaming-services)
6. [Build Android](#build-android)
7. [Cấu trúc dự án](#cấu-trúc-dự-án)
8. [Sinh lại model và hình bằng Blender](#sinh-lại-model-và-hình-bằng-blender)
9. [Nguồn và giấy phép asset](#nguồn-và-giấy-phép-asset)
10. [Khai báo sử dụng công cụ AI](#khai-báo-sử-dụng-công-cụ-ai)

## Cài và chơi bản build

- Thiết bị: điện thoại Android 7.1 (API 25) trở lên, chip ARM64.
- Tải file `ChayDon.apk` ở mục **Releases** của repo, mở file trên điện thoại và cho phép *cài ứng dụng từ nguồn không xác định*.
- Lần đầu mở game có màn hướng dẫn (đơn đầu tiên không thể thua). Muốn xem lại: **Cài đặt → Xem lại hướng dẫn**.
- Không có mạng vẫn chơi được; chỉ bảng xếp hạng cần mạng.

## Cách chơi

| Thao tác | Tác dụng |
|---|---|
| Vuốt trái / phải | Đổi làn (đường lớn 3 làn, hẻm 2 làn nhỏ) |
| Ở làn sát lối hẻm khi qua **vạch vàng** | Xe tự rẽ vào hẻm (lối tắt ngắn hơn nhưng xóc, nhiều vật cản) |
| Nút còi (góc dưới phải) | Xe máy phía trước dạt sang, ô tô và xe buýt tăng tốc nhường đường; hồi 3 giây |
| Nút tạm dừng (góc trên trái) | Mở Cài đặt: tiếp tục, chơi lại đơn, về nhà |

- **Mục tiêu một đơn**: lấy hàng ở cửa hàng, chạy tới nhà khách trước khi hết giờ, giữ **độ nguyên vẹn Q** của hàng trên 0. Cà phê tan dần theo thời gian, hoa dập khi va chạm, gốm nứt khi xóc.
- **Va chạm** làm xe chậm lại và hàng mất Q; hết giờ hoặc Q về 0 thì đơn bị hủy (trừ một ít xu).
- **Giao xong**: nhận xu và kinh nghiệm (EXP), trả lời câu hỏi về tên con đường; đúng thì nhận **Thẻ Ký Ức** của đường đó.
- **Mở khu vực mới** (Quận 3): đủ cấp 5 và trả xu; có đủ 9 thẻ Quận 1 thì giá rẻ nhất.
- **Bảng xếp hạng**: nút cúp trên màn hình chính, xếp theo tổng xu đã kiếm và theo cấp.

## Mở dự án Unity

1. Cài **Unity 6000.3.28f1** (Unity 6.3 LTS) qua Unity Hub, có module **Android Build Support**.
2. Cài **Git LFS** (âm thanh, model, hình được lưu bằng LFS) rồi clone:
   ```
   git lfs install
   git clone https://github.com/motchiecmeowber/ChayDon.git
   ```
3. Unity Hub → **Add project from disk** → chọn thư mục vừa clone. Lần mở đầu Unity sẽ tạo lại `Library/`, mất vài phút.
4. Import hai gói bên ngoài (bắt buộc, xem dưới). Hai gói này không nằm trong repo vì giấy phép không cho phát tán lại file gốc; mỗi người tự lấy, đều miễn phí:

   | Gói | Tác giả | Link |
   |---|---|---|
   | Low Poly Cars | Broken Vector | https://assetstore.unity.com/packages/3d/vehicles/land/low-poly-cars-101798 |
   | Pho Dining Set: Free Low Poly Asian Street Food | AlleyBits | https://assetstore.unity.com/packages/3d/environments/urban/pho-dining-set-free-low-poly-asian-street-food-410814 |

   - Mở link, bấm **Add to My Assets**; trong Unity: **Window → Package Manager → My Assets** → chọn gói → **Download** → **Import**.
   - Sau khi import Low Poly Cars, chạy menu **Chạy Đơn → Convert Low Poly Cars Materials to URP** để xe không bị hồng.
   - Thiếu gói Pho Dining Set thì game vẫn chạy, chỉ không có quán ăn vỉa hè.
5. Bấm **Play**: game luôn bắt đầu từ scene `Boot` (màn khởi động → màn hình chính), bất kể đang mở scene nào. Tắt hoặc bật ở menu **Chạy Đơn → Play From Boot**.

## Dựng lại scene và dữ liệu

Scene, prefab giao diện và dữ liệu được dựng bằng các menu **Chạy Đơn/...** trong Editor (code ở `Assets/_Project/Scripts/Editor`). Repo đã có sẵn kết quả, chỉ cần chạy lại khi sửa code dựng hoặc thêm asset, theo thứ tự:

| # | Menu | Việc |
|---|---|---|
| 1 | Build Flow Scenes | Ba scene Boot, Home, Run và danh sách build |
| 2 | Build Prefabs From Models | Prefab cho mọi model trong `Art/Models` (collider, điểm gắn, vật liệu bảng màu) |
| 3 | Create Lighting Presets | Ánh sáng theo khung giờ (Sáng vắng, Tan tầm) |
| 4 | Build HUD Prefab | Giao diện lúc chạy |
| 5 | Build Popups Prefab | Popup đơn, câu hỏi, thẻ, tổng kết, đơn bị hủy |
| 6 | Build Run Scene | Màn chạy: đường, giao thông, vật cản, dữ liệu món hàng và đường |
| 7 | Build Home Scene | Màn hình chính: bản đồ khu vực, Sổ Ký Ức, bảng xếp hạng, cài đặt, hướng dẫn |
| 8 | Build Boot Splash | Màn khởi động và lớp phủ chuyển cảnh |
| 9 | Build Audio | Nạp nhạc và hiệu ứng từ `Art/Audio` theo tên file |
| – | Bake Font Atlas | Chạy lại khi thêm chữ có ký tự mới (font dùng atlas cố định) |
| – | Apply Android Size Settings | Thiết lập build Android gọn nhẹ |

## Bảng xếp hạng (Unity Gaming Services)

Game dùng đăng nhập ẩn danh và Leaderboards của Unity Gaming Services. Project đã liên kết sẵn với project Unity Cloud của nhóm. Khi dùng project Cloud khác:

1. Edit → Project Settings → **Services**: liên kết project với Unity Cloud.
2. Trên [Unity Cloud Dashboard](https://cloud.unity.com), môi trường **production**:
   - Authentication: nhà cung cấp **Anonymous** (bật sẵn).
   - Leaderboards: tạo hai bảng, **Sort order: High to low**, **Update type: Keep best score**:

     | Leaderboard ID | Nội dung |
     |---|---|
     | `tong_xu` | Tổng xu đã kiếm |
     | `cap` | Tổng EXP (hiện thành cấp) |

Không có mạng hoặc chưa thiết lập thì game vẫn chạy; điểm được giữ trên máy và gửi lại khi có mạng. Lỗi mạng ghi trong Console với tiền tố `[Online]`.

## Build Android

1. Chạy **Chạy Đơn → Apply Android Size Settings** (IL2CPP, ARM64, rút gọn code, nén ASTC).
2. **File → Build Profiles** → chọn **Android** → **Switch Platform** (lần đầu).
3. Để ra file `.apk` cài trực tiếp: **bỏ tick Build App Bundle (Google Play)**. Để ra `.aab` cho Google Play: giữ tick.
4. Kiểm tra danh sách scene: `Boot`, `Home`, `Run` (bật), theo đúng thứ tự.
5. **Build** → chọn thư mục ra file.

## Cấu trúc dự án

| Thư mục | Nội dung |
|---|---|
| `Assets/_Project/Art/Models` | Model low-poly tự tạo: `Pho`, `Duong`, `Hem`, `CongVien`, `Nguoi`, `HangHoa`, `XeShipper`, `XeAI`, `DiaDiem` |
| `Assets/_Project/Art/Textures` | `BangMau_LowPoly.png`, `BangMau_Quan3.png`: bảng màu dùng chung cho mọi model tự tạo (Quận 3 dùng bảng riêng) |
| `Assets/_Project/Art/Audio` | Nhạc, tiếng môi trường, hiệu ứng; nguồn từng file ở `NGUON_AM_THANH.md` |
| `Assets/_Project/Art/UI` | Sprite giao diện, bản đồ khu vực, khung tranh mở đầu (`Intro`) |
| `Assets/_Project/Art/Fonts` | Font Baloo 2 (OFL) và font asset TextMeshPro |
| `Assets/_Project/Data` | Dữ liệu ScriptableObject: món hàng, đường và câu hỏi, khu vực, bố trí Quận 3 |
| `Assets/_Project/Scripts/Core` | Luồng game, EventBus, âm thanh, giao diện, hướng dẫn, mạng (`Online`) |
| `Assets/_Project/Scripts/Track` | Sinh tuyến đường, hẻm, vật cản, xe AI, giao lộ |
| `Assets/_Project/Scripts/Vehicle` | Xe người chơi: đổi làn, va chạm, còi, hàng hóa |
| `Assets/_Project/Scripts/Delivery` | Đơn hàng, đồng hồ, dữ liệu đường |
| `Assets/_Project/Scripts/Progression` | Khu vực, mở khu vực, bản đồ màn hình chính |
| `Assets/_Project/Scripts/Editor` | Công cụ dựng scene, prefab, âm thanh, font, build |
| `Tools/Blender` | Script Python sinh model low-poly và hình minh họa |

## Sinh lại model và hình bằng Blender

Cần Blender 5.2. Chạy trong thư mục `Tools/Blender`:

```
blender --background --factory-startup --python tao_asset_lowpoly.py -- ../../Assets/_Project/Art
```

Thêm tên nhóm ở cuối để chỉ dựng một phần: `cu`, `cong_trinh`, `cong_trinh2`, `cong_vien`, `hem`, `hem2`, `duong`, `nga_re`, `vat_can`, `xe_ai`, `xe_dong`, `dia_diem`, `nha_o`. Mỗi lần chạy đều sinh lại hai ảnh bảng màu. Model sinh ra ghi đè file cũ nhưng giữ nguyên file `.meta`, nên liên kết trong scene không bị mất.

Khung tranh mở đầu của hướng dẫn được render từ chính các model đó (đường dẫn nên để tuyệt đối):

```
blender --background --factory-startup --python tao_tranh_mo_dau.py -- <đường dẫn>/Assets/_Project/Art <đường dẫn>/Assets/_Project/Art/UI/Intro
```

Quy ước: 1 đơn vị = 1 m; gốc model ở giữa đáy; mặt trước model quay về **+Z** trong Unity; đường kéo dài theo +Z.

## Nguồn và giấy phép asset

| Nhóm | Nguồn | Giấy phép |
|---|---|---|
| Model 3D (phố, hẻm, người, xe máy, xe shipper, hàng hóa, cửa hàng, công viên, vật cản), bảng màu, khung tranh mở đầu | Nhóm tự tạo bằng script Blender | Thuộc nhóm |
| Ô tô, xe tải, xe buýt | Low Poly Cars, Broken Vector (Unity Asset Store) | Standard Unity Asset Store EULA; không phân phối lại file gốc |
| Bàn ghế, chén bát quán vỉa hè | Pho Dining Set, AlleyBits | Giấy phép của AlleyBits: dùng trong game kể cả thương mại, không bắt buộc ghi công; không phân phối lại file gốc |
| Font Baloo 2 | Ek Type, Google Fonts | SIL Open Font License (`Art/Fonts/Baloo2-OFL.txt`) |
| Nhạc nền, tiếng môi trường, hiệu ứng (32 file) | OpenGameArt, Freesound, Kenney, Pixabay | CC0, Pixabay Content License, và hai file cần ghi công (dưới đây); chi tiết từng file trong `Assets/_Project/Art/Audio/NGUON_AM_THANH.md` |

**Ghi công bắt buộc:**

- "Win Music #3" by remaxim, https://opengameart.org/content/win-music-3, licensed CC-BY-SA 3.0 (nhạc giao thành công).
- "lose.ogg" from "Game states: die, lose, fail, win" by AiTechEye, https://opengameart.org/content/game-states-die-lose-fail-win, licensed CC-BY 4.0 (nhạc đơn bị hủy).

Tên đường dùng trong game là tên đường thật ở TP.HCM; nội dung trang thông tin của Thẻ Ký Ức ghi nguồn trong GDD (chương 5). Nhà, công trình trong game là mô hình cách điệu, không sao chép ảnh hay mô hình của bên thứ ba.

## Khai báo sử dụng công cụ AI

- **Script Blender** sinh model low-poly và hình minh họa: viết với sự hỗ trợ của AI (Claude, Anthropic).
- **Code C# của game và công cụ Editor**: viết với sự hỗ trợ của AI (Claude Code, Anthropic); nhóm thiết kế, kiểm thử và chịu trách nhiệm về code.
- **Tiếng lên cấp** (`sfx_level_up.mp3`, "Awesome Level Up" của KoiRoylers trên Pixabay): trang nguồn ghi là do AI tạo.
