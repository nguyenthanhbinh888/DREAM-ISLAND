# DREAM ISLAND — IMPLEMENTATION TASK BOARD

**Nguồn tham chiếu:** `DEVELOPMENT_ROADMAP.md`, `GAME_DESIGN_DOCUMENT.md`, `TECHNICAL_ARCHITECTURE.md`, `QA_TEST_PLAN.md`, `ACCEPTANCE_CRITERIA.md`.  
**Quy ước trạng thái (`MASTER_PROMPT.md §9`):** `NOT_STARTED` | `IN_PROGRESS` | `IMPLEMENTED` | `COMPILED` | `TESTED` | `PASSED` | `BLOCKED` | `ACCEPTED`.

---

## Tổng quan Dependencies & Thứ tự thực hiện (Critical Path)

```text
M0 (Audit, Git, Art Bible, Font VN)
 └─▶ M1 (Folder, Input, Movement 8-dir, Camera, Sorting, Interact, Pause) [Gate A]
      └─▶ M2 (ItemDef, Inventory, Resource Nodes, Tools, Hotbar/Inventory UI, Save Core Stub)
           └─▶ M3 (GameClock/Sleep, CropDef, FarmingService, 3 Crops, Save/Load Crops)
                ├─▶ M4 (Economy/Gold, Shop, 6 Quests, Save/Load Quests) [Gate B]
                │    └─▶ M5 (Grid Occupancy, Placement Ghost/Rotate/Remove, 6 Furniture, Area Gate)
                │         └─▶ M7 (MainMenu, HUD/Panels, Map, Settings, Audio, Final Cozy Art, Tutorial) [Gate C]
                │              └─▶ M8 (Atomic Save/Backup, Corrupt Recovery, Migration, Regression)
                │                   └─▶ M9 (Windows Build, Standalone Smoke, Cross-session Save, Release) [Gate D]
                └─▶ [M6 Stretch - sau Gate C/MVP]: Fishing -> Crafting -> Animals -> 5 Crops & 8-12 Furniture
```

---

## M0 — Project Audit & Production Setup

| Task ID | Mục tiêu & Mô tả | Priority | Dependency | Đầu ra dự kiến (Files / Scenes / Prefabs) | Acceptance Criteria | Test / Verification | Evidence | Status |
|---|---|---|---|---|---|---|---|---|
| **M0.1** | Audit Unity version, packages, scenes, assets, build modules | P0 | None | `Documentation/PROJECT_AUDIT.md` | Ghi nhận đúng version, packages, template settings, lockfile | Kiểm tra thực tế files & `Logs/Editor.log` | `Documentation/PROJECT_AUDIT.md` | `PASSED` |
| **M0.2** | Audit compile/log errors baseline và đồng bộ 7 docs vào `Documentation/` | P0 | None | `Documentation/*.md` (7 spec files + `PROJECT_AUDIT.md`) | 0 compile errors baseline; 7 spec docs nằm trong `Documentation/` | Đọc `Logs/Editor.log` | `Logs/Editor.log` (0 error CS) | `PASSED` |
| **M0.3** | Khởi tạo Git repository, `.gitignore` Unity 6 và tạo checkpoint baseline | P0 | M0.1 | `.git/`, `.gitignore`, commit `m0-baseline` | `git status` sạch (không track `Library/`, `Temp/`, `Logs/`, `UserSettings/`) | `git status`, `git log -1` | Commit `e3bcf27` (`m0-baseline`) & `.gitignore` | `PASSED` |
| **M0.4** | Tạo `DECISIONS_LOG.md` & `TASKS.md` (đối chiếu GDD, Tech Arch, Roadmap) | P0 | M0.1, M0.2 | `Documentation/DECISIONS_LOG.md`, `Documentation/TASKS.md` | Mọi mâu thuẫn có đề xuất giải pháp; mọi task có AC & test cụ thể | Review chéo 7 tài liệu | `DECISIONS_LOG.md`, `TASKS.md` | `PASSED` |
| **M0.5** | Thiết lập Art Bible, `ASSET_CREDITS.md`, `CHANGELOG.md` và chuẩn bị Font Tiếng Việt OFL cho TMP | P0 | M0.3 | `Documentation/ART_BIBLE.md`, `Documentation/ASSET_CREDITS.md`, `Documentation/CHANGELOG.md`, `Inter-Regular.ttf`, `Inter-SemiBold.ttf`, TMP SDF Assets | Chốt 32 PPU, palette pastel, sorting layers; Font TMP hiển thị đủ dấu tiếng Việt; ghi nguồn license rõ | `M1FoundationTests.VietnameseFontAsset_IsDefaultAndContainsFullVietnameseGlyphs` | `ART_BIBLE.md`, `ASSET_CREDITS.md`, `Logs/test_m1_final_editmode.xml` (6/6 foundation pass) | `PASSED` |

---

## M1 — Foundation & Playable Movement (Target: Gate A — AC-001..AC-014)

