# Nhịp nghiên cứu trong Conquest

[Đo lại ba seed ngày 25/12](ConquestTrial-2026-12-25.md) gồm kịch bản chạy lại, số node đã hoàn thành và quan sát quân dừng di chuyển trên seed 1543.

## Mốc 24 node

Conquest yêu cầu 24/50 node hoàn thành, gồm ít nhất một synergy, để hạ khiên thành trì. Sức mạnh công thành vẫn tăng ở các mốc 6, 12 và 18 node. Các mô tả mốc 18 để hạ khiên ở dưới là kết quả của phiên bản trước.

Mỗi đồn đã hạ tăng tốc độ nghiên cứu thêm 25%, tối đa 75%. `TickResearch` nhân tốc độ vào lượng tiến độ mỗi tick và giữ nguyên ngưỡng thời lượng trong catalog. Giao diện quy đổi sang số giây cần ở tốc độ hiện tại. Điều này giữ giá trị tiến độ lưu cũ hợp lệ với công nghệ đang chạy. Bài Edit Mode `CapturedOutpostsAccelerateResearchInConquest` đối chiếu tiến độ sau một giây ở hai chế độ. [Mô phỏng ba seed](ConquestTowerEscort-2026-12-25.md)

Trong `GameplaySimulationSystem.ConfigureResearchCatalog`, Gathering Tools, Cargo, Archery, Training và Tower dùng giá Conquest cũ. Năm node đã đổi sang gỗ giữ công thức cũ. Các node thường còn lại dùng gỗ bằng 45% giá gỗ gốc cộng 40% giá vàng gốc, làm tròn lên từng phần, và giá vàng bằng 0. Giá thịt, synergy và thời lượng gốc giữ theo quy tắc cũ. Như vậy vàng vẫn cần cho quân, công trình và synergy, còn có thể dành gỗ cho các nâng cấp sau đó. UI và giao dịch đọc cùng giá trong catalog runtime. Survival không đi qua nhánh giá Conquest.

## Mục tiêu

Lượt tham chiếu seed 0 thắng sau 15 đêm với 7/50 node. Bản cân bằng hướng tới một trận khoảng 15 đêm có nhiều nâng cấp hoàn thành hơn, trong đó nghiên cứu giúp đội tấn công sống sót và hạ thành trì. Mục tiêu thử gồm seed 0, 1 và 1543 với cùng kịch bản điều khiển. [Kết quả tham chiếu](../Conquest/Playtest-2026-12-24.md)

## Chi phí và sức mạnh

| Hạng mục | Trước thay đổi | Sau thay đổi trong Conquest |
|---|---|---|
| Node thường | Giá trong catalog | 55% gỗ, 35% vàng, 50% thịt |
| Haul Roads, Late Shift, Giant Axe, Adrenaline Rush, Battle Workers | Gỗ và vàng | Dùng gỗ bằng 75% giá gỗ gốc làm tròn lên cộng số vàng gốc, vàng bằng 0 |
| Node kết hợp | Giá trong catalog | 70% gỗ, 50% vàng, 50% thịt |
| Tăng tiến chiến đấu | Hiệu ứng riêng của từng node | Các hiệu ứng riêng và ba mốc chiến đấu theo số node hoàn thành |
| Thành trì | Lõi chịu sát thương ngay | Lõi có khiên đến khi hoàn thành 18 node, gồm ít nhất một node kết hợp |

Giá từng loại tài nguyên được làm tròn lên. Gathering Tools từ 35 gỗ và 10 vàng xuống 20 gỗ và 4 vàng. Haul Roads từ 55 gỗ và 25 vàng sang 67 gỗ. Nhóm dùng gỗ cho phép tiếp tục mở node khi vàng được dành cho quân hoặc các mỏ gần đã cạn. Thời gian nghiên cứu dùng giá trị gốc. Nhà chính vẫn nghiên cứu từng node. Mỗi trận vẫn chọn tối đa một trong tám node kết hợp. Người chơi có thể lấy nâng cấp kinh tế hoặc quân sự theo nhu cầu và chọn bất kỳ nhánh kết hợp nào để mở khiên.

