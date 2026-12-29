# Four Rivals — đo ngày thắng và tiến độ nghiên cứu

Các lượt trong phần R7 gốc được đo trước [thay đổi màn ra mắt và chiến thuật của bốn phe](FourRivals-Arrivals.md). Lượt kiểm tra lại dưới đây chạy sau khi tích hợp kiến trúc riêng và giọng thủ lĩnh. Đọc [bản cân bằng ngày 15](FourRivals-Day15-Balance.md) để xem điều kiện thắng và kết quả mới.

## Kiểm tra lại sau khi thêm giọng thủ lĩnh

Unity Editor chạy working tree trên `5af98277`, có các thay đổi hủy móng đang được phát triển riêng. Dùng bot ở `Tools/PlaytestConquest.cs` với `requireRivalCampaign: true`, `skipTowerResearch: true`, `siegeTower: false` và `seconds: 145`. Seed 1543 đặt `researchCap: 6`. Seed 1 dùng Stand firm. Hai seed còn lại dùng `offerPeace: true`. Bot bấm nút trong hộp thoại khi nút khả dụng để Unity phát câu tuyên chiến và hoàn tất chuyển cảnh. Bản bot trước đó gọi luật tuyên chiến trực tiếp và bỏ qua phần này.

| Seed | Wildfang | Ironmaw | Reedhaven | Ashen Crown | Kết quả quan sát | Node ở cuối lượt |
|---|---:|---:|---:|---:|---|---:|
| 1 | 5 | — | — | — | Chạm giới hạn ở hoàng hôn ngày 5, còn 3 đồn | 5 |
| 1543 | 4 | 6 | 7 | 9 | Thắng ban ngày ở ngày 9 | 6 |
| 42 | 5 | 6 | 8 | 9 | Thắng ban đêm ở ngày 9 | 15 |

Cột từng phe là ngày hạ thành theo nhật ký. Nhà chính còn 1.200 HP trong cả ba lượt. Khi hết thời gian, seed 1 vẫn ở trạng thái Running. Hai lượt thắng sớm hơn ngày 10 nên không tới cảnh ra mắt theo lịch của Ashen Crown. Đây là phép thử bot ở tốc độ đặt 21×, có giới hạn thời gian thực. Số node giữa các seed có giới hạn nghiên cứu khác nhau và không đo riêng hiệu quả của từng node.

Chạy thêm `Tools/FourRivalsCampaignProbe.cs` cho cả ba seed với sát thương chủ động qua API ECS. Seed 1 hạ đồn theo thứ tự 1–2–3–4, hai seed còn lại phá Shrine và hạ Ashen Crown trước theo thứ tự 4–3–1–2. Cả ba đều xác nhận phá tiếp tế dừng nhập kho, khiên chặn sát thương trước khi phá Shrine, lựa chọn thưởng và nhật ký giữ đúng sau khi nạp checkpoint, cuối cùng hiện Victory. Kịch bản này cô lập luật chiến dịch, không dùng để đo độ khó.

EditMode qua Unity MCP đạt 152/152 ca thuộc SwarmSimulationTests, ProceduralMapGeneratorTests và SaveLoadTests.

## Chạy tới kết quả và thử dưới 6 node

Chạy lại seed 1 từ trận mới vì lượt trước đã đóng Play Mode. Giữ lựa chọn Stand firm và bỏ nhánh Tower. Bot hạ Wildfang ngày 5 với 5 node, Ironmaw ngày 6 với 7 node, Reedhaven ngày 7 với 9 node và Ashen Crown ngày 9 với 12 node. Unity ghi Victory ở giây 42,9 ban ngày của ngày 9, sau 134,1 giây chạy bot. Town Hall còn 1.200 HP.

Lượt đầu ở trần 0 của seed 1543 được dừng khi phát hiện bot giữ vàng cho Archery Range và ngừng huấn luyện ở ba Warrior. Khi trần đã đạt mà Archery vẫn khóa, bot nay tiếp tục chi vàng huấn luyện Warrior. Sửa đổi nằm trong `Tools/PlaytestConquest.cs` và chỉ áp dụng cho phép thử. Các lượt trần thấp bắt đầu từ ví mặc định, chọn Offer peace khi hộp thoại xuất hiện và kết thúc khi trận có kết quả, qua hết ngày 18 hoặc chạm 410 giây thực. Bot gửi lệnh khai thác, xây, huấn luyện và chiến đấu qua API gameplay.