| Task ID | Mục tiêu & Mô tả | Priority | Dependency | Đầu ra dự kiến (Files / Scenes / Prefabs) | Acceptance Criteria | Test / Verification | Evidence | Status |
|---|---|---|---|---|---|---|---|---|
| **M1.1** | Tạo cấu trúc thư mục `Assets/_DreamIsland/...`, asmdef (`Runtime`, `Editor`, `Tests`), cấu hình Tags, Layers, Sorting Layers, Physics2D gravity `(0,0)`, URP 2D Custom Axis `(0,1,0)` | P0 | M0.3, M0.5 | `Assets/_DreamIsland/` tree, 4 asmdefs (`Runtime`, `Editor`, `Tests.EditMode`, `Tests.PlayMode`), `Editor/DreamIslandProjectSetup.cs`, `TagManager.asset`, `Physics2DSettings.asset`, `Renderer2D.asset` | Compile sạch 0 errors/warnings; có đủ Sorting Layers (`Water`..`WorldUI`); Gravity 2D = `(0,0)`; URP `CustomAxis (0,1,0)` | `M1FoundationTests` (6 tests) + `DreamIslandValidator` | `Logs/test_m1_final_editmode.xml`, `Logs/batch_m1_validate.log` | `PASSED` |
| **M1.2** | Tạo scene `Game.unity`, Tilemap layers (`Water`, `Ground`, `GroundDetail`, `Obstacles`) cho khu `Home Cove` + `IslandBounds2D` + URP `Global Light 2D` | P0 | M1.1 | `Assets/_DreamIsland/Scenes/Game.unity`, `Tilemaps/Tiles/*.asset`, `Editor/M1SceneAndPrefabBuilder.cs`, `IslandBounds` | Mở được `Game.unity`, có đường đi, đất, nước (`Polygons` CompositeCollider2D), cây/nhà/vật cản có collision, không chặn lối đi chính | `DreamIslandValidator` + PlayMode bounds/collision check (`QA012_QA015`, `QA013`) | `Logs/batch_m1_validate.log` (0 errors), `Logs/test_m1_final_playmode.xml` | `PASSED` |
| **M1.3** | Tạo `DreamIslandInput.inputactions` theo GDD §6 & `PlayerInputController` + `GameStateService` + `GameBootstrapper` (tách UI lock khỏi gameplay input) | P0 | M1.1 | `Assets/_DreamIsland/Settings/DreamIslandInput.inputactions`, `Scripts/Core/GameState.cs`, `GameStateService.cs`, `GameBootstrapper.cs`, `Scripts/Player/PlayerInputController.cs` | Đọc đủ `Move`, `Interact(E)`, `PrimaryAction`, `SecondaryAction`, `Hotbar1-6`, `I`, `J`, `M`, `Esc`, `R`; khóa input khi UI mở/pause | `M1DomainTests.GameStateService_*` + PlayMode `QA014` | `Logs/test_m1_final_editmode.xml`, `Logs/test_m1_final_playmode.xml` | `PASSED` |
| **M1.4** | Tạo Player Prefab (`Rigidbody2D` dynamic `gravityScale=0`, `CapsuleCollider2D`) & `PlayerMotor2D` di chuyển 8 hướng chuẩn hóa | P0 | M1.2, M1.3 | `Prefabs/Characters/Player.prefab`, `Scripts/Player/MovementMath.cs`, `PlayerMotor2D.cs`, tích hợp vào `Game.unity` | Di chuyển 8 hướng mượt; độ dài vector chéo = trục đơn; dừng velocity tức thì khi pause; không đi xuyên collider (`AC-011`, `AC-012`) | `M1DomainTests.MovementMath_*` (2 tests) + PlayMode `QA010_QA011`, `QA012_QA015` | `Logs/test_m1_final_editmode.xml`, `Logs/test_m1_final_playmode.xml` | `PASSED` |
| **M1.5** | Animation Idle/Walk 4 hướng cho Player & `PlayerAnimator` | P1 | M1.4 | `Animations/Player/` (8 `.anim` clips + `PlayerAnimator.controller`), `Scripts/Player/PlayerAnimator.cs` | Animation đổi đúng hướng di chuyển (`MoveX`/`MoveY`) và quay về Idle khi dừng (`IsMoving = false`) | PlayMode `QA010_QA011` (`IsMoving`/`MoveX` assertions) | `Logs/test_m1_final_playmode.xml` | `PASSED` |
| **M1.6** | `CameraFollow2D` theo Player và giới hạn trong `IslandBounds` | P0 | M1.2, M1.4 | `Scripts/Core/CameraBoundsCalculator.cs`, `IslandBounds2D.cs`, `CameraFollow2D.cs`, gắn lên `Main Camera` trong `Game.unity` | Camera mượt theo Player, không vượt rìa ngoài bản đồ (`AC-012`) | `M1DomainTests.CameraBoundsCalculator_*` (2 tests) + PlayMode `QA013` | `Logs/test_m1_final_editmode.xml`, `Logs/test_m1_final_playmode.xml` | `PASSED` |
| **M1.7** | Hệ thống Interaction (`IInteractable`, `InteractionTargetSelector`, `PlayerInteractor`, HUD `InteractionPromptUI`, `MessageBannerUI`) + `Signpost` mẫu | P0 | M1.3, M1.4 | `Scripts/Interaction/*.cs`, `Scripts/UI/InteractionPromptUI.cs`, `MessageBannerUI.cs`, `Prefabs/World/Signpost.prefab`, `Prefabs/UI/InteractionPrompt.prefab`, `MessageBanner.prefab` | Tìm target ưu tiên theo khoảng cách & hướng nhìn; hiện prompt khi lại gần; nhấn `E` thực thi 1 lần theo cooldown (`AC-013`) | `M1DomainTests.InteractionTargetSelector_*` (2 tests) + PlayMode `QA016` | `Logs/test_m1_final_editmode.xml`, `Logs/test_m1_final_playmode.xml` | `PASSED` |
| **M1.8** | Pause Panel cơ bản (`Esc`) + Editor Scene Validator kiểm tra missing script/reference & baked tilemap colliders (`AC-003`) | P0 | M1.3, M1.7 | `Scripts/UI/PausePanelUI.cs`, `Prefabs/UI/PausePanel.prefab`, `Editor/DreamIslandValidator.cs`, Pause UI trong `Game.unity` | Nhấn `Esc` mở/đóng Pause, dừng gameplay time & khóa movement/interaction (`AC-014`); validator 0 errors (`AC-003`) | PlayMode `QA014` + `DreamIslandValidator.ExecuteCli` | `Logs/batch_m1_validate.log`, `Logs/test_m1_final_playmode.xml` | `PASSED` |

