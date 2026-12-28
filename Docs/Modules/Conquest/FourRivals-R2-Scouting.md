# Four Rivals R2 — trinh sát Ironmaw

Đợt này thêm một nhiệm vụ trinh sát vào bản thử hai phe. Trước đây Thief tuần tra hoặc đi cùng đợt tập kết. Bây giờ Ironmaw có thể điều một Thief có sẵn đi quan sát ban ngày, sau khi đã tham chiến. Thief giữ nguyên prefab, máu và khả năng bị tấn công. Chọn quân trinh sát qua trường `Scout` trong `Assets/Game/Resources/FourRivalsPreview.prefab`.

## Luồng và tham số

- `EnemyWaveManager.RivalScouting.cs` kiểm tra mỗi 2 giây mô phỏng. Chọn một lính Guard rảnh thuộc loại Scout được khai báo, đồng thời giữ lại ít nhất 40% chỉ tiêu quân đồn trú. Mỗi phe có tối đa một trinh sát đang làm nhiệm vụ.
- `SwarmJobs.cs` cho lệnh `Scout` đi theo trường đường hiện có về khu vực Town Hall. Trinh sát di chuyển qua đường đi thật và bỏ qua việc chủ động giao chiến trong khi làm nhiệm vụ.
- Phần quan sát kiểm Town Hall và các đơn vị chiến đấu gần Hall. Đơn vị phải cách Thief tối đa 8 đơn vị và có đoạn nhìn đến mép thân trên lưới. Vùng bị chặn giữa đường cản quan sát. Ghi tâm Hall, thời điểm và số người phòng thủ nhìn thấy, gồm tháp. Dân và Town Hall không tính vào quân phòng thủ.
- Khi lấy được tin, Thief nhận lệnh Return. Nếu bị chặn đường, nhiệm vụ hết hạn sau 90 giây. Độ tin cậy giảm tuyến tính từ 1 về 0 sau 30 giây mô phỏng. Khi bị chặn trước khi thấy Hall, trinh sát không tạo tin mới. Ý định đánh úp dựa trên độ tin cậy thuộc đợt sau.
- Tìm đường tái sử dụng trường tới Town Hall, gồm cơ chế chọn Hall chung đã có. Số quân phòng thủ là số nhìn thấy từ một vị trí, vì vậy vật cản và góc quan sát ảnh hưởng kết quả.

## Checkpoint và tích hợp

Schema 7 thêm `Wave.RivalScouting` để lưu trạng thái theo ID vùng. Lệnh Scout đi theo Entity đã lưu, còn dữ liệu theo phe giữ thời điểm quan sát, mẫu tiếp theo và hạn điều quân. Decoder nâng schema 2–6 bằng danh sách trinh sát rỗng. Bộ kiểm tra từ chối bản ghi ngoài chế độ thử, ID vùng trùng hoặc nhiều thực thể Scout cùng phe.

## Cách chạy và đối chứng

1. Bật Four Rivals Preview và Play trực tiếp `ProceduralGame`. Kích hoạt chiến tranh với Ironmaw và quan sát Thief đi về phía căn cứ.
2. Qua Unity MCP `csharp-exec`, chạy class `FourRivalsScoutingProbe`, method `Run` từ [công cụ kiểm thử](../../../Tools/FourRivalsScoutingProbe.cs). Truyền `{intercept: true}` để thử chặn Thief trước khi thấy Hall, rồi `{intercept: false}` để lưu và tải lại giữa đường, sau đó đợi báo cáo. Mỗi lần mở một trận thử mới.
3. EditMode `SchemaSixUpgradesWithoutInventingScoutingIntelligence` kiểm tra mở checkpoint schema 6 với danh sách tin rỗng. Các phép thử R1 dùng lại để đối chiếu tuyên chiến trước khi cử trinh sát.
4. Khi đo CPU, lấy `RTS.RivalScouting`, `RTS.DOTS.Tick` và `SwarmAgentJob` trên cùng seed, số quân và nhịp mô phỏng. Chưa có số đo Player.

## Kết quả kiểm tra

Hai lượt Play Mode qua Unity MCP trên seed 1 đạt. Khi Ironmaw còn trung lập, không có Scout. Sau khi bị tác động, đúng một Thief rời đồn. Lượt chặn Thief trên đường không tạo báo cáo. Lượt tải giữa đường giữ lệnh Scout và hạn nhiệm vụ, sau đó Thief đi tới tầm nhìn, ghi vị trí Hall và nhận lệnh Return. Lượt quan sát ghi 0 quân phòng thủ nhìn thấy. Chưa đối chứng nhiều bố trí phòng thủ hoặc địa hình khác.

[Kế hoạch Four Rivals](FourRivals-BuildPlan.md) · [Ngoại giao R1](FourRivals-R1-Diplomacy.md) · [Kiến trúc DOTS](../DOTS/Architecture.md)