Để tái hiện, chạy `ConquestTrial.Run` với `requireRivalCampaign: true`, `skipTowerResearch: true`, `siegeTower: false`, `offerPeace: true`, `researchCap: 0`, `limit: 18` và `seconds: 410`.

| Seed | Node | Wildfang | Ironmaw | Reedhaven | Ashen Crown | Kết quả |
|---|---:|---:|---:|---:|---:|---|
| 1543 | 0 | 5 | 6 | 8 | — | Đến đầu ngày 19 còn Shrine và thành cuối |
| 42 | 0 | 4 | 6 | 7 | 17 | Victory đêm ngày 17, giây 59,4 |
| 7 | 0 | 5 | 6 | 8 | — | Đến đầu ngày 19 còn Shrine và thành cuối |
| 1543 | 1 | 5 | 7 | 8 | 11 | Victory ban ngày của ngày 11, giây 75,1 |
| 7 | 1 | 5 | 7 | 8 | — | Đến đầu ngày 19 còn Shrine và thành cuối |

Seed 42 chứng minh 0 node đã đủ để hạ cả bốn phe trong một lượt. Trận dùng Warrior, nhà chính còn 1.200 HP và danh sách công nghệ hoàn thành rỗng. Seed 1543 và seed 7 hạ ba phe ở cùng mức nghiên cứu trong khoảng đo. Ở lượt kiểm trước, seed 42 thắng ngày 9 với 15 node. Chênh lệch ngày phản ánh cả đội hình, diễn biến trận và tiến độ nghiên cứu.

Các lượt 1 node giữ nguyên giới hạn trận và dùng `researchCap: 1`, `prioritizeArchery: true`. Node `military_archery` được nghiên cứu trước, cho phép xây Archery Range để tuyển Archer và Monk. Kết quả thắng với 1 node được xác nhận ở seed 1543. Mức thấp nhất để thắng seed 7 chưa xác định. Nhà chính còn 1.200 HP trong cả năm lượt trần thấp.

### Tăng trần nghiên cứu trên seed 7

Tiếp tục từ trần 2, giữ `prioritizeArchery: true`, `skipTowerResearch: true`, `siegeTower: false`, `offerPeace: true`, `limit: 18` và `seconds: 410`. Mỗi trần chạy lại từ trận mới để đếm công nghệ và quân thực sự huấn luyện trong lượt đó. Dòng `shrine` của bot ghi trạng thái đầu tiên khi cờ bảo vệ bởi nguồn tiếp tế của thành Ashen Crown tắt. Nhật ký `captureOrder` ghi thứ tự và ngày của bốn đồn.

| Trần | Node hoàn thành ngoài `military_archery` và `economy_tools` | Ngày hạ Wildfang, Ironmaw, Reedhaven | Shrine | Kết quả |
|---:|---|---|---|---|
| 2 | — | 4, 5, 6 | Còn sau ngày 18 | Hạ 3/4 |
| 3 | `economy_cargo` | 4, 5, 6 | Còn sau ngày 18 | Hạ 3/4 |
| 4 | `economy_cargo`, `military_hold` | 4, 5, 6 | Còn sau ngày 18 | Hạ 3/4 |
| 5 | `economy_cargo`, `economy_road`, `military_hold` | 3, 5, 6 | Còn sau ngày 18 | Hạ 3/4 |
| 6 | `economy_cargo`, `economy_road`, `military_hold`, `titan_blood` | 4, 5, 6 | Còn sau ngày 18 | Hạ 3/4 |
| 7 | `economy_cargo`, `economy_road`, `military_hold`, `titan_blood`, `giant_spear` | 4, 6, 7 | Phá đêm ngày 8, giây 11,0 | Victory ban ngày ngày 10, giây 117,0 |