---

## M2 — Items, Gathering, Inventory & Save Foundation

| Task ID | Mục tiêu & Mô tả | Priority | Dependency | Đầu ra dự kiến (Files / Scenes / Prefabs) | Acceptance Criteria | Test / Verification | Evidence | Status |
|---|---|---|---|---|---|---|---|---|
| **M2.1** | Tạo `ItemDefinition` (ScriptableObject với stable `itemId`, `ItemCategory`, `maxStack`, `sellPrice`, `buyPrice`, `isSellable`) + Item Database & ID uniqueness validator | P0 | M1.1 | `Scripts/Inventory/ItemDefinition.cs`, `ItemDatabase.cs`, `IItemCatalog.cs`, `Data/Items/*.asset`, `Editor/DreamIslandValidator.cs` | Mỗi item có `itemId` duy nhất, không rỗng; có đủ Tools (Axe, Pickaxe, Hoe, WateringCan), Resources (Wood, Stone), Seeds & Crops | `M2DomainTests.ItemDatabase_*` + `DreamIslandValidator` | `Logs/test_m2_editmode.xml`, `Logs/batch_m2_validate.log` | `PASSED` |
| **M2.2** | Xây dựng Domain `InventoryService` & `InventorySlotState` (slot model, stack limit, atomic add/remove/transfer, events sau commit) | P0 | M2.1 | `Scripts/Inventory/InventorySlotState.cs`, `InventoryService.cs` | Không có count âm; không vượt `maxStack`; inventory đầy trả remainder rõ ràng không làm mất item (`AC-021`) | `M2DomainTests` (`QA021`, `QA022`, `QA023`, `SwapOrMergeSlots`) | `Logs/test_m2_editmode.xml` (19/19 pass) | `PASSED` |
| **M2.3** | Tạo `ResourceNode` (Cây gỗ, Tảng đá) có durability, loot table, hiệu ứng hit/vỡ, respawn rule & chống double-reward | P0 | M1.7, M2.2 | `Scripts/World/ResourceNode.cs`, `IToolTarget.cs`, `Prefabs/World/TreeNode.prefab`, `RockNode.prefab`, đặt vào `Game.unity` | Khai thác bằng công cụ đúng cộng đúng số Wood/Stone (`AC-020`); nếu inventory đầy không mất tài nguyên; chống double-reward | PlayMode gathering tests (`QA020`, `QA022_QA024`) | `Logs/test_m2_playmode.xml` | `PASSED` |
| **M2.4** | Tạo `PlayerToolController` & liên kết Hotbar selection với dùng công cụ (Axe/Pickaxe + phản hồi khi dùng sai tool hoặc sai vị trí) | P0 | M1.3, M2.2, M2.3 | `Scripts/Player/PlayerToolController.cs` trên `Player.prefab`, `Interaction/WorldTargetQuery.cs` | Chọn slot hotbar 1–6 (hoặc lăn chuột) dùng đúng tool tương ứng; hiện feedback rõ khi sai điều kiện (`AC-021`, `AC-026`) | PlayMode `QA020`, `QA025` | `Logs/test_m2_playmode.xml` | `PASSED` |
| **M2.5** | UI Hotbar (6 slots gắn HUD) + Inventory Panel (`I` toggle, chọn/hoán đổi slot, đóng bằng `Esc`/close button) + Feedback Toast UI | P0 | M1.8, M2.2, M2.4 | `Scripts/UI/SlotViewUI.cs`, `HotbarUI.cs`, `InventoryPanelUI.cs`, `ToastFeedbackUI.cs`, `PausePanelUI.cs`, UI prefabs trong `Game.unity` | Hotbar là view đồng bộ của 6 slot đầu Inventory; đóng/mở bằng `I`/`Esc` không mất dữ liệu, khóa gameplay input, `Esc` đóng Inventory trước Pause (`QA071`..`QA073`) | PlayMode `QA071_QA072_QA073_AC040` | `Logs/test_m2_playmode.xml` | `PASSED` |
| **M2.6** | Khung `SaveService` (`ISaveRepository`, `JsonSaveRepository`, `GameSaveData` với `schemaVersion = 1`) lưu Player pos + Inventory | P0 | M2.2 | `Scripts/Save/ISaveRepository.cs`, `JsonSaveRepository.cs`, `SaveService.cs`, `GameSaveData.cs` | Lưu/đọc được JSON tại `Application.persistentDataPath` không chứa Unity object refs (`QA080`, `QA086`); xử lý save corrupt/item lạ an toàn | `M2DomainTests.QA080_QA086_*` + PlayMode `QA080_QA086_*` | `Logs/test_m2_editmode.xml`, `Logs/test_m2_playmode.xml` | `PASSED` |

