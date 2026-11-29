# DREAM ISLAND — CHANGELOG

Ghi nhận các thay đổi theo từng milestone và quyết định kiểm thử.

---

## [0.1.0-m0] - 2026-11-26
### Added
- Đồng bộ 7 tài liệu đặc tả chính thức vào `Documentation/`.
- Tạo `Documentation/PROJECT_AUDIT.md`, `Documentation/DECISIONS_LOG.md`, `Documentation/TASKS.md`.
- Tạo `.gitignore` chuẩn Unity 6, `Documentation/ART_BIBLE.md`, `Documentation/ASSET_CREDITS.md`, `Documentation/CHANGELOG.md`.

---

## [0.2.0-m1] - 2026-11-26 — Milestone 1: Foundation & Playable Movement (Gate A)
### Added
- Cấu trúc thư mục `Assets/_DreamIsland/` với 4 Assembly Definitions (`Runtime`, `Editor`, `Tests.EditMode`, `Tests.PlayMode`).
- Cấu hình Unity 2D top-down trong `DreamIslandProjectSetup.cs`: Physics2D gravity `(0,0)`, Sorting Layers (`Default`..`WorldUI`), User Layers (`Player`, `Obstacles`, `Interactable`, `GroundTile`, `PlacementBlocking`), URP `Renderer2D` CustomAxis `(0,1,0)`, `Inter-Regular SDF` & `Inter-SemiBold SDF` TMP font assets đầy đủ dấu tiếng Việt.
- Prototype 32 PPU Point-filtered cozy pixel art (`spr_char_player_prototype`, `spr_tile_island_prototype`, Cottage, Tree, Signpost, UI 9-slice panel) và 11 Tile assets.
- `DreamIslandInput.inputactions` (Action Maps `Player` & `UI`), `GameStateService`, `GameBootstrapper`, `IslandBounds2D`, `CameraBoundsCalculator`, `CameraFollow2D`.
- Nhân vật `Player.prefab` với `PlayerInputController`, `PlayerMotor2D` (8 hướng chuẩn hóa, khóa velocity tức thì khi pause), `PlayerAnimator`, Animator Blend Trees (`Idle`/`Walk` 4 hướng).
- Hệ thống Interaction (`IInteractable`, `InteractionTargetSelector`, `PlayerInteractor`, `SignpostInteractable`), `Signpost.prefab`, `InteractionPromptUI`, `MessageBannerUI`, `PausePanelUI` (`Esc`).
- Scene `Assets/_DreamIsland/Scenes/Game.unity` (Home Cove Tilemaps `Water`/`Ground`/`GroundDetail`/`Obstacles`, `Global Light 2D`, props, `Main Camera`, `HUDCanvas`, `EventSystem`).
- Automated verification: `DreamIslandValidator` (kiểm tra settings, prefabs, scene, non-empty `CompositeCollider2D` trên `Water` & `Obstacles`), `M1FoundationTests` (6 EditMode tests), `M1DomainTests` (7 EditMode tests), `M1IntegrationTests` (6 PlayMode tests).

### Fixed
- Bổ sung đồng bộ `PlayerMotor2D` theo `GameStateService.StateChanged` để xóa velocity ngay khi pause (`Time.timeScale = 0f`).
- Sửa `M1SceneAndPrefabBuilder` chuyển `CompositeCollider2D.geometryType` sang `Polygons` và gọi `RefreshAllTiles()`/`ProcessTilemapChanges()`/`GenerateGeometry()` trước khi lưu `Game.unity` trong batchmode (trước đó lưu `m_ColliderPaths` rỗng).

---

