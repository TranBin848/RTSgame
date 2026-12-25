# Kiểm tra Tower công thành và mốc 24 node Conquest

## Tổ chức thi công

Lần trước bot giao một lệnh xây, sau đó không kiểm tra công trường còn dân làm việc. Bản kiểm tra đầu ở seed 1 xác nhận cử dân thay được và giữ tiến độ sau khi mất người. Cử liên tiếp tới công trường xa có thể làm suy yếu kinh tế. Seed 1 cần chín lượt thay dân trước khi xây xong ngày 14. Tower đã mất cơ hội bắn khi đồn gần đó bị phá từ trước.

Trong [kịch bản hiện tại](../../../Tools/PlaytestConquest.cs), bot chọn ô đã khám phá, kiểm tra footprint và đưa một dân tới điểm có đường đi trước khi đặt móng xa. Cần ít nhất ba quân trong bán kính tám đơn vị để bố trí công trường công thành. Quân ưu tiên địch gần Tower khi hộ tống. Trong ban ngày, bot kiểm tra lại công trường sau mỗi sáu giây mô phỏng. Khi không còn dân đang xây hoặc đang trú và có lệnh xây để quay lại, bot tìm dân thay có đường đến công trường bằng `TryLogisticsRoute`. Bot giới hạn tổng số lần giao dân cho một Tower là bốn và dừng cử thêm nếu đã chuyển sang đồn khác. Lệnh `SendToBuild` dùng lại tiến độ xây sẵn có. Quy tắc người chơi tự chỉ định công trình cho dân vẫn giữ nguyên.

## Chạy lại

Vào Play Mode từ scene `ProceduralGame`, dùng Unity MCP `csharp-exec` chế độ class với `ConquestTrial.Run`, lần lượt truyền seed 0, 1 và 1543. Dùng giá trị mặc định `fresh=true`, `limit=15`, `seconds=265`, `siegeTower=true`, timeout 285 giây. Tốc độ đặt 21 lần. Bot dùng lệnh thật và chi ngân sách thông thường. Bot có quyền đọc vị trí ECS để đánh giá mục tiêu. Tắt autosave trong mỗi lượt. Kết thúc ở Victory, Defeat hoặc bình minh ngày 16. Số phát dựa trên `GameplayActor.Strikes`; số node dựa trên mask hoàn thành. Là kiểm tra kịch bản trên Editor, chưa đo hiệu năng bản Player.

## Lượt đầu

Lượt đầu áp giá và yêu cầu 24 node, chưa áp thưởng tốc độ theo số đồn và chưa giới hạn giao dân thay.

| Seed | Node | Đồn đã phá | Hoàn thành Tower | Phát Tower |
|---|---:|---:|---|---:|
| 0 | 22/50 | 3/4 | Chưa | 0 |
| 1 | 20/50 | 3/4 | Ngày 14 | 0 |
| 1543 | 20/50 | 3/4 | Chưa | 0 |

[Seed 0](Evidence/Conquest24-0.txt) · [Seed 1](Evidence/Conquest24-1.txt) · [Seed 1543](Evidence/Conquest24-1543.txt)

## Lượt xác nhận

| Seed | Chiến thắng | Đêm trọn vẹn đã qua | Node khi thắng | Tower hoàn thành | Phát Tower |
|---|---|---:|---:|---|---:|
| 0 | Đêm 13, giây 58,6 | 12 | 26/50 | Ngày 6, một dân | 0 |
| 1 | Ngày 14, giây 103,0 | 13 | 24/50 | Chưa ghi nhận | 0 |
| 1543 | Ngày 14, giây 44,3 | 13 | 26/50 | Chưa ghi nhận | 0 |

Cả ba lượt phá đủ bốn đồn, mở Army of Giants và giữ Town Hall ở 1.200 HP. Seed 0 phá đồn mục tiêu từ ngày 5, trước khi Tower hoàn thành. Hai seed còn lại đặt móng ngày 12 khi bao vây thành trì. Kết quả thắng trong 15 đêm đạt trên ba lượt đo này. Số phát bằng 0 chưa cho thấy Tower đóng góp vào các chiến thắng.

[Seed 0](Evidence/ConquestTowerEscort-0.txt) · [Seed 1](Evidence/ConquestTowerEscort-1.txt) · [Seed 1543](Evidence/ConquestTowerEscort-1543.txt)

## Kiểm tra lấy phát bắn đầu

Chạy thêm seed 0 với `letTowerLead=true`, `limit=8`, `seconds=165`. Bot giữ quân ở rìa đồn đầu hoặc cho đánh các mối đe dọa gần công trường, đồng thời chọn ô trong tầm dự kiến của Tower tới lõi. Móng đặt ngày 6, giao dân thay ngày 7 và tháp dựng xong ngày 8. Đồn đầu đã mất trước khi tháp khai hỏa. Dừng ở bình minh ngày 9 với 10/50 node, một đồn đã phá và 0 phát. Lượt này xác nhận dân thay hoàn tất Tower trong trận, còn tác dụng bắn của Tower trong các chiến thuật đã đo vẫn chưa quan sát được. [Log](Evidence/ConquestTowerFirstShot-0.txt)
