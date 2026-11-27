# DREAM ISLAND — ASSET CREDITS & LICENSE TRACKING

Tài liệu theo dõi nguồn gốc, tác giả, giấy phép (license) và trạng thái thay thế của toàn bộ asset (Art, Font, Audio) trong dự án `DREAM ISLAND`.  
**Quy tắc (`MASTER_PROMPT.md §6`):** Không sử dụng asset không rõ nguồn gốc hoặc vi phạm bản quyền.

---

## 1. Fonts (UI / TextMeshPro)

| Asset Name | File Path | Author / Source | License | URL / Origin | Status |
|---|---|---|---|---|---|
| Inter Regular | `Assets/_DreamIsland/Art/UI/Fonts/Inter-Regular.ttf` (+ `Inter-Regular SDF.asset`) | The Inter Project Authors (Rasmus Andersson), bundled with Unity 6000.6.5f1 Editor (`Inter-LICENSE.txt`) | SIL Open Font License 1.1 | https://github.com/rsms/inter | `ACTIVE_FINAL` |
| Inter SemiBold | `Assets/_DreamIsland/Art/UI/Fonts/Inter-SemiBold.ttf` (+ `Inter-SemiBold SDF.asset`) | The Inter Project Authors (Rasmus Andersson), bundled with Unity 6000.6.5f1 Editor (`Inter-LICENSE.txt`) | SIL Open Font License 1.1 | https://github.com/rsms/inter | `ACTIVE_FINAL` |

---

## 2. 2D Art & Sprites

