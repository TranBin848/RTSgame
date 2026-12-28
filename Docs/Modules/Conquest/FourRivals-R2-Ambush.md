# Four Rivals R2 — quyết định đánh úp Town Hall

Ironmaw trong Four Rivals Preview dùng tin của Thief để chọn giữa giữ quân và đánh Town Hall. Trước đợt này, Ironmaw tập kết theo lịch hoàng hôn khi đã thù địch. Bây giờ, phe có thể xuất quân theo cơ hội trong bất kỳ pha nào. Wildfang tiếp tục tập kết theo lịch. Cấu hình `OpportunityRaids`, `RaidThreshold` (0,60) và `HomeReserve` (40%) chỉnh trong `Assets/Game/Resources/FourRivalsPreview.prefab`. Các giá trị là tham số thử nghiệm.

## Quyết định và hành quân

- `EnemyWaveManager.RivalAmbush.cs` đánh giá mỗi 2 giây mô phỏng. Cần phe đang thù địch, đồn còn sống và trên nửa máu, tin chưa quá 30 giây, Hall đã báo khớp với mục tiêu của trường đường, và ít nhất ba lính Guard rảnh có đường đi. Lấy quân đang có, giữ lại ít nhất 40% quân còn sống ở đồn và giới hạn đội xuất kích theo hạn mức của ngày.
- Điểm bằng 0,35 × sơ hở + 0,25 × lợi thế + 0,20 × giá trị Hall (1) + 0,20 × độ tin cậy − 0,20 × chi phí đường. Sơ hở giảm tuyến tính từ 1 xuống 0 khi số quân được nhìn thấy tăng từ 0 lên 15. Lợi thế là số lính sẵn sàng chia cho số lớn hơn giữa quân sẵn sàng và hai lần số quân phòng thủ. Chi phí lấy khoảng cách tuyến tính chia 100 rồi giới hạn ở 1. Trường đường DOTS xác nhận hướng đi hiện có, không chạy thêm BFS riêng.
- Điểm đủ ngưỡng thì chọn lính Guard theo thứ tự roster, chuyển sang `AmbushRally`, đợi bốn giây rồi chuyển sang `Ambush`. Quân đi và giao chiến bằng `SwarmAgentJob`. Nếu lõi bị đánh trong nhiệm vụ, đích đổi, hết 90 giây, đường bị chặn hoặc mất ít nhất một nửa toán quân, toán nhận Return. Sau khi rút, đồn đợi 35 giây trước khi cân nhắc lại.
- Cảnh báo có chân dung và tiếng còi khi người chơi nhìn thấy toán đang hành quân. Cảnh báo dùng lại prefab ngoại giao R1. Unity Console ghi lý do giữ quân, điểm khi tập kết, thời điểm xuất phát và lý do rút. Tài liệu này giới hạn quyết định ở Hall. Đánh kho hoặc đổi mục tiêu sang kho cần đường đi và dữ liệu quan sát tương ứng ở đợt sau.

## Lưu trận

Schema 8 thêm `Wave.RivalAmbushes`. Bản ghi chứa đích đã quan sát, số quân cam kết, máu lõi lúc chọn nhiệm vụ, hạn điều quân, hạn nhiệm vụ, thời điểm được thử lại, nhịp đánh giá và cờ đã cảnh báo. Từng Entity giữ lệnh tập kết hoặc hành quân. Bộ kiểm tra đối chiếu số quân làm nhiệm vụ với bản ghi phe. Nâng checkpoint schema 2–7 giữ danh sách đánh úp rỗng, các lệnh Raid cũ vẫn qua luồng rút quân hiện có.

## Chạy và đo

1. Bật Four Rivals Preview và Play trực tiếp `ProceduralGame`. Chặn Thief trước khi nó thấy Hall, hoặc giữ quân phòng thủ gần Hall để thay đổi tin mà Ironmaw nhận được.
2. [FourRivalsAmbushProbe.cs](../../../Tools/FourRivalsAmbushProbe.cs) chạy qua Unity MCP `csharp-exec`, class `FourRivalsAmbushProbe`, method `Run`. Truyền `{scenario:"open"}`, `{scenario:"guarded"}`, `{scenario:"unknown"}` cho ba lượt trận thử. Công cụ dùng cùng cách tạo checkpoint đầu ngày 2 và đưa vào báo cáo cố định 5 quân, 15 quân hoặc bỏ trống. Đây là phép thử quyết định và đường lưu trận. Thử để Thief tự quan sát và đưa 25 trong 30 quân đi đánh Bear là bước chơi thử tiếp theo trong kế hoạch.
3. Dùng Profiler lấy `RTS.RivalAmbush`, `RTS.RivalScouting`, `SwarmAgentJob`, CPU và số quân trên cùng seed. So với đợt R1 và ghi riêng thời điểm tập kết, hành quân, rút. Chưa có số đo hiệu năng hay cân bằng Player.

## Kết quả kiểm tra

Unity MCP chạy ba nhánh Play Mode trên seed 1. Với báo cáo 5 quân, điểm 0,69 vượt ngưỡng 0,60 và 7 lính xuất phát. Tải lại giữa đường giữ cả 7 lính và hạn nhiệm vụ. Gây sát thương lên lõi Ironmaw khiến quân nhận lệnh rút. Với báo cáo 15 quân, điểm 0,34 và Ironmaw giữ đồn. Khi chưa có tin, Ironmaw giữ quân và tiếp tục cho Thief quan sát. Khi để trận này chạy tiếp, log ghi báo cáo 0 quân nhìn thấy và một đợt xuất kích 7 lính. Chưa chạy đủ kịch bản điều 25 trong 30 quân đi công thành hoặc kiểm cảnh báo bằng thao tác thủ công.

EditMode đạt phép thử nâng schema 7 lên 8, với danh sách toán đánh úp rỗng.

[Build plan](FourRivals-BuildPlan.md) · [Trinh sát](FourRivals-R2-Scouting.md) · [DOTS](../DOTS/Architecture.md)
