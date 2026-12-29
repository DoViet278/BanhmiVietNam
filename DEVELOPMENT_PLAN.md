# Kế hoạch phát triển

Mô tả kỹ thuật từng hệ thống: xem `GAME_SYSTEMS.md`.

## Đã xong

### Nền tảng
- Vòng lặp chính, nấu bằng tay (nướng, phết, cắt, đặt nhân), cảm ứng và chuột.
- Cốt truyện, hướng dẫn, chợ, kho, ngày bán, báo cáo, nâng cấp, phá sản, lưu game.
- Toàn bộ chữ trong game là tiếng Việt.

### Giai đoạn 0 – Chuẩn hóa kiến trúc
- Tách chấm điểm khỏi phần gợi ý bước nấu; trọng số không còn viết cứng trong code.
- Đủ các sự kiện cho đơn hàng, nguyên liệu, thao tác nấu, khách hài lòng, đầu và cuối ngày.
- Đơn hàng có mã, thời gian làm và kết quả; mỗi đơn chỉ đóng được một lần.
- Lưu thêm điểm, tiền thưởng và 20 kết quả gần nhất; file lưu cũ vẫn mở được.

### Giai đoạn 1 – Chấm chất lượng bánh
- 9 tiêu chí có trọng số, chỉ tính tiêu chí áp dụng được.
- Nhận xét sinh từ kết quả thật; lời và vẻ mặt khách theo xếp loại.
- Tiền thưởng theo điểm; màn hình kết quả có nút Tiếp tục.

### Giai đoạn 2 – Danh tiếng quán
- Điểm danh tiếng theo kết quả từng đơn, 5 cấp, thưởng tự động một lần mỗi cấp.
- Danh tiếng cao có thêm khách mỗi ngày, thêm hai loại khách mới, khách nhắc tới tiếng tăm của quán.
- Thanh danh tiếng, nhãn cộng/trừ điểm, màn hình lên cấp, bảng danh tiếng.
- Lưu cùng file cũ; file chưa có danh tiếng bắt đầu từ 0.

### Giai đoạn 3 – Mở khóa công thức
- 8 công thức (3 có sẵn, 5 mở dần), 3 nguyên liệu mới, điều kiện chỉnh trong Inspector.
- Mở theo danh tiếng, ngày, số đơn, công thức trước, tiền, hoặc kết hợp.
- Sổ công thức có tiến độ, trang chi tiết, thông báo món mới, dấu đếm món chưa xem.
- Khách chỉ gọi món đã mở; ưu tiên món quán làm được.
- Lưu cùng file cũ; file cũ được tính công cho tiến độ đã có.

### Giai đoạn 4 – Nâng cấp quán
- 9 nâng cấp nhiều cấp trong 3 nhóm, và 5 cấp quán; giá, tác dụng, điều kiện chỉnh trong Inspector.
- Tác dụng thật: số khách, sức hút, kho, tốc độ nướng, thời gian bánh vàng, độ dễ khi thái, quãng phết, kiên nhẫn.
- Điều kiện theo danh tiếng, ngày, cấp quán, nâng cấp khác, công thức. Công thức cũng có thể mở theo cấp quán.
- Màn hình nâng cấp có thông tin quán, 4 tab, hỏi lại trước khi mua, thông báo thành công.
- Hình nền, quầy, lò nướng, đồ trang trí đổi theo cấp.
- Lưu cùng file cũ; nâng cấp đã mua trước đây thành cấp 1.

### Giai đoạn 5 – Nhiệm vụ hằng ngày
- 26 nhiệm vụ, mỗi ngày phát 3 (Dễ, Vừa, Khó), chỉ chọn cái làm được trong ngày với món, khách và tiền đang có.
- 9 loại mục tiêu, ghép được thành nhiệm vụ tổng hợp; tiến độ tự chạy theo đơn hàng, điểm chất lượng, nâng cấp, danh tiếng.
- Thưởng tiền, danh tiếng, nguyên liệu, mỗi nhiệm vụ nhận một lần; thưởng chưa nhận được giữ qua ngày.
- Màn hình nhiệm vụ mở từ bếp, cửa hàng và bảng kết quả ngày; dấu đếm thưởng chờ nhận; thông báo khi xong.
- Lưu cùng file cũ; file chưa có nhiệm vụ được phát ngay cho ngày đang chơi.

## Giới hạn hiện tại
- Đơn đặc biệt mở khóa theo danh tiếng mới chỉ là điểm nối, hiện "sắp ra mắt".
- Mỗi lúc chỉ phục vụ một khách, nên chưa có nâng cấp phục vụ nhiều đơn cùng lúc.
- Mức thưởng và mục tiêu của nhiệm vụ là ước lượng, chưa cân chỉnh bằng người chơi thật.
- Giá, điều kiện và mức tác dụng của nâng cấp là ước lượng, chưa cân chỉnh bằng người chơi thật.
- Kho giới hạn 30 phần mỗi loại lúc đầu; hàng đang có nhiều hơn thì vẫn giữ nguyên.
- Nâng cấp Biển hiệu, dao, ghế, bảng thực đơn, quầy phục vụ chưa có hình riêng trong scene.
- Điều kiện và giá 5 món mới là ước lượng, chưa cân chỉnh bằng người chơi thật.
- Trứng, xíu mại, thịt gà được đặt thẳng lên bánh; chưa có thao tác chiên, hấp hay xé.
- Mốc 50/150/300/500 điểm chưa được cân chỉnh bằng người chơi thật: 10 bánh Xuất sắc liên tiếp là lên cấp 2.
- Mốc thời gian (75/120/200 giây) là ước lượng, cần chỉnh sau khi nhiều người chơi thử.
- Hết kiên nhẫn chỉ mất điểm thời gian; khách chưa bỏ đi vì game chưa có luật đó.
- Bơ, pate phết ra ngoài bánh không được ghi lại nên không bị trừ.
- Chỉ dưa leo có thao tác cắt.
- Chưa có tệp âm thanh, các điểm phát âm thanh đã sẵn.