---

## M3 — Farming Vertical Slice

| Task ID | Mục tiêu & Mô tả | Priority | Dependency | Đầu ra dự kiến (Files / Scenes / Prefabs) | Acceptance Criteria | Test / Verification | Evidence | Status |
|---|---|---|---|---|---|---|---|---|
| **M3.1** | Hệ thống `GameClock` (in-game day/hour, pause-aware) + Sleep/Bed point trong `Home Cove` để sang ngày mới & auto-save (`DEC-005`) | P0 | M1.7, M1.8, M2.6 | `Scripts/Time/GameClock.cs`, `GameClockConfig.cs`, `GameClockConfig.asset`, `Scripts/World/BedInteractable.cs`, `Prefabs/World/BedInteractable.prefab` | Thời gian chạy độc lập đồng hồ OS, dừng khi pause; tương tác Bed chuyển sang 06:00 ngày mới và trigger auto-save | `M3DomainTests.GameClock_*` + `M3IntegrationTests.QA031_to_QA036_*` | `Logs/test_m3_editmode.xml`, `Logs/test_m3_playmode.xml` | `PASSED` |
| **M3.2** | Tạo `CropDefinition` (Carrot 2d, Tomato 3d, Strawberry 4d) + `CropPlotState` + `GridCoordinateService` thống nhất tọa độ | P0 | M2.1 | `Scripts/Farming/CropDefinition.cs`, `CropDatabase.cs`, `CropPlotState.cs`, `Scripts/World/GridCoordinateService.cs`, `Data/Crops/*.asset`, `Data/CropDatabase.asset` | 3 loại cây có đủ sprite stages, `growthDays`, `seedItemId`, `harvestItemId` | `M3DomainTests.CropDatabase_*` + `DreamIslandValidator` | `Logs/test_m3_editmode.xml`, `Logs/batch_m3_validate.log` | `PASSED` |
| **M3.3** | `FarmingService` + `FarmPlot` presentation trên Grid: Till (`Empty -> Tilled`), Plant (`Tilled -> Planted`), Water (`isWateredToday`), Growth tick (`Growing -> Mature`), Harvest (`Mature -> Empty`) | P0 | M2.2, M2.4, M3.1, M3.2 | `Scripts/Farming/FarmingService.cs`, `FarmPlot.cs`, `FarmManager.cs`, `Prefabs/World/FarmPlot.prefab`, `FarmZone` (3x3) trong `Game.unity` | Không trồng trên tile không hợp lệ (`QA-030`); Plant trừ đúng 1 hạt (`QA-031`); chỉ lớn khi được tưới theo ngày (`QA-032`, `QA-033`); Harvest 1 lần duy nhất (`QA-034`, `QA-035`) | `M3DomainTests` (`QA030_QA031`, `QA032_QA033`, `QA034_QA035`) + `M3IntegrationTests` | `Logs/test_m3_editmode.xml` (25/25), `Logs/test_m3_playmode.xml` (13/13) | `PASSED` |
| **M3.4** | Farming Visuals, Tile highlight & UI Feedback (HUD Day/Time, chỉ báo đất đã tưới/chưa tưới, thông báo lỗi) + tích hợp Save/Load `GameClock` & `CropPlotState` | P0 | M2.6, M3.3 | `Scripts/UI/HudClockView.cs`, `TileHighlightView.cs`, `ToastFeedbackUI.cs`, `HudClock.prefab`, cập nhật `GameSaveData.cs` & `SaveService.cs` | State của tất cả ô đất, hạt đã gieo, trạng thái tưới và stage giữ nguyên 100% sau save/load (`QA-036`, `AC-022`) | `M3DomainTests.QA036_*` + `M3IntegrationTests` | `Logs/test_m3_editmode.xml`, `Logs/test_m3_playmode.xml`, `Logs/batch_m3_validate.log` | `PASSED` |

