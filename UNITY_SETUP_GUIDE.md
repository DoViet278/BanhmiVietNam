# Hướng dẫn thiết lập trong Unity: Sự kiện hằng ngày

Unity 6000.3.14f1. Scene, prefab và asset mẫu đã được nối sẵn. Tài liệu này dành cho lúc muốn thêm, chỉnh hoặc nối lại. Kiến trúc và cách tính nằm ở `GAME_SYSTEMS.md`, mục 13.

> Menu `Banh Mi > Rebuild Prototype Scene and Data` dựng lại scene và ghi đè các asset có sẵn. Muốn giữ thay đổi qua Rebuild thì sửa trong `Assets/Scripts/Editor/PrototypeEventBuilder.cs`. Asset mới do bạn tạo không bị xóa, nhưng phải kéo lại vào `Events` của `DailyEventConfig`.

## 1. Tạo một sự kiện
1. Trong `Assets/ScriptableObjects/Events`, chọn `Create > Banh Mi > Daily Event`.
2. Điền phần đầu:

| Trường | Ý nghĩa |
|---|---|
| Id | Mã duy nhất, viết liền không dấu. File lưu dùng mã này nên đừng đổi về sau |
| Display Name, Description | Người chơi nhìn thấy |
| Icon | Hình nhỏ trên dòng sự kiện trong bếp |
| Illustration | Hình lớn trên thẻ sự kiện. Để trống thì dùng Icon |
| Category | Customer, Ingredient, Recipe, Business, Special. Hai sự kiện cùng nhóm không chạy chung ngày |
| Duration Days | Số ngày bán, tính cả ngày đầu |

## 2. Chỉnh tác dụng (`Effects`)

| Trường | Ý nghĩa |
|---|---|
| Type | Thứ được thay đổi |
| Operation | `Multiply` nhân, `Add` cộng thêm |
| Value | Multiply: 1.5 là +50%, 0.8 là −20%. Add: 0.2 là thêm 20 điểm phần trăm |
| Target | Để trống mọi danh sách là áp cho tất cả. `Ingredients` và `Ingredient Types` cộng gộp với nhau; `Recipes` và `Recipe Categories` cũng vậy |
| Minimum Score | Chỉ cho `OrderReward` và `ReputationReward`: điểm bánh tối thiểu |

Ví dụ:

| Muốn | Type | Operation | Value | Target |
|---|---|---|---|---|
| Khách đông gấp rưỡi | CustomerSpawnRate | Multiply | 1.5 | trống |
| Rau giảm 20% | IngredientPrice | Multiply | 0.8 | Ingredient Types: Vegetable, Herb |
| Món trứng được gọi nhiều | RecipeRequestWeight | Multiply | 4 | Recipe Categories: Egg |
| Anh Khoa dễ ghé | SpecialCustomerChance | Add | 0.8 | Customers: Customer_reviewer |

`RecipeRequestWeight` phải có món; `SpecialCustomerChance` phải có khách có hồ sơ. Thiếu thì sự kiện không bao giờ được chọn. Chữ mô tả tác dụng tự sinh từ các số này.

## 3. Chỉnh mục tiêu (tùy chọn)
Bật `Has Objective`, chọn `Objective` (Type, Target, và món hoặc khách nếu loại đó cần) rồi điền `Reward`. Loại `ReachReputationLevel` và `PurchaseUpgrades` không dùng được ở đây.

## 4. Chỉnh lúc xuất hiện

| Trường | Ý nghĩa |
|---|---|
| Is Active | Tắt là không bao giờ được chọn |
| Rarity, Selection Weight | Độ hiếm và trọng số so với sự kiện khác |
| Priority | Số cao được chọn trước |
| Can Repeat | Tắt: chỉ một lần trong cả game |
| Cooldown Days | Số ngày nghỉ sau khi kết thúc |
| Every Days | 0 là ngẫu nhiên; 7 là luôn vào ngày 7, 14, 21… và báo trước một ngày |
| Minimum Day, Maximum Day | Khoảng ngày; Maximum 0 là không giới hạn |
| Minimum Reputation Level, Minimum Shop Level, Minimum Completed Orders | Điều kiện tiến trình |
| Required Recipes | Mọi món ở đây phải có trên thực đơn |

## 5. Đăng ký sự kiện
Chọn `Assets/ScriptableObjects/Events/DailyEventConfig`, kéo asset mới vào `Events`. Cùng chỗ đó:

| Trường | Ý nghĩa |
|---|---|
| Frequency | Từ ngày nào thì có ít nhất, nhiều nhất bao nhiêu sự kiện |
| Rarity Weights | Trọng số từng độ hiếm |
| Different Categories | Bật: sự kiện cùng ngày phải khác nhóm |
| Limits | Hệ số tổng nhỏ nhất và lớn nhất của từng loại tác dụng |
| Price Rounding, Reward Rounding | Làm tròn giá mua và tiền thưởng |
| History Length | Số sự kiện đã qua được nhớ. Nên giữ từ 30, vì thời gian nghỉ dựa vào lịch sử |

## 6. Nối hệ thống

| Object trong scene `Gameplay` | Trường |
|---|---|
| `Systems/DailyEventEffects` | Config = `DailyEventConfig` |
| `Systems/DailyEventManager` | Config, Effects, Orders, Reputation, Upgrades, Progression, Recipes, Visits, Rewards (`MissionRewardManager`), Pick Events = bật |
| `Systems/GameManager` | Events = `DailyEventManager`, Event Effects = `DailyEventEffects` |
| `Systems/SaveManager` | Events = `DailyEventManager` |
| `Systems/IngredientShopManager`, `OrderEvaluator`, `ReputationManager`, `CustomerVisitPlanner`, `DailyMissionManager` | Events = `DailyEventEffects` |

## 7. Nối UI

| Object | Trường |
|---|---|
| `Canvas/EventAnnouncement` (`EventAnnouncementUI`) | Events, Game, Tutorial, Level Up, New Recipe, Interaction, Root, Window, Cards, Title Text, Continue Button |
| `Canvas/DailyEvents` (`DailyEventsUI`) | Events, Interaction, Root, Window, Day Text, Scroll, Cards, Empty Text, History Root, History Text, Close Button |
| `List` trong hai cửa sổ trên (`EventCardListUI`) | Events, Card Prefab = `Prefabs/UI/EventCard` |
| Cha của `EventRow` (`EventIndicatorUI`) | Events, Screen = `DailyEventsUI`, Row = `EventRow`, Button, Icon Image, Name Text, Effect Text, Calm Icon |
| `Canvas/MissionNotice` (`EventNoticeUI`) | Events, Banner |
| Prefab `EventCard` (`EventCardUI`) | Picture Image, Name, Time, Status, Description, Effects Text, Objective Root, Bar, Objective Text, Layout |

`Root` là nền mờ được bật tắt, không phải object chứa script. `Row` cũng không được là object chứa `EventIndicatorUI`.

## 8. Thử bằng tay
Tiến trình chơi trong Editor được lưu như khi chơi thật, và asset giữ mọi thay đổi trong Play Mode. Ghi lại số cũ trước khi sửa.

1. Mở `Assets/Scenes/Gameplay.unity`, chọn `DailyEventConfig`.
2. Ở `Frequency`, sửa dòng đầu thành From Day 2, Minimum 1, Maximum 1.
3. Ở sự kiện muốn thử, đặt `Minimum Day` = 2 và `Priority` = 100.
4. Nhấn Play, bán hết ngày 1 (hoặc Cài đặt > Đóng quầy), sang ngày 2.

| Kiểm tra | Kết quả mong đợi |
|---|---|
| Sáng ngày 2 | Thông báo có hình, tên, thời gian, tác dụng; nhấn Tiếp tục thì vào chợ |
| Phố đông người | Tổng số khách ở thanh trên cùng tăng |
| Chợ rau tươi | Giá cũ gạch ngang, giá mới bên cạnh; tổng tiền dùng giá mới |
| Ngày hội thịt nướng | Màn hình kết quả có dòng "Thưởng sự kiện" với món thịt nướng |
| Ngày tri ân khách | Dòng danh tiếng ghi thêm "(sự kiện +1)" |
| Dòng sự kiện trong bếp | Có tên, thời gian còn lại, tác dụng; bấm vào mở trang chi tiết |
| Dừng Play rồi Play lại | Sự kiện còn nguyên, không báo lần nữa |
| Sang ngày 3 | Tác dụng hết, sự kiện nằm ở mục "Đã qua" |

Nhớ trả `Frequency`, `Minimum Day` và `Priority` về số cũ.

Test tự động: `Window > General > Test Runner`, EditMode `EventTests` và PlayMode `DailyEventTests`.