| Node hoàn thành | Sát thương lên quân và lõi thuộc đồn | Giảm sát thương quân người chơi nhận từ địch |
|---:|---:|---:|
| 0–5 | +0% | 0% |
| 6–11 | +25% | 10% |
| 12–17 | +50% | 20% |
| 18 trở lên | +75% | 30% |

Giảm sát thương áp dụng cho quân cận chiến, Archer và Monk. Quân trú đồn và quân xuất kích đều có ID đồn. Lính canh thành trì vẫn nhận sát thương trong lúc khiên bảo vệ lõi. Mở khiên yêu cầu node đã hoàn tất. Việc vừa đưa một node vào nghiên cứu chưa đủ.

## Tích hợp DOTS và bản lưu

`GameSceneCompositionRoot` chuyển chế độ trận vào `GameplaySimulationSystem.ConfigureResearchCatalog`. ECS sao chép catalog, áp giá theo chế độ và dùng cùng một bản giá cho UI và giao dịch. `PlayerResearch.UnlockMask` là nguồn dữ liệu cho các mốc. Mặt nạ các node kết hợp được tính lúc cấu hình. `SwarmSimulationSystem.ApplyDamage` đọc tiến trình một lần trước khi gộp hit, chặn hit vào lõi có khiên và áp hệ số lên hit đủ điều kiện.

`ResearchTreePanel` hiển thị cấp công thành và điều kiện bỏ khiên. Cổng thành có thanh máu xanh trong lúc được bảo hộ. Lệnh tấn công lên cổng có khiên hiện thông báo điều kiện. Survival dùng giá, luật sát thương và giao diện tổng số nghiên cứu cũ.

Bản lưu dùng cùng schema và thời gian nghiên cứu. Các trận Conquest nạp lại lấy giá và mốc chiến đấu từ catalog mới. Các node đã hoàn tất và tiến độ đang chạy lấy từ checkpoint. Thành trì đã bị phá trong bản lưu được giữ ở trạng thái đã phá. Fingerprint bản trước nằm trong danh sách tương thích hiện có.

## Cách chạy và đo

Chạy ProceduralGame từ trận mới, mở cây bằng T. So sánh mốc 5→6, 11→12 và 17→18 trên quân cùng loại. Xem cổng thành trước và sau khi mở đủ node kèm node kết hợp. Bộ test Edit Mode kiểm tra giá theo chế độ, trừ ví, hệ số sát thương hai chiều và bảo hộ của lõi.

Các lần Play Mode chạy với `Time.timeScale = 21` và dùng lệnh đặt móng, huấn luyện, nghiên cứu, khai thác và chiến đấu của game. Kịch bản đóng báo cáo bình minh để tiếp tục. Đếm node từ mặt nạ hoàn tất. Các trial dùng ngân sách ban đầu mặc định. Cần kiểm chứng cân bằng với thao tác tay và Player riêng. Thay đổi thêm một lần đọc tiến trình trong `ApplyDamage` và kiểm tra trên hit Conquest. Chưa đo CPU ở Player.

## Các lượt thăm dò

Seed 0 với ngưỡng thăm dò 12 thắng vào ngày 9, sau 8 đêm, ở đúng 12 node. Ngưỡng đó cho phép thắng sớm hơn nhịp mong muốn. Với ngưỡng 18, lượt ưu tiên huấn luyện seed 0 phá ba đồn ngoài nhưng dùng phần lớn vàng còn lại để bổ sung quân. Sau 18 đêm lượt này dừng với 16 node, Town Hall còn 1.200 HP và lõi thành trì còn nguyên khiên cùng 3.000 HP. Kịch bản so sánh bên dưới giữ vàng nghiên cứu khi đã có ít nhất tám quân và còn tối đa hai đồn.

