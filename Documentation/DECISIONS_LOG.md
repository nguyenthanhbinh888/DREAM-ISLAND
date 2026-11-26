# DREAM ISLAND — DECISIONS LOG

Nhật ký ghi nhận các phát hiện, mâu thuẫn giữa tài liệu/project thực tế và quyết định thiết kế–kỹ thuật được đề xuất hoặc phê duyệt.

**Quy ước trạng thái:** `PROPOSED` (đề xuất chờ xác nhận / mặc định theo GDD), `APPROVED` (đã chốt), `SUPERSEDED` (đã thay thế).

---

## DEC-001: Vị trí bộ 7 tài liệu đặc tả ban đầu
- **Ngày:** 2026-11-26  
- **Trạng thái:** `APPROVED` (Non-destructive alignment)  
- **Bối cảnh / Phát hiện:** Khi audit `D:\MyProject\DREAM ISLAND`, thư mục `Documentation/` không tồn tại. Toàn bộ 7 file đặc tả + `README.md` nằm tại `C:\Users\Admin\Downloads\New folder\Dream_Island_Antigravity_Prompt_Pack\`.  
- **Quyết định:** Tạo `D:\MyProject\DREAM ISLAND\Documentation\` và sao chép nguyên văn 7 file tài liệu chính thức vào đó (giữ nguyên bản gốc trong `Downloads`), đồng thời tạo `PROJECT_AUDIT.md`, `DECISIONS_LOG.md`, `TASKS.md` tại `Documentation/` theo đúng `MASTER_PROMPT.md §8` và yêu cầu khởi tạo.

---

## DEC-002: Giữ nguyên Unity Version `6000.6.5f1`
- **Ngày:** 2026-11-26  
- **Trạng thái:** `PROPOSED` (Áp dụng mặc định theo `TECHNICAL_ARCHITECTURE.md §2`)  
- **Mâu thuẫn / Ràng buộc:** `MASTER_PROMPT.md` nêu `"dùng phiên bản LTS đã cài trong project"`, trong khi project hiện tại đã được tạo trên `6000.6.5f1` (Unity 6.6, không phải 6000.0 LTS hay 6000.3 LTS). `TECHNICAL_ARCHITECTURE.md §2` và `MASTER_PROMPT.md §4.1` nghiêm cấm tự ý nâng/hạ Unity version.  
- **Giải pháp đề xuất:** Giữ nguyên `6000.6.5f1` (`3ff58d469c8a`) và tận dụng Windows Standalone Mono module đã cài sẵn; sử dụng API chuẩn Unity 6 (`Rigidbody2D.linearVelocity`, `TMPro` tích hợp trong `com.unity.ugui@2.6.0`).

---

## DEC-003: Xử lý Input Actions & Di chuyển 8 hướng
- **Ngày:** 2026-11-26  
- **Trạng thái:** `PROPOSED`  
- **Mâu thuẫn / Ràng buộc:**  
  - `GDD §6`, `ROADMAP M1.4`, `ACCEPTANCE_CRITERIA AC-011`: di chuyển 8 hướng chuẩn hóa vector.  
  - `QA_TEST_PLAN QA-010`: ghi `"WASD di chuyển đúng 4 hướng"`, `QA-011`: `"Di chuyển chéo không nhanh hơn trục đơn"`.  
  - `Assets/Settings/InputSystem_Actions.inputactions` hiện là template mặc định (`Interact` đặt `Hold`, phím `1`/`2` gắn `Previous`/`Next`, thiếu `I/J/M/Esc` và `Hotbar 1–6`).  
- **Giải pháp đề xuất:**  
  1. Giải thích `QA-010` là kiểm tra 4 trục phím `W/A/S/D` và `QA-011` là di chuyển chéo (tổng hợp thành **di chuyển 8 hướng chuẩn hóa**).  
  2. Tạo `Assets/_DreamIsland/Settings/DreamIslandInput.inputactions` riêng cho DREAM ISLAND (không phá template gốc nếu không cần) với các action khớp `GDD §6`: `Move` (`WASD`/Arrows/LeftStick), `Interact` (`E` Press), `PrimaryAction` (`Left Mouse`), `SecondaryAction` (`Right Mouse` — hủy placement/tool cancel), `Rotate` (`R`), `HotbarSlot1..6` (`1..6`), `ScrollHotbar` (`Mouse Scroll`), `ToggleInventory` (`I`), `ToggleQuest` (`J`), `ToggleMap` (`M`), `PauseOrClose` (`Esc`), plus action map `UI`.

---

## DEC-004: Hệ thống Energy trong MVP
- **Ngày:** 2026-11-26  
- **Trạng thái:** `PROPOSED`  
- **Mâu thuẫn / Ràng buộc:** `GDD §6` ghi `"MVP có thể dùng energy... Nếu triển khai..."`, nhưng `DEVELOPMENT_ROADMAP`, `QA_TEST_PLAN` và `ACCEPTANCE_CRITERIA` không yêu cầu Energy cho Gate A–D.  
- **Giải pháp đề xuất:** Hoãn cơ chế tiêu hao Energy sang hậu MVP (`M6` stretch) để đảm bảo tiêu chí `"Relaxation first"` và tránh rủi ro soft-lock; giữ sẵn field `energyCost` (mặc định `0`) trong dữ liệu tool để mở rộng sạch về sau.

---

## DEC-005: Đồng hồ In-game, Ngủ qua ngày & Cơ chế Save
- **Ngày:** 2026-11-26  
- **Trạng thái:** `PROPOSED`  
- **Khoảng trống tài liệu:** `GDD §7.3` yêu cầu cây lớn theo ngày in-game (Carrot 2 ngày, Tomato 3 ngày...), `GDD §7.12` nêu `"Auto-save tại checkpoint hợp lý và manual save nếu design có"`, nhưng chưa chốt độ dài 1 ngày in-game và cách chuyển ngày nhanh.  
- **Giải pháp đề xuất:**  
  1. Tạo `GameClockConfig` (ScriptableObject): mặc định 1 ngày in-game = 180 giây thực (6:00 → 24:00, cấu hình được để test nhanh trong PlayMode).  
  2. Đặt **Ngôi nhà / Giường ngủ (Sleep/Rest Point)** tại `Home Cove`: tương tác cho phép nghỉ qua đêm sang `06:00` ngày tiếp theo (cập nhật growth tick cho cây đã tưới nước + respawn resource nodes + **Auto-Save**).  
  3. Bổ sung nút **"Lưu game"** thủ công trong Pause Menu (`Esc`) ngoài auto-save để người chơi chủ động lưu trước khi thoát (`QA-082`).

---

## DEC-006: Chốt định lượng phạm vi MVP vs. Mở rộng (Crops, Quests, Decorations, Regions, M6)
- **Ngày:** 2026-11-26  
- **Trạng thái:** `PROPOSED`  
- **Mâu thuẫn / Khác biệt giữa GDD chi tiết và GDD §11 / AC / Roadmap:**  
  - Crops: `GDD §7.3` liệt kê 5 cây vs. `GDD §11`, `ROADMAP M3.7`, `AC-022` yêu cầu tối thiểu 3 cây.  
  - Quests: `GDD §7.10` nêu 8–10 vs. `GDD §11`, `AC-025` yêu cầu tối thiểu 5.  
  - Decorations: `GDD §7.7` nêu 8–12 vs. `GDD §11`, `ROADMAP M5`, `AC-024` yêu cầu tối thiểu 5.  
  - Panels: `GDD §8` có `Map` & `Crafting` vs. `AC-040` kiểm tra `Main Menu, HUD, Inventory, Shop, Quest, Settings, Pause`.  
  - `ROADMAP M5` nhắc `"mua/chế tạo và đặt ít nhất 5 đồ trang trí"`, trong khi Crafting nằm ở `M6`.  
- **Giải pháp đề xuất:**  
  1. **MVP Core (M1–M5, M7–M9 — bắt buộc đạt Gate A–D):**  
     - **3 loại cây trồng** ở M3 (`Carrot` 2d, `Tomato` 3d, `Strawberry` 4d); nâng lên 5 (`Sunflower`, `Pumpkin`) ở M6/M7 nếu đủ thời gian art.  
     - **6 nhiệm vụ** tutorial + progression ở M4 (vượt chuẩn tối thiểu 5).  
     - **6 đồ trang trí** ở M5 (vượt chuẩn tối thiểu 5), **tất cả mua được bằng Gold tại Shop** hoặc nhận qua Quest để M5 không phụ thuộc `M6 Crafting`.  
     - **Khu vực MVP:** `Home Cove` + `Meadow Farm` (nối bằng 1 cổng/cầu khôi phục ở `M5.7`); `MapPanel` (`M`) hiển thị sơ đồ đảo tối giản với trạng thái mở khóa.  
  2. **M6 Stretch (Fishing, Crafting, Animals):** Chỉ triển khai sau khi toàn bộ Gates A–C cốt lõi đã ổn định; không tính là blocker của MVP nếu ngân sách bị giới hạn (theo `DEVELOPMENT_ROADMAP §8 & §12`).

---

## DEC-007: Baseline Kinh tế MVP & Chống Soft-Lock (`GDD §10`)
- **Ngày:** 2026-11-26  
- **Trạng thái:** `PROPOSED`  
- **Khoảng trống tài liệu:** `GDD §10` mới có giá bán 5 loại nông sản và Gỗ/Đá (2 Gold), chưa quy định Gold khởi đầu, giá hạt giống, công cụ và đồ trang trí.  
- **Giải pháp đề xuất (lưu trong ScriptableObject để cân bằng linh hoạt):**  
  - Khởi đầu New Game: `50 Gold`, 4 công cụ cơ bản (Axe, Pickaxe, Hoe, Watering Can — gắn cờ `isSellable = false` để không bao giờ mất công cụ), và `3 Carrot Seed`.  
  - Giá hạt giống / giá bán: Carrot Seed `5G` → Crop `15G`; Tomato Seed `10G` → Crop `25G`; Strawberry Seed `15G` → Crop `40G`; (Stretch: Sunflower Seed `15G` → `35G`, Pumpkin Seed `30G` → `80G`).  
  - Tài nguyên Wood/Stone tự respawn mỗi ngày (hoặc sau chu kỳ) và bán được `2G`/cái → người chơi không bao giờ bị soft-lock hết Gold.  
  - Giá 6 đồ trang trí cơ bản dao động `15G–60G` (hoàn trả 100% item vào Inventory khi Remove).

---

## DEC-008: Đưa Save Infrastructure lên M2/M3 thay vì chờ đến M8
- **Ngày:** 2026-11-26  
- **Trạng thái:** `PROPOSED`  
- **Mâu thuẫn:** `ROADMAP M3, M4, M5` đều có test yêu cầu kiểm tra persistence sau reload (`QA-036`, `QA-056`, `QA-063`), nhưng `Save/Load Hardening` lại nằm ở `M8`.  
- **Giải pháp đề xuất:** Xây dựng `ISaveRepository`, `JsonSaveRepository` và `GameSaveData (schemaVersion = 1)` ngay cuối `M2` / đầu `M3` (tích hợp dần cho Player/Inventory/Clock/Crops ở M3, Gold/Quests ở M4, PlacedObjects/Gates ở M5). `M8` tập trung vào atomic temp-file write + `.bak` backup, corrupt recovery UI, migration test v1→v2 và full soak test.

---

## DEC-009: Xử lý Physics2D Gravity, URP 2D Sorting & Domain Reload
- **Ngày:** 2026-11-26  
- **Trạng thái:** `PROPOSED`  
- **Phát hiện audit:**  
  1. `Physics2DSettings.asset` đang có `m_Gravity = (0, -9.81)`.  
  2. `Renderer2D.asset` đang có `m_TransparencySortMode = 0 (Default)`.  
  3. `EditorSettings.asset` đang bật `m_EnterPlayModeOptions = 1` (Disable Domain Reload).  
- **Giải pháp đề xuất:**  
  - Ở `M1`: đặt `Physics2D.gravity = Vector2.zero` + `gravityScale = 0` trên Player/Entities; chuyển `Renderer2D.asset` sang `Custom Axis (0, 1, 0)` cùng hệ Sorting Layers (`BackgroundWater`, `Ground`, `GroundDetail`, `WorldActors`, `OverheadVFX`, `WorldUI`); tránh mọi mutable static state (hoặc reset rõ qua `SubsystemRegistration`).

---

## DEC-010: Pipeline Art, Font Tiếng Việt & Automation Strategy
- **Ngày:** 2026-11-26  
- **Trạng thái:** `PROPOSED`  
- **Phát hiện audit:** Project chưa có art/audio asset, chưa có font tiếng Việt cho TMP, và không có Unity MCP.  
- **Giải pháp đề xuất:**  
  1. **Art Bible (`M0.5`):** Chuẩn pixel art `32 PPU` (32x32 px cho 1 tile/cell cơ bản), `FilterMode.Point`, `Compression.None`, bảng màu Cozy Pastel ấm, góc nhìn Top-Down 3/4 nhẹ. Dùng prototype pixel sprite có đánh dấu rõ ở `M1–M5`, thay 100% bằng asset hoàn chỉnh tự tạo/từ công cụ hợp lệ (hoặc asset người dùng cung cấp có license rõ) ở `M7.5` và ghi đầy đủ vào `ASSET_CREDITS.md`.  
  2. **Font Tiếng Việt:** Dùng font open-source giấy phép SIL OFL (hỗ trợ đầy đủ Unicode Tiếng Việt) tạo TMP Font Asset trong `Assets/_DreamIsland/Art/UI/Fonts/`.  
  3. **Unity Automation:** Dùng Editor scripts idempotent trong `Assets/_DreamIsland/Editor/` (tạo scene, prefab, catalog, validate references) kết hợp Unity Test Runner (EditMode/PlayMode). Khi chạy CLI `-batchmode`, đóng GUI Editor trước để nhả `Temp/UnityLockfile`.

---

## DEC-011: Cấu trúc Scene & Xử lý `SampleScene.unity` / `Welcome`
- **Ngày:** 2026-11-26  
- **Trạng thái:** `PROPOSED`  
- **Phát hiện audit:** Project chỉ có `Assets/Scenes/SampleScene.unity` và thư mục `Assets/Welcome/` (trong đó `NewWelcomePage.asset` có reference sai namespace).  
- **Giải pháp đề xuất:** Gộp bootstrap vào `MainMenu.unity` (`TECHNICAL_ARCHITECTURE §4`: không tạo `Boot.unity` thừa), dùng 2 scene chính trong Build Settings: `MainMenu.unity` (index 0) và `Game.unity` (index 1). Giữ nguyên `Assets/Scenes/SampleScene.unity` và `Assets/Welcome/` ở `Assets/` (chỉ gỡ `SampleScene` khỏi Build Settings khi `MainMenu`/`Game` sẵn sàng) để không phá template gốc nếu không cần thiết.
