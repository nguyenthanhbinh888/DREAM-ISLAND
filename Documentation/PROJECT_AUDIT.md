# DREAM ISLAND — PROJECT AUDIT REPORT

**Ngày audit:** 2026-11-26  
**Người thực hiện:** AI Game Development Team (Google Antigravity)  
**Thư mục gốc project:** `D:\MyProject\DREAM ISLAND`  
**Trạng thái giai đoạn:** PHASE 0 — AUDIT FIRST (Chưa viết game code)

---

## 1. Tóm tắt điều hành (Executive Summary)

Project Unity `DREAM ISLAND` hiện là một **project trắng vừa khởi tạo** từ Unity template `com.unity.template.2d-cross-platform-2d-7.0.0.tgz` (`com.unity.template.universal-2d@7.0.0`) trên **Unity `6000.6.5f1`**. Project mở và biên dịch sạch (0 lỗi compile trong `Logs/Editor.log`), đã cài sẵn URP 2D (`17.6.0`), New Input System (`1.20.0`), Unity Test Framework (`1.8.0`), UGUI/TextMeshPro (`2.6.0`), và bộ package 2D đầy đủ.

Tuy nhiên, quá trình audit phát hiện **8 lỗ hổng/rủi ro cấu hình và vận hành quan trọng** cần xử lý trước hoặc ngay đầu Milestone 1:
1. Thư mục `Documentation/` chưa tồn tại trong project root khi bắt đầu (7 file tài liệu đặc tả đang nằm ở `C:\Users\Admin\Downloads\New folder\Dream_Island_Antigravity_Prompt_Pack\` và đã được sao chép nguyên trạng vào `Documentation/` trong bước audit này — xem `DEC-001`).
2. Project chưa khởi tạo Git (`Test-Path .git = False`), chưa có `.gitignore` và checkpoint rollback.
3. Unity Editor GUI (`PID 11144`) đang mở project và khóa `Temp/UnityLockfile`, không có Unity MCP được cài đặt.
4. `Physics2DSettings.asset` đang để gravity mặc định của game platformer `(0, -9.81)` thay vì `(0, 0)` cho game top-down 2D.
5. `Renderer2D.asset` đang để `m_TransparencySortMode: 0` (Default) dù `m_TransparencySortAxis` là `(0, 1, 0)`; chưa có Sorting Layers và Physics2D Layers cho game.
6. `EditorSettings.asset` đang bật `Enter Play Mode Options` với `DisableDomainReload` (`m_EnterPlayModeOptions: 1`), dễ gây lỗi rò rỉ static state/event giữa các lần chạy Play Mode.
7. `ProjectSettings.asset` đặt `activeInputHandler: 1` (chỉ dùng New Input System), nhưng `InputSystem_Actions.inputactions` hiện tại chỉ là template mặc định (thiếu Hotbar 1–6, Inventory `I`, Quest `J`, Map `M`, Pause `Esc`, và `Interact` đang gắn `Hold`).
8. Chưa có font TextMeshPro hỗ trợ đầy đủ tiếng Việt (`MASTER_PROMPT.md` yêu cầu ngôn ngữ mặc định là Tiếng Việt) và chưa có bất kỳ asset đồ họa/âm thanh/gameplay nào.

---

## 2. Thông tin môi trường & Unity Project

| Hạng mục | Giá trị thực tế quan sát | Ghi chú / Nguồn |
|---|---|---|
| **Unity Version** | `6000.6.5f1` (`3ff58d469c8a`) | `ProjectSettings/ProjectVersion.txt` |
| **Template gốc** | `com.unity.template.2d-cross-platform-2d-7.0.0.tgz` (`universal-2d@7.0.0`) | `Logs/Editor.log`, `ProjectSettings.asset` |
| **OS / Hardware** | Windows 11 (10.0.26300) Pro x64, 16068 MB RAM, NVIDIA GeForce RTX 4050 Laptop GPU (D3D12) | `Logs/Editor.log` |
| **Render Pipeline** | Universal Render Pipeline (`17.6.0`), `Renderer2D.asset` (`UniversalRP.asset`) | `GraphicsSettings.asset`, `ProjectSettings/URPProjectSettings.asset` |
| **Active Input Handling** | `1` (Input System Package — New only) | `ProjectSettings.asset` dòng 690 |
| **Product / Company** | `productName: DREAM ISLAND`, `companyName: DefaultCompany`, `Standalone ID: com.DefaultCompany.2D-URP` | `ProjectSettings.asset` |
| **Default Resolution** | `1920 x 1080`, `fullscreenMode: 1`, `resizableWindow: 0` | `ProjectSettings.asset` |
| **Build Modules đã cài** | `windowsstandalonesupport` (Mono x86/x64/ARM64), `WebGLSupport` | `C:\Program Files\Unity\Hub\Editor\6000.6.5f1\Editor\Data\PlaybackEngines\` |
| **IL2CPP (Windows)** | Không có thư mục variations IL2CPP (chỉ có Mono variations) | `windowsstandalonesupport/Variations/` |
| **Git Repository** | Chưa khởi tạo (`.git` không tồn tại); `git version 2.55.0.windows.5` có sẵn trên máy | Kiểm tra filesystem + CLI |
| **Unity MCP** | Không cài đặt trong `Packages/manifest.json` hoặc tool environment | Kiểm tra `manifest.json` |
| **Unity Editor Process** | Đang mở (`Unity.exe` PID `11144`), giữ lock trên `Temp/UnityLockfile` | `Win32_Process`, Lock check |

---

## 3. Kiểm kê Packages (`Packages/manifest.json` & `packages-lock.json`)

Tổng cộng **71 packages** (gồm dependencies trực tiếp và transitive) đã được Unity Package Manager resolve thành công trong `Logs/upm.log` (chỉ có 1 cảnh báo phiên bản phụ: `com.unity.settings-manager` 1.0.3 được nâng lên 2.1.1).

### Packages chính đang có
| Package | Version | Tình trạng / Phù hợp cho DREAM ISLAND |
|---|---|---|
| `com.unity.render-pipelines.universal` | `17.6.0` | Hoạt động — hỗ trợ 2D Lights, Global Light 2D, Day/Night tint |
| `com.unity.inputsystem` | `1.20.0` | Hoạt động — cần thay/cập nhật Input Actions cho DREAM ISLAND |
| `com.unity.ugui` | `2.6.0` | Hoạt động — đã tích hợp TextMeshPro (Unity 6); thiếu TMP Essential Resources & font tiếng Việt trong `Assets/` |
| `com.unity.test-framework` | `1.8.0` | Sẵn sàng cho EditMode và PlayMode tests |
| `com.unity.2d.tilemap` & `.tilemap.extras` | `1.0.0` / `9.0.1` | Sẵn sàng cho Ground, Water, Farm, Collision, RuleTile |
| `com.unity.2d.animation` | `16.0.1` | Sẵn sàng cho character/animal animation |
| `com.unity.2d.aseprite` / `.psdimporter` / `.spriteshape` | `6.0.0` / `15.0.1` / `16.0.0` | Sẵn sàng nếu dùng asset `.aseprite` hoặc `.psd` |
| `com.unity.2d.sprite` / `2d.tooling` | `1.0.0` / `4.0.1` | Sẵn sàng |
| `com.unity.timeline` | `6.6.0` | Có sẵn nếu cần intro sequence ngắn |
| `com.unity.ide.visualstudio` / `ide.rider` | `2.0.26` / `3.0.38` | IDE integration |
| `com.unity.visualscripting` / `learn.iet-framework` / `collab-proxy` | `1.9.12` / `6.0.7` / `2.13.6` | Gói mặc định từ template, không cần dùng cho runtime DREAM ISLAND |

### Packages chưa cài (đánh giá nhu cầu)
- `com.unity.cinemachine`: Chưa cài. **Không cần cài thêm** vì camera top-down follow + clamp bounds bằng C# thuần đơn giản, ổn định và tuân thủ nguyên tắc ưu tiên Unity native (`TECHNICAL_ARCHITECTURE.md` §1).
- `com.unity.localization`: Chưa cài. **Không cần cài cho MVP**; kiến trúc text data table/ScriptableObject có thể mở rộng bản địa hóa sau mà không tăng độ phức tạp MVP.

---

## 4. Kiểm kê cấu trúc `Assets/`, Scenes, Settings và Compile Logs

### 4.1 Hiện trạng `Assets/`
```text
Assets/
  Scenes/
    SampleScene.unity          (Main Camera [Ortho 5, URP 2D] + Global Light 2D [White, Intensity 1])
  Settings/
    DefaultVolumeProfile.asset
    InputSystem_Actions.inputactions  (Template Player + UI action maps)
    Lit2DSceneTemplate.scenetemplate
    Renderer2D.asset           (TransparencySortMode = 0 [Default], SortAxis = (0,1,0))
    UniversalRenderPipelineGlobalSettings.asset
    UniversalRP.asset
    Scenes/URP2DSceneTemplate.unity
  Welcome/
    2d-template.png
    NewWelcomePage.asset       (Lỗi reference nhẹ trong template: trỏ tới DefaultNamespace.Welcome2DScript, Assembly-CSharp thay vì Unity.U2D.Welcome)
    TutorialProjectSettings.asset
    Unity.2D.Welcome.asmdef
    Welcome2DScript.asset
    Welcome2DScript.cs
```

### 4.2 Hiện trạng `ProjectSettings/`
- **Build Scenes (`EditorBuildSettings.asset`):** Chỉ có `Assets/Scenes/SampleScene.unity` (enabled).
- **Tags & Layers (`TagManager.asset`):**
  - `tags: []` (trống).
  - `layers`: chỉ có mặc định (`Default`, `TransparentFX`, `Ignore Raycast`, `Water`, `UI`).
  - `m_SortingLayers`: chỉ có `Default`.
- **Physics2D (`Physics2DSettings.asset`):** `m_Gravity: {x: 0, y: -9.81}`, `m_SimulationMode: 0` (FixedUpdate), `m_QueriesHitTriggers: 1`.
- **Quality (`QualitySettings.asset`):** 6 mức (`Very Low` đến `Ultra`), mặc định `Standalone: 5 (Ultra)` gắn `UniversalRP.asset`.
- **Audio (`AudioManager.asset`):** Mặc định chưa cấu hình AudioMixer.
- **Editor (`EditorSettings.asset`):** `m_SerializationMode: 2` (Force Text), `m_EnterPlayModeOptionsEnabled: 1`, `m_EnterPlayModeOptions: 1` (Disable Domain Reload).

### 4.3 Kết quả kiểm tra Compile & Logs (`Logs/Editor.log`)
- Đọc trực tiếp `Logs/Editor.log` (4152 dòng, đang được Unity Editor PID `11144` ghi):
  - `Unity.2D.Welcome.dll` biên dịch thành công, copy ra `Library/ScriptAssemblies/Unity.2D.Welcome.dll`.
  - **0 lỗi compile (`error CS...`)**.
  - **0 runtime exception nghiêm trọng**.
  - Chỉ có cảnh báo hệ thống không ảnh hưởng gameplay: `Curl error 7` (Unity Analytics/CDP offline), `d3d12: failed to query info queue interface (0x80004002)`, và 2 cảnh báo duplicate hint path hệ thống của `Unity.ILPP.Runner` cho `.NET` facades.
  - Ghi chú template: `Assets/Welcome/NewWelcomePage.asset` tham chiếu `DefaultNamespace.Welcome2DScript, Assembly-CSharp`, trong khi `Welcome2DScript.cs` thuộc namespace `Unity.U2D.Welcome` và asmdef `Unity.2D.Welcome`. Đây là lỗi sẵn có của template 2D URP, không ảnh hưởng compile hoặc gameplay của DREAM ISLAND (không xóa tùy tiện trước khi kiểm tra tác động).

---

## 5. Phân tích đã có vs. còn thiếu (Gap Analysis)

### Đã có
1. Unity project mở được trên `6000.6.5f1`, URP 2D đã cấu hình.
2. Windows Standalone Mono build module đã cài đặt (`windowsstandalonesupport`).
3. New Input System (`1.20.0`), Test Framework (`1.8.0`), UGUI/TMP (`2.6.0`), Tilemap (`1.0.0` + `extras 9.0.1`) đã sẵn sàng.
4. Bộ 7 tài liệu đặc tả chính thức nay đã được đặt vào `Documentation/`.

### Còn thiếu (100% cần xây dựng mới)
- **Hạ tầng project & quy trình:** Git repository + `.gitignore` + baseline tag/commit; cấu trúc `Assets/_DreamIsland/...`; `ASSET_CREDITS.md`; `CHANGELOG.md`; Art Bible; Vietnamese TMP Font Asset + TMP Essential Resources; Sorting Layers, Physics2D Layers, Tags.
- **Scenes & Core Services:** `MainMenu.unity`, `Game.unity`, `GameBootstrapper`, `GameStateService`, `SceneFlowController`, `GameClock`, `AudioService`, `ISaveRepository` / `JsonSaveRepository` / `SaveService`.
- **Player & Interaction:** `DreamIslandInput.inputactions`, `PlayerInputController`, `PlayerMotor2D`, `PlayerAnimator`, `PlayerInteractor`, `PlayerToolController`, `CameraFollow2D` + bounds, Player prefab & animations 4/8 hướng.
- **World & Gathering:** Tilemap đảo MVP (`Home Cove` + `Meadow Farm` + vùng nước/lối đi), `ResourceNode` (Gỗ, Đá) với durability/loot/respawn, `GridCoordinateService`, `AreaGate` (mở khóa khu vực).
- **Data & Domain:** `ItemDefinition`, `CropDefinition`, `QuestDefinition`, `ShopCatalogDefinition`, `FurnitureDefinition`, `InventoryService`, `FarmingService`, `EconomyService`, `QuestService`, `PlacementValidator` / `PlacementController`.
- **UI/UX:** `MainMenu`, `HUD` (Gold, Day/Time, Hotbar 1-6, Interaction Prompt, Active Quest Hint, Feedback Toast), `InventoryPanel`, `ShopPanel`, `QuestJournalPanel`, `MapPanel`, `SettingsPanel`, `PausePanel`, `TutorialOverlay`.
- **Art & Audio Assets:** Toàn bộ sprites top-down cozy pixel art (nhân vật, cây cối, đá, tilemap đất/cỏ/nước/nhà, 3–5 loại cây trồng theo giai đoạn, 5–8 đồ trang trí, UI icons, UI frames) và Audio (BGM, ambient sóng/chim/gió, SFX tương tác/nông trại/UI).
- **Automated Tests & Validation:** EditMode tests, PlayMode tests, Editor Scene/Data Validator, Windows build script & smoke verification.

---

## 6. Báo cáo Rủi ro Kỹ thuật (Technical Risks)

| ID | Mức độ | Mô tả rủi ro | Tác động | Biện pháp giảm thiểu |
|---|---|---|---|---|
| **RISK-01** | **High** | **Domain Reload Disabled (`EnterPlayModeOptions = 1`)** đang bật trong `EditorSettings.asset`. | Static events, static caches hoặc singleton state không reset giữa các lần bấm Play trong Editor -> bug chỉ xuất hiện từ lần chạy thứ 2. | Tránh static mutable state; gắn `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]` nếu bắt buộc có static registry; hoặc cân nhắc tắt `DisableDomainReload` nếu chi phí reload nhỏ. |
| **RISK-02** | **High** | **Thiếu Font Tiếng Việt cho TextMeshPro** (`MASTER_PROMPT.md` yêu cầu ngôn ngữ mặc định Tiếng Việt). | Ký tự có dấu như `ă, â, đ, ê, ô, ơ, ư` và thanh điệu bị biến thành ô vuông (`□`) trên UI (`AC-041`). | Ở M1/M2 phải tạo TMP Font Asset từ font Unicode đầy đủ tiếng Việt (ví dụ: font pixel/sans giấy phép OFL như *Noto Sans*, *Roboto*, *Be Vietnam Pro*, hoặc *VT323/Pixel* hỗ trợ Vietnamese) và test chuỗi tiếng Việt thực tế. |
| **RISK-03** | **High** | **Unity Editor Lockfile & Không có Unity MCP** (`PID 11144` đang chạy GUI). | Không thể chạy Unity CLI `-batchmode` song song khi GUI đang mở; Agent không thể thao tác trực tiếp Inspector bằng MCP. | Dùng Editor C# scripts idempotent trong `Assets/_DreamIsland/Editor/` (menu items + CLI entry points); phối hợp đóng GUI khi chạy batchmode test/build hoặc chạy Test Runner từ menu/CLI. |
| **RISK-04** | **High** | **Thiếu Git & Checkpoint ban đầu**. | Rủi ro mất cấu hình hoặc hỏng scene/meta không thể rollback nhanh. | Khởi tạo Git ngay ở `M0.3` với `.gitignore` chuẩn Unity 6 trước khi tạo file mới trong `Assets/`. |
| **RISK-05** | **Medium** | **Physics2D Gravity `(0, -9.81)` & Transparency Sort Mode `Default`**. | Nhân vật `Rigidbody2D` bị rơi xuống dưới màn hình; sprite trước/sau che khuất sai thứ tự Y. | Chuẩn hóa `Physics2D.gravity = Vector2.zero` (và `gravityScale = 0` trên prefab), cấu hình `Renderer2D.asset` dùng `Custom Axis (0, 1, 0)` + Sorting Layers rõ ràng ở `M1`. |
| **RISK-06** | **Medium** | **Mâu thuẫn thời điểm Save/Load trong Roadmap (`M3–M5` cần persistence, `M8` mới làm Save hardening)**. | Không kiểm thử được `QA-036`, `QA-056`, `QA-063` đúng milestone nếu trì hoãn Save tới `M8`. | Đưa `ISaveRepository` + `JsonSaveRepository` + `GameSaveData (schemaVersion = 1)` lên cuối `M2` / đầu `M3`; dành `M8` cho atomic write/backup/migration/corrupt recovery/soak QA. |
| **RISK-07** | **Medium** | **Thiếu toàn bộ Art & Audio thật trong project**. | Rủi ro dính placeholder vào Release Candidate (`AC-042` fail) hoặc thiếu bản quyền (`AC-044`). | Lập Art Bible & bảng tracking trong `ASSET_CREDITS.md` ở `M0.5`; dùng placeholder có đánh dấu rõ ở M1–M5 và thay thế 100% ở `M7.5` bằng pixel art đồng bộ + audio có license rõ. |
| **RISK-08** | **Low** | **Unity Version `6000.6.5f1` không phải LTS truyền thống (6000.0 LTS / 6000.3 LTS)** trong khi `MASTER_PROMPT.md` nhắc "phiên bản LTS đã cài". | API khác biệt nhỏ ở Unity 6.6 (ví dụ `BuildProfile`, `ugui 2.6` tích hợp TMP, `Rigidbody2D.linearVelocity`). | Giữ nguyên `6000.6.5f1` theo quy tắc không tự nâng/hạ version (`DEC-002`); viết code chuẩn Unity 6 (`linearVelocity`, `TMPro` qua `com.unity.ugui`). |
| **RISK-09** | **Low** | **Chưa cài IL2CPP cho Windows Standalone**. | Không build được bản IL2CPP nếu muốn obfuscation/hiệu năng native. | Dùng Windows Standalone Mono (`win64_player_nondevelopment_mono`) đã cài sẵn — đáp ứng đầy đủ `AC-050` đến `AC-055`. |

---

## 7. Kế hoạch triển khai MVP & Điều kiện bắt đầu Milestone 1

### Tóm tắt lộ trình MVP (Gate A → Gate D)
1. **Hoàn tất M0 (Setup an toàn):**
   - `M0.3`: `git init` + `.gitignore` + checkpoint `m0-baseline`.
   - `M0.5`: Chốt Art Bible (32 PPU, Top-down cozy pixel pastel, Sorting Layers), tạo `ASSET_CREDITS.md` & `CHANGELOG.md`, chuẩn bị font tiếng Việt OFL cho TMP.
2. **M1 — Foundation & Playable Movement (Gate A):**
   - Cấu trúc `Assets/_DreamIsland/`, Tags/Layers/Sorting Layers, Physics2D gravity `(0,0)`, URP 2D Custom Axis sorting `(0,1,0)`.
   - `DreamIslandInput.inputactions` theo GDD (`WASD`, `E`, `LeftClick`, `RightClick`, `1–6`, `I`, `J`, `M`, `Esc`, `R`).
   - `Game.unity` (khu `Home Cove` nền tảng), `Player` prefab (`PlayerMotor2D`, `PlayerAnimator`, `PlayerInteractor`), `CameraFollow2D` + bounds, object tương tác mẫu + prompt, Pause menu khóa input.
3. **M2 — Items, Gathering & Inventory:**
   - `ItemDefinition` (stable `itemId`), `InventoryService` (slot, stack, atomic add/remove/transfer), `ResourceNode` (Wood, Stone), `PlayerToolController` (Axe, Pickaxe), HUD Hotbar 1–6 + Inventory Panel (`I`) + Toast feedback.
   - Đưa khung `SaveService` (`ISaveRepository`, `JsonSaveRepository`, `schemaVersion = 1`) vào cuối M2/đầu M3 để sẵn sàng lưu.
4. **M3 — Farming Vertical Slice:**
   - `GameClock` (ngày/giờ in-game + Bed/Sleep để qua ngày & auto-save), `CropDefinition`, `CropPlotState`, `FarmingService`, `FarmPlot` trên Tilemap.
   - Tối thiểu **3 loại cây trồng** end-to-end (Carrot 2 ngày, Tomato 3 ngày, Strawberry 4 ngày) + đủ 5 loại nếu kịp ở M7.
5. **M4 — Economy, Shop & Quest (Gate B):**
   - `EconomyService` (Gold wallet), `ShopCatalogDefinition` & `ShopPanel` (mua hạt giống/đồ trang trí, bán nông sản/gỗ/đá, atomic transaction, chống soft-lock).
   - `QuestService` & `QuestJournalPanel` (`J`), **6 nhiệm vụ tutorial/progression** end-to-end không trùng reward.
6. **M5 — Decoration & Island Progression:**
   - `GridOccupancyService`, `PlacementController`, `PlacementValidator`, preview ghost hợp lệ/không hợp lệ, xoay/di chuyển/tháo dỡ.
   - **6 vật phẩm trang trí** mua được tại Shop, lưu `PlacedObjectState` qua reload.
   - 1 `AreaGate` khôi phục nối `Home Cove` → `Meadow Farm` (hoặc góc `Whispering Woods`).
7. **M7 — UI, Art, Audio & Onboarding (Gate C):**
   - `MainMenu.unity` (Continue/New Game/Settings/Credits/Exit), `MapPanel` (`M`), `SettingsPanel` (Master/Music/SFX volume, Resolution/Fullscreen), `AudioService` (BGM + Ambience + SFX).
   - Thay thế 100% placeholder trọng yếu bằng bộ Cozy Pixel Art thống nhất; ghi đầy đủ nguồn trong `ASSET_CREDITS.md`.
8. **M8 & M9 — Save Hardening, QA & Windows Build (Gate D):**
   - Atomic save write (`temp` + replace + `.bak`), corrupt fallback UI, schema v1→v2 migration test, full EditMode + PlayMode + Editor Validation, clean Windows 64-bit Mono build, smoke test & cross-session save/load ngoài Editor, báo cáo nghiệm thu.
9. **M6 — Stretch / Post-MVP (Chỉ làm sau khi Gates A–C ổn định hoặc sau MVP):**
   - Fishing mini-game (5 loại cá), Crafting station (5–8 công thức), Animals (Gà & Thỏ), mở rộng lên 5 cây & 8–12 decorations & Day/Night tint.

### Điều kiện cần thiết để bắt đầu Milestone 1
1. Người dùng xác nhận các đề xuất xử lý mâu thuẫn tài liệu trong `Documentation/DECISIONS_LOG.md` (`DEC-001` đến `DEC-011`) — hoặc không có phản đối để mặc định áp dụng theo GDD.
2. Hoàn thành **M0.3** (khởi tạo Git + `.gitignore` + commit baseline) và **M0.5** (Art Bible + `ASSET_CREDITS.md` + `CHANGELOG.md` + chọn font tiếng Việt OFL).
3. Xác nhận quy trình chạy Unity Editor: khi cần chạy CLI tests / scene build tự động qua batchmode, đóng Unity Editor GUI đang giữ `Temp/UnityLockfile` (hoặc chạy menu Editor scripts trực tiếp trong Unity GUI).