| Asset Name | File Path | Type | Author / Source | License | Prototype / Final |
|---|---|---|---|---|---|
| Player Character Sheet (M1) | `Assets/_DreamIsland/Art/Characters/spr_char_player_prototype.png` | 128x128 (4x4 @ 32x32, 32 PPU) | Self-generated in-project via Python Pillow script | Project-owned / CC0 | `[PROTOTYPE]` — Thay bằng art hoàn chỉnh ở M7.4 |
| Island Tile Sheet (M1) | `Assets/_DreamIsland/Art/Environment/spr_tile_island_prototype.png` | 256x64 (8x2 @ 32x32, 32 PPU) | Self-generated in-project via Python Pillow script | Project-owned / CC0 | `[PROTOTYPE]` — Thay bằng art hoàn chỉnh ở M7.4 |
| Cozy Cottage (M1) | `Assets/_DreamIsland/Art/Environment/spr_world_cottage_prototype.png` | 96x96 (32 PPU) | Self-generated in-project via Python Pillow script | Project-owned / CC0 | `[PROTOTYPE]` — Thay bằng art hoàn chỉnh ở M7.4 |
| Island Tree (M1) | `Assets/_DreamIsland/Art/Environment/spr_world_tree_prototype.png` | 64x64 (32 PPU) | Self-generated in-project via Python Pillow script | Project-owned / CC0 | `[PROTOTYPE]` — Thay bằng art hoàn chỉnh ở M7.4 |
| Wooden Signpost (M1) | `Assets/_DreamIsland/Art/Environment/spr_world_signpost_prototype.png` | 32x32 (32 PPU) | Self-generated in-project via Python Pillow script | Project-owned / CC0 | `[PROTOTYPE]` — Thay bằng art hoàn chỉnh ở M7.4 |
| Cozy UI Panel 9-Slice (M1) | `Assets/_DreamIsland/Art/UI/spr_ui_panel_prototype.png` | 48x48 (9-slice 12px) | Self-generated in-project via Python Pillow script | Project-owned / CC0 | `[PROTOTYPE]` — Thay/polish ở M7.2/M7.4 |
| M2 Item & Tool Icons Sheet | `Assets/_DreamIsland/Art/Items/spr_items_m2_sheet.png` | 128x96 (4x3 @ 32x32, 32 PPU) | Self-generated in-project via Python Pillow script | Project-owned / CC0 | `[PROTOTYPE]` — Thay bằng art hoàn chỉnh ở M7.4 |
| Tree Stump (M2) | `Assets/_DreamIsland/Art/Environment/spr_world_tree_stump_prototype.png` | 64x64 (32 PPU) | Self-generated in-project via Python Pillow script | Project-owned / CC0 | `[PROTOTYPE]` — Thay bằng art hoàn chỉnh ở M7.4 |
| Rock Node & Rubble (M2) | `Assets/_DreamIsland/Art/Environment/spr_world_rock_node_prototype.png`, `spr_world_rock_rubble_prototype.png` | 32x32 (32 PPU) | Self-generated in-project via Python Pillow script | Project-owned / CC0 | `[PROTOTYPE]` — Thay bằng art hoàn chỉnh ở M7.4 |
| UI Slot & Bag Icon (M2) | `Assets/_DreamIsland/Art/UI/spr_ui_slot_prototype.png`, `spr_ui_bag_icon.png` | 32x32 (9-slice 6px / icon) | Self-generated in-project via Python Pillow script | Project-owned / CC0 | `[PROTOTYPE]` — Thay/polish ở M7.2/M7.4 |
| Farm Soil Sheet (M3) | `Assets/_DreamIsland/Art/Environment/spr_farm_soil_sheet.png` | 96x32 (3x1 @ 32x32, 32 PPU) | Self-generated in-project via Python Pillow script | Project-owned / CC0 | `[PROTOTYPE]` — Thay bằng art hoàn chỉnh ở M7.4 |
| Crops Growth Sheet (M3) | `Assets/_DreamIsland/Art/Crops/spr_crops_sheet.png` | 128x96 (4x3 @ 32x32, 32 PPU) | Self-generated in-project via Python Pillow script | Project-owned / CC0 | `[PROTOTYPE]` — Thay bằng art hoàn chỉnh ở M7.4 |
| Cozy Bed & Tile Highlight (M3) | `spr_world_bed_prototype.png`, `spr_world_tile_highlight.png` | 32x32 (32 PPU) | Self-generated in-project via Python Pillow script | Project-owned / CC0 | `[PROTOTYPE]` — Thay/polish ở M7.4 |
| Island Shop Stand (M4) | `Assets/_DreamIsland/Art/Environment/spr_world_shop_stand_prototype.png` | 64x48 (32 PPU) | Self-generated in-project via Python Pillow script | Project-owned / CC0 | `[PROTOTYPE]` — Thay bằng art hoàn chỉnh ở M7.4 |
| UI Gold Coin & Quest Scroll (M4) | `Assets/_DreamIsland/Art/UI/spr_ui_gold_coin.png`, `spr_ui_quest_icon.png` | 32x32 (32 PPU) | Self-generated in-project via Python Pillow script | Project-owned / CC0 | `[PROTOTYPE]` — Thay/polish ở M7.2/M7.4 |
| Furniture Set 6 items (M5) | `Assets/_DreamIsland/Art/Furniture/spr_furn_*.png` (Chair, Table, FlowerPot, GardenLamp, WoodenFence 32x32; StoneBench 64x32) | 32 PPU | Self-generated in-project via Python Pillow script | Project-owned / CC0 | `[PROTOTYPE]` — Thay bằng art hoàn chỉnh ở M7.4 |
| Bridge Gate Broken & Restored (M5) | `Assets/_DreamIsland/Art/Environment/spr_world_bridge_broken.png`, `spr_world_bridge_restored.png` | 96x64 (32 PPU) | Self-generated in-project via Python Pillow script | Project-owned / CC0 | `[PROTOTYPE]` — Thay bằng art hoàn chỉnh ở M7.4 |

---

## 3. Audio (Music / Ambience / SFX)

| Asset Name | File Path | Category | Author / Source | License | Status |
|---|---|---|---|---|---|
| *(Sẽ ghi ở M7.3)* | — | — | — | — | `PENDING` |
