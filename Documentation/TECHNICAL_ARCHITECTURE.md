# DREAM ISLAND — TECHNICAL ARCHITECTURE

**Mục tiêu:** kiến trúc thực dụng cho Unity 2D, tránh over-engineering nhưng đủ modular để mở rộng.

---

## 1. Architecture Principles

- Modular monolith trong một Unity project.
- Tách domain gameplay, presentation, infrastructure và data.
- Dữ liệu cấu hình tách khỏi logic bằng ScriptableObject.
- Runtime state không lưu trực tiếp vào asset cấu hình.
- Giao tiếp qua interface/event khi cần; tránh event bus toàn cục không kiểm soát.
- Scene/Prefab wiring phải rõ ràng, validate được.
- Ưu tiên giải pháp Unity native trước khi thêm framework.

## 2. Unity Project Audit

Trước khi triển khai, xác minh:
- Unity version từ `ProjectSettings/ProjectVersion.txt`.
- Packages từ `Packages/manifest.json`.
- Render pipeline hiện tại.
- Input System package và Active Input Handling.
- Sorting Layers, Tags, Physics 2D layers.
- Scene list và Build Profiles/Build Settings.
- Git status và asset ownership.

Không tự nâng version. Nếu cần package, xác nhận compatibility trước khi cài.

## 3. Folder Structure

```text
Assets/
  _DreamIsland/
    Art/
      Characters/
      Environment/
      Crops/
      Animals/
      Items/
      Furniture/
      UI/
    Audio/
      Music/
      SFX/
      Ambient/
    Animations/
    Materials/
    Prefabs/
      Characters/
      World/
      Crops/
      Items/
      UI/
      Animals/
    Scenes/
    Scripts/
      Core/
      Player/
      Interaction/
      World/
      Inventory/
      Farming/
      Fishing/
      Economy/
      Building/
      Crafting/
      Animals/
      Quest/
      Time/
      Save/
      UI/
      Audio/
    Data/
      Items/
      Crops/
      Fish/
      Recipes/
      Quests/
      Furniture/
    Tilemaps/
    Settings/
    Editor/
    Tests/
      EditMode/
      PlayMode/
Documentation/
```

Giữ `.meta` files. Không di chuyển asset bằng thao tác ngoài Unity nếu không bảo toàn GUID/meta.

## 4. Scenes

- `Boot.unity` (optional): khởi tạo services và chuyển scene.
- `MainMenu.unity`: menu, settings, load/new game.
- `Game.unity`: world, player, HUD, world systems.

Có thể gộp Boot vào MainMenu nếu project nhỏ. Không tạo scene thừa chỉ để có vẻ chuyên nghiệp.

## 5. Runtime Layers

### Presentation
MonoBehaviours điều khiển visual, animation, UI, input view, audio playback.

### Application
Use cases/orchestrators: plant crop, harvest crop, buy item, sell item, place furniture, accept quest, save game.

### Domain
Các rule độc lập Unity khi khả thi: inventory rules, transaction validation, crop state progression, quest progress.

### Infrastructure
Save repository, file IO, Unity adapters, asset/data loading, clock adapter.

Không bắt buộc tạo bốn assembly riêng ở MVP. Có thể dùng namespaces/folders trước; chỉ tạo asmdef khi có lợi rõ ràng.

## 6. Core Services and Contracts

Đề xuất các thành phần (điều chỉnh theo project audit):
- `GameBootstrapper`: khởi tạo dependency và scene flow.
- `GameStateService`: trạng thái menu/playing/paused.
- `GameClock`: thời gian trong game.
- `InventoryService`: add/remove/transfer và stack validation.
- `EconomyService`: currency và transaction.
- `InteractionController`: chọn target tương tác.
- `SaveService`: serialize/deserialize save DTO.
- `QuestService`: quest state/progress/reward.
- `AudioService`: music/SFX/ambience.
- `SceneFlowController`: scene transition.

Không tạo một `GameManager` khổng lồ nắm toàn bộ logic.

## 7. Data Model

### ScriptableObject definitions
- `ItemDefinition`: itemId, displayName, description, icon, category, maxStack, sellPrice, prefab reference (nếu cần).
- `CropDefinition`: cropId, seedItemId, harvestItemId, growthDuration, stageSprites, sellValue, waterRule.
- `FishDefinition`: fishId, rarity, sellValue, catch conditions.
- `RecipeDefinition`: recipeId, inputs, outputs, craftingDuration.
- `QuestDefinition`: questId, objectives, rewards, prerequisites.
- `FurnitureDefinition`: furnitureId, footprint, prefab, placement rules.
- `AnimalDefinition`: animalId, product, care rules, visuals.

Stable IDs phải duy nhất, không dựa vào display name hoặc array index.

### Runtime state
- `InventorySlotState`
- `CropPlotState`
- `PlacedObjectState`
- `PlayerSaveState`
- `QuestSaveState`
- `AnimalSaveState`
- `WorldSaveState`
- `GameSaveData`

Save DTO chỉ chứa primitive/list/string IDs/vector serializable values. Không serialize GameObject, Sprite, ScriptableObject reference trực tiếp.

