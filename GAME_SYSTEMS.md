# Các hệ thống của game

Bánh Mì Việt Nam – Ông Chủ Ẩm Thực Đường Phố. Unity 6 (6000.3), URP, uGUI + TextMeshPro, Input System, màn hình dọc 1080×1920.
Mã nguồn nằm trong `Assets/Scripts`, namespace `BanhMi`. Kế hoạch theo giai đoạn: xem `DEVELOPMENT_PLAN.md`.

## 1. Sơ đồ

```
                       GameManager  (chỉ quyết định thứ tự)
                            │
   CookingManager ──SandwichCompleted──►│
                            ▼
                     OrderEvaluator.Evaluate(order)
                            │  đọc IQualityDataSource:
                            │    CookingManager, BreadToastingController, SpreadingController,
                            │    SliceBowl, IngredientPlacementController
                            │  chấm: QualityCriteriaRater → QualityScoreCalculator
                            │  lời nhận xét: QualityFeedbackGenerator
                            │  tiền: BusinessSettings.GetPayment + RewardConfig
                            ▼
                 sự kiện OrderEvaluated(order, result)
                            ▼
   GameManager.TryCollectPayment ──► DailyReportManager.RecordSale ──► MoneyManager
                            ▼
          OrderManager.CompleteOrder ── sự kiện OrderCompleted(order, result)
              │            │              │               │
         SaveManager  OrderEvaluator  OrderBubbleUI   TutorialManager   ReputationManager (mục 8)
         (lưu)        (lịch sử)       + UIManager                       DailyMissionManager (mục 11)
                                                                        RegularCustomerManager (mục 12)
                            ▼
      CustomerManager (biểu cảm, sự kiện CustomerSatisfied)
                            ▼
      GameManager.ResultReady ──► QualityResultUI ──nút Tiếp tục──► GameManager.ContinueAfterResult
```

## 2. Hệ thống và trách nhiệm

| Hệ thống | Trách nhiệm | Không làm |
|---|---|---|
| `GameManager` | Pha trong ngày, trình tự giao bánh, khách kế tiếp | Chấm điểm, tính giá |
| `OrderManager` | Đơn hiện tại, mã đơn, đóng đơn đúng một lần; hỏi `CustomerVisitPlanner` xem ai tới | Trả tiền, chọn khách |
| `OrderTimer` | Đo thời gian làm bánh, dừng khi mở cửa sổ hoặc hội thoại | Chấm thời gian |
| `CookingManager` | Nội dung ổ bánh, luật thêm/bớt, khóa khi giao | Chấm điểm |
| `Interaction/*` | Nướng, phết, cắt, đặt nhân bằng tay; cung cấp số đo | Biết trọng số hay tiền |
| `CookingProgressEvaluator` | Gợi ý bước tiếp theo | Chấm điểm (đã tách ra) |
| `OrderEvaluator` | Gom số đo, chấm, tính thưởng, giữ 20 kết quả gần nhất | Sửa tiền, kho, UI |
| `DailyReportManager` | Đường duy nhất để tiền ra/vào; sổ sách trong ngày | |
| `MoneyManager` | Số dư | |
| `InventoryManager`, `IngredientShopManager` | Kho, chợ | |
| `BusinessProgressionManager` | Giữ danh sách công thức, nguyên liệu đã mở (nơi duy nhất) | Xét điều kiện công thức, giữ nâng cấp |
| `ShopUpgradeManager` | Giữ cấp của mọi nâng cấp và cấp quán, bán cấp kế tiếp, là nơi duy nhất trả lời chỉ số quán (mục 10) | Biết tới UI |
| `ShopVisuals` | Đổi hình nền, quầy, lò, đồ trang trí theo cấp | Có luật chơi |
| `RecipeUnlockManager` | Xét điều kiện, mở công thức, nhớ ngày mở và món mới, đếm đơn đã phục vụ, thực đơn hôm nay | Biết tới UI |
| `SaveManager`, `SaveFile` | Chép trạng thái ra/vào JSON | Có luật chơi riêng |
| `QualityResultUI` | Hiện kết quả, nút Tiếp tục | Tính toán |
| `ReputationManager` | Điểm danh tiếng, cấp, lịch sử; mỗi đơn tính một lần | Trả thưởng, biết tới UI |
| `ReputationRewardManager` | Trao thưởng từng cấp đúng một lần, trả lời "đã mở khóa chưa" | Tính điểm |
| `ReputationEffects` | Số khách thêm trong ngày, lời khách nhắc tới quán | Tạo hàng khách |
| `DailyMissionManager` | Phát nhiệm vụ mỗi sáng, theo dõi tiến độ qua event, cho nhận thưởng đúng một lần (mục 11) | Chấm điểm, giữ tiền, biết tới UI |
| `MissionRewardManager` | Trao tiền, danh tiếng, nguyên liệu qua các hệ thống giữ chúng (nhiệm vụ và khách quen dùng chung) | Quyết định có được nhận hay không |
| `RegularCustomerManager` | Nhớ từng khách: lượt ghé, tình thân, sở thích đã biết, thưởng đã nhận (mục 12) | Chấm điểm, chọn khách, biết tới UI |
| `CustomerVisitPlanner` | Lên danh sách khách và món của cả ngày, giữ nguyên tới hết ngày | Mở, đóng đơn |
| `DailyEventManager` | Chọn, bắt đầu, kết thúc sự kiện; theo dõi mục tiêu, giữ lịch sử (mục 13) | Tính tác dụng, biết tới UI |
| `DailyEventEffects` | Trả lời giá, số khách, thưởng... khi có sự kiện | Chọn sự kiện, sửa giá trị gốc |
| `CustomerManager` | Khách bước vào, biểu cảm, rời đi (không đổi) | Nhớ khách |

## 3. Sự kiện

Dùng event C# thường, đăng ký trong `OnEnable`, hủy trong `OnDisable`.

| Yêu cầu | Event trong dự án | Tham số |
|---|---|---|
| OnOrderStarted | `OrderManager.OrderStarted` | `OrderData` |
| OnIngredientAdded | `CookingManager.PortionAdded` | nguyên liệu, số lượng mới |
| OnIngredientRemoved | `CookingManager.PortionRemoved` | nguyên liệu, số lượng mới |
| OnCookingActionCompleted | `CookingInteractionManager.ActionCompleted` | `CookingAction`, nguyên liệu (null khi nướng) |
| OnOrderEvaluated | `OrderEvaluator.OrderEvaluated` | `OrderData`, `QualityEvaluationResult` |
| OnOrderCompleted | `OrderManager.OrderCompleted` (đã chấm **và** đã trả tiền) | `OrderData`, `QualityEvaluationResult` |
| OnCustomerSatisfied | `CustomerManager.CustomerSatisfied` | `CustomerData`, `QualityEvaluationResult` |
| OnDayStarted | `GameManager.DayStarted` (không phát khi mở lại ngày đang chơi) | số ngày |
| OnDayEnded | `GameManager.DayEnded` | `DailyReport` |
| Hủy đơn | `OrderManager.OrderCancelled` | `OrderData` |
| Đóng màn hình kết quả | `GameManager.ResultClosed` | – |
| OnReputationChanged | `ReputationManager.ReputationChanged` | `ReputationChange` (điểm và cấp cũ/mới, lý do, đơn hàng) |
| OnReputationLevelChanged | `ReputationManager.LevelChanged` (cả lên và xuống) | `ReputationChange` |
| OnReputationMilestoneReached | `ReputationManager.MilestoneReached` (lần đầu tới mỗi cấp) | số cấp, `ReputationLevelData` |
| OnReputationRewardClaimed | `ReputationRewardManager.RewardClaimed` | số cấp, `ReputationLevelData` |
| Mở khóa nội dung | `ReputationRewardManager.ContentUnlocked` | `ReputationUnlock` |
| OnRecipeUnlocked | `RecipeUnlockManager.RecipeUnlocked` (mỗi món một lần, không phát khi tải game) | `RecipeData` |
| OnRecipeProgressChanged | `RecipeUnlockManager.ProgressChanged` | – |
| OnRecipeBookUpdated | `RecipeUnlockManager.BookUpdated` | – |
| OnRecipeSelected | `RecipeBookUI.RecipeSelected` | `RecipeData` |
| OnShopUpgradePurchased, OnUpgradeLevelChanged | `ShopUpgradeManager.UpgradePurchased` (đã trả tiền và đã áp dụng; không phát khi tải game) | `UpgradeData`, cấp mới |
| OnShopLevelChanged, OnShopStageUnlocked | `ShopUpgradeManager.StageChanged` | `ShopStageData` |
| OnShopStatsChanged | `ShopUpgradeManager.Changed` (cả sau khi tải game) | – |
| Đủ điều kiện nâng cấp | `ShopUpgradeManager.LevelUnlocked` (một lần mỗi cấp) | `UpgradeData`, cấp |
| OnDailyMissionsGenerated | `DailyMissionManager.MissionsGenerated` (chỉ khi phát bộ mới) | số ngày |
| OnMissionProgressChanged | `DailyMissionManager.MissionProgressChanged` | `DailyMissionRuntimeData` |
| OnMissionCompleted | `DailyMissionManager.MissionCompleted` (một lần, không phát khi tải game) | `DailyMissionRuntimeData` |
| OnMissionRewardClaimed | `DailyMissionManager.MissionRewardClaimed` (thưởng đã trao đủ) | `DailyMissionRuntimeData` |
| OnDailyMissionSetChanged | `DailyMissionManager.MissionSetChanged` (ngày mới, game mới, tải game) | – |
| OnCustomerDiscovered | `RegularCustomerManager.CustomerDiscovered` (một lần mỗi người) | `CustomerData` |
| OnCustomerVisitStarted | `RegularCustomerManager.VisitStarted` | `OrderData` |
| OnRegularCustomerReturned | `RegularCustomerManager.CustomerReturned` (mọi khách đã gặp ghé lại) | `CustomerData` |
| OnCustomerVisitCompleted | `RegularCustomerManager.VisitCompleted` (cả khi khách về tay không) | `OrderData`, `CustomerVisitRecord` |
| OnCustomerRelationshipChanged | `RegularCustomerManager.RelationshipChanged` | `RelationshipChange` (điểm và cấp cũ/mới) |
| OnCustomerRelationshipLevelChanged | `RegularCustomerManager.LevelChanged` (cả lên và xuống) | `RelationshipChange` |
| OnCustomerPreferenceDiscovered | `RegularCustomerManager.FavoriteDiscovered`, `PreferenceDiscovered` | `CustomerData`, món hoặc sở thích |
| OnCustomerRewardClaimed | `RegularCustomerManager.RewardClaimed` (quà đã trao xong) | `CustomerData`, số cấp |

