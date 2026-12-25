# Đo lại Conquest sau khi chỉnh sân Town Hall và hiệu ứng trúng đòn

## Điều kiện chạy

Dùng Unity Editor với mã nguồn từ `ae298ce8` cộng thay đổi hiển thị vụ nổ. Chạy từng trận độc lập ở ProceduralGame. Ba seed dùng chung [kịch bản điều khiển](../../../Tools/PlaytestConquest.cs). Không nạp file lưu Survival. Mỗi trận bắt đầu với 100 gỗ, 100 vàng, 100 thịt, ba dân, một Warrior và bốn đồn địch. Giới hạn 18 đêm hoặc 255 giây thực mỗi lượt.

Trong Play Mode riêng cho thử nghiệm, chạy toàn bộ file qua Unity MCP `csharp-exec` ở chế độ class, chọn `ConquestTrial.Run`, đặt `seed` lần lượt là 1, 1543, 0, `fresh=true`, `limit=18`, `seconds=255`, timeout 285 giây. Kịch bản thay scene đang chạy, tắt autosave trong lượt đo, trả timeScale về 0 khi xong. Thoát Play Mode sau lượt cuối.

Bot dùng lệnh ECS khai thác và chiến đấu, kiểm tra vị trí qua PlacementProcess, trừ chi phí xây nhà, dùng action huấn luyện và ResearchService. Bot nhắm tới 11 dân, điều chỉnh phân công theo ví, xây Barrack và Archery Range, huấn luyện Warrior, Archer và Monk. Khi đủ sáu quân, đội tập kết trước từng đồn theo thứ tự ID và chờ khiên hạ trước khi đánh thành trì. Nghiên cứu tiếp sau mốc 18 khi đủ tài nguyên. Chỉ tính node đã hoàn thành từ `ConquestResearch.Completed`. Bot đóng báo cáo ban đêm bằng nút trong game.

## Kết quả cùng kịch bản

| Seed | Trạng thái cuối | Đêm trọn vẹn | Node xong | Đồn đã phá | HP nhà |
|---|---|---:|---:|---:|---:|
| 0 | Bình minh ngày 19, còn chơi được | 18 | 18/50 | 3/4 | 1.200 |
| 1 | Victory ở giây 21,0 ban ngày, ngày 14 | 13 | 19/50 | 4/4 | 1.200 |
| 1543 | Bình minh ngày 19, còn chơi được | 18 | 20/50 | 3/4 | 1.200 |

Seed 0 đã đủ số node từ đêm 11 nhưng thiếu công nghệ kết hợp. Ở ngày 15, khiên vẫn bật và lõi còn 3.000 HP. Khi dừng còn 7 vàng, 1.716 gỗ. Seed 1 có Army of Giants, thắng sau khi mở 19 node. Seed 1543 có Army of Giants và đã bỏ khiên. Mẫu kiểm tra trong ngày 17 cho thấy lõi còn 2.316 HP và không có quân thuộc nhóm WarriorUnit trong vòng 7 đơn vị. Đây là quan sát tức thời, chưa đủ để kết luận lỗi tìm đường.

## Đổi điểm tập kết trên seed 1543

Chạy lại với `closeRally=true`. Khi đã hạ khiên và hết 32 giây tập kết, quân ngoài bán kính 5 nhận lệnh đến các vị trí cách lõi khoảng 3,3 ô, lệch ngang theo chỉ số Entity. Đến bình minh ngày 19 có 21 node. Chạy nối bằng `fresh=false`, `closeRally=true`, `limit=25`, `seconds=102` trong cùng trận. Đến bình minh ngày 26 vẫn ở trạng thái Running, nhà 1.200 HP, lõi cuối 729/3.000 HP tại (39,5 / −1,5), 21 node. Đây là giới hạn đo, chưa có kết quả thắng hoặc thua.

Bốn Warrior và hai Archer có trạng thái Moving nhưng tọa độ trùng nhau ở ba lần đọc ECS vào ngày 19, đêm 20 và bình minh ngày 26. Đích X = 36,5 và Y từ −2,5 đến −0,5. Ví dụ một Warrior ở (−18,288 / −1,154), một Archer ở (−14,911 / −4,915). Barrack đặt tại (−16 / 1), Archery Range tại (−17 / −6). Ví chỉ còn 9 vàng. Cần kiểm tra đường thoát khỏi khu nhà, vật cản và cập nhật waypoint để xác định nguyên nhân. Lượt bổ sung có nhịp kinh tế khác, nên không thể quy khác biệt về HP lõi chỉ cho lệnh tập kết.

[Log từng pha và ID công nghệ](Evidence/ConquestTrial-2026-12-25.txt) · [Mốc so sánh ngày 24/12](../Progression/ConquestResearchBalance.md)

## Lượt thăm dò và giới hạn

Trước khi chốt kịch bản, seed 0 thắng giữa đêm 12 với 18 node. Seed 1 đi hết 18 đêm, còn một đồn và 11 node. Có dân mang 20 gỗ hoặc 30 vàng nhưng WorkPhase là None và không có lệnh. Kịch bản thử ban đầu bỏ qua mọi dân còn hàng. Bản dùng trong bảng giao việc lại cho dân ở trạng thái None, đồng thời điều tối đa hai dân lấy thịt sang gỗ hoặc vàng khi kho thịt vượt 200. Không thay logic làm việc của dân trong game. Hai lượt thăm dò được ghi riêng trong log.

Kết quả dùng timeScale 21, thời gian thực phụ thuộc máy, nhịp frame và lịch lệnh. Bot đọc mục tiêu trực tiếp từ ECS, kể cả ngoài tầm nhìn người chơi. Mỗi seed chỉ đo một trận với kịch bản cuối. Các lượt trước dùng chiến thuật khác nên không thể quy chênh lệch cho riêng thay đổi đồ họa. Chưa đo tỉ lệ thắng, thời điểm sớm nhất, hiệu năng Player hay trải nghiệm thao tác tay.