Trước khi thêm nhóm nâng cấp dùng gỗ, seed 0 thắng giữa đêm 13 với 18 node. Bộ 18 node của lượt này có tổng chi phí 689 gỗ, 243 vàng và 26 thịt, so với 1.210 gỗ, 640 vàng và 50 thịt trong catalog gốc. Tổng thời gian nghiên cứu liên tục là 454 giây. Seed 1 hạ ba đồn nhưng dừng sau đêm 18 ở 17 node, một node kết hợp đã mở và ví còn 0 vàng. Đây là ca dẫn tới nhóm năm nâng cấp dùng gỗ.

## Kết quả bản cân bằng

Bộ thử dùng cùng chiến thuật Warrior, Archer và Monk, tập kết trước khi đánh đồn. Bộ điều khiển tự phân dân theo lượng tài nguyên, xây kho ở một vùng an toàn, ưu tiên nghiên cứu trước khi bổ sung quân ở giai đoạn cuối. Seed 1 ưu tiên móng Archery Range `(-18, -3)` để kiểm lại đường xây cũ.

| Seed | Mốc hạ khiên | Mốc thắng | Node khi thắng | HP Town Hall |
|---:|---|---|---:|---:|
| 0 | Ngày 12, ban ngày | Hoàng hôn ngày 12, sau 11 đêm | 18/50 | 1.200 |
| 1 | Hoàng hôn ngày 14 | Giây 22,8 của đêm 14 | 18/50 | 1.200 |
| 1543 | Hoàng hôn ngày 12 | Giây 10,3 của đêm 12 | 18/50 | 1.200 |

Cả ba lượt mở Army of Giants và Haul Roads. Seed 0 còn mở Late Shift. Seed 1 và 1543 dùng cùng bộ 18 node với tổng giá 725 gỗ, 234 vàng và 26 thịt theo bảng giá mới. So với lượt tham chiếu, seed 0 hoàn thành thêm 11 node và thắng sau 11 đêm. Các mốc được đo bằng chiến thuật trên trong Editor. [Màn hình Victory](Evidence/ConquestResearchFinalVictory1.png)

### Đối chứng 7 node

Seed 0 bắt đầu lại với cùng kịch bản, giới hạn 7 node đã hoàn tất. Đến ngày 8 đã hạ ba đồn ngoài. Ở giây 7,1 của đêm 9, 10 actor sống đang ở trạng thái Attacking và có mục tiêu là lõi thành trì. Lõi còn 3.000 HP và khiên vẫn hoạt động.

Dừng ở bình minh ngày 16, sau 15 đêm. Đội còn 11 Warrior, 7 Archer và 9 Monk. Town Hall đủ 1.200 HP và lõi thành trì vẫn còn 3.000 HP. Lượt đối chứng đạt cấp công thành 1 với bảy node. Ba lượt thắng đạt cấp 3 và mở khiên ở 18 node.

[Log các lượt chạy theo pha và danh sách ID nghiên cứu](Evidence/ConquestResearchBalance-2026-12-24.txt)

## Kiểm chứng giao diện và lưu trận

Unity MCP đọc dòng trạng thái của cây từ trận mới: `0/50 | Siege +0% | Shield: 18 incl. 1 synergy`. Phép thử tương thích dùng checkpoint 318.806 byte có Gathering Tools đang chạy, mã hóa với fingerprint của bản trước rồi nạp từ bộ nhớ. Sau khi nạp, công nghệ giữ được 5,13/20 giây đã nghiên cứu. Sau khi Resume, Gathering Tools hoàn tất và khiên vẫn hoạt động.

Unity Test Runner qua MCP đạt 5/5 ca cân bằng mới, 244/244 ca DOTS và SaveLoad, và 279/279 ca Edit Mode có tên đầy đủ chứa `RTS.`. Các bộ lọc có ca trùng nhau.

[Kiến trúc Conquest](../Conquest/Architecture.md) · [Cây công nghệ](EvolutionTree.md) · [Catalog gốc](../../../Assets/Game/DOTS/EconomyTools.asset)