## Tiếp theo (chưa làm)

| Giai đoạn | Nội dung | Điểm nối đã sẵn |
|---|---|---|
| 6 | Khách quen | `result.customerId`, `CustomerData.Patience`, `OrderEvaluator.History`, unlock kiểu `Customer` |
| – | Đơn đặc biệt | `ReputationRewardManager.IsUnlocked` / `ContentUnlocked` |
| 7 | Sự kiện trong ngày | `GameManager.DayStarted` |

Trước Giai đoạn 6 nên chơi thử trên điện thoại để cân chỉnh trọng số, mốc thời gian, mức thưởng và mốc danh tiếng.

## Cách kiểm tra

Tự động: `Window > General > Test Runner`, chạy cả EditMode và PlayMode. Test dùng thư mục lưu riêng, không đụng đến tiến trình chơi thật.

| Tiêu chí | Thử bằng tay |
|---|---|
| Nguyên liệu | Bỏ một loại, hoặc thêm một miếng ớt khách không gọi |
| Số lượng | Đặt 4 miếng chả lụa cho món cần 3 |
| Nướng | Lấy bánh ra lúc 2 giây, 5 giây, 7 giây và sau 8 giây |
| Bơ / pate | Phết một vệt ngắn; phết kín nửa bánh; phết đều cả bánh |
| Rau củ | Cắt sát vạch gợi ý, rồi cắt thật dày |
| Cách xếp | Đặt mọi miếng vào cùng một điểm |
| Thời gian | Để khách chờ hơn 2 phút (không mở cửa sổ nào) |
| Không trả tiền hai lần | Nhấn nhanh nút Giao bánh và nút Tiếp tục nhiều lần |
| Lưu | Tắt game lúc màn hình kết quả đang mở, rồi mở lại |
| Danh tiếng | Giao một bánh thật ngon rồi một bánh trống: thanh danh tiếng tăng, rồi giảm |
| Lên cấp nhanh | Trong Play Mode, giảm `Required Points` cấp 2 ở `ReputationConfig` xuống 5, giao một bánh Xuất sắc. Nhớ trả lại 50, vì asset giữ thay đổi |
| Đóng quầy sớm | Cài đặt > Đóng quầy khi khách đang chờ: mất 1 điểm, có báo trước |
| Mở công thức nhanh | Trong Play Mode, giảm `Required Completed Orders` ở `Recipes/Unlock_egg` xuống 1, giao một bánh: thông báo hiện sau màn hình kết quả. Nhớ trả lại 10 |
| Sổ công thức | Bấm nút quyển sổ cạnh thanh danh tiếng: xem món đã mở, món khóa và tiến độ |
| Mở theo ngày | Chơi tới sáng ngày 3: thông báo Bánh mì xíu mại, cửa hàng có thêm xíu mại |
| Không báo lại | Đóng game sau khi nhấn Tuyệt vời, mở lại: không có thông báo nữa |
| Mua nâng cấp | Cửa hàng hoặc báo cáo cuối ngày > Nâng cấp > chọn tab > bấm giá > xác nhận: tiền trừ đúng một lần, cấp tăng 1 |
| Mua nhanh để thử | Trong Play Mode, giảm `Price` ở `Progression/Upgrade_*`. Nhớ trả lại giá cũ, vì asset giữ thay đổi. Tiến trình chơi vẫn được lưu như thường |
| Lên cấp quán nhanh | Giảm `Reputation`, `Business Day`, `Price` ở dòng đầu của `Upgrade_shop_stage`, rồi mua ở tab Mở rộng: nền và quầy đổi. Nhớ trả lại số cũ |
| Tác dụng | Mua lò cấp 1 rồi nướng: bánh vàng sau khoảng 3,2 giây thay vì 4. Mua tủ: cửa hàng hiện "Trong kho: x/45" |
| Lưu nâng cấp | Mua, đóng game, mở lại: cấp, tiền và hình quán giữ nguyên |
| Nhiệm vụ | Bấm nút bảng kẹp màu xanh cạnh quyển sổ: có 3 nhiệm vụ. Giao một bánh, mở lại: tiến độ tăng |
| Nhận thưởng | Xong nhiệm vụ: có thông báo ở mép trên và dấu đỏ trên nút. Bấm Nhận nhiều lần thật nhanh: chỉ được một lần |
| Thử nhanh | Trong Play Mode, chọn `ScriptableObjects/Missions/DailyMissionConfig`, chỉ để lại nhiệm vụ muốn thử trong `Missions`, rồi sang ngày mới. Nhớ trả lại, vì asset giữ thay đổi |
| Thưởng qua ngày | Xong một nhiệm vụ, đừng nhận, sang ngày mới: nó nằm đầu danh sách, ghi "Xong từ ngày N" |
| Lưu nhiệm vụ | Đóng game giữa ngày, mở lại: vẫn đúng 3 nhiệm vụ đó, tiến độ giữ nguyên, không báo lại |