## [0.3.0-m2] - 2026-11-26 — Milestone 2: Items, Gathering, Inventory & Save Foundation
### Added
- Data & Catalog (`Scripts/Inventory/`): `ItemCategory`, `ToolType`, `ItemDefinition`, `IItemCatalog`, `InMemoryItemCatalog`, `ItemDatabase` cùng 12 ScriptableObject item assets (`tool_axe`, `tool_pickaxe`, `tool_hoe`, `tool_watering_can`, `res_wood`, `res_stone`, 3 loại `seed_*`, 3 loại `crop_*`).
- Domain `InventoryService` & `InventorySlotState`: 24 ô (6 Hotbar + 18 Backpack), giới hạn `maxStack`, `CanAddExact` / `TryAddExact`, `RemoveItem` atomic không âm, `SwapOrMergeSlots`.
- Gathering & Tools: `IToolTarget`, `ResourceNode` (chặt cây lấy Gỗ, đập đá lấy Đá, durability, hit punch, chống double-reward, bảo vệ node khi inventory đầy, respawn), `WorldTargetQuery` dùng chung giữa `PlayerInteractor` & `PlayerToolController`.
- UI M2 (`Scripts/UI/`): `SlotViewUI`, `HotbarUI` (1–6 + lăn chuột + nút mở túi), `InventoryPanelUI` (`I` bật/tắt, đổi/gộp ô, chi tiết vật phẩm, `Esc` đóng trước Pause), `ToastFeedbackUI`, nút `Lưu game` & `Tải lại` trên `PausePanelUI`.
- Save Core (`Scripts/Save/`): `GameSaveData` (`schemaVersion = 1`), `ISaveRepository`, `JsonSaveRepository` (ghi `.tmp` + backup `.bak`), `SaveService` (lưu/tải vị trí Player, hotbar, inventory, bỏ qua item ID lạ an toàn).
- Art & Automation: sprite sheet icon 32 PPU (`spr_items_m2_sheet.png`), stump/rock/rubble/slot/bag sprites, `M2SceneAndAssetBuilder.cs`, mở rộng `DreamIslandValidator.cs`, `M2DomainTests.cs` (6 EditMode tests) & `M2IntegrationTests.cs` (5 PlayMode tests).

### Fixed
- Chuyển kiểm tra `EventSystem.current.IsPointerOverGameObject()` từ callback `InputAction.performed` sang `PlayerToolController.Update()` để hết cảnh báo frame-lag của Unity Input System.

---

## [0.4.0-m3] - 2026-11-26 — Milestone 3: Farming Vertical Slice
### Added
- Time & Sleep (`Scripts/Time/` & `Scripts/World/`): `GameClockConfig` (`06:00–24:00`, `180s/day`), `GameClock` (tạm dừng theo `GameStateService`), `BedInteractable` & `Prefabs/World/BedInteractable.prefab` (nghỉ ngơi sang 06:00 ngày mới, tick nông trại, respawn `ResourceNode` cạn, tự động lưu).
- Crops & Coordinate Grid (`Scripts/Farming/` & `Scripts/World/`): `GridCoordinateService`, `CropDefinition`, `CropDatabase` (`ICropCatalog` / `InMemoryCropCatalog`), `CropPlotState` (`Empty -> Tilled -> Planted -> Growing -> Mature`), cùng 3 `CropDefinition` assets (`crop_carrot` 2d, `crop_tomato` 3d, `crop_strawberry` 4d) và `CropDatabase.asset`.
- Farming Core & Scene Integration: `FarmingService`, `FarmPlot` (`IToolTarget` & `IInteractable`), `FarmManager`, `Prefabs/World/FarmPlot.prefab`, khu vườn 3x3 `FarmZone` (ô `(1,0)..(3,2)`) và `BedInteractable` tại `(1.55, 3.20)` trong `Game.unity`, cùng bảo vệ túi đầy & chống thu hoạch đúp (`QA-030`..`QA-035`).
- Visuals, UI Feedback & Persistence: `HudClockView` (`Prefabs/UI/HudClock.prefab`), `TileHighlightView` (`WorldUI` layer), sprite sheets 32 PPU (`spr_farm_soil_sheet.png`, `spr_crops_sheet.png`, `spr_world_bed_prototype.png`, `spr_world_tile_highlight.png`), cập nhật `ToastFeedbackUI`, `PlayerToolController`, `GameSaveData`, `SaveService`, và `GameBootstrapper`.
- Tooling & Tests: `M3SceneAndAssetBuilder.cs`, mở rộng `DreamIslandProjectSetup.cs` & `DreamIslandValidator.cs`, `M3DomainTests.cs` (6 EditMode tests) & `M3IntegrationTests.cs` (2 PlayMode tests).

### Verified
- `DreamIslandValidator`: Pass (0 errors).
- EditMode Tests: `25/25` Passed (M1 + M2 + M3).
- PlayMode Tests: `13/13` Passed (M1 + M2 + M3), `0` compiler warnings.

