# Tăng quân số và sức mạnh Four Rivals

## Mục tiêu

Tăng sức ép quanh thời điểm mỗi phe ra mắt. Bản trước đã thêm khắc chế và đội tiên phong, nhưng bot trên seed 1 thường thắng với nhà chính nguyên máu. Tham số thử này giữ thời điểm vào trận và các điều kiện để hạ Ashen Crown. [Bản khắc chế trước](FourRivals-Counters.md)

## Tham số

| Phe | Đồn trú cũ → mới | Quân xuất kích cơ sở cũ → mới | Đợt đầu tối đa | Thời gian tuyển mới | Máu lính | Sát thương lính | Máu thành / kho mới |
|---|---:|---:|---:|---:|---:|---:|---:|
| Wildfang | 4 → 5 | 4 → 5 | 0 | 5,5 giây | +10% | +10% | 1.050 / 320 |
| Ironmaw | 8 → 11 | 8 → 11 | 6 | 4,75 giây | +20% | +15% | 2.100 / 470 |
| Reedhaven | 8 → 12 | 8 → 12 | 9 | 4,25 giây | +25% | +20% | 2.350 / 500 |
| Ashen Crown | 20 → 25 | 12 → 18 | 20 | 4,5 giây | +30% | +25% | 6.700 / 1.450 |

Ngày 1, 5, 10, 15 vẫn là mốc tuyên chiến. Wildfang để người chơi có thời gian lập đội. Các phe còn lại điều đội mở màn khi tuyên chiến, nếu có đủ quân vượt số cần giữ đồn. Tính năng đánh úp qua trinh sát tiếp tục dùng thông tin và tình hình thực tế.

## Luồng và tích hợp

`Assets/Game/Resources/FourRivalsCampaign.prefab` lưu các tham số trên. `FourRivalsPreview.Rival` khai báo thêm phần trăm máu và sát thương. `EnemyWaveManager.Outposts.SpawnCampUnit` lấy cấu hình gốc của prefab quân, áp hệ số vào bản cấu hình tạo Entity khi ở Four Rivals. Cả thủ lĩnh lẫn lính thường hưởng hệ số. Sát thương làm tròn về số nguyên như phần mô phỏng hiện có. Thành và kho dùng HP riêng. Mức tăng số quân chịu giới hạn chỗ đứng hợp lệ, nguồn dự trữ và định mức ngày. Đội Ashen Crown đang Raid giữ hiệu ứng tiên phong hiện có.

Checkpoint tiếp tục giữ dữ liệu máu, sát thương, điều hướng và lệnh của Entity. Quân sinh mới sau khi nạp lấy tham số chiến dịch hiện tại. Luồng khắc chế theo cặp lính giữ nguyên.

## Cách chạy và đo

Chạy `ConquestTrial.Run` trong Unity Editor với Stand firm, `requireRivalCampaign: true`, `siegeTower: false`, `skipTowerResearch: true`, `limit: 25`, `seconds: 570`, ví mặc định. Đối chiếu ngày xuất quân, ngày thắng, số đêm, node, HP và thống kê sát thương Town Hall. Chạy thêm `FourRivalsCampaignProbe.Run` để kiểm chiến dịch và checkpoint.

Đo hiệu năng bằng cách chụp số agent thực tế, CPU `RTS.RivalAmbush` và `SwarmAgentJob` ở cùng seed và pha. Tăng quân dự kiến làm tăng công việc tìm chỗ đứng, cập nhật agent và render. Các lượt gameplay tự động không dùng để suy ra FPS Player hoặc độ khó khi chơi tay.

## Kết quả trong Unity Editor

| Seed | Ngày hạ bốn đồn | Ngày thắng | Đêm hoàn tất | Node | HP Town Hall | Sát thương Town Hall |
|---|---|---|---:|---:|---:|---:|
| 1 | 5 / 6 / 10 / 15 | Hoàng hôn ngày 15 | 14 | 29 | 1.147/1.200 | 53 |
| 7 | 4 / 5 / 10 / 15 | Ban ngày ngày 15 | 14 | 32 | 1.178/1.200 | 22 |

Hai lượt lần lượt đo được 6 lính Ironmaw, 9 lính Reedhaven và 14 hoặc 16 lính Ashen Crown nhận lệnh Raid ở màn tuyên chiến. Mức 20 của Ashen Crown là trần, số thực tế còn phụ thuộc số lính đủ điều kiện sau khi dành quân giữ đồn. Seed 1 mất máu trong khoảng từ khi Ironmaw tuyên chiến đến khi thành phe đó sập. Seed 7 mất máu trong cuộc đánh Ashen Crown. Probe seed 7 đạt lịch ra mắt, khiên Shrine và Công thành II, lưu/nạp giữa trận và Victory.