Bot chọn theo thứ tự ưu tiên và tài nguyên hiện có, do đó mỗi dòng ghi danh sách node thực sự hoàn thành trong lượt.

Town Hall còn 1.200 HP trong toàn bộ lượt 2–7 node. Lượt thắng không xây Tower và hoàn tất ở bậc công thành 1. Trần 7 là mức thấp nhất đã thắng trên seed 7 với bot và cửa sổ thời gian này. `giant_spear` là node bổ sung so với lượt 6. Phép thử chưa cô lập tác dụng của node đó hoặc thử mọi cách phối node khác.

## Mục tiêu và phạm vi

Đo một trận mới cho đến khi hạ bốn cổng hoặc chạm giới hạn, ghi ngày hạ từng phe, ngày thắng và số công nghệ thực sự đã hoàn thành. Đối chứng nhánh Tower để đánh giá một trường hợp có thể bỏ qua trong chiến thuật Warrior, Archer và Monk.

## Luật cần đối chiếu

| Hạng mục | Conquest cũ | Four Rivals |
|---|---|---|
| Khiên Thành trì | Cần 24 node hoàn thành và một synergy. | Khiên mất khi phá Relic Shrine. Có thể tấn công trước ngày Ashen Crown tuyên chiến. |
| Sức mạnh công thành | Ba bậc, ở 6, 12 và 18 node. | Giữ ba bậc. Mỗi bậc tăng 25% sát thương lên mục tiêu đồn và giảm 10% sát thương quân nhận từ đối phương. |
| Giá nghiên cứu | Báo giá Conquest theo catalog. | Giá tăng thêm 10% sau mỗi năm node hoàn tất, tối đa 60%. |
| Lựa chọn synergy | Chọn tối đa một trong tám. | Giữ giới hạn này. Từ 50 node hiển thị, một trận có thể hoàn thành tối đa 43 node. |

Chỉ số 40 node tương ứng với việc mở gần hết phần cây có thể hoàn thành trong một trận. Chênh lệch giữa 40 và số node khi thắng đo nhịp chiến dịch và chiến thuật của lượt thử. Để đánh giá từng nâng cấp, cần xét hiệu ứng và các phụ thuộc trong ID của nhánh. Ví dụ, `expansion_tower` mở Tower và nhiều công nghệ phòng thủ. `expansion_fortify` tăng sát thương Tower. Một đội không xây Tower có thể vẫn nhận điểm vào mốc công thành khi nghiên cứu các node này, nhưng không dùng được hiệu ứng riêng của chúng.

## Cách chạy

1. Mở Unity Editor vào Play Mode và dùng `Tools/PlaytestConquest.cs` với Unity MCP C# Execute, class `ConquestTrial`, method `Run`. Dùng `seed: 1, siegeTower: false, requireRivalCampaign: true, seconds: 225` cho lượt tham chiếu. `siegeTower: false` tắt cách đánh hộ tống Tower, bot vẫn có thể đặt Tower nếu đủ điều kiện.
2. Đặt `skipTowerResearch: true` cho đối chứng. Bot bỏ `expansion_tower`; luật prerequisite tự chặn các node phụ thuộc. Có thể đặt thêm `researchCap` để kiểm ngưỡng chính xác. Bắt đầu lại bản đồ cho mỗi lượt.
3. Đọc `captureOrder` từ nhật ký chiến dịch và `end` để lấy kết quả, ngày, pha, thời gian trong pha, HP nhà chính và số đồn còn lại. `unlocked` liệt kê ID đã hoàn thành, không tính node đang chạy. Dòng `capture` ghi trạng thái ở lần đọc đầu tiên sau khi số đồn giảm. Nhật ký là nguồn cho ngày của đồn cuối.

Bot dùng ví khởi đầu mặc định, phân dân qua lệnh khai thác, đặt móng qua API gameplay và cho quân tập kết rồi đánh cổng. Bot chuyển mục tiêu sang Shrine khi gặp khiên. Các lượt dùng `Time.timeScale = 21` và tự đóng báo cáo bình minh. Giới hạn mặc định là hết ngày 15 hoặc 225 giây thực với tham số trên. Node và ngày đo tại kết quả trận trong Editor. Thời gian thực của công cụ chỉ là thời lượng chạy tự động. Chưa dùng các số này làm kết quả hiệu năng hay thời lượng chơi tay ở tốc độ 1×.