---

## [0.5.0-m4] - 2026-11-26 — Milestone 4: Economy, Shop & Quest
### Added
- Economy & Shop (`Scripts/Economy/` & `Scripts/World/`): `EconomyService` (khởi đầu `50 Gold`, chống số dư âm, emit `CurrencyChanged` sau commit), `ShopCatalogDefinition` (`IShopCatalog` / `InMemoryShopCatalog`), `ShopService` (giao dịch Mua/Bán atomic kiểm tra đủ Gold/Stock/Inventory trước khi commit, bảo vệ item `IsSellable = false`), `ShopCatalog.asset`, `ShopStand` (`IInteractable`) & `Prefabs/World/ShopStand.prefab` đặt tại `(-1.8, 1.8)` trong `Game.unity`.
- Quest System (`Scripts/Quest/`): `QuestDefinition`, `QuestDatabase` (`IQuestCatalog` / `InMemoryQuestCatalog`), `QuestRuntimeState`, `QuestService` (chống duplicate `eventId`, chống claim reward 2 lần, kiểm tra đầy túi khi nhận thưởng item, tự mở khóa quest kế tiếp), cùng 6 ScriptableObject `Quest_01..06.asset` (`Q01` Thu gỗ/đá -> `Q02` Cuốc đất/gieo hạt -> `Q03` Tưới/thu hoạch -> `Q04` Giao thương Cửa hàng -> `Q05` Trang trí đảo -> `Q06` Mở rộng Meadow Farm) và `QuestDatabase.asset`.
- UI & Event Wiring (`Scripts/UI/` & `Scripts/Core/`): `HudGoldView` (`Prefabs/UI/HudGold.prefab`), `HudQuestHintView` (`Prefabs/UI/HudQuestHint.prefab`), `ShopRowViewUI` + `ShopPanelUI` (`Prefabs/UI/ShopPanel.prefab` với `ScrollRect` 12 dòng mua / 24 slot bán), `QuestRowViewUI` + `QuestJournalUI` (`Prefabs/UI/QuestJournalPanel.prefab`, phím `J`), mở rộng `ResourceNode.DepletionSequence`, `FarmingService` (`PlotTilled`/`SeedPlanted`/`PlotWatered`), `ToastFeedbackUI`, `GameBootstrapper` (đồng bộ modal & thứ tự `Esc`).
- Save/Load & Art: mở rộng `GameSaveData` & `SaveService` lưu/tải Gold (`hasGold` giữ tương thích save M2/M3), trạng thái/tiến độ 6 quest và `processedQuestEventIds`; thêm 3 sprite 32 PPU (`spr_world_shop_stand_prototype.png`, `spr_ui_gold_coin.png`, `spr_ui_quest_icon.png`) vào `DreamIslandProjectSetup.cs` & `ASSET_CREDITS.md`.
- Tooling & Tests: `M4SceneAndAssetBuilder.cs`, mở rộng `DreamIslandValidator.cs`, `M4DomainTests.cs` (5 EditMode tests) & `M4IntegrationTests.cs` (2 PlayMode tests).

### Verified
- `DreamIslandValidator`: Pass (0 errors).
- EditMode Tests: `30/30` Passed (M1 + M2 + M3 + M4).
- PlayMode Tests: `15/15` Passed (M1 + M2 + M3 + M4), `0` compiler warnings.

---

