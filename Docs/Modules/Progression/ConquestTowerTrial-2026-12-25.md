# Thử Tower trong 15 đêm Conquest

Ba seed 0, 1 và 1543 bắt đầu từ trận mới trong scene `ProceduralGame`. Chạy [Tools/PlaytestConquest.cs](../../../Tools/PlaytestConquest.cs) qua Unity MCP `csharp-exec`, class `ConquestTrial`, method `Run`, truyền `seed`, `fresh=true`, `limit=15`, `seconds=265` và timeout 285 giây. Tốc độ mô phỏng đặt 21 lần. Kịch bản dùng ECS để khai thác, điều quân, đọc đường địch và thống kê. Chi phí, điều kiện nghiên cứu, lệnh xây dựng và huấn luyện lấy từ game. Tắt autosave trong từng lượt.

## Vị trí đặt tháp ban đầu

Bot mua một Tower với giá 145 gỗ và 100 vàng, gần Town Hall về hướng đồn còn sống gần nhất. Cả ba lượt đã đặt móng, ghi nhận 0 lần Tower khai hỏa. Kịch bản ban đầu chưa ghi trạng thái hoàn tất thi công. Cả ba trận tiếp tục ở bình minh ngày 16, mỗi trận phá 3/4 đồn và còn Town Hall 1.200 HP.

| Seed | Node hoàn thành | Ngày đặt Tower |
|---|---:|---:|
| 0 | 15/50 | 6 |
| 1 | 18/50 | 5 |
| 1543 | 17/50 | 4 |

[Seed 0](Evidence/ConquestTower-0.txt) · [Seed 1](Evidence/ConquestTower-1.txt) · [Seed 1543](Evidence/ConquestTower-1543.txt)

## Vị trí đặt tháp theo đường địch đi

Bot đếm lượt xuất hiện của địch ở trạng thái Raid theo ô bản đồ trong bán kính từ 4 đến 12 quanh Town Hall. Khi tìm vị trí xây, chỉ giữ các mẫu từ đồn còn sống và xếp hạng theo mật độ ô lân cận. Bot kiểm tra ô đã khám phá, footprint hợp lệ và chọn dân gần nhất có thể nhận việc xây. Số lần Tower khai hỏa đọc từ `GameplayActor.Strikes`, trước khi tính va chạm hay sát thương thực tế. Bài Edit Mode trong [kiến trúc DOTS](../DOTS/Architecture.md#chọn-mục-tiêu-cho-tower) xác nhận tháp đổi sang mục tiêu trong tầm và trừ HP.

Bot ưu tiên Giant Spear trước Army of Giants để đáp ứng đủ điều kiện của node kết hợp. Khi có ít nhất tám quân và đã nghiên cứu Giant Spear, bot dành vàng cho node kết hợp lúc hàng nghiên cứu trống. Hai lượt dùng chính sách nghiên cứu và vị trí xây khác nhau. Không thể quy chênh lệch tốc độ thắng cho riêng Tower. Thời gian thực trong log dùng để giám sát lượt chạy, chưa dùng làm phép đo hiệu năng.

| Seed | Node xong | Đồn đã phá | Sau 15 đêm |
|---|---:|---:|---|
| 0 | 16/50 | 3/4 | Đang chơi |
| 1 | 14/50 | 3/4 | Đang chơi |
| 1543 | 12/50 | 3/4 | Đang chơi |

Cả ba seed mở Army of Giants, giữ đủ HP Town Hall và chưa tìm được vị trí đặt móng theo tiêu chí này. Chạy với `siegeTower=false` để chọn ô theo đường địch.

[Seed 0](Evidence/ConquestTower-Route-0.txt) · [Seed 1](Evidence/ConquestTower-Route-1.txt) · [Seed 1543](Evidence/ConquestTower-Route-1543.txt)

## Đặt tháp công thành

Với `siegeTower=true`, bot tìm ô đã khám phá gần lính canh hoặc lõi của đồn đang đánh, xếp hạng theo số mục tiêu trong vòng hai đơn vị và chọn dân gần công trường. Lượt đầu trên seed 1 dựng Tower ngày 4, hoàn tất ngày 5 sau khi đồn mục tiêu đã bị phá. Tower bắn 0 phát. Trận còn một đồn ở bình minh ngày 16 và có 18/50 node. [Log](Evidence/ConquestTower-Siege-1.txt)

Kịch bản tiếp theo cho quân tập kết khi xây Tower, tối đa 115 giây mô phỏng. Khi tháp bắn hai lần hoặc hết thời gian chờ, quân tiếp tục kế hoạch tấn công.

Lượt này trên seed 1 đặt móng ngày 6. Đến bình minh ngày 16, móng mới tích lũy 1,52 giây trong 10 giây thi công và không còn dân được giao việc trên đó. Tower chưa bắn. Trận có 18/50 node, đã phá 3/4 đồn và Town Hall còn 1.200 HP. [Log](Evidence/ConquestTower-Cover-1.txt)

Kiểm tra riêng trong Play Mode dùng prefab Tower hoàn chỉnh và một địch thử cách tâm 1,6 đơn vị. Với trạng thái nghiên cứu ở cuối lượt này, Tower tự chọn địch, khai hỏa hai lần và HP địch giảm từ 100 xuống 74. Đây là phép thử tầm bắn và sát thương, tách khỏi kết quả trận tự nhiên ở trên.
