# DREAM ISLAND — QA VERIFICATION REPORT

**Ngày kiểm thử:** 2026-11-29  
**Unity Version:** `6000.6.5f1` (`WindowsEditor` + `StandaloneWindows64`)  
**Trạng thái P0/P1 mở:** `0` lỗi chặn mở trong Editor PlayMode/EditMode.

---

## 1. Tóm tắt kết quả Automated Validation & Tests

| Kiểm tra | Phạm vi | Kết quả gần nhất | Thời lượng | Ghi chú / Bằng chứng |
|---|---|---|---|---|
| `DreamIslandValidator` | Toàn bộ `MainMenu.unity`, `Game.unity`, Prefabs, ScriptableObjects, `Light2D`, `15` FarmPlots, `HudMiniMapView` | **PASS (`0` errors)** | < 2s | Unity Console log via `unityMCP` |
| Unity **EditMode** Tests | M1 Foundation/Domain, M2 Inventory/Save, M3 Clock/Farm, M4 Shop/Quest, M5 Placement, M6 Fish/Craft/Animal, M7 UI/Audio, CozyLiving, M8 Save Hardening | **51 / 51 Passed** (`0` failed, `0` skipped) | `1.71s` | Unity Test Runner (`965d1fc4865043039cfd9bf0475b8009`) |
| Unity **PlayMode** Tests | End-to-end movement, collision, gathering, farming, shop, 6-9 quests, decoration, Meadow Farm, NPCs, Rain, Energy, Mailbox, Lamps, Cross-session `.bak` recovery, `HudMiniMap` tracking & `[M]` toggle | **33 / 33 Passed** (`0` failed, `0` skipped) | `27.05s` | Unity Test Runner (`fe8215270145437d9b535006d40ebbcc`) |
| Windows x64 Build (`BuildPipelineTool`) | `Builds/Windows/DREAM ISLAND.exe` (`MainMenu.unity`, `Game.unity`, Mono2x) | **SUCCEEDED (`0` errors, `0` warnings)** | — | `107.2 MB` package (`Builds/Windows/DREAM ISLAND_Data` rebuilt) |
| Standalone Launch Check | Chạy trực tiếp `Builds/Windows/DREAM ISLAND.exe` ngoài Unity Editor | **ALIVE_AT_4S = True** (không crash trong 4s khởi chạy) | 4s | Chưa thực hiện manual UI playtest dài hạn bên trong cửa sổ `.exe` |

---

## 2. Các lỗi phát hiện & đã xử lý triệt để trong quá trình QA
1. **Lỗi UI cắt mép nút `Chế tạo` & `Nhận thưởng` (`M6SceneAndAssetBuilder.cs`):**
   - *Nguyên nhân:* `Content` của `ScrollRect` thiếu `anchoredPosition = Vector2.zero; sizeDelta = Vector2.zero;`, giữ width `+100px` tràn khỏi `RectMask2D`.
   - *Sửa & Xác nhận:* Đã đặt lại kích thước chuẩn và rebuild prefab `CraftingPanel.prefab`, `QuestJournalPanel.prefab`.
2. **Xung đột ưu tiên tương tác `Bác Ba` che `ShopStand` (`CozyLivingBuilder.cs`):**
   - *Nguyên nhân:* `Npc_BacBa` spawn sát điểm đứng mua hàng `(-1.8, 0.95)` với `Priority = 3`.
   - *Sửa & Xác nhận:* Chuyển `Bác Ba` sang `(-3.6, 0.55)` với `Priority = 2`; toàn bộ PlayMode `M4`/`M5` pass lại `100%`.
3. **Lỗi `MissingComponentException` giả null trong `CozyLivingBuilder`:**
   - *Nguyên nhân:* Dùng toán tử C# `??` với `GetComponent<T>()` của Unity trong Editor.
   - *Sửa & Xác nhận:* Chuyển sang `GetOrAddComponent<T>()` dùng so sánh `== null` chuẩn Unity.
4. **Trùng `SignpostInteractable` khi thêm biển báo Meadow Farm (`M1IntegrationTests.QA016`):**
   - *Nguyên nhân:* `FindAnyObjectByType<SignpostInteractable>()` nhặt nhầm biển Meadow thay vì biển Home Cove.
   - *Sửa & Xác nhận:* Tách component riêng `MeadowInfoSign.cs` (`IInteractable`) cho biển Meadow Farm; PlayMode `32/32 Passed`.
