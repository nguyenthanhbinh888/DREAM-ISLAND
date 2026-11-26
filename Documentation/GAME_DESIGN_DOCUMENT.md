# DREAM ISLAND — GAME DESIGN DOCUMENT (GDD)

**Version:** 1.0  
**Genre:** 2D Cozy Simulation / Life Simulation / Island Building  
**Platform:** Windows PC first  
**Mode:** Single-player, offline  
**Camera:** Top-down 2D  
**Art:** Cozy Pixel Art

---

## 1. High Concept

DREAM ISLAND là trò chơi mô phỏng cuộc sống trên một hòn đảo nhỏ. Người chơi đến một hòn đảo bị bỏ hoang và từng bước khôi phục nơi đây thành thiên đường của riêng mình. Người chơi tự chọn nhịp độ: trồng trọt, câu cá, thu thập, chế tạo, chăm sóc động vật, trang trí hoặc khám phá.

**Fantasy của người chơi:** “Đây là hòn đảo của mình; mọi thay đổi mình tạo ra đều khiến nó đẹp và sống động hơn.”

## 2. Design Pillars

1. **Relaxation first:** Không có áp lực thời gian thực, không phạt nặng khi bỏ lỡ một ngày.
2. **Visible progress:** Khu vực được dọn dẹp, mở khóa và trang trí phải tạo thay đổi dễ nhận thấy.
3. **Player expression:** Người chơi có quyền sắp xếp đồ đạc và thiết kế không gian.
4. **Accessible depth:** Cơ chế cơ bản dễ hiểu; chiều sâu đến từ vật phẩm, công thức, bộ sưu tập và mở khóa.
5. **A living island:** NPC/động vật, thời tiết, âm thanh môi trường và chu kỳ ngày đêm tạo sức sống.

## 3. Audience and Session

- Người chơi yêu thích game thư giãn, sáng tạo, nông trại và mô phỏng.
- Phiên chơi mục tiêu: 15–45 phút, nhưng không giới hạn.
- Không yêu cầu kết nối mạng.
- Không có PvP, leaderboard hoặc multiplayer trong phạm vi hiện tại.

## 4. Story and World

Người chơi nhận được một tấm bản đồ cũ dẫn đến hòn đảo từng là nơi sinh sống của một cộng đồng nhỏ. Đảo đã bị bỏ hoang. Người chơi quyết định ở lại, sửa chữa nhà, khôi phục khu vườn và khám phá các vùng đất.

Cốt truyện nhẹ, truyền tải qua thư, bảng nhiệm vụ, vật phẩm và NPC. Không ép người chơi theo tuyến truyện dài.

### Khu vực bản đồ
1. **Home Cove:** nhà chính, hộp thư, kho đồ và khu vườn đầu tiên.
2. **Meadow Farm:** đất trồng trọt và khu chăn nuôi nhỏ.
3. **Whispering Woods:** rừng, gỗ, đá, nấm và vật liệu.
4. **Sunny Beach:** bờ biển, câu cá và vỏ sò.
5. **Hidden Pond:** hồ nước, cá hiếm và khu thiên nhiên.
6. **Old Grove (later unlock):** vùng mở rộng dành cho nội dung hậu MVP.

### Quy tắc mở khóa
- Khu vực đầu tiên mở bằng nhiệm vụ và tài nguyên.
- Mỗi cổng/khu vực phải có chỉ dẫn rõ ràng về yêu cầu.
- Không khóa tiến trình chính sau vật phẩm ngẫu nhiên hiếm.
- Khu vực MVP: Home Cove + một phần Meadow Farm; một phần bờ biển chỉ mở nếu còn trong ngân sách MVP.

## 5. Core Gameplay Loop

**Chọn hoạt động → thực hiện hoạt động → thu tài nguyên/sản phẩm → bán/chế tạo/trang trí → nhận tiến bộ và mở khóa → chọn hoạt động tiếp theo.**

Ví dụ phiên chơi:
1. Nhận nhiệm vụ “Thu hoạch 3 cà rốt”.
2. Tưới cây và thu hoạch.
3. Bán một phần nông sản, giữ lại một phần để chế tạo.
4. Mua hạt giống mới.
5. Đặt một chiếc ghế gần nhà.
6. Nhận thưởng và mở khóa luống đất mới.

## 6. Player

### Điều khiển mặc định
- `WASD` / phím mũi tên: di chuyển.
- `E`: tương tác / xác nhận.
- `Left Mouse`: chọn ô, dùng công cụ hoặc đặt vật phẩm tùy context.
- `1–6`: chọn hotbar slot.
- `I`: Inventory.
- `J`: Quest Journal.
- `M`: Map.
- `Esc`: Pause / đóng panel.
- Có thể remap trong phiên bản sau; MVP cần Input Actions tập trung.

### Movement
- Di chuyển 8 hướng.
- Chuẩn hóa vector để không chạy chéo nhanh hơn.
- Collision với địa hình, nhà, cây và vật cản.
- Animation idle/walk theo hướng.
- Camera theo nhân vật, giới hạn trong bounds của đảo.

