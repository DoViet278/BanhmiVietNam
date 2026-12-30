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

### Giai đoạn 6 – Khách quen
- 6 khách có hồ sơ riêng (tính cách, món ruột, sở thích, lịch ghé, lời nói) và 3 khách vãng lai.
- Game nhớ từng người qua các ngày: lượt ghé, đơn, tiền đã chi, tình thân; sở thích lộ dần khi thân hơn.
- 5 cấp thân thiết với lợi ích và quà một lần; phục vụ kém thì tình thân giảm.
- Khách quay lại theo ngày bán hàng, không ai tới hai lần một ngày, luôn có khách vãng lai.
- Đơn riêng ("thêm ớt", "khỏi bỏ ngò rí") được kho, đi chợ, gợi ý và chấm điểm hiểu đúng.
- Sổ khách quen với bộ lọc và trang riêng từng người; thông báo gặp mới, ghé lại, thân hơn, sở thích mới, quà.

### Giai đoạn 7 – Sự kiện hằng ngày
- 13 sự kiện thuộc 5 nhóm, chỉnh được trong Inspector; 8 loại tác dụng dùng chung một cách tính.
- Mỗi sáng chọn một lần theo ngày, danh tiếng, cấp quán, món đã mở, độ hiếm và thời gian nghỉ; không hợp thì bán bình thường.
- Giá chợ, số khách, kiên nhẫn, món được gọi, thưởng đơn và danh tiếng đổi trong ngày sự kiện, hết là về như cũ.
- Thông báo buổi sáng, dòng sự kiện trong bếp, trang chi tiết có tiến độ và lịch sử.
- Mục tiêu tùy chọn trả thưởng một lần; một nhiệm vụ đi kèm Lễ hội xóm.

### Âm thanh
- 35 hiệu ứng, 3 bản nhạc nền, tiếng phố; nhạc đổi theo phần của ngày và ngày có sự kiện.
- Hai nút Nhạc nền và Âm thanh trong Cài đặt, nhớ lựa chọn khi mở lại game.
- Chi tiết: `GAME_SYSTEMS.md` mục 14.

## Giới hạn hiện tại
- Mỗi khách mua một ổ mỗi lần, nên chưa có đơn nhiều ổ cho gia đình.
- Mức tác dụng, tần suất và độ hiếm của sự kiện là ước lượng, chưa cân chỉnh bằng người chơi thật.
- Sự kiện chưa có loại tăng số chỗ hàng chờ, vì game chưa có hàng chờ nhìn thấy được.
- Blogger ẩm thực chỉ xuất hiện từ danh tiếng cấp 4, khi anh Khoa đã có thể tới.
- Bơ, pate, mayonnaise được chấm theo độ phủ, nên "thêm pate" chỉ có ở món vốn không có pate.
- Phần thêm theo lời dặn không tính thêm tiền.
- Trên màn hình khách hiện một người mỗi lúc; chưa có hàng chờ nhìn thấy được.
- Điểm, mốc và lịch ghé của khách quen là ước lượng, chưa cân chỉnh bằng người chơi thật.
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
- Âm thanh được tổng hợp bằng mã, chưa phải bản thu nhạc cụ thật.

## Tiếp theo (chưa làm)

| Giai đoạn | Nội dung | Điểm nối đã sẵn |
|---|---|---|
| – | Đơn đặc biệt | `ReputationRewardManager.IsUnlocked` / `ContentUnlocked` |

Trước giai đoạn tiếp theo nên chơi thử trên điện thoại để cân chỉnh trọng số, mốc thời gian, mức thưởng và mốc danh tiếng.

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
| Khách quen | Bấm nút màu hồng có trái tim cạnh bảng nhiệm vụ: Linh đã có tên, người chưa gặp là bóng tối và "???" |
| Ghé lại | Giao bánh ngon cho Linh, chơi tiếp vài ngày: Linh quay lại, bong bóng đổi lời chào, sổ tăng lượt ghé |
| Lên thân nhanh | Trong Play Mode, giảm `Required Points` cấp 2 ở `Customers/RegularCustomerConfig` xuống 5, giao một bánh Xuất sắc: có báo lên cấp và một sở thích. Nhớ trả lại 20 |
| Lời dặn | Đặt `Request Chance` và `Return Chance` của `Customers/Profile_student` thành 1 sau khi biết sở thích: hôm sau Linh dặn riêng. Nhớ trả lại số cũ |
| Lưu khách quen | Đóng game khi khách đang chờ, mở lại: đúng khách, đúng lời dặn, lượt ghé không tăng |
| Sự kiện | Chơi tới ngày 5: buổi sáng luôn có thông báo sự kiện. Nhấn Tiếp tục, dòng sự kiện hiện dưới thanh trên cùng; bấm vào để xem chi tiết |
| Thử một sự kiện | Làm theo mục "Thử bằng tay" trong `UNITY_SETUP_GUIDE.md` |
| Giá sự kiện | Ngày Chợ rau tươi: giá rau có giá cũ gạch ngang, tổng giỏ hàng và tiền bị trừ khớp nhau; hôm sau về giá cũ |
| Lưu sự kiện | Đóng game giữa ngày sự kiện, mở lại: sự kiện và tiến độ giữ nguyên, không có thông báo lần nữa |
| Âm thanh | Bấm Play (tab Game không bật Mute Audio): nghe nhạc đi chợ, mở quầy thì đổi sang nhạc bếp và tiếng phố |
| Tiếng lò | Cho bánh vào lò: tiếng tích tắc; mở Cài đặt thì ngừng, đóng lại thì tiếp tục, lấy bánh ra thì hết |
| Tắt tiếng | Cài đặt > Nhạc nền, Âm thanh: tắt, đóng game, mở lại vẫn tắt |