## [0.6.0-m5] - 2026-11-27 — Milestone 5: Decoration & Island Progression (Gate B Complete)
### Added
- Grid & Placement Domain (`Scripts/Building/`): `PlacedObjectState` (`ComputeOccupiedCells`, hỗ trợ multi-cell & xoay `0..3`), `GridOccupancyService`, `PlacementValidator` (`IPlacementEnvironment` + `InMemoryPlacementEnvironment` + `ScenePlacementEnvironment`), `PlacementService` (Place atomic, Move với rollback, Remove hoàn trả 100% và bảo vệ đầy túi `QA-050..055`), `FurnitureDefinition`, `FurnitureDatabase`.
- 6 MVP Furniture Items & Shop Integration: `furn_chair` (1x1, 15G), `furn_table` (1x1, 25G), `furn_flower_pot` (1x1, 20G), `furn_garden_lamp` (1x1, 30G), `furn_wooden_fence` (1x1, 15G), `furn_stone_bench` (2x1 có thể xoay `R` -> 1x2, 45G) với sprite 32 PPU (`Art/Furniture/spr_furn_*.png`), world prefabs (`Prefabs/World/Furniture/*.prefab`), đăng ký trong `ItemDatabase.asset` & `ShopCatalog.asset`.
- Placement Presentation & World Progression: `PlacementGhostView` (tint xanh/đỏ trên layer `WorldUI`), `PlacementController` (`Left Click` đặt, `R` xoay, `Right Click`/`Esc` hủy giữ nguyên item, kết nối `PlayerToolController` & `ToastFeedbackUI`), `PlacedFurniture` (`[E]` thu hồi hoàn trả), cùng `AreaGate` (`Prefabs/World/BridgeGate.prefab`, `30G + 2 Gỗ + 2 Đá`) nối `Home Cove` sang khu `Meadow Farm` mở rộng phía Đông trong `Game.unity` (sprite cầu gãy/khôi phục `spr_world_bridge_*.png`).
- Quest & Save/Load Wiring: `GameBootstrapper` kết nối `PlacementService.ObjectPlaced -> Q05` và `AreaGate.AreaUnlocked -> Q06` (hoàn tất đủ chuỗi 6 nhiệm vụ M1–M5), mở rộng `GameSaveData` & `SaveService` lưu/tải `placedObjects` và `unlockedAreaIds` (`QA-056`).
- Tooling & Tests: `M5SceneAndAssetBuilder.cs`, mở rộng `DreamIslandProjectSetup.cs`, `DreamIslandValidator.cs`, `ASSET_CREDITS.md`, `M5DomainTests.cs` (4 EditMode tests) & `M5IntegrationTests.cs` (2 PlayMode tests).

### Verified (Gate B — AC-020..AC-026 Covered)
- `DreamIslandValidator`: Pass (0 errors).
- EditMode Tests: `34/34` Passed (M1 + M2 + M3 + M4 + M5).
- PlayMode Tests: `17/17` Passed (M1 + M2 + M3 + M4 + M5), `0` compiler warnings.

---

## [0.7.0-m7] - 2026-11-27 — Milestone 7: UI, Audio, Art & Polish (Gate C Baseline)
### Added
- Scene Flow & Main Menu (`M7.1`): `SceneFlowController` (`NewGame` / `Continue` / `LoadMainMenu`), `MainMenuUI`, `Assets/_DreamIsland/Scenes/MainMenu.unity` (BuildIndex 0, `Game.unity` BuildIndex 1), vô hiệu hóa `Tiếp tục` khi chưa có save và xác nhận ghi đè khi chọn `Chơi mới` lúc đã có dữ liệu lưu (`QA-002..004`).
- UI Stack & Panels (`M7.2`): `IManagedPanel`, `UIPanelManager` (ngăn panel chồng chéo, `Esc` đóng overlay trên cùng trước Pause), `MapPanelUI` (`M`, trạng thái `Home Cove`/`Meadow Farm` và vị trí Player live), `SettingsPanelUI`, `CreditsPanelUI`, mở rộng `PausePanelUI` (`Cài đặt`, `Xem hướng dẫn`, `Về Menu chính`).
- Settings & Audio (`M7.3`): `SettingsService` (JSON `dream_island_settings.json`, Master/Music/SFX, 3 độ phân giải, Fullscreen), `AudioCatalogDefinition`, `AudioService` (3 kênh BGM/Ambience/SFX), sinh 9 tệp `.wav` cozy và ghi nguồn `ACTIVE_FINAL` tại `ASSET_CREDITS.md` (`QA-077`, `AC-044`).
- Cozy Pixel Art Upgrade (`M7.4`): nâng cấp toàn bộ sprite trọng yếu (`Player`, `Tilemap`, `Cottage`, `Tree`, `Signpost`) giữ nguyên 32 PPU & Point filter, cập nhật 100% trạng thái `ACTIVE_FINAL` tại `ASSET_CREDITS.md` (`AC-042`, `AC-043`).
- Lighting, VFX & Onboarding (`M7.5`): `DayNightLighting2D` (đổi tint/intensity `Global Light 2D` theo chu kỳ `06:00–24:00`), `WorldVfxController` (hạt particle trên `OverheadVFX`), `TutorialController` (5 bước non-blocking góc dưới-phải có nút `Tiếp theo`, `Bỏ qua`, xem lại từ Pause và lưu `tutorialDismissed`).
- Builder, Validator & Tests: `M7SceneAndAssetBuilder.cs`, mở rộng `DreamIslandValidator.cs`, `M7DomainTests.cs` (6 EditMode tests) & `M7IntegrationTests.cs` (5 PlayMode tests).