---

## M4 — Economy, Shop & Quest (Target: Gate B — AC-020..AC-026)

| Task ID | Mục tiêu & Mô tả | Priority | Dependency | Đầu ra dự kiến (Files / Scenes / Prefabs) | Acceptance Criteria | Test / Verification | Evidence | Status |
|---|---|---|---|---|---|---|---|---|
| **M4.1** | `EconomyService` (Gold wallet, không âm, `CurrencyChanged` event sau commit) & HUD Gold View | P0 | M2.2 | `Scripts/Economy/EconomyService.cs`, `Scripts/UI/HudGoldView.cs`, `Prefabs/UI/HudGold.prefab` | Khởi đầu `50 Gold` (`DEC-007`); không cho trừ âm; HUD tự cập nhật đúng | `M4DomainTests.QA044_EconomyService_*` + `DreamIslandValidator` | `Logs/test_m4_editmode.xml`, `Logs/batch_m4_validate.log` | `PASSED` |
| **M4.2** | `ShopCatalogDefinition` + Atomic Buy/Sell Use Cases + NPC/Quầy `ShopStand` + `ShopPanel` UI | P0 | M2.5, M4.1 | `Scripts/Economy/ShopCatalogDefinition.cs`, `ShopService.cs`, `Scripts/UI/ShopPanelUI.cs`, `ShopRowViewUI.cs`, `Scripts/World/ShopStand.cs`, `Data/ShopCatalog.asset`, `Prefabs/World/ShopStand.prefab`, `Prefabs/UI/ShopPanel.prefab` | Đủ Gold mới mua được; thiếu Gold hoặc đầy Inventory không mất Gold/item (`QA-040`, `QA-041`, `QA-043`); bán trừ đúng item & cộng đúng Gold (`QA-042`, `AC-023`) | `M4DomainTests.QA040_to_QA044_*` + `M4IntegrationTests.QA040_to_QA045_*` | `Logs/test_m4_editmode.xml` (30/30), `Logs/test_m4_playmode.xml` (15/15) | `PASSED` |
| **M4.3** | `QuestDefinition`, `QuestService`, `QuestSaveState` (chống duplicate event & chống nhận reward 2 lần) + `QuestJournalPanel` (`J`) & HUD Quest Hint | P0 | M2.2, M3.3, M4.2 | `Scripts/Quest/QuestDefinition.cs`, `QuestDatabase.cs`, `QuestService.cs`, `QuestSaveState.cs`, `Scripts/UI/QuestJournalUI.cs`, `QuestRowViewUI.cs`, `HudQuestHintView.cs`, UI prefabs | Nhận event gameplay cập nhật đúng 1 lần; reward chỉ cấp 1 lần; UI chỉ xem mục tiêu/nhấn claim qua `QuestService` (`QA-060`..`QA-062`) | `M4DomainTests.QA060_QA061_QA062_*` + `M4IntegrationTests.QA060_to_QA064_*` | `Logs/test_m4_editmode.xml`, `Logs/test_m4_playmode.xml` | `PASSED` |
| **M4.4** | Bộ **6 nhiệm vụ Tutorial & Progression** (`Q01` Thu gỗ/đá -> `Q02` Cuốc đất & gieo hạt -> `Q03` Tưới & thu hoạch -> `Q04` Bán nông sản & mua hạt -> `Q05` Trang trí đảo -> `Q06` Mở khóa Meadow Farm) + Save/Load Quests | P0 | M2.6, M4.3 | `Data/Quests/Quest_01..06.asset`, `Data/QuestDatabase.asset`, cập nhật `GameSaveData.cs` & `SaveService.cs` | Hoàn thành chuỗi nhiệm vụ từ đầu tới cuối không soft-lock (`QA-064`, `AC-025`); trạng thái quest tồn tại qua save/load (`QA-063`) | `M4DomainTests.QA063_QA064_*` + `M4IntegrationTests.QA060_to_QA064_*` | `Logs/test_m4_editmode.xml`, `Logs/test_m4_playmode.xml`, `Logs/batch_m4_validate.log` | `PASSED` |

---

## M5 — Decoration & Island Progression

