# DREAM ISLAND — ACCEPTANCE CRITERIA

Tài liệu này là chuẩn nghiệm thu. Agent không được tự sửa tiêu chí để phù hợp với kết quả đã làm.

## 1. Quy ước trạng thái

- `NOT_RUN`: chưa thực hiện.
- `PASS`: có bằng chứng đạt.
- `FAIL`: đã chạy và không đạt.
- `BLOCKED`: không thể chạy do giới hạn được ghi rõ.
- `NOT_APPLICABLE`: ngoài phạm vi đã được xác nhận.

Mỗi tiêu chí cần ghi evidence path, test ID hoặc log reference.

## 2. Project integrity

| ID | Tiêu chí | Bằng chứng |
|---|---|---|
| AC-001 | Unity project mở/import được bằng phiên bản đã xác định | Editor log/project audit |
| AC-002 | Không có compile error | Compile log |
| AC-003 | Không có missing script/reference quan trọng | Scene/prefab validation |
| AC-004 | Không có package dependency lỗi | Package manifest/import |
| AC-005 | Thay đổi có checkpoint/rollback strategy | Git/checkpoint log |

## 3. Core playability

| ID | Tiêu chí | Bằng chứng |
|---|---|---|
| AC-010 | New Game vào được gameplay scene | PlayMode smoke |
| AC-011 | Player di chuyển 8 hướng, không tăng tốc chéo | QA-010/011 |
| AC-012 | Collision và camera bounds hoạt động | QA-012/013 |
| AC-013 | Tương tác có prompt và thực thi đúng | QA-016 |
| AC-014 | Pause khóa gameplay input | QA-014 |

## 4. MVP gameplay

| ID | Tiêu chí | Bằng chứng |
|---|---|---|
| AC-020 | Thu thập được ít nhất 2 loại tài nguyên | QA-020 |
| AC-021 | Inventory/hotbar hoạt động và không tạo item âm/duplication | QA-021–025 |
| AC-022 | Có ít nhất 3 loại cây trồng end-to-end | QA-030–036 |
| AC-023 | Shop mua/bán và Gold transaction chính xác | QA-040–045 |
| AC-024 | Đặt được ít nhất 5 vật phẩm trang trí | QA-050–056 |
| AC-025 | Có tối thiểu 5 nhiệm vụ tutorial/progression | QA-060–064 |
| AC-026 | Có feedback rõ cho thao tác hợp lệ/không hợp lệ | Manual UX evidence |

## 5. Persistence

| ID | Tiêu chí | Bằng chứng |
|---|---|---|
| AC-030 | Save lưu trạng thái gameplay bắt buộc | QA-080/081 |
| AC-031 | Thoát hẳn và mở lại load đúng | QA-082 |
| AC-032 | Save corrupt/missing được xử lý an toàn | QA-083/084 |
| AC-033 | Save có schema version và migration strategy | Code review/test |

## 6. UI, art and audio

| ID | Tiêu chí | Bằng chứng |
|---|---|---|
| AC-040 | Main Menu, HUD, Inventory, Shop, Quest, Settings, Pause hoạt động theo scope | QA-070–077 |
| AC-041 | Không có chữ cắt/overlap nghiêm trọng ở resolution mục tiêu | Screenshot review |
| AC-042 | Asset trọng yếu không còn primitive placeholder | Asset review |
| AC-043 | Art nhất quán về palette, pixel density và góc nhìn | Art review |
| AC-044 | Audio có volume controls và license/source record | Settings test/credits |

## 7. Build and release

| ID | Tiêu chí | Bằng chứng |
|---|---|---|
| AC-050 | Windows build tạo thành công | Build log |
| AC-051 | Build chạy ngoài Unity Editor | Launch evidence |
| AC-052 | Core gameplay smoke test pass trong build | QA-092 |
| AC-053 | Save/load hoạt động trong build | QA-093 |
| AC-054 | Không phụ thuộc absolute path trên máy phát triển | Build review |
| AC-055 | Có release notes và known issues | Release docs |

## 8. Quality gates

### Gate A — Prototype
AC-001 đến AC-014 đạt.

### Gate B — MVP Gameplay
AC-020 đến AC-026 đạt.

### Gate C — Persistence & UX
AC-030 đến AC-044 đạt.

### Gate D — Release Candidate
AC-050 đến AC-055 đạt, không có P0/P1 mở.

## 9. Không được chấp nhận

- Chỉ có code nhưng không có scene/prefab tích hợp.
- Game chỉ chạy trong Editor nhưng build không chạy.
- Test được đánh dấu pass nhưng không có test result.
- Tắt test hoặc nới assertion để che lỗi.
- Dùng placeholder cho nhân vật/môi trường cốt lõi trong release candidate.
- Save/load chỉ test trong cùng một phiên runtime.
- Tính năng hiển thị trong UI nhưng không hoạt động.
- Agent tự tuyên bố hoàn thành khi còn tiêu chí FAIL/BLOCKED chưa giải trình.
