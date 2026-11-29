# DREAM ISLAND — GAP ANALYSIS REPORT (MẪU DOCX VS. SẢN PHẨM THỰC TẾ)

**Tài liệu đối chiếu:** `Bao_cao_Dream_Island_Unity_2D.docx` (báo cáo mẫu lập ở giai đoạn phân tích/thiết kế)  
**Đối tượng xác thực:** Toàn bộ Unity Project `DREAM ISLAND` (`Unity 6000.6.5f1`, commit `5028434` trên nhánh `master`).

---

## 1. Nội dung trong báo cáo mẫu được giữ lại (có cập nhật ngữ cảnh)
1. **Bố cục chuẩn học thuật 5 Chương + Mở đầu + Kết luận + Tài liệu tham khảo + Phụ lục:** Cách tổ chức chương mục rõ ràng từ Công nghệ → Phân tích thiết kế → Kiến trúc hệ thống → Triển khai sản phẩm → Kiểm thử & Nghiệm thu.
2. **Định dạng trình bày chuyên nghiệp A4:** Times New Roman `13pt` thân bài, lề trái `3.0 cm` / phải `2.0 cm` / trên `2.2 cm` / dưới `2.0 cm`, bảng mã màu tiêu đề `#1F3A5F`, đánh số bảng/hình phân cấp theo chương.
3. **Trang bìa với placeholder thông tin hành chính:** `[TÊN TRƯỜNG / HỌC VIỆN]`, `[KHOA / BỘ MÔN]`, `[Họ và tên – MSSV]`, `[Lớp / Khóa]`, `[Họ và tên giảng viên]`, `[Tên học phần hoặc đồ án]` (giữ nguyên nguyên tắc không bịa thông tin cá nhân).
4. **Cơ sở khái niệm Unity 2D nền tảng:** Tilemap, Physics2D top-down, Sprite PPU (`32 PPU`), ScriptableObject tách cấu hình khỏi runtime, Application.persistentDataPath, và kiến trúc Modular Monolith phân lớp sạch.

---

## 2. Nội dung trong báo cáo mẫu được chỉnh sửa toàn diện
| Hạng mục trong mẫu DOCX | Thực trạng trong mẫu cũ | Điều chỉnh trong báo cáo Final |
|---|---|---|
| Trạng thái dự án | Ghi *"Chưa có Unity Project, nhật ký chạy thử hoặc bản build... mọi kết quả test ở trạng thái Chưa thực hiện"* | Cập nhật thành **sản phẩm hoàn thiện đã triển khai, kiểm thử và build** (`121` runtime scripts, `84` tests pass, `Builds/Windows/DREAM ISLAND.exe` `107.2 MB`). |
| Phiên bản Unity & Packages | Giả định *"Khuyến nghị Unity 6.3 LTS (6000.3)"*, Input System `@1.20` chung chung | Ghi đúng phiên bản thực tế từ `ProjectVersion.txt` & `manifest.json`: **Unity `6000.6.5f1`**, **URP `17.6.0`**, **Input System `1.20.0`**, **Test Framework `1.8.0`**, **2D Animation `16.0.1`**, **Tilemap Extras `9.0.1`**, **Aseprite `6.0.0`**, **UGUI `2.6.0`**. |
| Phạm vi MVP vs Mở rộng | Chỉ dừng ở Home Cove + 1 phần Meadow Farm, 3 cây trồng, chưa có Câu cá/Chế tạo/Động vật | Phản ánh đúng **tất cả 9 milestone (M0–M9) + Cozy Living** đều đã triển khai xong: `5` cây trồng, `10` nội thất, `15` ô đất, `5` loài cá, `7` công thức chế tạo, `5` cá thể vật nuôi, `9` nhiệm vụ. |
| Tiêu đề Chương 4 | *"KẾ HOẠCH TRIỂN KHAI VÀ TỔ CHỨC PHÁT TRIỂN"* (mang tính dự kiến) | Đổi thành **"CHƯƠNG 4. TRIỂN KHAI SẢN PHẨM"** — mô tả cụ thể quá trình xây dựng thế giới, nhân vật, hệ thống gameplay, đồ họa/âm thanh, các tính năng mới và ảnh chụp màn hình thực tế. |
| Chương 5 (Kiểm thử) | Ma trận 12 test case `TC-01..TC-12` ghi *"Chưa thực hiện"* | Bổ sung kết quả chạy thực tế **`51/51` EditMode Tests + `33/33` PlayMode Tests = `84/84` PASS**, `DreamIslandValidator` (`0 errors`), bug-fix history thực tế từ QA (ScrollRect, Bác Ba Priority, `GetOrAddComponent`, `MeadowInfoSign`) và bảng Build/Smoke check. |
| Sơ đồ & Mục lục | 4 hình vẽ từ giai đoạn thiết kế; Mục lục gõ tay số trang cứng; thiếu số trang ở Danh mục Hình/Bảng; lỗi dính chữ `THIẾT KẾGAME` trên trang bìa | Khắc phục lỗi trình bày; thay Mục lục bằng Word Dynamic TOC (`TOC`, `TOF`, `LOT` cập nhật số trang thật qua Word COM); vẽ lại và bổ sung **8 sơ đồ kỹ thuật** khớp 100% class/method trong C# code thật. |
| Tài liệu tham khảo | Link manual bản `6000.3` chung | Cập nhật theo hệ thống `6000.6` / package `17.6.0` & `1.20.0` thực dùng (chính xác từng hệ thống như URP 2D Lighting, Cinemachine không dùng mà tự viết `CameraFollow2D`, v.v.). |