### Verified
- `M7SceneAndAssetBuilder`: Exit `0`, `DreamIslandValidator`: Pass (`0` errors).
- EditMode Tests: `40/40` Passed (`M1–M5 + M7`).
- PlayMode Tests: `22/22` Passed (`M1–M5 + M7`), `0` compiler warnings.

---

## [0.8.0-m6] - 2026-11-27 — Milestone 6: Fishing, Crafting, Animals & Content Expansion
### Added
- Fishing Loop (`M6.1`): `FishDefinition`, `FishDatabase` (`IFishCatalog` / `InMemoryFishCatalog`, 5 loài cá `fish_blue`, `fish_clownfish`, `fish_gold`, `fish_jellyfish`, `fish_rainbow`), `FishingService` (bảng xác suất trọng số có seed test deterministic & kiểm tra đầy túi atomic), `FishingSpot` (`[E]` & `ToolType.FishingRod`) đặt tại cầu tàu `Home Cove` và bờ `Meadow Farm`, `FishingMiniGameUI` (`Space`/Nút Giật cần, `Esc` hủy an toàn), `tool_fishing_rod` mua tại Shop hoặc chế tạo.
- Crafting Station (`M6.2`): `RecipeDefinition`, `CraftingDatabase` (`ICraftingCatalog` với 7 công thức `recipe_fishing_rod`, `recipe_animal_feed`, `recipe_chair`, `recipe_wood_crate`, `recipe_flower_pot`, `recipe_fish_skewer`, `recipe_veggie_salad`), `CraftingService` (mô phỏng trừ nguyên liệu + kiểm tra chỗ trống sau khi trừ hoàn toàn atomic), `CraftingStation` (`(-6.5, 1.5)`), `RecipeRowViewUI` & `CraftingPanelUI`.
- Animals (`M6.3`): `AnimalDefinition` (`Chicken`, `Rabbit`), `AnimalDatabase`, `AnimalService` (vuốt ve, cho ăn `res_animal_feed` sinh sản phẩm `prod_egg` / `prod_wool_tuft` 1 lần/ngày, reset qua `AdvanceDay()` khi ngủ), `AnimalController` (di chuyển giới hạn vùng & tránh collider `Obstacles`/`WorldBounds`/`Player`, animation 4 khung), tích hợp `AnimalSaveData` vào `GameSaveData` & `SaveService`.
- Content Expansion & Assets (`M6.4`): mở rộng `CropDatabase` lên **5 cây trồng** (thêm `crop_sunflower` 4d & `crop_pumpkin` 6d), `FurnitureDatabase` lên **10 đồ trang trí** (thêm `furn_mailbox`, `furn_stone_well`, `furn_wood_crate`, `furn_scarecrow`), `QuestDatabase` lên **9 nhiệm vụ** (thêm `q07_first_catch`, `q08_island_crafter`, `q09_cozy_caretaker` với `CatchFish`/`CraftItem`/`CareAnimal`), nâng cấp `ShopPanel` (`20` buy rows) & `QuestJournalPanel` (`ScrollRect` `10` rows), bổ sung pixel art 32 PPU & 2 SFX (`sfx_fish_splash.wav`, `sfx_craft_complete.wav`) ghi nhận `ACTIVE_FINAL` tại `ASSET_CREDITS.md`.
- Builder, Validator & Tests: `M6SceneAndAssetBuilder.cs`, mở rộng `DreamIslandProjectSetup.cs`, `DreamIslandValidator.cs`, `ToastFeedbackUI.cs`, `WorldVfxController.cs`, `GameBootstrapper.cs`, `M6DomainTests.cs` (4 EditMode tests) & `M6IntegrationTests.cs` (4 PlayMode tests).

