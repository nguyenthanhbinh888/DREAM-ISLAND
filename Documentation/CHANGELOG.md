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