---

## 3. Nội dung bị loại bỏ và lý do
1. **Tuyên bố miễn trừ giả định chưa có Unity Project (trong Tóm tắt, 1.6, 5.1, 5.5, Kết luận):** Loại bỏ hoàn toàn vì dự án Unity hoàn chỉnh đã tồn tại và kiểm chứng trực tiếp.
2. **Kế hoạch "Dự kiến làm theo milestone M0–M9 ở thì tương lai" (Bảng 4.3 viết kiểu đề xuất):** Chuyển sang tường thuật tiến độ hoàn thành thực tế kèm commit/kết quả kiểm chứng, không giữ giọng văn *"dự kiến sẽ làm"*.
3. **Giả định `Whispering Woods`, `Sunny Beach`, `Hidden Pond`, `Old Grove` đã hoặc sắp có sẵn trong bản build:** Loại khỏi danh sách tính năng đang chạy; chuyển rõ sang mục **Thiết kế dự kiến chưa triển khai (Hướng phát triển tương lai)** ở Chương 2 & Kết luận để đảm bảo trung thực 100%.
4. **Đoạn mô tả chung chung *"Chưa có screenshot / Chưa có tool automation"* (Bảng 4.4 ghi rủi ro thiếu automation):** Thực tế dự án có **`unityMCP`**, `BuildPipelineTool`, `DreamIslandValidator` và `84` automated tests — thay rủi ro lý thuyết bằng các hạn chế/rủi ro thực tế còn lại (ví dụ thiếu số đo Profiler FPS/RAM, chưa kiểm tra Gamepad UI, chưa manual GUI playtest toàn bộ trong file `.exe`).

---

## 4. Nội dung mới & Tính năng phát hiện thêm ngoài GDD / Báo cáo mẫu

Quá trình audit toàn bộ `Assets/_DreamIsland` phát hiện hàng loạt hệ thống quan trọng đã được xây dựng hoàn chỉnh và tích hợp vào `Game.unity`, vượt xa phạm vi thiết kế tối giản của báo cáo mẫu:

1. **Hệ thống M6 mở rộng hoàn chỉnh (từ "tùy chọn hậu MVP" thành `Fully Implemented`):**
   - **Câu cá (`FishingService`, `FishingSpot`, `FishingMiniGameUI`):** `2` bến câu (`HomeDock`, `MeadowShore`), `5` loài cá có độ hiếm/trọng số (`Cá Xanh`, `Cá Hề`, `Cá Vàng`, `Sứa Mặt Trăng`, `Cá Cầu Vồng`), mini-game căn thanh trượt.
   - **Chế tạo (`CraftingService`, `CraftingStation`, `CraftingPanelUI`):** Bàn chế tạo tại `(-6.5, 1.5)` với `7` công thức vật phẩm & món ăn (`CanFitOutputAfterDeduction` chống kẹt túi đồ).
   - **Chăn nuôi (`AnimalService`, `AnimalController`):** `2` loài (`Gà Mái Mơ`, `Thỏ Bông Trắng`), `5` cá thể rải trên cả 2 đảo, cho ăn/vuốt ve/thu hoạch Trứng & Len hằng ngày.