| Task ID | Mục tiêu & Mô tả | Priority | Dependency | Đầu ra dự kiến (Files / Scenes / Prefabs) | Acceptance Criteria | Test / Verification | Evidence | Status |
|---|---|---|---|---|---|---|---|---|
| **M5.1** | `GridOccupancyService` & `PlacementValidator` (kiểm tra bounds, water/forbidden tiles, occupied cells, va chạm player/lối đi bắt buộc) | P0 | M3.2 | `Scripts/Building/GridOccupancyService.cs`, `PlacementValidator.cs`, `ScenePlacementEnvironment.cs` | Từ chối đặt lên ô đã chiếm, nước, ngoài bounds hoặc lên Player (`QA-051`, `QA-052`) | `M5DomainTests.QA051_QA052_*` + `DreamIslandValidator` | `Logs/test_m5_editmode.xml`, `Logs/batch_m5_validate.log` | `PASSED` |
| **M5.2** | `FurnitureDefinition` + **6 vật phẩm trang trí MVP** (Chair, Table, FlowerPot, GardenLamp, WoodenFence, StoneBench) đưa vào Shop | P0 | M4.2, M5.1 | `Scripts/Building/FurnitureDefinition.cs`, `FurnitureDatabase.cs`, `Data/Furniture/*.asset`, `Data/Items/furn_*.asset`, `Prefabs/World/Furniture/*.prefab`, cập nhật `ShopCatalog` | Có ít nhất 6 vật phẩm trang trí mua được ở Shop, có footprint và preview sprite rõ (`AC-024`) | `M5DomainTests.FurnitureDatabase_*` + `M5IntegrationTests.QA050_to_QA055_*` | `Logs/test_m5_editmode.xml`, `Logs/test_m5_playmode.xml`, `Logs/batch_m5_validate.log` | `PASSED` |
| **M5.3** | `PlacementController` (Preview ghost xanh/đỏ, Confirm `Left Click`, Rotate `R`, Cancel `Right Click`/`Esc`, Move/Remove hoàn trả item) | P0 | M2.2, M5.1, M5.2 | `Scripts/Building/PlacementService.cs`, `PlacementController.cs`, `PlacementGhostView.cs`, `PlacedFurniture.cs` | Ghost hiện đúng màu hợp lệ/không hợp lệ (`QA-050`); cancel không mất item (`QA-053`); đặt thành công trừ đúng 1 item (`QA-054`); remove hoàn trả item (`QA-055`) | `M5DomainTests.QA053_QA054_QA055_*` + `M5IntegrationTests.QA050_to_QA055_*` | `Logs/test_m5_editmode.xml` (34/34), `Logs/test_m5_playmode.xml` (17/17) | `PASSED` |
| **M5.4** | Tích hợp Save/Load `PlacedObjectState` + Xây dựng `AreaGate` (Cầu/Cổng khôi phục từ `Home Cove` sang `Meadow Farm`, yêu cầu Gold + Gỗ + Đá, lưu trạng thái mở khóa) | P0 | M2.6, M4.4, M5.3 | `Scripts/Building/PlacedObjectState.cs`, `Scripts/World/AreaGate.cs`, `Prefabs/World/BridgeGate.prefab`, khu `Meadow Farm` trong `Game.unity`, cập nhật `GameSaveData` & `SaveService` | Đồ trang trí & trạng thái mở khóa `Meadow Farm` tồn tại qua reload (`QA-056`); cổng hiển thị rõ yêu cầu mở khóa (`GDD §4`) | `M5DomainTests.QA056_*` + `M5IntegrationTests.QA056_QA064_*` | `Logs/test_m5_editmode.xml`, `Logs/test_m5_playmode.xml`, `Logs/batch_m5_validate.log` | `PASSED` |

---

## M7 — UI, Audio, Art & Polish (Target: Gate C — AC-030..AC-044)

*(Lưu ý: M7 được ưu tiên trước M6 Stretch theo `GDD §11` và `ROADMAP §8 & §12` để bảo toàn chất lượng MVP Core.)*

