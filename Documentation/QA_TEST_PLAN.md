# DREAM ISLAND — QA & TEST PLAN

## 1. Mục tiêu

Xác minh game hoạt động đúng ở ba tầng:
1. Code/domain rules.
2. Integration trong Unity Scene/Prefab/UI.
3. Người chơi trải nghiệm qua Play Mode và bản build.

Không coi compile thành công là đủ.

## 2. Test environment

Ghi lại:
- Unity version.
- OS/version.
- Build target.
- Packages và versions.
- Resolution/window mode.
- Input device.
- Commit/checkpoint.
- Test date và Agent.

## 3. Test levels

### EditMode
Dùng cho logic độc lập:
- Inventory stacking/capacity.
- Economy transaction.
- Crop growth/state transitions.
- Placement validation.
- Quest progress/reward.
- Save serialization/version migration.
- Item ID uniqueness/data validation.

### PlayMode
Dùng cho tích hợp:
- Player movement/collision.
- Camera bounds.
- Interaction prompt and execution.
- Farming end-to-end.
- Inventory UI and hotbar.
- Shop buy/sell.
- Decoration placement.
- Quest completion.
- Save/load.

### Manual/automated gameplay smoke
- Launch scene.
- New Game.
- Complete tutorial steps.
- Gather resource.
- Plant and harvest crop.
- Sell crop and buy seed.
- Place decoration.
- Save, quit, relaunch, load.
- Confirm persistent state.

## 4. Severity

| Severity | Định nghĩa | Ví dụ |
|---|---|---|
| Blocker | Không thể chạy/chơi hoặc mất dữ liệu nghiêm trọng | Game không mở, save bị phá |
| Critical | Core progression hỏng/soft-lock | Không thể thu hoạch hoặc tiếp tục quest bắt buộc |
| Major | Tính năng quan trọng sai nhưng có workaround | Shop trừ Gold sai trong trường hợp cụ thể |
| Minor | Lỗi nhỏ không chặn tiến trình | Tooltip lệch nhẹ |
| Cosmetic | Sai khác thị giác nhỏ | Một sprite chưa đúng màu |

## 5. Test cases

### Project and startup
- QA-001: Project mở/import không phát sinh compile error.
- QA-002: Main Menu hiển thị đúng.
- QA-003: New Game tạo trạng thái ban đầu hợp lệ.
- QA-004: Continue chỉ khả dụng khi có save hợp lệ.
- QA-005: Không có missing script/reference trọng yếu.

### Player and world
- QA-010: WASD di chuyển đúng 4 hướng.
- QA-011: Di chuyển chéo không nhanh hơn trục đơn.
- QA-012: Collision ngăn nhân vật xuyên vật cản.
- QA-013: Camera không vượt island bounds.
- QA-014: Pause khóa gameplay input.
- QA-015: Player không thể đi vào vùng không hợp lệ.
- QA-016: Interaction target đúng theo khoảng cách/hướng.

### Inventory and gathering
- QA-020: Thu thập node tăng đúng item count.
- QA-021: Item stack không vượt maxStack.
- QA-022: Inventory đầy thì không mất vật phẩm.
- QA-023: Remove không cho số lượng âm.
- QA-024: Double interaction không nhân đôi reward.
- QA-025: Hotbar selection dùng đúng item.

### Farming
- QA-030: Không trồng trên tile không hợp lệ.
- QA-031: Trồng cần có seed và trừ đúng số lượng.
- QA-032: Watering cập nhật trạng thái đúng.
- QA-033: Crop growth tăng theo in-game time.
- QA-034: Harvest chỉ thành công khi crop mature.
- QA-035: Harvest cùng một crop không cấp reward hai lần.
- QA-036: Crop state giữ nguyên sau save/load.

### Economy and shop
- QA-040: Mua khi đủ Gold thành công.
- QA-041: Mua khi thiếu Gold thất bại, không trừ item/Gold.
- QA-042: Bán item cập nhật inventory và Gold chính xác.
- QA-043: Inventory đầy được xử lý rõ ràng.
- QA-044: Transaction không tạo item/Gold âm hoặc duplication.
- QA-045: UI shop cập nhật sau transaction.

