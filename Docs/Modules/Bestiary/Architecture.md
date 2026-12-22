# Sổ tay quái và lịch phòng thủ

## Mục tiêu và phạm vi

Trong `ProceduralGame`, người chơi có thể nhận diện địch mới và xem cách đối phó mà không mất thời gian điều quân. Lịch 22/12 tăng số địch dự kiến từ 64 lên 77, giữ năm loại hiện có, chỉ số chiến đấu, hướng tấn công và thời lượng đêm 45 giây.

## Lịch và dữ liệu

| Đêm | Cũ → mới | Skull | Sentinel | Gnoll | Shaman | Minotaur | Tổng HP | Giây sinh con cuối lý tưởng |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | 10 → 12 | 12 | 0 | 0 | 0 | 0 | 1.320 | 37,60 |
| 2 | 12 → 14 | 10 | 4 | 0 | 0 | 0 | 1.720 | 39,10 |
| 3 | 14 → 16 | 9 | 2 | 3 | 2 | 0 | 2.480 | 38,70 |
| 4 | 16 → 19 | 10 | 5 | 1 | 3 | 0 | 2.595 | 39,20 |
| 5 | 12 → 16 | 3 | 4 | 4 | 4 | 1 | 3.130 | 31,45 |

Đêm 4 dồn quân một hướng. Đêm 5 ít quân hơn nhưng có nhiều Gnoll và Minotaur dẫn đợt ba vào khoảng giây 21,55. Bảng tính từ `TacticalNightPlan.PrefabSlot` và HP prefab trong Unity. Thời gian lý tưởng bằng tổng số khoảng giữa hai lần sinh trong mỗi đợt nhân `SpawnInterval`, cộng hai lần `Delay`. Thời gian thực còn phụ thuộc bước mô phỏng và việc tìm cổng hợp lệ. Bình minh dừng sinh quái.

## Luồng xử lý

1. `GameSceneCompositionRoot` truyền `EnemyWaveManager` qua `MatchSession` đến `GameFlowMenu.InitializeBestiary`. Sổ tay lấy sprite Idle và HP, sát thương từ prefab của từng slot. Mẹo, tên và vai trò nằm trong `GameFlowMenu.Bestiary.cs`.
2. Sau khi bridge sinh thành công tại cổng, `Spawned` cung cấp `PrefabSlot`. Mỗi bit của `RTS.Bestiary.Seen.v1` trong PlayerPrefs ứng với một slot. Thứ tự bit là Skull, Gnoll, Sentinel, Shaman, Minotaur. Không đổi thứ tự này khi sắp xếp lại giao diện.
3. Slot mới bật bit và vào hàng chờ một lần. Mỗi thông báo hiện sáu giây khi đang chơi, không chặn chuột. Sổ tay dùng sprite tô đen và dấu hỏi cho mục chưa mở. Tiến độ dùng chung các trận trên máy, độc lập với slot lưu. Trận thử trong CombatTest và lần sinh thất bại không mở mục.
4. Nhấn **B** khi chơi để tạm dừng và mở sách. Bấm từng hình để đọc. **B**, **Esc** hoặc **Close** quay về trạng thái trước khi mở. Có thể vào từ **Pause → Bestiary**.

Khi mở sách, `GameFlowMenu` lưu trạng thái Pause và `Time.timeScale`, ẩn cả bảng lẫn nút Pause rồi đặt thời gian về 0. `MenuBloom` vẽ trên Canvas riêng nên thay thứ tự các phần tử trong Canvas menu không đủ để ẩn viền sáng. Khi đóng, menu khôi phục trạng thái đã lưu. Kiểm tra trên prefab PauseMenu đã áp dụng `MenuPlate.Style` qua bốn lượt mở và đóng cho thấy cả bảy viền đều ngừng hoạt động khi đọc, chỉ hiện lại khi quay về Pause.

## Kiểm tra và giới hạn

Unity EditMode ngày 22/12 đạt 252/252 bài kiểm thử. Kiểm tra riêng trên bản tạm của PauseMenu bằng Unity MCP đã phát lại 77 sự kiện theo lịch và nhận đúng năm thông báo theo thứ tự Skull, Sentinel, Gnoll, Shaman, Minotaur. Mặt nạ cuối là 31. Thông báo ẩn khi tạm dừng. Đây là kiểm tra sự kiện mô phỏng, chưa chạy đủ trận thực tế.

![Bản dựng thử khi mở hai mục](Preview.png)

- Dùng bản tạm của PauseMenu với các mặt nạ 0, 5 và 31 để đối chiếu số mục, tên, hình và màu. Kiểm tra đêm 3 để xác nhận thông báo Gnoll và Shaman xếp hàng. Thoát rồi mở lại để kiểm tra tiến độ trên máy. Không xóa PlayerPrefs người chơi để thử.
- Khi đánh giá độ khó, chạy cùng chiến thuật trên các seed 0, 1, 1543, 137 và 901. Ghi số quái sinh thành công, thời điểm con cuối, HP Town Hall mỗi bình minh, tổn thất và tỉ lệ thắng. So sánh p95 thời gian khung hình và GC Alloc trong Profiler ở lúc mở sổ và khi xuất hiện quái mới với cùng cấu hình máy. Chưa đo lại hiệu năng hay tỉ lệ thắng cho lịch này.
- Sổ tay ghi nhận từ lúc sinh thành công, kể cả ngoài tầm nhìn. Không suy ngược những trận trước khi có tính năng. Cơ chế kiểm tra nội dung save có thể từ chối checkpoint cũ sau khi thay đổi lịch.

## Nguồn đối chiếu

[Lịch cấu hình](../../../Assets/Game/ProceduralGeneration/Resources/ProceduralNightPlan.asset), [chọn quái](../../../Assets/Game/DOTS/Integration/TacticalNightPlan.cs), [sự kiện sinh quái](../../../Assets/Game/Scripts/Managers/EnemyWaveManager.cs), [giao diện](../../../Assets/Game/Scripts/UI/GameFlowMenu.Bestiary.cs), [Minotaur](../DOTS/Minotaur.md).
