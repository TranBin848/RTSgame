# Four Rivals R1 — prefab kịch bản thử hai phe

Đợt đầu R1 tạo một kịch bản thử trên bản đồ FourFrontiers để kiểm chứng vòng đời hai phe. Conquest mặc định bố trí bốn đồn. Khi bật cấu hình thử, chỉ vùng Rừng và Mỏ có đồn, mỗi đồn lấy thông số và đội hình từ prefab. Hai vùng ngoài còn lại vẫn được sinh theo seed. Cổng thứ hai bị phá thì kết quả trận được xét theo điều kiện chiến thắng Conquest hiện có. Bảng dưới ghi cấu hình gốc của đợt đầu. [Đội hình hiện tại](FourRivals-R1-Roster.md)

## Dữ liệu prefab

Mở `Assets/Game/Resources/FourRivalsPreview.prefab` trong Inspector. Component `FourRivalsPreview` lưu đội hình dưới dạng tham chiếu trực tiếp tới component `EnemyUnit` của prefab quân. Để đổi đội hình, kéo prefab quân tương ứng vào `Roster`. Quân mới tiếp tục dùng chung spawn bridge, chỉ số combat và renderer DOTS hiện có.

| Thứ tự và vùng | Phe | Máu lõi | Đồn trú | Xuất kích cơ sở | Bổ sung | Prefab quân tạm |
|---|---|---:|---:|---:|---:|---|
| 1, Rừng | Wildfang Clan | 800 | 4 | 3 | 6 giây | Skull |
| 2, Mỏ | Ironmaw Dominion | 1.600 | 8 | 6 | 6 giây | Gnoll, Skull |

`GameSceneCompositionRoot` chọn chế độ trước khi tạo HUD. `EnemyWaveManager.Outposts` ánh xạ từng mục theo ID vùng, tạo lõi, lấy prefab tiếp theo theo số quân hiện có và dùng điểm đứng hợp lệ để tạo Entity. Khoảng bổ sung giới hạn 0,1–12 giây để tương thích bộ kiểm tra checkpoint. Thuật toán xuất kích theo pha, công thức tăng hạn mức theo ngày và cách đồn hiển thị trong fog dùng lại Conquest.

Checkpoint schema 5 nhận ra kịch bản thử qua tổ hợp hai đồn và năm vùng. Tải lại sẽ chọn cấu hình tương ứng dù công tắc trong Inspector đang tắt. Hai đồn trên bản đồ ba vùng tiếp tục là Conquest cũ. Các thông số tuyển quân khi tải lấy từ prefab hiện hành, vì vậy cần bắt đầu trận thử mới sau khi chỉnh dữ liệu cân bằng.

## Chạy và kiểm tra

1. Mở `Assets/Scenes/ProceduralGame.unity` và chọn `GameManager`. Trong `GameSceneCompositionRoot`, bật **Four Rivals Preview** và để **Survival Mode** tắt. Bỏ chọn **RTS → Game Flow → Bắt đầu Play từ MainMenu** để Play trực tiếp scene đang mở. Cấu hình scene trong repo mặc định tắt công tắc thử.
2. Kiểm tra ngày đầu có 2 lõi và 21 Guard. Hoàng hôn có 12 Guard và 9 Rally. Đầu đêm có 12 Guard và 9 Raid. Có thể dùng lại [công cụ đối chứng R0](../../../Tools/FourRivalsBaseline.cs) với `expectedOutposts: 2` trên trận thử đang chạy.
3. Lưu và nạp lại đầu đêm. Kiểm tra còn hai lõi và lính giữ đúng lệnh. Hạ cổng Rừng, xác nhận trận vẫn diễn ra. Hạ cổng Mỏ khi còn Town Hall, xác nhận Victory. Tạo trận mới với công tắc tắt để kiểm số lượng bốn đồn cũ.
4. Khi đo hiệu năng, dùng cùng seed, ngày, góc máy và tách riêng ảnh hưởng của quân số. Đo CPU `RTS.DOTS.Tick` và `SwarmAgentJob` như [R0](FourRivals-R0.md). Chưa có số đo hiệu năng của đợt này.

## Kết quả kiểm tra

Unity 6000.3.11f1 qua MCP đã đọc được hai đội hình và các tham chiếu Skull, Gnoll từ prefab. Trên seed 1, kịch bản thử có đúng 2 lõi và 21 Guard ở ngày 1. Đầu đêm có 12 Guard và 9 Raid. Snapshot schema 5 kích thước 269.155 byte khôi phục đúng quân số và Town Hall 1.200 HP. Sau khi tiếp tục trận, cấp sát thương kiểm thử lên cổng Rừng cho trạng thái Running với một đồn còn sống. Phá cổng Mỏ cho Victory.

Đã thêm mã nội dung Conquest đã công bố trước R1 vào danh sách tương thích của `SaveContentCatalog`. Chưa xác nhận nạp checkpoint từ bản cũ và chạy lại bản bốn đồn sau thay đổi, do MCP mất kết nối trong lượt kiểm tra hồi quy.

[Kế hoạch Four Rivals](FourRivals-BuildPlan.md) · [Kiến trúc Conquest](Architecture.md)