## Kết quả ở Unity Editor

Cấu hình chiến dịch trên working tree ngày 28/12/2026, có thay đổi cơ chế hủy móng đang phát triển cùng nhánh. Lượt tham chiếu dùng ngân sách đầu trận 100 gỗ, 100 vàng và 100 thịt.

| Seed và kịch bản | Wildfang | Ironmaw | Reedhaven | Ashen Crown | Kết quả |
|---|---|---|---|---|---|
| 1, thứ tự công nghệ mặc định | Đêm 9, 5 node | Ngày 11, 8 node | Hoàng hôn ngày 12, 9 node | Ngày 14, 12 node | Victory, Hall 1.200 HP |
| 1, bỏ nhánh Tower | Hoàng hôn ngày 4, 4 node | Đêm 5, 7 node | Ngày 7, 9 node | Ngày 9, 14 node | Victory, Hall 1.200 HP |
| 1543, bỏ nhánh Tower, trần 6 node | Ngày 4, 5 node | Hoàng hôn ngày 5, 6 node | Hoàng hôn ngày 6, 6 node | Ngày 8, 6 node | Victory, Hall 1.200 HP |

Lượt tham chiếu thắng ở giây 47,0 ban ngày của ngày 14, sau 13 đêm trọn vẹn. Editor chạy 176,7 giây thực. Ba node `expansion_tower`, `expansion_fortify` và `twin_turret` hoàn thành mà bot không đặt móng Tower và không bắn phát nào. Các node đã hoàn thành còn lại theo thứ tự catalog là `economy_tools`, `economy_cargo`, `military_archery`, `military_training`, `economy_road`, `military_hold`, `titan_blood`, `giant_spear` và `army_of_giants`.

Lượt bỏ Tower thắng ở giây 105,2 ban ngày của ngày 9, sau 8 đêm trọn vẹn và trước mốc Ashen Crown tự tham chiến. Editor chạy 105,8 giây thực. Cây hoàn thành chín node ngoài Tower của lượt tham chiếu, cộng `military_volley`, `triple_shot`, `arcane_split`, `arcane_giant` và `wide_slash`. Bot không nghiên cứu Tower nên cũng không giữ tài nguyên chờ xây tháp. Chênh lệch năm ngày phản ánh cả hai thay đổi trong chiến thuật bot, cùng sai khác thời điểm lệnh khi chạy tăng tốc.

Seed 1543 dùng cùng tùy chọn bỏ Tower và thêm `researchCap: 6`. Bot thắng ở giây 15,0 ban ngày của ngày 8, sau 7 đêm trọn vẹn. Editor chạy 97,7 giây thực. Sáu node là `economy_tools`, `economy_cargo`, `military_archery`, `economy_road`, `military_hold` và `titan_blood`. Đây là một lượt thắng ở bậc công thành 1, chưa mở synergy. Lượt thử giới hạn thấp hơn vẫn còn mở.

## Đánh giá nhánh Tower

Ba node Tower trong lượt tham chiếu không tạo hiệu ứng riêng tại chiến trường đó, dù vẫn cộng vào tổng để tính bậc công thành. Đối chứng cho thấy có thể bỏ qua cả nhánh khi đi đội quân cơ động. Giữ các node trong catalog vì chúng mở hoặc cải thiện Tower, đồng thời dẫn tới công nghệ phụ thuộc đang có. Chưa có phép thử cô lập chứng minh một node vô dụng trong đội hình thực sự dùng tháp.

[Bot playtest](../../../Tools/PlaytestConquest.cs) · [Nguồn công nghệ](../../../Assets/Game/DOTS/Runtime/GameplayResearch.cs) · [Catalog](../../../Assets/Game/DOTS/EconomyTools.asset) · [Baseline R6](FourRivals-R6-Validation.md)
