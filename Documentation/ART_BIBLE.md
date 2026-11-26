# DREAM ISLAND — ART BIBLE (MVP & Production Standard)

**Phiên bản:** 1.0  
**Phong cách:** Cozy Top-Down Pixel Art  
**Góc nhìn:** Top-Down 2D (3/4 nhẹ — thấy mặt trước vật thể và bóng đổ nhẹ phía dưới)  
**Tài liệu liên quan:** `MASTER_PROMPT.md §6`, `GAME_DESIGN_DOCUMENT.md`, `ACCEPTANCE_CRITERIA.md (AC-042, AC-043)`, `ASSET_CREDITS.md`.

---

## 1. Thông số kỹ thuật Sprite & Tilemap

| Tham số | Giá trị chuẩn | Ghi chú |
|---|---|---|
| **Tile / Grid Size** | `32 x 32 px` | 1 ô lưới = `1 x 1` Unity World Unit |
| **Pixels Per Unit (PPU)** | `32` | Thống nhất cho toàn bộ world sprites & tiles |
| **Filter Mode** | `Point (no filter)` | Giữ cạnh pixel sắc nét, không mờ |
| **Compression** | `None` | Tránh nhiễu màu (banding/artifacts) ở pixel art |
| **Mip Maps** | `Disabled` | Không bật mipmap cho 2D pixel art |
| **Sprite Pivot** | Nhân vật / cây / nhà / đồ trang trí: `Bottom-Center (0.5, 0.0)` hoặc `Base Center (0.5, 0.15)`; Tiles & Icons: `Center (0.5, 0.5)` | Hỗ trợ Y-sorting chính xác khi nhân vật đi phía trước/sau vật thể |
| **Outline** | Colored dark warm outline (không dùng `#000000` đen gắt; ưu tiên `#2B2533` hoặc tone tối của vật liệu) | Tạo cảm giác ấm áp, cozy |

---

## 2. Bảng màu Cozy Pastel / Ấm (Core Palette)

- **Cỏ sáng / Trung tính / Bóng:** `#8EC872`, `#70AE5B`, `#528C49`
- **Đất đường đi / Đất khô / Đất tưới:** `#D9B684`, `#B98D5A`, `#8B6441`, `#66452E`
- **Cát bờ biển:** `#F2DFB3`, `#DEC48E`
- **Nước biển / Hồ nông & sâu:** `#72CBD9`, `#4BA8C4`, `#337CA3`, bọt sóng `#EAF9FC`
- **Gỗ nhà / Hàng rào / Nội thất:** `#C98C5B`, `#9E633D`, `#6E4027`, mái ngói `#D97962` / `#B55846`
- **Áo & da nhân vật:** Da ấm `#F5CBB0`, tóc nâu `#6E473B`, áo kem `#F4EDE2`, yếm xanh teal `#4C918E`
- **UI Pastel Wood & Cream:** Nền giấy `#FBF3E4`, viền gỗ `#8B5E3C`, chữ chính `#3B2B23`, highlight vàng mật `#EAB64D`, hợp lệ `#5EC269`, lỗi `#DE635C`

---

## 3. Sorting Layers & Order Convention

Cấu hình trong `ProjectSettings/TagManager.asset` và `Assets/Settings/Renderer2D.asset` (`TransparencySortMode = CustomAxis`, `TransparencySortAxis = (0, 1, 0)`):

1. `Water` — Mặt nước, sóng bờ.
2. `Ground` — Cỏ nền, cát, đường đất.
3. `GroundDetail` — Hoa dại, sỏi nhỏ, ô đất cày/tưới, vệt bóng đổ nền.
4. `WorldActors` — Nhân vật, NPC, cây cối, đá, nhà, đồ trang trí, cây trồng (dùng Y-sorting tự động theo trục Y).
5. `OverheadVFX` — Tán lá cao, hạt nước, hiệu ứng thu hoạch.
6. `WorldUI` — Thanh highlight ô đất, prompt tương tác gắn world.

---

## 4. Quy chuẩn Đặt tên Asset

- Spritesheet / Texture: `spr_<category>_<name>_<variant>.png` (ví dụ: `spr_char_player_sheet.png`, `spr_tile_island_ground.png`)
- Tile assets: `tile_<group>_<name>.asset`
- Prefabs: `pf_<category>_<name>.prefab`
- Animations: `anim_<entity>_<state>_<dir>.anim`

---

## 5. Chính sách Placeholder & Thay thế (`AC-042`)

- **M1–M5 (Prototype & Core Systems):** Cho phép dùng pixel sprite tạo bằng script nội bộ có nhãn `[PROTOTYPE]` rõ ràng trong `ASSET_CREDITS.md`, tuyệt đối dùng đúng PPU `32`, kích thước lưới chuẩn và phân biệt được nhân vật/hướng/trạng thái.
- **M7.4 (Trước Release Candidate):** Thay thế 100% sprite prototype quan trọng bằng Cozy Pixel Art hoàn chỉnh, kiểm tra đồng nhất góc nhìn, mật độ pixel và cập nhật đầy đủ bảng nguồn trong `ASSET_CREDITS.md`.