### Verified
- `M6SceneAndAssetBuilder`: Exit `0`, `DreamIslandValidator`: Pass (`0` errors).
- EditMode Tests: `44/44` Passed (`M1–M5 + M7 + M6`).
- PlayMode Tests: `26/26` Passed (`M1–M5 + M7 + M6`), `0` compiler warnings.

---

## [0.9.0-cozy] - 2026-11-29 — Cozy Living Island (Hướng 1) & UI Scroll Fix
### Added
- **Dân đảo, Hội thoại & Tình cảm (`DreamIsland.Social`):** `NpcDefinition`, `NpcDatabase` (2 dân đảo `Bác Ba` & `Bé Mây`), `NpcService` (nói chuyện hàng ngày `+10 ♥`, tặng quà `+25 ♥` / quà yêu thích `+40 ♥`, tối đa `500 ♥` = 5 tim), `IslandNpcController` (đi dạo giới hạn vùng, tránh collider), `NpcDialoguePanelUI`.
- **Hòm thư trước nhà (`MailboxService`):** `HomeMailbox.prefab` (`(-1.15, 3.15)`), `MailboxPanelUI`, thư chào mừng Ngày 1 & thư mốc tiến trình (Ngày 2, mở cầu Meadow Farm, đạt `>= 100 ♥`) kèm cơ chế chống nhận trùng quà đính kèm.
- **Thời tiết & Tưới tự động (`WeatherService`):** Ngày 1–2 cố định `Nắng đẹp` (`Sunny`), từ Ngày 3 trở đi có xác suất `Mưa nhẹ` (`Rainy`), tự tưới đất qua `FarmingService.WaterAllTilledPlots()`, huy hiệu `HudWeatherView`.
- **Năng lượng mềm, Ăn món & Ghế nghỉ (`EnergyService`):** `EnergyService` (`100/100 NL`, không bao giờ khóa thao tác khi về 0), `HudEnergyView`, `Chuột phải` ăn món `ItemCategory.Food` (`+35`/`+50 NL`) hoặc nghỉ bên `furn_chair`/`furn_stone_bench` (`+15 NL`) giữ nguyên `[E]` thu hồi.
- **Không khí ban đêm & Âm thanh:** `GardenLampLightController` bật `Light2D` ấm cho `Furniture_GardenLamp` từ `17:30`, `CozyAtmosphereController` (hạt mưa, đom đóm buổi tối `>= 18:30`, SFX bước chân `sfx_footstep.wav`, chuông `sfx_npc_chime.wav`).
- **Save/Load, Validator & Tests:** Mở rộng `GameSaveData` & `SaveService` lưu Weather, Energy, NpcSaveData, Mail read/claimed; `CozyLivingBuilder.cs`, mở rộng `DreamIslandValidator.cs`, `CozyLivingDomainTests.cs` (4 EditMode) & `CozyLivingIntegrationTests.cs` (4 PlayMode).

### Fixed
- Sửa lỗi `ScrollRect` `Content` thiếu `anchoredPosition = Vector2.zero; sizeDelta = Vector2.zero` trong `M6SceneAndAssetBuilder.cs` khiến icon bị ẩn bên trái và nút `Chế tạo` / `Nhận thưởng` bị cắt mép phải.
- Điều chỉnh vị trí tuần tra của `Bác Ba` (`-3.6, 0.55`) & độ ưu tiên để không che tương tác `ShopStand` tại `(-1.8, 1.8)`.

### Verified
- `CozyLivingBuilder` + `DreamIslandValidator`: Pass (`0` errors).
- EditMode Tests: `48/48` Passed (`M1–M7 + M6 + CozyLiving`).
- PlayMode Tests: `30/30` Passed (`M1–M7 + M6 + CozyLiving`).

---

## [1.0.0-m8-m9-expansion] - 2026-11-29 — M8 Save Hardening, Meadow Farm Expansion, Action Polish & M9 Release Build
### Added
- **M8 Save/Load Hardening & Schema Migration:**
  - `SaveMigrator.cs`: nâng cấp/chuẩn hóa dữ liệu cũ (`schemaVersion = 0` và `UpgradeV1ToV2`), lọc item ID không hợp lệ, kiểm tra biên giá trị.
  - `JsonSaveRepository.cs`: tự động fallback sang file `.bak` khi file lưu chính bị hỏng hoặc thiếu, đồng thời `MainMenuUI` chặn vào màn hình lỗi và hiển thị rõ lý do khi cả bản chính lẫn `.bak` đều hỏng.
  - `M8DomainTests.cs` (`3` EditMode tests) & `M8IntegrationTests.cs` (`1` PlayMode cross-session Continue + `.bak` test).