## 8. Input and Player

- Dùng Unity Input System nếu package tương thích; nếu project hiện tại dùng Input Manager cũ, đánh giá migration riêng.
- Tạo Input Actions: Move, Interact, UseTool, OpenInventory, OpenQuest, OpenMap, Pause, HotbarSelect.
- `PlayerInputController` đọc input.
- `PlayerMotor2D` xử lý movement/physics.
- `PlayerAnimator` xử lý animation parameters.
- `PlayerInteractor` tìm target.
- `PlayerToolController` dùng công cụ.
- Tách input khỏi logic domain để test được.

Movement: Rigidbody2D hoặc CharacterController-style kinematic implementation; chọn một cách nhất quán, không trộn transform teleport với physics movement không kiểm soát.

## 9. World and Tilemap

- Tilemap layers: Ground, GroundDetail, Collision/Obstacles, Decoration (tùy design).
- Dùng Tilemap Collider 2D + Composite Collider 2D nếu phù hợp.
- Sorting theo Y cho top-down sprites; kiểm tra sprite pivot và transparency sort axis.
- Camera bounds theo island boundary.
- Không để player ra ngoài playable area.
- Collider không được chặn lối đi bắt buộc.
- Dùng grid coordinate service thống nhất cho farming/building.

## 10. Farming Design

- `FarmPlot` là component/presentation adapter.
- `CropDefinition` chứa cấu hình.
- `CropPlotState` chứa runtime state.
- `FarmingService` xử lý till/plant/water/harvest validation.
- Crop visuals cập nhật theo growth stage.
- Thời gian tiến triển dựa trên GameClock/day tick.
- Harvest transaction chỉ cấp item một lần; thao tác phải idempotent hoặc bảo vệ double input.

## 11. Inventory and Economy

- Inventory model giữ item ID và count.
- Add/remove trả kết quả rõ ràng (success, remainder/failure reason).
- Stack limit và slot capacity được kiểm tra.
- Economy transaction kiểm tra đủ currency và item trước khi commit.
- Buy/sell phải atomic ở cấp application service.
- UI chỉ hiển thị và gọi use case; không tự chỉnh số Gold/inventory.

## 12. Building and Placement

- `PlacementController` quản lý preview, rotate, confirm, cancel.
- `PlacementValidator` kiểm tra bounds, occupied cells, forbidden tiles, collision.
- `FurnitureDefinition` khai báo footprint và prefab.
- `PlacedObjectState` lưu ID, grid position, rotation.
- Placement và item deduction phải atomic.
- Dùng grid occupancy map hoặc query tương đương.
- Có cách remove/move object rõ ràng.

## 13. Quest

- QuestDefinition cấu hình objectives/rewards.
- QuestService nhận gameplay events và cập nhật progress.
- Chống duplicate event/reward.
- Quest state serialize bằng stable quest ID.
- Không để UI tự cấp reward.

## 14. Save Architecture

- `ISaveRepository` interface.
- `JsonSaveRepository` implementation local.
- `SaveService` orchestrates validation/version migration.
- Save file đặt trong `Application.persistentDataPath`.
- Ghi vào temp file rồi atomic replace/move khi có thể.
- Backup save trước migration/overwrite.
- Có schemaVersion và migration chain.
- Validate data sau load; xử lý item ID không còn tồn tại bằng recovery policy.
- Không ghi save mỗi frame.

## 15. UI Architecture

- UI panels: MainMenu, HUD, Inventory, Shop, QuestJournal, Map, Crafting, Settings, Pause.
- Mỗi panel có controller/presenter riêng.
- UI subscribe/unsubscribe event đúng lifecycle.
- Khi panel mở, gameplay input bị khóa theo UI state.
- Có focus/selection state và Escape handling.
- UI chỉ gọi application services; không nắm business rules.

## 16. Events

Dùng event typed hoặc C# events cho:
- InventoryChanged
- CurrencyChanged
- CropStageChanged
- QuestProgressChanged
- TimeChanged
- PlayerInteractionTargetChanged
- SaveCompleted/SaveFailed

Quy tắc:
- Unsubscribe khi disable/destroy.
- Không phát event trước khi state commit.
- Không dùng string event name nếu typed event phù hợp.
- Tránh event chain khó debug; log event quan trọng trong development.

## 17. Testing Architecture

- EditMode: inventory rules, economy transaction, crop growth, placement validation, quest progress, save serialization/migration.
- PlayMode: player movement, interaction, farming integration, UI interaction, save/load integration.
- Scene validation: editor script kiểm tra missing references, duplicate IDs, invalid definitions.
- Smoke test: mở scene, bootstrap, chơi luồng MVP và không có exception nghiêm trọng.

## 18. Performance

- Profile trước khi tối ưu.
- Tránh Instantiate/Destroy liên tục nếu số lượng lớn; pooling khi có căn cứ.
- Giảm allocations trong Update.
- Dùng Tilemap và sprite atlases phù hợp.
- Giới hạn số update polling; ưu tiên event/tick.
- Mục tiêu prototype: ổn định trên PC phổ thông; đặt FPS target theo project thực tế và đo bằng profiler.