| OnEventScheduled | `DailyEventManager.EventScheduled` | `DailyEventData`, `DailyEventRuntimeData` (sáu event này đều vậy) |
| OnEventActivated, OnEventExpired | `EventActivated`, `EventExpired` | như trên |
| OnEventProgressUpdated | `EventProgressChanged` | như trên |
| OnEventCompleted, OnEventRewardGranted | `EventCompleted`, `EventRewardGranted` (một lần mỗi sự kiện) | như trên |
| Vẽ lại giao diện, lưu | `DailyEventManager.Changed` (cả sau khi tải game) | – |

Các event khách quen và sự kiện hằng ngày không phát khi tải game, trừ `Changed` để giao diện vẽ lại.

Hai event thêm/bớt nguyên liệu có sẵn từ trước nên giữ tên cũ, không tạo event trùng. Cấp nâng cấp chỉ đổi khi mua, và cấp quán chỉ đổi khi lên đời, nên hai cặp tên của quán dùng chung một event.

## 4. Dữ liệu

| Loại | Ở đâu |
|---|---|
| Cấu hình tĩnh (ScriptableObject) | `IngredientData`, `RecipeData`, `RecipeUnlockData`, `CustomerData`, `CustomerProfileData`, `RegularCustomerConfig`, `CustomerFeedbackData`, `ToastSettings`, `CuttingSettings`, `BusinessSettings`, `ProgressionData`, `UpgradeData`, `ShopStageData`, `QualityEvaluationConfig`, `QualityFeedbackData`, `RewardConfig`, `ReputationConfig`, `DailyMissionData`, `DailyMissionConfig`, `DailyEventData`, `DailyEventConfig` |
| Trạng thái khi chơi (class C#) | `OrderData`, `Sandwich`, `CookingQualityData`, `QualityEvaluationResult`, `DailyReport`, `OrderReward`, `RecipeRuntimeData`, `ShopUpgradeRuntimeData`, `DailyMissionRuntimeData`, `CustomerRuntimeData`, `CustomerVisitRecord`, `VisitPlan`, `DailyEventRuntimeData` (từ `RecipeRuntimeData` trở đi cũng được lưu) |
| Dữ liệu lưu | `SaveData` (JSON, có bản `.bak`) |

Lưu hiện có: tiền, kho, ngày, số khách, pha, đơn kế tiếp, mở khóa, nâng cấp, hướng dẫn, sổ trong ngày (có điểm và tiền thưởng), 20 kết quả chấm gần nhất, danh tiếng và số khách thêm trong ngày, nhiệm vụ, khách quen và danh sách khách của ngày, sự kiện hằng ngày. File lưu cũ vẫn mở được. Hệ thống mới chỉ cần thêm trường vào `SaveData`, rồi chép ra/vào trong `SaveManager.Capture` và `Apply`.

## 5. Chấm điểm

`Điểm = Tổng(trọng số × điểm) / Tổng(trọng số)`, chỉ tính tiêu chí áp dụng được.

| Tiêu chí | Trọng số | Cách chấm | Khi nào bỏ qua |
|---|---|---|---|
| Đúng nguyên liệu | 30 | % loại có mặt; −20 cho mỗi loại không ai gọi | – |
| Đúng số lượng | 15 | Trung bình từng loại nhân theo độ lệch | Món chỉ có đồ phết |
| Nướng bánh | 15 | Chưa nướng 0, non 40, hơi non 70, vàng 100, hơi sậm 70, cháy 0 | Không có số đo |
| Phết bơ / Phết pate / Sốt mayonnaise | 10 mỗi loại | Đủ và đều 100, hơi thiếu 80, thiếu, dồn một bên hoặc quá nhiều 55, gần như không 20, không có 0 | Khách không gọi |
| Cắt rau củ | 10 | Mỗi lát: chuẩn 100, hơi lệch 75, lệch nhiều 40; không cắt 0 | Món không có dưa leo |
| Cách xếp nhân | 5 | Trừ điểm khi lòi ra ngoài, chồng cùng một loại, dồn một chỗ | Không đặt miếng nào |
| Thời gian | 5 | ≤75 giây 100, ≤120 giây 80, ≤200 giây 50, lâu hơn 0 (nhân với độ kiên nhẫn) | Không đo |

Xếp loại: 90 Xuất sắc (3 sao), 75 Ngon (2 sao), 50 Tạm được (1 sao), dưới 50 Chưa đạt.

Tiền: giá bán (vẫn giảm khi sai nhân theo `BusinessSettings`) + thưởng 10% từ 90 điểm hoặc 5% từ 75 điểm + 1.000đ khi đạt 100. Sai món đến mức bị trừ giá thì không có thưởng.

### Chống trả tiền hai lần
1. `CookingManager` khóa ngay khi giao.
2. `OrderData.Evaluation` chỉ được gán một lần.
3. `GameManager.TryCollectPayment` chỉ trả tiền khi đơn vẫn là đơn hiện tại, sau đó đóng đơn.

## 6. Chỉnh trong Inspector

| Muốn đổi | Mở asset (trong `Assets/ScriptableObjects`) |
|---|---|
| Trọng số, mức xếp loại, dung sai số lượng, điểm từng mức, thời gian | `Quality/QualityEvaluationConfig` |
| Câu nhận xét | `Quality/QualityFeedback` (`{ingredient}`, `{actual}`, `{expected}`) |
| Tiền thưởng | `Quality/RewardConfig` |
| Thời điểm vàng / sậm / cháy | `Settings/ToastSettings` |
| Độ dày lát cắt | `Settings/CuttingSettings` |
| Độ phủ lý tưởng và tối đa của bơ, pate, sốt | `Ingredients/Ingredient_…` → Spread |
| Lời khách, độ kiên nhẫn | `Customers/Feedback_…`, `Customers/Customer_…` |

**Chú ý:** menu `Banh Mi > Rebuild Prototype Scene and Data` ghi lại scene, prefab và các giá trị mặc định (trọng số, xếp loại, câu nhận xét, mức thưởng %, lời khách, độ phủ). Nếu đã chỉnh tay, hãy sửa cả trong `Assets/Scripts/Editor/PrototypeQualityBuilder.cs` (danh tiếng: `PrototypeReputationBuilder.cs`, công thức: `PrototypeRecipeBuilder.cs`) hoặc đừng chạy menu này.

### Tạo asset mới
Chuột phải trong cửa sổ Project > `Create > Banh Mi`, chọn `Quality Evaluation Config`, `Quality Feedback`, `Reward Config` hoặc `Customer Feedback`. Ba loại đầu được gán ở `Systems/OrderEvaluator`; cấu hình chấm điểm còn phải gán ở `Canvas/QualityResult`. Lời khách được gán ở `CustomerData > Feedback`.

### Thêm một thao tác nấu mới vào phần chấm điểm
1. Thêm phần số đo vào `CookingQualityData`; để null nghĩa là "chưa đo".
2. Cho controller thực hiện `IQualityDataSource`, rồi thêm nó vào `Systems/OrderEvaluator > Sources`.
3. Thêm giá trị vào cuối `QualityCriterionId` và một hàm chấm trong `QualityCriteriaRater`.
4. Thêm dòng tiêu chí trong `QualityEvaluationConfig`, và câu nhận xét nếu cần. Màn hình kết quả có sẵn 9 dòng.

## 7. Scene `Gameplay`

- `Systems`: thêm `OrderEvaluator`, `OrderTimer`.
- `Canvas/QualityResult`: màn hình kết quả mới, thay thẻ điểm nhỏ `QualityResult` từng nằm trong khu nấu.
- `Systems`: thêm `ReputationManager`, `ReputationRewardManager`, `ReputationEffects`.
- Hàng `ReputationBar` nằm giữa thanh trên cùng và khu khách. `CustomerArea/ReputationNote` là nhãn cộng/trừ điểm.
- `Canvas/ReputationDetails` (bảng danh tiếng) và `Canvas/ReputationLevelUp` (màn hình lên cấp).
- `Systems/RecipeUnlockManager`; `Canvas/RecipeBook` (sổ công thức) và `Canvas/RecipeUnlocked` (thông báo món mới). Nút mở sổ: `RecipeBookButton` ở hàng danh tiếng, `ShopRecipeBookButton` ở cửa hàng.

## 8. Danh tiếng

```
OrderCompleted / OrderCancelled ──► ReputationManager ──ReputationChanged──► ReputationBarUI (nhãn cộng/trừ)
                                       │  │  └─LevelChanged────► ReputationLevelUpUI (ghi nhớ cấp cũ)
                                       │  └─MilestoneReached───► ReputationRewardManager ──► tiền, mở khóa
                                       │                    └──► ReputationLevelUpUI (hiện sau màn hình kết quả)
                                       └─Changed──► SaveManager, các UI
```

### Điểm

| Tình huống | Điểm |
|---|---|
| Xuất sắc / Ngon / Tạm được / Chưa đạt | +5 / +3 / +1 / −2 |
| Khách chờ quá lâu (điểm thời gian bằng 0) | thêm −1 |
| Đóng quầy khi khách đang chờ | −1 |
| `CustomerData > Reputation Influence` | nhân điểm theo xếp loại (Anh Khoa: ×2) |

Một đơn không trừ quá 4 điểm; tổng điểm không xuống dưới 0. Danh tiếng không mua được bằng tiền.

### Cấp

| Cấp | Điểm | Khách | Tiền thưởng | Mở khóa |
|---|---|---|---|---|
| 1 Quán Mới Mở | 0 | ×1 | – | – |
| 2 Quán Được Chú Ý | 50 | ×1,1 | 20.000đ | Khách Chị Mai, bánh mì thịt nguội |
| 3 Quán Đông Khách | 150 | ×1,2 | 40.000đ | Bánh mì gà |
| 4 Quán Ruột Khu Phố | 300 | ×1,35 | 60.000đ | Khách Anh Khoa, bánh mì đặc biệt (còn cần 3 công thức khác), đơn đặc biệt (sắp ra mắt) |
| 5 Thương Hiệu Nổi Tiếng | 500 | ×1,5 | 100.000đ | Trang trí quầy cao cấp (nâng cấp `decoration` cấp 2, còn cần quán cấp 3) |

- Cấp luôn được tính từ điểm, không lưu riêng. Tụt cấp vẫn giữ thưởng và nội dung đã mở; lên lại không nhận thưởng lần hai.
- Tiền thưởng ghi vào mục "Tiền được tặng", không tính là lãi.
- Số khách thêm được chốt đầu ngày và được lưu, nên đổi cấp giữa ngày không làm đổi hàng khách. Phần lẻ được cộng dồn: 4 khách × 1,1 là thêm 2 khách mỗi 5 ngày.
- Lời khách: cứ 2 đơn có một khách nhắc tới danh tiếng. Tổng 3 thay đổi gần nhất âm thì khách tỏ ra ngần ngại.

### Lưu
`SaveData.reputation`: `points`, `lifetimeEarned`, `highestLevel`, `claimedLevels`, `lastOrderId`, `history` (20 thay đổi gần nhất). `SaveData.extraCustomers`: số khách thêm của ngày đang chơi. File cũ thiếu hai trường này thì bắt đầu từ 0 điểm, cấp 1. `version` vẫn là 1 vì chỉ thêm trường.

Chống cộng hai lần: mã đơn chỉ tăng, nên đơn có mã ≤ `lastOrderId` bị bỏ qua, kể cả sau khi mở lại game.

### Chỉnh trong Inspector
Tất cả nằm trong `Assets/ScriptableObjects/Reputation/ReputationConfig`. Asset này phải được gán ở `Systems/ReputationManager > Config`. Tạo asset mới: `Create > Banh Mi > Reputation Config`. Bảng danh tiếng có sẵn 5 dòng; thêm cấp thứ 6 thì nhân bản một dòng trong `ReputationDetails` và gán vào `Rows`.

### Nối hệ thống sau này
- Hỏi `ReputationRewardManager.IsUnlocked("special_orders")`, hoặc nghe `ContentUnlocked`. Khi tính năng đã có, bật `Available` trong config để bỏ chữ "sắp ra mắt".
- Điều kiện theo danh tiếng: đọc `ReputationManager.Points`, `Level`, `HighestLevel`.
- Loại khách mới (gia đình, sinh viên…): tạo `CustomerData`, rồi thêm một unlock kiểu `Customer`.

## 9. Công thức và mở khóa

```
OrderCompleted ─────┐
ReputationChanged ──┤                          ┌─ RecipeUnlockRules (so điều kiện, không đụng scene)
DayStarted ─────────┼─► RecipeUnlockManager ───┤
DayEnded ───────────┤                          └─ BusinessProgressionManager.UnlockRecipe
Tải game xong ──────┘                                (thêm công thức + nguyên liệu nó cần)
                                                          │ RecipeUnlocked
        SaveManager ◄── BookUpdated ── RecipeUnlockManager ◄┘
        RecipeBookUI ◄─ BookUpdated, ProgressChanged
        RecipeUnlockedUI ◄─ RecipeUnlocked (đợi đóng màn hình kết quả và màn hình lên cấp)
        OrderManager ── CollectMenu ──► chỉ các món đang có trong thực đơn
```

### Các món

| ID | Món | Giá | Điều kiện |
|---|---|---|---|
| `classic`, `grilled_pork`, `spicy` | Truyền thống, Thịt nướng, Cay | 25.000đ, 32.000đ, 28.000đ | Có sẵn |
| `cold_cuts` | Thịt nguội | 34.000đ | 50 danh tiếng |
| `egg` | Trứng | 33.000đ | 10 đơn đã phục vụ |
| `meatball` | Xíu mại | 38.000đ | Ngày 3 |
| `chicken` | Gà | 40.000đ | 150 danh tiếng |
| `special` | Đặc biệt | 55.000đ | 300 danh tiếng, và đã mở `cold_cuts`, `egg`, `chicken` |

Ba nguyên liệu mới (trứng ốp la, xíu mại, thịt gà) đặt bằng tay như chả lụa, và chỉ xuất hiện khi có món cần tới.

### Luật
- Mọi điều kiện được đánh dấu phải đạt cùng lúc. Các món đủ điều kiện mở trong cùng một lần xét; món này là điều kiện của món kia cũng được.
- Đã mở thì không bao giờ khóa lại, kể cả khi danh tiếng giảm.
- Mở khi quầy đang bán hoặc ở báo cáo cuối ngày: khách gọi món **từ ngày hôm sau**, để người chơi kịp mua nguyên liệu. Mở vào buổi sáng: bán ngay hôm đó.
- Khách ưu tiên gọi món mà kho đủ, hoặc quán còn đủ tiền mua phần thiếu (`IngredientShopManager.CanSupply`). Không món nào làm được thì theo thứ tự thực đơn.

### Dữ liệu
- `RecipeData`: thông tin cố định của món. `Unlock` để trống nghĩa là có sẵn từ đầu.
- `RecipeUnlockData`: điều kiện. Không chứa ID công thức, vì `RecipeData > Unlock` đã trỏ tới nó.
- `RecipeRuntimeData`: `recipeId`, `unlockedDay`, `menuDay`, `announced` (đã xác nhận thông báo), `isNew` (chưa xem trang món). Chỉ có cho món mở trong lúc chơi. Trạng thái "đã mở" chỉ nằm ở `BusinessProgressionManager`.

### Lưu
`SaveData.unlockedRecipes` (có từ trước), `recipes` (danh sách `RecipeRuntimeData`), `completedOrders`, `currentRecipe` (món khách đang chờ). File cũ thiếu `completedOrders` thì dùng `orderIndex`, tức số thứ tự đơn kế tiếp, nên có thể lệch một đơn hoặc tính cả đơn đã hủy. Món đủ điều kiện sẽ mở và báo một lần ngay khi tải. `version` vẫn là 1.

### Tạo một công thức
1. Project > chuột phải > `Create > Banh Mi > Recipe`, đặt trong `Assets/ScriptableObjects/Recipes`.
2. Điền `Id` (duy nhất, không đổi về sau), `Display Name`, `Description`, `Order Line`, `Icon`, `Preview Image`, `Difficulty`, `Category`, `Estimated Seconds`, `Sell Price`.
3. `Ingredients`: chọn nguyên liệu và số lượng, tối đa 9 loại (trang công thức có 10 ô, một ô là bánh mì). Đồ phết để số lượng 1. Dưa leo thì chọn lát dưa leo.
4. `Preparation Steps`: mỗi dòng một bước, không cần đánh số.
5. Thêm asset vào `ProgressionData > Recipes`. Thứ tự ở đây là thứ tự trong sổ và trong thực đơn.
6. Nguyên liệu phải có trong `IngredientCatalog`. Nguyên liệu mới đặt `Unlock Level` là 2 để ẩn tới khi có món cần.

### Tạo điều kiện mở khóa
1. `Create > Banh Mi > Recipe Unlock`.
2. `Conditions`: đánh dấu một hoặc nhiều loại. Chỉ số của loại được đánh dấu mới được dùng.
3. Điền `Required Reputation`, `Required Day`, `Required Completed Orders`, `Required Money` (chỉ cần có đủ, không bị trừ) hoặc `Required Recipes`.
4. Kéo asset vào `RecipeData > Unlock`. Không đánh dấu loại nào nghĩa là món chỉ mở bằng nâng cấp quán (`Unlocked Recipes` của một cấp). Loại `Shop Level` mở món khi quán đạt cấp `Required Shop Level`.
5. Nếu mở theo danh tiếng, sửa cả dòng giới thiệu ở `ReputationConfig > Unlocks` để màn hình lên cấp nói đúng. Dòng đó chỉ để hiển thị; một test EditMode báo lỗi khi hai nơi lệch nhau.

### Nối trong Inspector (menu Rebuild đã làm sẵn)

| Object | Trường |
|---|---|
| `Systems/RecipeUnlockManager` | `Progression`, `Reputation`, `Orders`, `Game`, `Progress`, `Money` |
| `Systems/OrderManager` | `Recipe Book` = `RecipeUnlockManager` |
| `Systems/SaveManager` | `Recipes` = `RecipeUnlockManager` |
| `Canvas/RecipeBook` (`RecipeBookUI`) | `Recipes`, `Interaction`, `Root`, `Window`, `List View`, `Count Text`, `Scroll`, `Card Prefab` = `Prefabs/UI/RecipeCard`, `Page`, `Back Button`, `Back Label` |
| `RecipePage` (`RecipePageUI`) | `Catalog`, ảnh, chữ, và 10 ô `Ingredients` (ô đầu là bánh mì) |
| `Canvas/RecipeUnlocked` (`RecipeUnlockedUI`) | `Recipes`, `Game`, `Level Up`, `Interaction`, ảnh, chữ, `Confirm Button` |
| Nút mở sổ bất kỳ (`RecipeBookButtonUI`) | `Recipes`, `Book`, `Button`, `Badge`, `Count Text` |

Thêm nút mở sổ ở nơi khác: gắn `RecipeBookButtonUI` vào nút rồi gán 5 trường trên, không cần code.

## 10. Nâng cấp quán

```
UpgradeScreenUI ── TryPurchase(nâng cấp, cấp muốn mua) ──► ShopUpgradeManager
                                                             │ kiểm tra: cấp, điều kiện, tiền
                                                             │ tăng cấp ─► DailyReportManager.TryPayUpgrade ─► MoneyManager
                                                             │ tiền không trừ được ─► trả cấp về như cũ
                                                             ▼
      Changed ─► TopBarUI, IngredientShopUI, UpgradeScreenUI, ShopVisuals, SaveManager
      UpgradePurchased ─► RecipeUnlockManager (xét món mở theo cấp quán)
      GetStat(chỉ số) ◄── GameManager, ReputationEffects, IngredientShopManager, OrderEvaluator, các thao tác nấu
```

### Chỉ số
Giá trị = giá trị gốc trong `BusinessSettings` + tổng `Bonuses` của mọi cấp đã mua. Tổng được tính lại từ danh sách cấp mỗi lần hỏi, không cộng dồn vào đâu cả, nên tải game hay hỏi nhiều lần không thể áp dụng hai lần. ScriptableObject không bao giờ bị sửa lúc chơi.

| `ShopStat` | Gốc | Nơi dùng |
|---|---|---|
| `CustomersPerDay` | 4 | `GameManager`: số khách trong ngày, tức hàng khách |
| `CustomerAttraction` | 1 | `ReputationEffects.PlanDay`: cộng với phần thêm của danh tiếng (1,2 và +10% thành 1,3), chốt đầu ngày |
| `StorageCapacity` | 30 | `IngredientShopManager`: số phần tối đa **mỗi loại** khi mua. Không bao giờ bỏ bớt hàng đang có |
| `ToastingSpeed` | 1 | `BreadToastingController`: tốc độ trước khi bánh vàng |
| `GoldenTime` | 1 | `BreadToastingController`: thời gian bánh vàng giòn trước khi cháy |
| `CuttingTolerance` | 1 | `CucumberCuttingController`: độ nghiêng của nhát cắt còn được nhận |
| `SpreadLength` | 1 | `SpreadingController`: quãng phết của một lần lấy |
| `CustomerPatience` | 1 | `OrderEvaluator`: mốc thời gian của tiêu chí Thời gian |

Dụng cụ chỉ giúp thao tác dễ hoặc nhanh hơn, không tự cộng điểm chất lượng.

**Chưa có tác dụng, vì game chưa có cơ chế tương ứng:**
- Phục vụ nhiều khách cùng lúc (`Service Efficiency`): quầy chỉ có một đơn mỗi lúc. Hàng khách được hiểu là số khách của ngày.
- Tốc độ chiên, hấp: chỉ có thao tác nướng bánh.
- `Shop Appearance Level`: không phải chỉ số riêng; dùng `ShopUpgradeManager.ShopLevel`.

Thêm chỉ số: thêm giá trị vào **cuối** `ShopStat`, thêm chữ ở `UpgradeFormat.Bonus`, giá trị gốc ở `BusinessSettings.GetBaseValue` nếu khác 1, rồi cho hệ thống liên quan gọi `GetStat`.

### Các nâng cấp

| ID | Tab | Cấp: giá → tác dụng (điều kiện) |
|---|---|---|
| `bigger_sign` Biển hiệu | Cơ sở | 1: 60.000đ → +2 khách. 2: 130.000đ → +5% sức hút (quán 2). 3: 260.000đ → +5% (quán 3, 150 danh tiếng) |
| `storage` Tủ nguyên liệu | Cơ sở | 1: 40.000đ → +15 chỗ. 2: 90.000đ → +20 (quán 2). 3: 200.000đ → +30 (quán 3) |
| `decoration` Trang trí quầy | Cơ sở | 1: 70.000đ → +5% sức hút (30 danh tiếng). 2: 320.000đ → +5%, +10% kiên nhẫn (500 danh tiếng, quán 3) |
| `faster_oven` Lò nướng | Thiết bị | 1: 50.000đ → +25% tốc độ. 2: 120.000đ → +25%, +25% thời gian vàng (quán 2). 3: 260.000đ → +50%, +25% (quán 3) |
| `chef_knife` Dao thái | Thiết bị | 1: 45.000đ → +15%. 2: 110.000đ → +15% (100 danh tiếng) |
| `butter_knife` Dao phết và chai sốt | Thiết bị | 1: 40.000đ → +25%. 2: 100.000đ → +25% (quán 2). 3: 220.000đ → +50% (quán 4) |
| `waiting_area` Ghế chờ | Phục vụ | 1: 50.000đ → +15%. 2: 120.000đ → +15% (quán 2). 3: 240.000đ → +20% (quán 4) |
| `menu_board` Bảng thực đơn | Phục vụ | 1: 60.000đ → +5% sức hút (món trứng). 2: 180.000đ → +5% (món gà, quán 3) |
| `serving_counter` Quầy phục vụ | Phục vụ | 1: 110.000đ → +1 khách (quán 2, ghế chờ 1) |

### Năm cấp quán

| Cấp | Tên | Giá | Điều kiện | Tác dụng |
|---|---|---|---|---|
| 1 | Xe Bánh Mì Nhỏ | – | – | – |
| 2 | Xe Bánh Mì Mới | 120.000đ | 50 danh tiếng, ngày 3 | +10 chỗ, +5% kiên nhẫn |
| 3 | Sạp Bánh Mì | 300.000đ | 150 danh tiếng, ngày 6, biển hiệu 2 | +15 chỗ, +5% sức hút |
| 4 | Tiệm Bánh Mì | 650.000đ | 300 danh tiếng, ngày 10, lò 2, món thịt nguội | +1 khách, +20 chỗ |
| 5 | Thương Hiệu Bánh Mì | 1.200.000đ | 500 danh tiếng, ngày 15, quầy phục vụ 1, món đặc biệt | +5% sức hút, +10% kiên nhẫn, +30 chỗ |

Cấp quán là một nâng cấp bình thường (`shop_stage`), nên dùng chung luật mua, lưu và điều kiện. Cấp quán = 1 + cấp của nó.

### Dữ liệu
- `UpgradeData`: phần cố định của một nâng cấp và danh sách `Levels` (giá, tác dụng, điều kiện, món hoặc nguyên liệu mở kèm).
- `ShopStageData`: tên, mô tả, điểm mới, hình của một cấp quán. Giá và điều kiện nằm ở `Upgrade_shop_stage`.
- `ShopUpgradeRuntimeData`: `upgradeId`, `level`, `moneySpent`, `unlockedLevel` (cấp cao nhất từng đủ điều kiện; giảm danh tiếng về sau không khóa lại).
- Phần `ShopData` (cấp, loại, tên quán, tổng số nâng cấp) không lưu riêng mà đọc từ `ShopUpgradeManager`: `ShopLevel`, `Stage`, `TotalUpgrades`, `TotalMoneySpent`.

### Lưu
`SaveData.shopUpgrades` là danh sách `ShopUpgradeRuntimeData`. Trường cũ `upgrades` (chỉ có ID) vẫn được ghi; file chỉ có trường cũ thì mỗi ID thành cấp 1. ID không còn trong game bị bỏ qua. `version` vẫn là 1.

### Tạo một nâng cấp
1. `Create > Banh Mi > Shop Upgrade`, đặt trong `Assets/ScriptableObjects/Progression`.
2. Điền `Id` (duy nhất, không đổi về sau), `Display Name`, `Description`, `Icon`, `Preview Image` (để trống thì dùng icon), `Category`, bật `Available`.
3. `Levels`: mỗi dòng là một cấp, số dòng là cấp tối đa. Điền `Price`; `Bonuses` là phần **cộng thêm** của riêng cấp đó (0,2 nghĩa là +20% với chỉ số có gốc là 1).
4. `Requirements` của cấp: `Reputation`, `Business Day`, `Shop Level`, `Upgrades`, `Recipes`. Để 0 hoặc trống nghĩa là không cần.
5. Thêm asset vào `BusinessProgression > Upgrades`. Thứ tự ở đây là thứ tự trên màn hình.

Menu `Banh Mi/Rebuild Prototype Scene and Data` ghi lại số liệu mặc định từ `PrototypeUpgradeBuilder`. Muốn giữ số đã chỉnh thì sửa ở đó, hoặc đừng chạy menu này.

### Gán hình
- Cấp quán: `ScriptableObjects/Progression/Stage_*`: `Preview Image` (640×500), `Background` (1440×1400), `Counter` (64×220, cắt lát giống `Environment/counter`). Để trống thì giữ hình của scene.
- Thiết bị, đồ trang trí: `UpgradeData > Scene Sprites`, dòng đầu là hình của cấp 1. Hiện dùng cho lò nướng và đồ trang trí.
- Vật mới trong scene: thêm `Image`, rồi thêm một dòng trong `Systems/ShopVisuals > Pictures` (`Upgrade`, `Image`, `Hidden At Start`).
- Hình hiện có là hình vẽ riêng cho bản thử, thay bằng cách gán sprite khác. Biển hiệu nằm trong hình nền của cấp quán, nên nâng cấp Biển hiệu chưa đổi hình riêng trong scene.

### Nối trong Inspector (menu Rebuild đã làm sẵn)

| Object | Trường |
|---|---|
| `Systems/ShopUpgradeManager` | `Data` = `BusinessProgression`, `Settings` = `BusinessSettings`, `Money`, `Accounts`, `Reputation`, `Progress`, `Progression`, `Game` |
| `GameManager`, `IngredientShopManager`, `ReputationEffects`, `RecipeUnlockManager`, `OrderEvaluator`, `SaveManager`, `TopBarUI`, ba bộ điều khiển nướng/phết/cắt | `Upgrades` = `ShopUpgradeManager` |
| `IngredientShopUI` | `Shop Upgrades` = `ShopUpgradeManager` (`Upgrades` là màn hình nâng cấp) |
| `BusinessProgression` | `Upgrades`, `Stages` (5 dòng), `Stage Upgrade` = `Upgrade_shop_stage` |
| `Canvas/Upgrades` (`UpgradeScreenUI`) | `Upgrades`, `Reputation`, `Money`, `Interaction`, `Confirm`, `Success`, `Toast`, `Root`, `Window`, `Info`, `Scroll`, `Item Prefab` = `Prefabs/UI/UpgradeItem`, `Close Button`, `Tabs` (4 nút theo thứ tự `UpgradeCategory`) |
| `ShopInfo` (`ShopInfoUI`) | Ảnh, chữ, `Progress Bar` |
| `UpgradeSuccess` (`UpgradeSuccessUI`) | `Interaction`, `Root`, `Window`, `Glow`, ảnh, chữ, `Continue Button` |
| `Systems/ShopVisuals` | `Upgrades`, `Background` = `StreetBackground`, `Counter`, `Pictures` |

## 11. Nhiệm vụ hằng ngày

```
GameManager.DayStarted ─► DailyMissionManager.EnsureMissions
                            │ ngày này đã có nhiệm vụ? ─► thôi
                            │ bỏ nhiệm vụ cũ chưa xong hoặc đã nhận thưởng, GIỮ cái xong mà chưa nhận
                            │ DailyMissionSelector.Select(kho nhiệm vụ, tình hình hôm nay)
                            ▼
OrderManager.OrderCompleted ───────┐
ShopUpgradeManager.UpgradePurchased ├─► MissionEvent ─► MissionObjectiveRule.Apply ─► tiến độ ─► MissionCompleted
ReputationManager.ReputationChanged ┘
                            ▼
DailyMissionsUI nút Nhận ─► TryClaim ─► đánh dấu đã nhận ─► MissionRewardManager.Grant
                                          ├─ DailyReportManager.ReceiveGift ─► MoneyManager
                                          ├─ InventoryManager.Add
                                          └─ ReputationManager.AddReward
```

### Dữ liệu
- `DailyMissionData` (asset, cố định): ID, tên, mô tả, hình, nhóm, độ khó, danh sách `Objectives`, `Reward`, `Is Active`, `Is Repeatable`, `Minimum Day`.
- `MissionObjective`: loại, mục tiêu, và các giới hạn tùy chọn: công thức, khách, điểm tối thiểu, xếp loại tối thiểu, nâng cấp. Giới hạn dùng được cho mọi loại về đơn hàng, ví dụ "bán 1 ổ trứng từ 80 điểm".
- `DailyMissionConfig` (asset): kho nhiệm vụ và cách chọn.
- `DailyMissionRuntimeData`: `missionId`, `assignedDay`, tiến độ và mục tiêu của từng phần, `isCompleted`, `isRewardClaimed`. Mục tiêu được chốt lúc phát, nên chỉnh số trong asset không làm xê dịch nhiệm vụ đang chạy.
- Không lưu giờ hoàn thành: chưa có tính năng nào cần tới.

### Chọn nhiệm vụ
Mặc định 3 nhiệm vụ: 1 Dễ, 1 Vừa, 1 Khó (`Slots`). Trước hết loại những nhiệm vụ không làm được hôm nay. `OrderManager` đi theo vòng cố định nên biết trước món và khách sắp tới (`GetUpcoming`, `GetUpcomingCustomers`); mục tiêu phải nằm trong khả năng đó. Vì vậy món chưa mở, khách chưa tới quán, số đơn quá số khách, nâng cấp chưa đủ điều kiện hay chưa đủ tiền đều không bao giờ được chọn.

Trong số còn lại, chọn ngẫu nhiên giữa những nhiệm vụ tốt nhất: ưu tiên không trùng hôm trước, rồi khác nhóm với cái đã chọn, rồi không quá dễ (`Minimum Effort`). Thiếu nhiệm vụ của một độ khó thì lấy độ khó khác (`Allow Other Difficulties`); vẫn thiếu thì phát ít hơn.

Hai trường hợp nhiệm vụ có thể thành không kịp làm giữa ngày: người chơi hết nguyên liệu của món đó, hoặc danh tiếng vừa lên cấp làm có thêm khách mới trong vòng. Nhiệm vụ không xong chỉ mất đi, không bị phạt.

### Tính tiến độ

| `MissionObjectiveType` | Đếm gì | Từ đâu |
|---|---|---|
| `CompleteOrders` | Đơn đã giao và trả tiền | `OrderCompleted` |
| `EarnMoney` | Tiền khách trả, có cả tiền thưởng chất lượng | `result.reward.Total`. Quà, thưởng nhiệm vụ, chi tiêu không tính |
| `QualityOrders` | Đơn đạt `Minimum Score` hoặc `Minimum Rating` | `result.score`, `result.rating` |
| `PrepareRecipe` | Đơn của một công thức | `order.Recipe` |
| `DifferentRecipes` | Số món khác nhau | `order.Recipe` |
| `ServeCustomer` | Đơn của một khách | `order.Customer` |
| `FlawlessOrders` | Đơn không bị góp ý | `result.mistakes` rỗng |
| `ReachReputationLevel` | Điểm danh tiếng so với mốc của cấp. `Target` = 0: cấp kế tiếp | `ReputationChanged` |
| `PurchaseUpgrades` | Cấp nâng cấp đã mua | `UpgradePurchased` |

Nhiều dòng trong `Objectives` = nhiệm vụ tổng hợp, xong khi mọi dòng đều xong.

Chống tính hai lần: mã đơn chỉ tăng, nên đơn có mã không lớn hơn `lastOrderId` bị bỏ qua, cả sau khi tải game. Món và cấp nâng cấp được nhớ theo tên trong `counted`.

### Nhận thưởng
`TryClaim` từ chối khi chưa xong, đã nhận, hoặc nhiệm vụ không thuộc game này. Nếu được, nhiệm vụ bị đánh dấu **trước**, rồi mới trao; bấm liên tiếp chỉ được một lần. Từng phần thưởng được ghi sổ trước khi báo cho nơi khác, nên một nơi nhận tin bị lỗi không làm mất phần còn lại. File chỉ được ghi một lần ở cuối khung hình, có cả dấu đã nhận lẫn phần thưởng.

Tiền thưởng vào mục "Tiền được tặng" của báo cáo, không phải doanh thu hay lãi. Mức mặc định: Dễ 5.000đ; Vừa 10.000đ và 1 danh tiếng; Khó 20.000đ và 3 danh tiếng. `Đổi món` cho thêm 3 bánh mì.

### Qua ngày
- Nhiệm vụ thuộc về ngày kinh doanh, không theo đồng hồ thật.
- Buổi tối vẫn nhận được thưởng, từ nút trên bảng kết quả ngày.
- Sáng hôm sau có bộ mới. Phần thưởng chưa nhận của các ngày trước nằm đầu danh sách, ghi "Xong từ ngày N", không hết hạn.

### Lưu
`SaveData.dailyMissions`: `day`, `lastOrderId`, `missions`, `previousIds`, `finishedIds` (cho nhiệm vụ không lặp lại). File cũ có `day` = 0 nên được phát nhiệm vụ cho phần còn lại của ngày đang chơi; file lưu lúc đã đóng quầy thì chờ sáng hôm sau. Nhiệm vụ có ID không còn trong kho bị bỏ. `version` vẫn là 1.

### Tạo một nhiệm vụ
1. `Create > Banh Mi > Daily Mission`, đặt trong `Assets/ScriptableObjects/Missions`.
2. Điền `Id` (duy nhất, không đổi về sau), `Display Name`, `Description`, `Icon`, `Category`, `Difficulty`; bật `Is Active`.
3. `Objectives`: chọn `Type` và `Target`. `PrepareRecipe` cần `Recipe`, `ServeCustomer` cần `Customer`, `QualityOrders` cần `Minimum Score` hoặc `Minimum Rating`; thiếu thì nhiệm vụ không bao giờ được chọn. `Unit` là chữ sau con số, để trống thì dùng chữ mặc định.
4. `Reward`: `Money`, `Reputation`, `Ingredients`. Thẻ nhiệm vụ hiện được ba loại.
5. `Minimum Day` nếu chỉ muốn xuất hiện từ một ngày nào đó. Tắt `Is Repeatable` nếu chỉ làm được một lần.
6. Thêm asset vào `DailyMissionConfig > Missions`.

Đổi số nhiệm vụ mỗi ngày: thêm hoặc bớt dòng trong `DailyMissionConfig > Slots`.

Menu `Banh Mi/Rebuild Prototype Scene and Data` ghi lại các nhiệm vụ mặc định từ `PrototypeMissionBuilder` và danh sách `Missions`.

### Thêm một loại mục tiêu
1. Thêm giá trị vào **cuối** `MissionObjectiveType`.
2. Viết một lớp con của `MissionObjectiveRule`: `GetReachable` (hôm nay làm được tối đa bao nhiêu) và `Apply` (đếm).
3. Thêm một dòng vào `MissionObjectiveRules`, và chữ mặc định ở `MissionFormat.Unit`.
4. Nếu cần một tin mới, thêm nó vào `MissionEvent` và cho `DailyMissionManager` nghe event tương ứng.

### Nối trong Inspector (menu Rebuild đã làm sẵn)

| Object | Trường |
|---|---|
| `Systems/DailyMissionManager` | `Config` = `DailyMissionConfig`, `Game`, `Progress`, `Orders`, `Money`, `Reputation`, `Progression`, `Upgrades`, `Rewards` = `MissionRewardManager` |
| `Systems/MissionRewardManager` | `Accounts` = `DailyReportManager`, `Reputation`, `Inventory` |
| `Systems/SaveManager` | `Missions` = `DailyMissionManager` |
| `Canvas/DailyMissions` (`DailyMissionsUI`) | `Missions`, `Progress`, `Interaction`, `Toast`, `Root`, `Window`, `Day Text`, `Bar`, `Summary Text`, `Reward Note`, `Reward Note Text`, `Scroll`, `Card Prefab` = `Prefabs/UI/MissionCard`, `Empty Text`, `Close Button` |
| `MissionsButton`, `ShopMissionsButton`, `ReportMissionsButton` (`MissionButtonUI`) | `Missions`, `Screen` = `DailyMissionsUI`, `Button`, `Badge`, `Count Text` |
| `Canvas/MissionNotice` (`MissionNoticeUI`) | `Missions`, `Group`, `Panel`, `Icon Image`, `Name Text`, `Visible Duration` |
| `Prefabs/UI/MissionCard` (`MissionCardUI`, `MissionRewardUI`) | Ảnh, chữ, thanh tiến độ, nút Nhận; `Difficulty Colors` theo thứ tự Dễ, Vừa, Khó; `Slots` = 3 ô thưởng |

## 12. Khách quen

```
RegularCustomerConfig ─ danh sách khách + luật chung      CustomerData ── CustomerProfileData (tính cách, sở thích, lịch, lời nói)
        │                                                        │
CustomerVisitPlanner ─ CustomerVisitScheduler (ai tới)           │
        │              CustomerPreferenceRules (món + lời dặn) ◄─┘
        ▼
OrderManager.StartNextOrder ─ OrderStarted ─► RegularCustomerManager  (đếm lượt ghé, gặp lần đầu)
OrderManager.CompleteOrder  ─ OrderCompleted ─►      │ RelationshipRules (điểm)
OrderManager.CancelOrder    ─ OrderCancelled ─►      ├─ MissionRewardManager.Grant (quà của cấp, một lần)
                                                     └─ event ─► CustomerBookUI, CustomerNoticeUI, SaveManager
```

### Danh tính
Mỗi khách là một `CustomerData` với `Id` cố định. Có gắn `Profile` là khách được nhớ; để trống là khách vãng lai. Lưu và tra cứu luôn theo `Id`, không theo tên. `CustomerRuntimeData` (một bản cho mỗi `Id`) chỉ tạo ở lần gặp đầu tiên. Cấp thân thiết không lưu, luôn tính lại từ điểm.

| Khách | Món ruột (món thay khi còn khóa) | Sở thích, theo thứ tự biết được | Nghỉ giữa hai lần |
|---|---|---|---|
| Linh, học sinh | trứng (truyền thống) | thêm dưa leo, thêm mayonnaise, không ớt | 1–3 ngày |
| Anh Tuấn, thợ sửa xe | thịt nướng (xíu mại) | thêm đồ chua, thêm ớt, bớt ngò rí | 1–2 ngày |
| Cô Ba, hàng xóm | cay (thịt nguội) | thêm ớt, thêm pate, không mayonnaise | 1–3 ngày |
| Chú Tư, kén ăn (từ ngày 2) | xíu mại (truyền thống) | không ngò rí, bớt ớt, thêm pate | 2–4 ngày |
| Chị Mai, văn phòng (danh tiếng cấp 2) | gà (thịt nướng) | thêm dưa leo, không ớt, bớt đồ chua | 1–4 ngày |
| Anh Khoa, sành ăn (danh tiếng cấp 4) | đặc biệt (thịt nguội) | thêm đồ chua, thêm ngò rí, thêm bơ | 2–5 ngày |

Khách vãng lai: Cô Đi Chợ, Anh Giao Hàng, Khách Du Lịch.

### Điểm tình thân

| Kết quả | Điểm |
|---|---|
| Xuất sắc / Ngon / Tạm được / Kém | +10 / +6 / +2 / −5 |
| Món ưa thích, làm từ Ngon trở lên | +3 |
| Làm đúng / bỏ qua lời dặn riêng | +2 / −3 |
| Thiếu hoặc dư nguyên liệu | −2 |
| Khách hết kiên nhẫn | −2 |
| Từ đơn ngon thứ 3 liên tiếp | +2 |
| Cho khách về tay không | −4 |

Xếp hạng và lỗi lấy từ `QualityEvaluationResult`, không chấm lại. Điểm nằm trong 0–250. `Data.lastVisitOrderId` và `lastResultOrderId` chặn việc tính một đơn hai lần, kể cả sau khi mở lại game.

### Cấp

| Cấp | Điểm | Lợi ích khi đang ở cấp | Một lần khi lên |
|---|---|---|---|
| 1 Khách Lạ | 0 | – | – |
| 2 Quen Mặt | 20 | – | Biết một sở thích |
| 3 Quen Tên | 50 | Gửi thêm 4% giá món ưa thích | Biết sở thích thứ hai |
| 4 Khách Quen | 100 | Gửi thêm 6%, ghé thường hơn (+15%) | Sở thích thứ ba, 15.000đ |
| 5 Khách Ruột | 200 | Gửi thêm 10%, ghé thường hơn (+25%) | 30.000đ, 5 danh tiếng |

Tiền gửi thêm nhân với `Generosity`, chỉ có khi bánh từ Ngon trở lên và được trả đủ giá; nằm trong `OrderReward.loyaltyBonus` nên vào tiền bằng đúng đường của đơn hàng. Quà một lần ghi là tiền tặng, không tính lãi. Tắt `Levels Can Drop` nếu không muốn khách tụt cấp; tụt rồi lên lại cũng không nhận quà lần hai (`claimedLevels`).

### Ai tới trong ngày
1. Bỏ người chưa đủ cấp danh tiếng, chưa tới `Earliest Day`, đã ghé hôm nay hoặc nghỉ chưa đủ `Minimum Days Between Visits`.
2. Chọn theo thứ tự: người vắng đủ `Maximum Days Between Visits` (chắc chắn được xét), người mới (tối đa 3), rồi người trúng `Return Chance`.
3. Khách có hồ sơ chiếm tối đa 75% số chỗ và luôn chừa một chỗ cho khách vãng lai. Không ai tới hai lần trong ngày.

Danh sách được lên một lần khi có hệ thống đầu tiên hỏi (`GetUpcomingVisits`), nên danh sách đi chợ, nhiệm vụ và đơn thật luôn khớp. Nó nằm trong file lưu, mở lại game vẫn đúng người đó.

### Đơn riêng
- Lần đầu khách gọi theo thực đơn. Từ lần sau, theo `Preferred Recipe Chance` họ gọi món ưa thích đầu tiên **đang có trên thực đơn**; món còn khóa không bao giờ được gọi.
- Món có thứ khách không ăn mà người chơi chưa biết thì khách chọn món khác; biết rồi thì khách luôn dặn "khỏi bỏ".
- Lời dặn chỉ gồm sở thích người chơi **đã biết**, tối đa 2 mỗi đơn. `CustomerPreferenceRules` bỏ lời dặn vô nghĩa: bớt thứ không có, vượt số phần tối đa, nguyên liệu chưa mở, hai ý trái nhau.
- `OrderData.Ingredients` là công thức sau khi áp lời dặn. Kho, đi chợ, gợi ý và chấm điểm đều đọc từ đó; `RecipeData` không bị sửa.
- Quán không đủ hàng: bỏ lời dặn trước, sau đó mới đổi món như luật cũ.
- Lời chào (`CustomerDialogue`) dựa trên lịch sử thật: khen hoặc nhắc theo lần trước, "như mọi khi" chỉ khi đã từng ăn món đó ở quán.

### Tạo một khách mới
1. `Create > Banh Mi > Customer Profile`: điền mô tả, `Preferred Recipes` (đầu tiên là món ruột), `Ingredient Preferences` (theo thứ tự muốn lộ ra), nhóm `Visits`, nhóm `Words` (`Usual Order` phải có `{0}`).
2. `Create > Banh Mi > Customer`: `Id` mới, không đổi về sau; tên, ba hình, `Patience`, `Feedback`; kéo hồ sơ vào `Profile`.
3. Kéo `CustomerData` vào `Regulars` của `ScriptableObjects/Customers/RegularCustomerConfig` (hoặc `Passersby` nếu không có hồ sơ). Sổ khách tự có thêm thẻ.
4. Muốn khách chỉ tới khi đủ danh tiếng: thêm unlock kiểu `Customer` vào cấp đó trong `ReputationConfig`.

Menu `Rebuild` ghi đè các asset có sẵn; muốn giữ thay đổi qua Rebuild thì sửa trong `PrototypeCustomerBuilder.cs`.

Chỉnh tần suất: `Return Chance` 0–1 cho những ngày giữa mức tối thiểu và tối đa; `Maximum Days` = 0 là không bao giờ chắc chắn tới; `Maximum Regular Share` là phần khách quen tối đa trong ngày.

### Nối trong Inspector (menu Rebuild đã làm sẵn)

| Object | Trường |
|---|---|
| `Systems/RegularCustomerManager` | Config, Orders, Progress, Rewards (`MissionRewardManager`) |
| `Systems/CustomerVisitPlanner` | Config, Game, Progress, Regulars, Progression, Reputation Rewards |
| `Systems/OrderManager` | Recipe Book, Visits |
| `Systems/GameManager`, `SaveManager` | Regulars, Visits |
| `Systems/OrderEvaluator`, `CustomerArea` (`OrderBubbleUI`), `QualityResult` | Regulars |
| `Canvas/CustomerBook` (`CustomerBookUI`) | Regulars, Progression, Interaction, Root, Window, List View, Count Text, Tabs (4, đúng thứ tự), Scroll, Card Prefab (`UI/CustomerCard`), Empty Text, Page, Back Button, Back Label |
| Nút mở sổ (`CustomerBookButtonUI`) | Book, Button |
| `Canvas/MissionNotice` | `NoticeBannerUI`; `MissionNoticeUI` và `CustomerNoticeUI` cùng trỏ Banner vào đó |

### Lưu
`SaveData.customers` (hồ sơ đã gặp, hai mã đơn chống trùng) và `SaveData.visitPlan` (khách của ngày). File cũ không có hai trường này: chưa quen ai, phần còn lại của ngày được lên danh sách mới. Mỗi khách giữ 5 lượt ghé gần nhất. Bản ghi hỏng, trùng hoặc của khách không còn trong game bị bỏ khi tải.

## 13. Sự kiện hằng ngày

```
DailyEventConfig ─ danh sách DailyEventData, tần suất, độ hiếm, giới hạn
        │
GameManager.BeginEvents ─► DailyEventManager.BeginDay ─ DailyEventSelector (chọn, luật thuần)
        │                         │ đưa các sự kiện đang chạy
        │                         ▼
        └─ PlanCustomers ─► DailyEventEffects ─ EventModifiers (tính, luật thuần)
                                  ▲ hỏi giá trị mỗi khi cần
   IngredientShopManager · OrderEvaluator · ReputationManager · CustomerVisitPlanner · GameManager · DailyMissionManager

DailyEventManager ─ event ─► EventAnnouncementUI, EventIndicatorUI, DailyEventsUI, EventNoticeUI, SaveManager
```

`DailyEventEffects` không biết hệ thống nào khác nên không có phụ thuộc vòng. `DailyEventManager` không điều khiển UI.

### Dữ liệu
- `DailyEventData` (asset): nội dung, tác dụng, điều kiện, mục tiêu tùy chọn. Không đổi khi chơi.
- `DailyEventRuntimeData`: mã, ngày bắt đầu, ngày cuối, trạng thái, đã báo, đã xong, đã trả thưởng, tiến độ.
- `DailyEventConfig` (asset): danh sách sự kiện và luật chung.

### Vòng đời
`Inactive → Scheduled → Active → Expired`; sự kiện đã lên lịch mà tới ngày không đủ điều kiện thì thành `Cancelled`. "Đã xong" là cờ riêng (`isCompleted`), vì sự kiện vẫn còn tác dụng tới hết ngày.

`BeginDay(day)` chạy đúng một lần cho mỗi ngày: kết thúc sự kiện cũ, bắt đầu sự kiện đã lên lịch, chọn thêm, lên lịch cho ngày mai. Gọi lại cùng ngày không làm gì. Sự kiện hai ngày bắt đầu ngày 7 có tác dụng ngày 7 và 8, hết vào sáng ngày 9.

### Chọn sự kiện
1. Số sự kiện theo `Frequency`: ngày 1 không có; từ ngày 2 là 0–1; từ ngày 5 là 1; từ ngày 12 là 1–2. Sự kiện nhiều ngày được tính vào mỗi ngày.
2. Bỏ sự kiện đang tắt, chưa đủ điều kiện (ngày, danh tiếng, cấp quán, số đơn, món), còn trong `Cooldown Days`, hoặc chỉ có một lần mà đã diễn ra.
3. Bỏ sự kiện không thể có tác dụng: món chưa có trên thực đơn, nguyên liệu chưa mở, chưa quen khách nào, khách đặc biệt chưa thể tới.
4. Bỏ sự kiện trùng nhóm hoặc trái chiều với sự kiện cùng ngày (ví dụ rau rẻ và rau đắt).
5. Lấy `Priority` cao nhất, rồi bốc theo `Selection Weight` × trọng số độ hiếm.

Không còn sự kiện nào thì ngày đó bán bình thường. Sự kiện có `Every Days` không bốc ngẫu nhiên và không tính vào số lượng ở bước 1: nó tới đúng ngày chia hết và được báo trước một ngày, theo ngày trong game chứ không theo lịch thật.

### Tính tác dụng
`(giá trị thường trực + tổng các Add) × tích các Multiply`, rồi kẹp theo `Limits`. Giá trị thường trực đã gồm nâng cấp, danh tiếng và tình thân. Kết quả không phụ thuộc thứ tự và không ghi ngược lại đâu cả, nên sự kiện hết là mọi thứ tự về như cũ.

| Loại | Áp vào | Nơi dùng |
|---|---|---|
| CustomerSpawnRate | Số khách trong ngày, chốt vào buổi sáng, thêm/bớt ít nhất 1, luôn còn ít nhất 1 khách | `GameManager.CustomersPerDay` |
| CustomerPatience | Kiên nhẫn sau nâng cấp | `OrderEvaluator.GetPatience` |
| CustomerReturnChance | Khả năng khách quen ghé lại | `CustomerVisitPlanner` |
| IngredientPrice | Giá mua, làm tròn 10đ | `IngredientShopManager.GetPrice` (hiển thị, kiểm tra và trả tiền cùng dùng) |
| OrderReward | Giá bán; chỉ phần dư được trả, thành `OrderReward.eventBonus` | `OrderEvaluator` |
| ReputationReward | Điểm danh tiếng được cộng; điểm bị trừ giữ nguyên | `ReputationManager`, `ReputationRecord.eventBonus` |
| RecipeRequestWeight | Khả năng khách gọi món; chỉ bốc trong thực đơn đã mở | `CustomerVisitPlanner` |
| SpecialCustomerChance | Khả năng khách được nêu tên ghé; dùng `Add` | `CustomerVisitPlanner` |

Thưởng sự kiện của đơn chỉ có khi bánh được trả đủ giá. Khách đặc biệt vẫn phải đủ danh tiếng, đủ ngày nghỉ và không tới hai lần một ngày. Không có loại "tăng số chỗ hàng chờ" vì game phục vụ từng khách và chưa có hàng chờ.

### Mục tiêu
Tùy chọn. Dùng lại `MissionObjective`, `MissionObjectiveRules` và `MissionRewardManager` của nhiệm vụ. Mục tiêu tự giảm nếu số khách không đủ. `lastOrderId` chặn đếm một đơn hai lần; `isRewardGranted` được đánh dấu trước khi trả thưởng.

### Các sự kiện

| Sự kiện | Nhóm | Từ ngày | Tác dụng |
|---|---|---|---|
| Phố đông người | Business | 3 | Khách +50% |
| Chợ rau tươi | Ingredient | 2 | Rau củ, rau thơm −20% |
| Khách thong thả | Customer | 2 | Chờ lâu hơn 30% |
| Ngày hội thịt nướng | Recipe | 3 | Món thịt nướng, cay: thưởng +25%, được gọi nhiều hơn; mục tiêu 2 ổ |
| Lễ hội xóm (2 ngày) | Business | 4 | Khách +20%; mục tiêu 8 đơn |
| Ngày tri ân khách | Business | 3 | Danh tiếng +25% |
| Blogger ẩm thực ghé phố | Customer | 5 | Anh Khoa dễ ghé (80%, cần danh tiếng cấp 4), danh tiếng từ đơn của anh +50% |
| Ngày bánh mì trứng | Recipe | 3 | Món trứng được gọi nhiều hơn, thưởng +20%; mục tiêu 2 ổ |
| Hội khách quen | Customer | 4 | Khách quen dễ ghé lại hơn 60% |
| Hương vị xưa | Recipe | 4 | Món truyền thống: thưởng +15%, danh tiếng +25% |
| Khan hàng rau | Ingredient | 5 | Rau củ, rau thơm +20% |
| Ngày vắng khách | Business | 5 | Khách −25%, chờ lâu hơn 20%, nguyên liệu −10% |
| Chợ phiên cuối tuần | Special | 7, 14, 21… | Khách +25%, thưởng +10% |

### Nhiệm vụ đi kèm sự kiện
`DailyMissionData.Required Event`: nhiệm vụ chỉ được chọn vào ngày có sự kiện đó. Mẫu có sẵn: "Góp vui lễ hội".

### Lưu
`SaveData.dailyEvents`: ngày đã chọn sự kiện, sự kiện đang chạy và sắp tới, lịch sử 30 mục, sự kiện chỉ có một lần, mã đơn cuối, số khách thêm bớt. Tải game không chọn lại, không báo lại, không trả thưởng lại. File cũ không có trường này: hôm đó bán bình thường, sự kiện bắt đầu từ sáng hôm sau. Bản ghi trùng, hỏng hoặc của sự kiện không còn trong game bị bỏ.

Cách tạo sự kiện và nối trong Inspector: xem `UNITY_SETUP_GUIDE.md`.

## 14. Âm thanh

| Script | Việc |
| --- | --- |
| `GameSound` | Danh sách thời điểm có tiếng. Giá trị mới luôn thêm ở cuối |
| `SoundLibrary` | Asset `ScriptableObjects/Audio/SoundLibrary`: file nào cho thời điểm nào, độ lớn, độ lệch cao độ, khoảng cách tối thiểu, bốn bản nhạc nền |
| `GameSoundPlayer` | Phát hiệu ứng bằng 8 `AudioSource` thay phiên, và tiếng lò lặp lại |
| `MusicPlayer` | Chọn nhạc theo phần của ngày, chuyển bản bằng cách nhỏ dần |
| `GameSoundTriggers` | Nghe sự kiện của ngày bán, đơn hàng và cửa hàng rồi phát tiếng |
| `ButtonSound` | Tiếng bấm trên từng nút, kể cả thẻ được tạo lúc chơi |
| `SoundSettings`, `SoundSettingsUI` | Hai nút bật/tắt trong Cài đặt. Lưu bằng `PlayerPrefs`, nên Chơi lại từ đầu không làm mất lựa chọn |

### Nhạc nền
- Buổi sáng, cửa hàng, báo cáo cuối ngày: `music_shop`.
- Đang bán: `music_kitchen`, hoặc `music_festival` nếu hôm đó có sự kiện. Kèm `street_ambience` ở phía sau.

### Đổi một âm thanh
1. Chép file vào `Assets/Audio/<nhóm>`. File mới tự nhận thiết lập cho điện thoại: hiệu ứng là mono ADPCM, nhạc trong `Music` là Vorbis phát dần từ bộ nhớ.
2. Mở `SoundLibrary`, kéo file vào `Clip` của thời điểm đó và chỉnh `Volume`.
3. Menu Rebuild ghi lại giá trị gốc trong `PrototypeSoundBuilder`. Muốn giữ lâu dài thì sửa cả ở đó, hoặc thay file bằng file mới cùng tên.

### Thêm một âm thanh
Thêm giá trị vào cuối `GameSound`, thêm một dòng trong `SoundLibrary`, rồi gọi `sounds.Play(...)` hoặc `interaction.PlaySound(...)`. Thời điểm chưa có file thì im lặng, không báo lỗi.