- **Mở rộng đảo Meadow Farm & Polish gameplay:**
  - Thêm `6` ô đất trồng mở rộng (`FarmPlot_Meadow_17_-2..19_-1`, tổng `15` ô), `TreeNode_Meadow_01`, `RockNode_Meadow_01`, gà `chicken_meadow_1` và biển `MeadowInfoSign` (`Signpost_Meadow`) bên Meadow Farm.
  - `PlayerActionVisualController.cs`: hiển thị vung sprite công cụ theo hướng mặt nhân vật khi sử dụng Rìu/Cuốc/Bình tưới/Cần câu + biểu tượng trái tim khi nghỉ bên ghế/băng đá.
  - Cập nhật `MapPanel` (`MapWindow` + chú giải 2 đảo) & văn bản `TutorialController` (5 bước).
- **M9 Build Pipeline & Release Docs:**
  - `BuildPipelineTool.cs` (`Tools/DreamIsland/Build/Build Windows x64 Release (M9)`), build độc lập `Builds/Windows/DREAM ISLAND.exe` (`107.2 MB`, `0` errors).
  - Bổ sung `Documentation/RELEASE_NOTES.md`, `Documentation/QA_REPORT.md`, `Documentation/ACCEPTANCE_REPORT.md`.

### Verified
- `DreamIslandValidator`: Pass (`0` errors).
- EditMode Tests: `51/51` Passed (`M1–M8 + M6 + CozyLiving`).
- PlayMode Tests: `32/32` Passed (`M1–M8 + M6 + CozyLiving`).
- `Builds/Windows/DREAM ISLAND.exe`: Biên dịch thành công (`errors = 0`, `warnings = 2`) và khởi chạy kiểm chứng ngoài Editor (`ALIVE_AT_4S=True`, `ALIVE_AT_5S=True`).

---

## [1.0.1-minimap] - 2026-11-29 — Live HUD MiniMap & Clickable Full-Map Icon
### Added
- **Live Top-Right `HudMiniMap` (`Assets/_DreamIsland/Prefabs/UI/HudMiniMap.prefab`):**
  - Đặt gọn ngay dưới `HudQuestHint` ở góc trên-phải màn hình (`212x128` tại `(-18, -110)`), hiển thị đảo thu nhỏ (`Home Cove`, `BridgeIndicator`, `Meadow Farm`), trạng thái mở khóa cầu, pin thời gian thực cho Người chơi + `Bác Ba` + `Bé Mây`, icon bản đồ pixel-art `Assets/_DreamIsland/Art/UI/spr_ui_map_icon.png` (`32x32`), và nhãn khu vực kèm gợi ý `[M]`.
  - Nhấn chuột vào bất kỳ vùng nào trên `HudMiniMap` (hoặc nhấn phím `M`) để mở/đóng `MapPanel` toàn màn hình thông qua `GameBootstrapper` (`m_HudMiniMapView`).
- **Tích hợp Pipeline & Kiểm thử tự động:**
  - Cập nhật `DreamIslandProjectSetup.cs` (`ConfigureSingleSprite`), `CozyLivingBuilder.cs` (`BuildHudMiniMapPrefab`), `GameBootstrapper.cs`, `DreamIslandValidator.cs`, `Game.unity`, và `Documentation/ASSET_CREDITS.md`.
  - Thêm PlayMode test `HudMiniMap_TracksPlayerPin_AndOpensFullMapOnButtonClickOrShortcut` trong `CozyLivingIntegrationTests.cs`.

### Verified
- `DreamIslandValidator`: Pass (`0` errors).
- EditMode Tests: `51/51` Passed (`0` failed, `0` skipped, `1.71s`).
- PlayMode Tests: `33/33` Passed (`0` failed, `0` skipped, `27.05s`, bao gồm test `HudMiniMap`).
- `Builds/Windows/DREAM ISLAND.exe`: Build Windows x64 (`107.2 MB`, `errors = 0`, `warnings = 0`) và smoke check khởi chạy độc lập ngoài Editor (`ALIVE_AT_4S=True`).
