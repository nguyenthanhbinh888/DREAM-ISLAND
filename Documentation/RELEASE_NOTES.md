# DREAM ISLAND — RELEASE NOTES (v1.0.0)

**Ngày phát hành:** 2026-11-29  
**Engine:** Unity `6000.6.5f1` (URP 2D, Windows x64 Mono)  
**Artifact build:** `Builds/Windows/DREAM ISLAND.exe` (`107.2 MB`)

---

## Tính năng nổi bật
- **Menu & Tùy chọn hoàn chỉnh (`MainMenu.unity`):** Chơi mới (có xác nhận ghi đè), Tiếp tục từ bản lưu an toàn, Cài đặt âm lượng (`Master/Music/SFX`), độ phân giải & toàn màn hình, Credits.
- **Nông trại & Chu kỳ Ngày–Đêm–Thời tiết:** `GameClock` (`06:00–24:00`), `DayNightLighting2D`, 5 loại cây trồng (Cà rốt, Cà chua, Dâu tây, Hướng dương, Bí ngô), thời tiết Nắng/Mưa nhẹ (tự tưới đất khi mưa), hạt mưa & đom đóm buổi tối, đèn sân vườn `Light2D` tự thắp từ `17:30`.
- **Khai thác, Chế tạo, Câu cá & Chăn nuôi:** Rìu/Cuốc chim/Cuốc/Bình tưới/Cần câu có hoạt ảnh vung công cụ, `Bàn chế tạo` (7 công thức), mini-game câu cá (5 loài cá), Gà & Thỏ cho ăn/thu trứng & lông hằng ngày.
- **Dân đảo, Hòm thư & Năng lượng mềm:** 2 dân đảo (`Bác Ba`, `Bé Mây`) có hội thoại theo giờ/thời tiết, thanh tim `♥` & tặng quà; Hòm thư trước nhà kèm quà mốc tiến trình; ăn món `Food` / `Chuột phải` cạnh ghế để hồi NL mà không khóa thao tác khi NL về 0.
- **Khám phá 2 hòn đảo:** Từ **Home Cove** khôi phục **Cầu Meadow Farm** (`30G + 2 Gỗ + 2 Đá`) để mở sang **Meadow Farm** với 6 ô ruộng mở rộng, gỗ/đá, gà/thỏ và bến câu bờ Nam.
- **Save/Load an toàn (`M8`):** Ghi file nguyên tử qua `.tmp` + `.bak`, tự động khôi phục từ `.bak` khi file chính hỏng, hỗ trợ `SaveMigrator` và bỏ qua item ID lạ an toàn.

## Phím tắt điều khiển
- `WASD` / Mũi tên: Di chuyển
- `1–6` / Cuộn chuột: Chọn Hotbar
- `Chuột trái`: Dùng công cụ / Đặt đồ trang trí
- `Chuột phải`: Ăn món đang cầm / Nghỉ bên ghế / Hủy đặt đồ
- `E`: Tương tác / Thu hoạch / Nói chuyện / Sửa cầu / Thu hồi đồ
- `R`: Xoay đồ trang trí
- `I`: Túi đồ | `J`: Sổ nhiệm vụ | `M`: Bản đồ | `Esc`: Đóng bảng / Tạm dừng

## Known Issues & Giới hạn đã ghi nhận
- Kiểm thử tương tác thủ công trực tiếp trên giao diện `.exe` (`AC-052`, `AC-053`) và log file ngoài Editor trên bản non-development chưa được thực hiện tự động hoàn toàn từ CLI (xem chi tiết tại `Documentation/ACCEPTANCE_REPORT.md`).