| Task ID | Mục tiêu & Mô tả | Priority | Dependency | Đầu ra dự kiến (Files / Scenes / Prefabs) | Acceptance Criteria | Test / Verification | Evidence | Status |
|---|---|---|---|---|---|---|---|---|
| **M7.1** | Tạo `MainMenu.unity` (Continue disabled khi chưa có save hợp lệ, New Game có xác nhận nếu đã có save, Settings, Credits, Exit) + `SceneFlowController` | P0 | M2.6, M5.4 | `Assets/_DreamIsland/Scenes/MainMenu.unity`, `Scripts/Core/SceneFlowController.cs`, `Scripts/UI/MainMenuUI.cs` | Continue tự động disable khi không có save (`QA-004`); New Game tạo state sạch vào `Game.unity` (`QA-002`, `QA-003`, `AC-010`) | PlayMode MainMenu tests (`QA-002`..`QA-004`) | `Logs/M7Verify/test_m7_playmode.xml` | `PASSED` |
| **M7.2** | Hoàn thiện bộ UI Panels (`HUD`, `MapPanel` phím `M`, `SettingsPanel`, `PausePanel`, `CreditsPanel`), Stack quản lý panel & `Esc` theo thứ tự trên cùng | P0 | M1.8, M2.5, M4.2, M4.3, M7.1 | `Scripts/UI/UIPanelManager.cs`, `MapPanelUI.cs`, `SettingsPanelUI.cs` | Mở/đóng mọi panel mượt, `Esc` đóng panel trên cùng trước khi mở Pause, không overlap/cắt chữ tiếng Việt tại `1920x1080` & `1280x720` (`QA-070`..`QA-076`, `AC-040`, `AC-041`) | PlayMode UI navigation + validator check | `Logs/M7Verify/test_m7_playmode.xml`, `Logs/M7Verify/m7_validate.log` | `PASSED` |
| **M7.3** | `AudioService` + Settings persistence (`Master`, `Music`, `SFX` volume, Resolution, Fullscreen) + Audio assets có bản quyền/tự tạo (BGM cozy, ambience sóng/chim, SFX bước/cuốc/tưới/thu hoạch/shop/UI) | P1 | M7.2 | `Scripts/Audio/AudioService.cs`, `AudioCatalog.asset`, `Audio/*`, cập nhật `ASSET_CREDITS.md` | Chỉnh volume/resolution có hiệu lực ngay và lưu qua phiên (`QA-077`, `AC-044`); 100% audio có ghi nguồn trong `ASSET_CREDITS.md` | PlayMode Settings test (`QA-077`) + `ASSET_CREDITS.md` audit | `Logs/M7Verify/test_m7_editmode.xml`, `Logs/M7Verify/test_m7_playmode.xml` | `PASSED` |
| **M7.4** | Thay thế 100% placeholder sprites trọng yếu bằng Cozy Pixel Art thống nhất (`32 PPU`, Top-Down, pastel palette) cho Player, Trees, Rocks, Tilemap, Crops, Furniture, Icons, UI | P0 | M0.5, M5.4 | `Art/*` spritesheets, `Tilemaps/*`, `Animations/*`, cập nhật `ASSET_CREDITS.md` | Không còn hình khối primitive placeholder cho nhân vật, cây, nhà, công cụ, vật phẩm chính (`AC-042`, `AC-043`) | EditMode Import Settings & Credits Validator | `Logs/M7Verify/test_m7_editmode.xml`, `ASSET_CREDITS.md` | `PASSED` |
| **M7.5** | Polish Animation/VFX (hạt nước tưới, lá/gỗ bay, chu kỳ sáng/chiều nhẹ bằng URP `Global Light 2D`) & Onboarding Tutorial (intro ngắn có nút Skip, hiện từng bước, xem lại được) | P1 | M7.2, M7.4 | `Scripts/UI/TutorialController.cs`, `Scripts/Time/DayNightLighting2D.cs`, VFX prefabs | Tutorial hướng dẫn đủ bước cơ bản, có Skip, không chặn tự do sau khi xong (`GDD §12`) | PlayMode tutorial, lighting & VFX flow | `Logs/M7Verify/test_m7_playmode.xml`, `Logs/M7Verify/m7_editmode.xml` | `PASSED` |

---

## M8 — Save/Load Hardening & QA (Target: Gate C Complete)

| Task ID | Mục tiêu & Mô tả | Priority | Dependency | Đầu ra dự kiến (Files / Scenes / Prefabs) | Acceptance Criteria | Test / Verification | Evidence | Status |
|---|---|---|---|---|---|---|---|---|
| **M8.1** | Atomic file write (ghi `.tmp` rồi replace file chính + tạo `.bak` backup trước overwrite/migrate) & xử lý missing/corrupt save an toàn | P0 | M2.6, M5.4 | Cập nhật `JsonSaveRepository.cs`, `SaveService.cs`, `SaveErrorDialogUI` | Corrupt JSON tự fallback sang `.bak` hoặc thông báo rõ cho người chơi không crash (`QA-083`, `QA-084`, `AC-032`) | EditMode corrupt/backup tests (`QA-083`, `QA-084`) | EditMode XML | `NOT_STARTED` |
| **M8.2** | Save Schema Migration (`v1 -> v2` test + unknown itemId recovery policy) | P0 | M8.1 | `Scripts/Save/Migrations/*.cs`, `SaveMigrator.cs` | Migrate dữ liệu mẫu v1 sang schema mới giữ nguyên gold/crops/quests/furniture; item ID lạ được dọn an toàn (`QA-085`, `AC-033`) | EditMode migration tests (`QA-085`) | EditMode XML | `NOT_STARTED` |
| **M8.3** | Full Automated Test Suite (EditMode + PlayMode) & Editor Validation Script trên mọi Scene/Prefab/SO | P0 | M7.5, M8.2 | `Tests/EditMode/*.cs`, `Tests/PlayMode/*.cs`, `Editor/ProjectValidationRunner.cs` | Toàn bộ EditMode + PlayMode tests chạy và `PASS`; 0 missing script/ref, 0 duplicate IDs (`AC-002`, `AC-003`) | Unity Test Runner + Validation tool | Test Runner XML logs | `NOT_STARTED` |
| **M8.4** | Long-session & Cross-session Persistence + Defect Triage (`QA_REPORT.md`) | P0 | M8.3 | `Documentation/QA_REPORT.md` | 0 lỗi P0/P1 mở; luồng smoke test end-to-end pass; thoát Editor/PlayMode vào lại load đúng (`AC-030`, `AC-031`) | Manual/automated cross-session QA | `QA_REPORT.md` + logs | `NOT_STARTED` |

---