### Energy
MVP có thể dùng energy để giới hạn khai thác/công cụ nhưng không tạo áp lực. Nếu triển khai:
- Energy hồi khi ngủ hoặc dùng món ăn.
- Không làm người chơi bị mắc kẹt; luôn còn hoạt động không tiêu hao năng lượng.
- Cấu hình qua dữ liệu, không hardcode.

## 7. Systems

### 7.1 Interaction
- Tìm đối tượng hợp lệ trong bán kính/ô tương tác.
- Ưu tiên đối tượng theo hướng nhìn và khoảng cách.
- Hiển thị prompt tương tác.
- Có feedback khi không đủ điều kiện.
- Tránh tương tác xuyên vật cản nếu gameplay yêu cầu.

### 7.2 Resource Gathering
- Tài nguyên: gỗ, đá, cỏ, sợi, nấm, vỏ sò.
- Công cụ: rìu, cuốc chim, cuốc đất, bình tưới, cần câu.
- Node có durability/loot table và respawn rule cấu hình.
- Không để tài nguyên bắt buộc biến mất vĩnh viễn do lỗi.

### 7.3 Farming
Trạng thái luống: `Empty → Tilled → Planted → Growing → Mature → Harvested/Empty`.
- Người chơi cuốc đất, gieo hạt, tưới nước, thu hoạch.
- Cây có dữ liệu: ID, tên, icon, sprite stages, grow duration, seed cost, sell value, season (optional), water requirement.
- Thời gian phát triển dùng in-game time/day, không dùng thời gian máy tính.
- MVP: 5 loại cây: carrot, tomato, strawberry, sunflower, pumpkin.
- Nếu thiếu nước, cây có thể tạm dừng phát triển; không chết trong MVP.
- Thu hoạch cập nhật inventory và quest progress đúng một lần.

### 7.4 Fishing
- Câu tại fishing spot hợp lệ.
- MVP có mini-game đơn giản, dễ hiểu, không yêu cầu phản xạ quá khắt khe.
- MVP fish: Blue Fish, Clownfish, Gold Fish, Moon Jellyfish, Rainbow Fish.
- Fish data: rarity, sell value, location, time/weather conditions.
- Tỉ lệ bắt phải có trọng số và seed test được.
- Nếu mini-game phức tạp vượt ngân sách, bản đầu dùng timing bar đơn giản.

### 7.5 Inventory and Items
- Inventory dạng slot; stackable item có max stack.
- Item definition bằng ScriptableObject hoặc data asset tương đương.
- Item category: Seed, Crop, Resource, Fish, Tool, Furniture, Food, Quest.
- Không cho số lượng âm.
- Chuyển item phải atomic: không mất item khi thao tác thất bại.
- Hotbar là view/selection của inventory, không phải kho dữ liệu độc lập.

### 7.6 Economy and Shop
- Một currency: Gold.
- Shop bán hạt giống, công cụ cơ bản và một số vật phẩm trang trí.
- Người chơi bán nông sản/cá/nguyên liệu được phép bán.
- Kiểm tra đủ tiền và số lượng trước khi giao dịch.
- Giao dịch cập nhật inventory và gold trong cùng một thao tác logic.
- Giá cân bằng ở mục 10 là giá khởi điểm, có thể điều chỉnh sau playtest.

### 7.7 Building and Decoration
- Grid-based placement.
- Preview ghost hiển thị vị trí hợp lệ/không hợp lệ.
- Kiểm tra footprint, collision, vùng cấm và quyền sở hữu.
- Không cho đặt lên nhân vật, nước hoặc lối đi bắt buộc.
- Cho phép xoay nếu asset hỗ trợ.
- MVP: 8–12 vật phẩm trang trí cơ bản.
- Có chế độ move/remove; khi tháo dỡ xử lý hoàn trả theo rule minh bạch.
- Save vị trí, rotation và item ID.

### 7.8 Crafting
- Recipe có input/output và thời gian chế tạo nếu cần.
- Kiểm tra đủ nguyên liệu trước khi trừ.
- Không mất nguyên liệu nếu chế tạo thất bại.
- MVP chỉ cần một crafting station và 5–8 công thức.

### 7.9 Animals
- MVP tối đa 2 loại động vật (gà và thỏ) nếu art/time budget cho phép.
- Chăm sóc: cho ăn, tương tác, thu sản phẩm.
- Không có cơ chế chết hoặc mất thú cưng trong MVP.
- AI di chuyển đơn giản trong khu vực giới hạn, tránh kẹt địa hình.
- Nếu Animal AI chưa ổn định, ưu tiên sản phẩm/interaction trước AI phức tạp.

### 7.10 Quest
- Main/Restoration quest, daily quest tùy chọn và collection quest.
- MVP: 8–10 nhiệm vụ hướng dẫn và tiến trình.
- Quest có điều kiện, tiến độ, reward, trạng thái.
- Không tăng progress nhiều lần cho cùng một event.
- Người chơi có thể xem mục tiêu và phần thưởng trước khi nhận/hoàn thành.