### Building and decoration
- QA-050: Preview hiển thị vị trí hợp lệ/không hợp lệ.
- QA-051: Không đặt vật phẩm chồng lên occupied cells.
- QA-052: Không đặt ngoài bounds hoặc trên forbidden tile.
- QA-053: Cancel placement không trừ item.
- QA-054: Placement thành công trừ đúng item.
- QA-055: Move/remove xử lý hoàn trả theo rule.
- QA-056: Placed object giữ vị trí sau load.

### Quest
- QA-060: Quest progress tăng đúng event.
- QA-061: Event trùng không cộng hai lần ngoài chủ đích.
- QA-062: Reward chỉ nhận một lần.
- QA-063: Quest state tồn tại sau load.
- QA-064: Quest không thể soft-lock do thiếu vật phẩm không thể kiếm lại.

### UI/UX
- QA-070: Tất cả nút chính hoạt động.
- QA-071: Panel mở/đóng đúng.
- QA-072: Escape đóng panel theo thứ tự hợp lý.
- QA-073: Gameplay input không lọt qua UI.
- QA-074: Text không bị cắt ở resolution mục tiêu.
- QA-075: Không có panel chồng lấn ngoài chủ đích.
- QA-076: UI cập nhật sau thay đổi gameplay.
- QA-077: Settings được lưu và áp dụng.

### Save/load
- QA-080: Save file được tạo ở persistentDataPath.
- QA-081: Load khôi phục player, inventory, Gold, crops, quests, decorations.
- QA-082: Save rồi thoát hẳn và mở lại vẫn đúng.
- QA-083: Thiếu save được xử lý như New Game.
- QA-084: Save corrupt có thông báo và fallback/backup.
- QA-085: Schema migration giữ được dữ liệu hợp lệ.
- QA-086: Save không chứa Unity object references không serialize được.

### Build
- QA-090: Windows build hoàn tất.
- QA-091: Build khởi chạy ngoài Editor.
- QA-092: Core gameplay smoke test pass trong build.
- QA-093: Save/load trong build pass.
- QA-094: Không phụ thuộc đường dẫn tuyệt đối trên máy phát triển.
- QA-095: Không có console/runtime exception nghiêm trọng.

## 6. Automated test requirements

- Tạo test assemblies phù hợp.
- Test names rõ ràng theo behavior.
- Test độc lập, deterministic; dùng seeded random khi có RNG.
- Dọn test data và temporary save sau test.
- Không phụ thuộc thứ tự test.
- Không dùng mock để thay thế integration khi cần xác minh Unity runtime.
- Lưu XML/JSON test result hoặc log do Unity Test Runner tạo nếu có thể.
- Ghi rõ test nào không chạy được do thiếu môi trường.

## 7. Evidence requirements

Mỗi milestone lưu:
- Test summary.
- Unity version/environment.
- Test result.
- Console log excerpt hoặc log file.
- Screenshot Scene/Game View/UI khi phù hợp.
- Build artifact path nếu có.
- Known issues.

Ảnh chụp chỉ là bằng chứng hỗ trợ; không thay thế test logic.

## 8. Defect workflow

1. Ghi bug ID, severity, reproduction steps, expected/actual.
2. Thu thập log và trạng thái project.
3. Xác định root cause.
4. Tạo checkpoint.
5. Sửa thay đổi nhỏ nhất có thể.
6. Chạy test tái hiện lỗi.
7. Chạy regression liên quan.
8. Cập nhật defect status và evidence.

Giới hạn tối đa 5 chu kỳ sửa cho cùng một root cause trước khi yêu cầu phân tích lại/đánh dấu BLOCKED. Không vô hiệu hóa test, không xóa feature để đạt pass.

## 9. Exit criteria

- Tất cả P0/P1 đã đóng.
- Tất cả test bắt buộc đã chạy và pass, hoặc có lý do BLOCKED rõ ràng được công khai.
- Không còn compile errors.
- Không có runtime exception nghiêm trọng trong core flow.
- Save/load và Windows build đã kiểm tra.
- Báo cáo QA có đầy đủ evidence và known issues.
