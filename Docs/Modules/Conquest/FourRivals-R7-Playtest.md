# Four Rivals — đo ngày thắng và tiến độ nghiên cứu

Các số dưới đây được đo trước [thay đổi màn ra mắt và chiến thuật của bốn phe](FourRivals-Arrivals.md).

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