### 7.11 Day/Night and Weather
- In-game clock có tốc độ cấu hình.
- Sáng/chiều/tối/đêm thay đổi ánh sáng và ambience.
- MVP: chu kỳ ngày đêm đơn giản; thời tiết mưa/nắng nếu đủ nguồn lực.
- Thời gian dừng khi pause hoặc ở menu.
- Không phụ thuộc đồng hồ hệ điều hành.

### 7.12 Save/Load
- Lưu player position, inventory, gold, day/time, crops, placed objects, unlocked areas, quests và animal state.
- Save có schema version.
- Ghi file an toàn (temporary file rồi replace), backup file trước khi migrate.
- Có fallback khi save lỗi/corrupt và thông báo người chơi.
- Không lưu reference Unity runtime trực tiếp; dùng ID và dữ liệu thuần.
- Auto-save tại checkpoint hợp lý và manual save nếu design có.
- Test save/load qua lần chạy game khác nhau.

## 8. UI/UX

### Main Menu
- Continue (disabled nếu chưa có save)
- New Game
- Settings
- Credits
- Exit

### HUD
- Gold
- Day/time
- Weather (nếu có)
- Hotbar
- Interaction prompt
- Quest hint tùy chọn

### Panels
- Inventory
- Quest Journal
- Map
- Shop
- Crafting
- Settings
- Pause

Quy tắc:
- UI không che nhân vật hoặc mục tiêu tương tác.
- Panel có focus management; tránh input gameplay lọt qua UI.
- Escape đóng panel trên cùng, sau đó mới pause.
- Confirm/cancel có feedback nhất quán.
- Không mất selection hoặc dữ liệu khi mở/đóng panel.

## 9. Audio and Feedback

- Nhạc nền nhẹ, không gây mệt.
- Ambience: sóng biển, chim, gió.
- SFX: bước chân, cuốc đất, tưới nước, thu hoạch, câu cá, đặt vật phẩm, mở UI.
- Có master/music/SFX volume.
- Asset audio phải có license rõ.
- Không dùng nhạc có bản quyền không được cấp phép.

## 10. Initial Economy (tunable baseline)

Các giá trị dưới đây là baseline để prototype, không phải cân bằng cuối:
| Item | Grow/Cost | Sell/Value |
|---|---:|---:|
| Carrot | 2 ngày | 15 Gold |
| Tomato | 3 ngày | 25 Gold |
| Strawberry | 4 ngày | 40 Gold |
| Sunflower | 4 ngày | 35 Gold |
| Pumpkin | 6 ngày | 80 Gold |
| Wood | Gathering | 2 Gold (nếu bán được) |
| Stone | Gathering | 2 Gold (nếu bán được) |

Giá hạt giống, công cụ và đồ trang trí phải được xác định trong data sheet, đảm bảo người chơi không thể soft-lock và có cách kiếm Gold ổn định.

## 11. MVP Scope

MVP phải chứng minh được vòng lặp chính, không cần tất cả nội dung hậu kỳ.

**Bắt buộc:**
- Main Menu và Game Scene.
- Một khu đảo nhỏ có đường đi, nhà, cây, nước và khu nông trại.
- Player movement, animation cơ bản, camera.
- Interaction prompt.
- Thu thập ít nhất gỗ và đá.
- Inventory + hotbar.
- Farming với tối thiểu 3 loại cây hoạt động end-to-end.
- Shop mua hạt giống và bán nông sản.
- Decoration placement tối thiểu 5 vật phẩm.
- Quest/tutorial tối thiểu 5 nhiệm vụ.
- Save/load hoạt động qua lần chạy khác.
- Settings âm lượng và pause.
- Windows build chạy được.

**Mục tiêu mở rộng trong cùng release nếu khả thi:**
- Fishing.
- Crafting.
- 2 loại animal.
- 5 loại cây.
- Day/night.
- 8–12 decoration items.

**Không thuộc MVP:** multiplayer, online account, procedural world generation, mobile release, monetization, cloud save, mod support.

## 12. Tutorial and Onboarding

- Bắt đầu bằng một đoạn intro ngắn có thể bỏ qua.
- Hướng dẫn di chuyển, tương tác, thu thập, trồng cây, thu hoạch, bán hàng và trang trí.
- Chỉ hiển thị một chỉ dẫn chính tại một thời điểm.
- Người chơi có thể xem lại hướng dẫn.
- Không chặn quyền tự do sau khi hoàn thành tutorial.

## 13. Success Metrics (qualitative)

- Người chơi hoàn thành tutorial mà không cần trợ giúp ngoài game.
- Người chơi hiểu cách trồng và thu hoạch.
- Người chơi có thể kiếm Gold và mua vật phẩm.
- Người chơi có thể thay đổi đảo bằng decoration.
- Save/load giữ nguyên tiến trình.
- Không có soft-lock trong đường chơi MVP.
- Vòng lặp chơi có mục tiêu ngắn hạn và tiến triển dài hạn.
