# DREAM ISLAND — DEVELOPMENT ROADMAP

Roadmap theo milestone, ưu tiên vertical slice và kiểm thử liên tục. Thời lượng không cố định; Agent ước lượng sau project audit và cập nhật khi phát hiện dependency/rủi ro.

---

## 1. Workflow chung

Mỗi task cần có:
- Task ID.
- Mô tả và mục tiêu.
- Dependency.
- File/scene/prefab dự kiến.
- Acceptance criteria.
- Test cases.
- Evidence.
- Status.

Không bắt đầu milestone sau nếu tiêu chí exit của milestone hiện tại chưa đạt, trừ khi task sau độc lập và có ghi nhận quyết định.

## 2. M0 — Project Audit & Production Setup

**Mục tiêu:** hiểu project và chuẩn bị môi trường an toàn.

Tasks:
- M0.1 Audit Unity version, packages, scenes, assets, build target.
- M0.2 Audit compile/log errors hiện có.
- M0.3 Kiểm tra Git và tạo checkpoint.
- M0.4 Tạo Documentation và decision log.
- M0.5 Xác định asset pipeline và license tracking.

**Exit criteria:**
- Có `PROJECT_AUDIT.md`.
- Không có thay đổi phá hủy chưa được phê duyệt.
- Có danh sách rủi ro, dependency và plan được cập nhật.
- Project có thể mở/import theo baseline hoặc lỗi baseline được ghi rõ.

## 3. M1 — Foundation & Playable Movement

**Mục tiêu:** người chơi có thể di chuyển trong đảo prototype.

Tasks:
- M1.1 Tạo folder structure và naming conventions.
- M1.2 Tạo Game Scene và Tilemap layers.
- M1.3 Tạo player prefab, collider, Rigidbody2D/kinematic setup.
- M1.4 Input actions và movement 8 hướng.
- M1.5 Idle/walk animation theo hướng.
- M1.6 Camera follow và bounds.
- M1.7 World collision và sorting.
- M1.8 Interaction target + prompt.
- M1.9 Pause cơ bản.

**Tests:** movement normalized, collision, camera bounds, input lock while UI open, interaction range.

**Exit criteria:** có thể khởi chạy scene, di chuyển quanh khu vực, không xuyên vật cản/ra khỏi map, tương tác được với một object mẫu.

## 4. M2 — Items, Gathering & Inventory

**Mục tiêu:** người chơi thu thập, lưu trữ và sử dụng vật phẩm.

Tasks:
- M2.1 ItemDefinition và stable IDs.
- M2.2 Inventory model/slots/stack limits.
- M2.3 Add/remove/transfer validation.
- M2.4 Resource nodes (wood/stone).
- M2.5 Tool interaction.
- M2.6 Inventory UI và hotbar.
- M2.7 Feedback và error states.

**Tests:** stack, capacity, no negative count, no duplication/loss, full inventory behavior.

**Exit criteria:** người chơi thu gỗ/đá, thấy inventory cập nhật, dùng hotbar và không exploit giao dịch cơ bản.

## 5. M3 — Farming Vertical Slice

**Mục tiêu:** hoàn thành một vòng trồng–chăm–thu hoạch.

Tasks:
- M3.1 CropDefinition và CropPlotState.
- M3.2 Tilling/planting.
- M3.3 Watering.
- M3.4 GameClock/day progression.
- M3.5 Growth stage visuals.
- M3.6 Harvest transaction.
- M3.7 3 crop types tối thiểu.
- M3.8 Farming UI feedback.

**Tests:** invalid planting, growth progression, water rules, harvest once, save/load crop state.

**Exit criteria:** người chơi trồng cây, chờ ngày trong game, thu hoạch và nhận đúng vật phẩm.

## 6. M4 — Economy, Shop & Quest

**Mục tiêu:** tạo động lực tiến triển.

Tasks:
- M4.1 Gold wallet.
- M4.2 Shop definitions and UI.
- M4.3 Atomic buy/sell transaction.
- M4.4 Quest definitions/progress.
- M4.5 Tutorial quest chain.
- M4.6 Rewards and unlock conditions.

**Tests:** insufficient gold, insufficient stock, inventory full, duplicate reward, quest persistence.

**Exit criteria:** người chơi hoàn thành nhiệm vụ, nhận thưởng, mua hạt giống và bán nông sản.

## 7. M5 — Decoration & Island Progression

**Mục tiêu:** người chơi cá nhân hóa đảo.

Tasks:
- M5.1 Grid coordinate/occupancy service.
- M5.2 Placement preview.
- M5.3 Placement validation.
- M5.4 Place/rotate/move/remove.
- M5.5 Furniture definitions and prefabs.
- M5.6 Save/load placed objects.
- M5.7 Unlockable area gate and restoration objective.

**Tests:** occupied cell, invalid terrain, bounds, placement rollback, persistence.

**Exit criteria:** người chơi mua/chế tạo và đặt ít nhất 5 đồ trang trí hợp lệ; vị trí tồn tại sau reload.

## 8. M6 — Fishing, Crafting & Animals (MVP stretch / post-MVP)

Thứ tự ưu tiên:
1. Fishing core loop.
2. Crafting station + recipes.
3. Animal care interaction.
4. Simple animal movement.
5. Additional fish/crops/recipes.

Không mở rộng số lượng nội dung trước khi core systems ổn định.

**Exit criteria:** từng tính năng có test logic và integration; không gây regression các hệ thống trước.

## 9. M7 — UI, Audio, Art & Polish

Tasks:
- M7.1 Main menu, continue/new game.
- M7.2 HUD/panels.
- M7.3 Settings (audio, display).
- M7.4 Audio ambience/music/SFX.
- M7.5 Replace approved placeholders with licensed art.
- M7.6 Animation and VFX polish.
- M7.7 Tutorial/onboarding.
- M7.8 Accessibility/readability pass.

**Exit criteria:** UI nhất quán, không có placeholder trọng yếu, asset credit đầy đủ, luồng onboarding hoàn thành.

## 10. M8 — Save/Load Hardening & QA

Tasks:
- M8.1 Save schema/version.
- M8.2 Atomic write and backup.
- M8.3 Corrupt/missing save handling.
- M8.4 Migration test.
- M8.5 Full regression.
- M8.6 Long session and edge-case tests.
- M8.7 Scene/prefab validation.

**Exit criteria:** save/load qua lần chạy khác chính xác; không có lỗi blocker/critical; test report hoàn chỉnh.

## 11. M9 — Build & Release Candidate

Tasks:
- M9.1 Build settings and icon/name.
- M9.2 Clean build.
- M9.3 Launch build outside Editor.
- M9.4 Smoke test build.
- M9.5 Verify save path.
- M9.6 Performance check.
- M9.7 Release notes and known issues.
- M9.8 Final acceptance report.

**Exit criteria:** build Windows chạy được; test suite bắt buộc pass; known issues được công khai; deliverables được đóng gói.

## 12. Priority and scope control

Priority:
- P0: crash, data loss, compile failure, soft-lock, core gameplay broken.
- P1: MVP feature broken, save corruption, major UI obstruction.
- P2: visual/audio issues, edge-case usability.
- P3: polish and post-MVP features.

Khi thời gian hoặc môi trường hạn chế:
- Giữ P0/P1.
- Giảm số lượng content, không giảm chất lượng hệ thống cốt lõi.
- Ghi tính năng bị hoãn vào `CHANGELOG.md`/known issues.
- Không tuyên bố hoàn thành tính năng đã hoãn.