2. **Cụm tính năng "Cozy Living Island" (hoàn toàn mới, không có trong báo cáo mẫu):**
   - **Thời tiết động (`WeatherService`, `HudWeatherView`):** Ngày 1–2 nắng đẹp, từ Ngày 3 có mưa nhẹ (`~35%`) **tự động tưới toàn bộ luống đất trồng**.
   - **Thể lực không trừng phạt (`EnergyService`, `HudEnergyView`):** Tiêu hao nhẹ (`-2 NL` khi dùng tool thành công), không bao giờ khóa người chơi ở `0 NL`; phục hồi bằng **ăn món chế tạo** (`+35`/`+50 NL`), **nghỉ cạnh ghế/băng đá** (`+15 NL`), hoặc **ngủ** (`100/100`).
   - **Dân đảo NPC & Thân mật (`NpcService`, `IslandNpcController`, `NpcDialoguePanelUI`):** `Bác Ba` & `Bé Mây` với hội thoại theo buổi/thời tiết, điểm thân mật `0–500` (`0–5` tim) qua trò chuyện & tặng quà (`+25` thường / `+40` yêu thích).
   - **Hòm thư Đảo Mơ (`MailboxService`, `CozyMailboxInteractable`, `MailboxPanelUI`):** Gửi thư cột mốc (Ngày 1, Ngày 2, Mở cầu Meadow, 100 điểm thân mật) kèm đính kèm quà nhận 1 lần duy nhất.
   - **Khí quyển, Chiếu sáng URP 2D & Đèn vườn (`DayNightLighting2D`, `CozyAtmosphereController`, `GardenLampLightController`, `WorldVfxController`):** Ngày/đêm 5 giai đoạn (`06:00–24:00`), hạt mưa + ánh sáng dịu trời mưa, đom đóm tối (`>=18:30`), đèn sân vườn tự bật sáng từ `17:30`, bước chân âm thanh.
   - **Hoạt ảnh vung công cụ & nghỉ ngơi (`PlayerActionVisualController`):** Vung sprite công cụ theo hướng quay mặt nhân vật kết hợp nhịp nhún nảy (`squash`), nổi tim khi ngồi nghỉ bên ghế.
3. **Mở rộng thực chất Đảo 2 (`Meadow Farm`):** Bổ sung thêm `6` luống trồng (`FarmPlot_Meadow_*`, nâng tổng số lên `15`), `TreeNode_Meadow_01`, `RockNode_Meadow_01`, `chicken_meadow_1`, `Signpost_Meadow` (`MeadowInfoSign.cs`) — biến Meadow Farm thành vùng chơi đầy đủ thay vì bãi cỏ trống.
4. **Live HUD MiniMap góc trên-phải (`HudMiniMapView`, `HudMiniMap.prefab`, `spr_ui_map_icon.png`):** Hiển thị bản đồ thu nhỏ trực tiếp vị trí Người chơi + `Bác Ba` + `Bé Mây`, trạng thái cầu, tên khu vực, hỗ trợ bấm chuột trực tiếp để bật/tắt `MapPanel [M]`.
5. **Hệ thống M7–M9 kỹ thuật cao (`UIPanelManager`, `TutorialController`, `SettingsService`, `AudioService`, `SaveMigrator`, `JsonSaveRepository`, `DreamIslandValidator`, `BuildPipelineTool`):** Ngăn xếp UI đóng bằng `Esc`, lưu cài đặt JSON, 11 audio clips 3 kênh, khôi phục tự động `.bak`, nâng cấp save `v1→v2`, kiểm định tự động Scene/Prefab và build pipeline tự động Windows x64.

---

## 5. Những nội dung chưa thể xác minh (`Unable to Verify`)
1. **Số liệu Profiler Runtime (FPS, Frame Time ms, GPU/Memory footprint):** Chưa thu thập số liệu benchmark trên nhiều cấu hình máy khác nhau (`NFR-01`).
2. **Kiểm thử tương tác GUI dài hạn trong bản `.exe` độc lập (`AC-052`, `AC-053`):** Đã xác minh bản build `DREAM ISLAND.exe` mở độc lập ổn định (`ALIVE_AT_4S=True`), nhưng phần chơi tay kéo dài nhiều ngày trong file `.exe` cần người dùng xác nhận trực tiếp (trong Unity Editor PlayMode đã pass `33/33` test).
3. **Điều khiển bằng Gamepad hoàn chỉnh:** Asset Input System có map cho Gamepad, nhưng chưa chạy kiểm thử thực địa bằng tay cầm nên chỉ xếp loại `Partially Implemented`.