## M9 — Build & Release Candidate (Target: Gate D — AC-050..AC-055)

| Task ID | Mục tiêu & Mô tả | Priority | Dependency | Đầu ra dự kiến (Files / Scenes / Prefabs) | Acceptance Criteria | Test / Verification | Evidence | Status |
|---|---|---|---|---|---|---|---|---|
| **M9.1** | Cấu hình Build Settings (`MainMenu.unity`, `Game.unity`), Product Name `DREAM ISLAND`, Company Name, App Icon, Build Script | P0 | M8.4 | `ProjectSettings.asset`, `EditorBuildSettings.asset`, `Editor/BuildPipelineTool.cs` | Clean Windows x64 Mono build thành công với 0 error (`AC-050`, `QA-090`) | Batchmode/Editor Build | Build log | `NOT_STARTED` |
| **M9.2** | Launch & Smoke Test Windows Build ngoài Unity Editor + kiểm tra `persistentDataPath` save/load qua 2 lần chạy `.exe` riêng biệt | P0 | M9.1 | `Builds/Windows/DREAM ISLAND.exe`, `Player.log` (Win64 AppData), test evidence | Khởi chạy `.exe` ngoài Editor (`AC-051`); pass smoke test thu thập/trồng/mua-bán/trang trí/quest (`AC-052`); thoát hẳn `.exe` mở lại load đúng state (`AC-053`); không phụ thuộc path máy dev (`AC-054`) | Run `.exe` thực tế + inspect `Player.log` & save JSON | `Player.log` excerpt, screenshots, save path check | `NOT_STARTED` |
| **M9.3** | Release Notes, Known Issues, `CHANGELOG.md` & `ACCEPTANCE_REPORT.md` | P0 | M9.2 | `Documentation/CHANGELOG.md`, `Documentation/RELEASE_NOTES.md`, `Documentation/ACCEPTANCE_REPORT.md` | Toàn bộ `AC-001`..`AC-055` được chấm trung thực kèm evidence paths (`AC-055`) | Cross-check toàn bộ Acceptance Criteria | `ACCEPTANCE_REPORT.md` | `NOT_STARTED` |

---

## M6 — MVP Stretch / Post-MVP Content (Chỉ thực hiện sau khi Core MVP ổn định hoặc sau Gate C)

| Task ID | Mục tiêu & Mô tả | Priority | Dependency | Đầu ra dự kiến | Acceptance Criteria | Test / Verification | Status |
|---|---|---|---|---|---|---|---|
| **M6.1** | Fishing Core Loop (Fishing spot, Timing-bar mini-game đơn giản, 5 loại cá có trọng số & seed test được) | P3 | M4.2, M7.2 | `Scripts/Fishing/*.cs`, `Scripts/World/FishingSpot.cs`, `Data/Fish/*.asset`, `FishingMiniGameUI`, `Prefabs/World/FishingSpot.prefab` | Bắt được cá theo bảng xác suất có seed test được; cộng đúng vào Inventory; không soft-lock | `M6DomainTests.FishingService_*`, `M6IntegrationTests.FishingSpot_*` (`Logs/M6Verify/`) | `PASSED` |
| **M6.2** | Crafting Station (`RecipeDefinition`, 5–8 công thức, kiểm tra atomic nguyên liệu) | P3 | M5.2, M6.1 | `Scripts/Crafting/*.cs`, `Scripts/World/CraftingStation.cs`, `Data/Recipes/*.asset`, `CraftingPanelUI`, `RecipeRowViewUI` | Không trừ nguyên liệu nếu thiếu hoặc inventory đầy; chế tạo đúng output | `M6DomainTests.CraftingService_*`, `M6IntegrationTests.CraftingStation_*` (`Logs/M6Verify/`) | `PASSED` |
| **M6.3** | Animals (Gà & Thỏ: cho ăn, tương tác, thu sản phẩm, di chuyển giới hạn vùng không kẹt, save state) | P3 | M5.4 | `Scripts/Animals/*.cs`, `Data/Animals/*.asset`, `Prefabs/Animals/*`, cập nhật `GameSaveData` & `SaveService` | Chăm sóc sinh sản phẩm 1 lần/ngày, lưu trạng thái qua save/load | `M6DomainTests.AnimalService_*`, `M6IntegrationTests.Animals_*` (`Logs/M6Verify/`) | `PASSED` |
| **M6.4** | Mở rộng nội dung (Sunflower & Pumpkin đủ 5 cây, 10 đồ trang trí trong khoảng 8–12, bổ sung Quest lên 9 trong khoảng 8–10) | P3 | M5.4, M6.2 | `Data/Crops/*`, `Data/Furniture/*`, `Data/Quests/*`, `Data/ShopCatalog.asset`, `Editor/M6SceneAndAssetBuilder.cs` | Đạt số lượng mở rộng trong GDD mà không gây regression cho M1–M5 & M7 | `M6DomainTests.M6ContentExpansion_*`, Full EditMode `44/44` & PlayMode `26/26` | `PASSED` |
