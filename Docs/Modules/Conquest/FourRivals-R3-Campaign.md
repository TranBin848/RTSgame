# Four Rivals R3 — mở chiến dịch bốn vùng

[Luồng ra mắt và ngoại giao hiện tại](FourRivals-Arrivals.md) thay lời tuyên chiến và cống nạp theo ngày của chiến dịch R3.

`FourRivalsCampaign.prefab` nối đủ 16 loại quân vào bốn vùng sinh theo seed. Trận mới từ MainMenu mở chiến dịch này theo cấu hình `ProceduralGame`. Có thể bật Four Rivals Preview trong Inspector để thử nhanh R1/R2 với hai phe.

| Vùng | Phe | Thủ lĩnh | Đội hình | Ngày gia nhập |
|---|---|---|---|---:|
| Rừng | Wildfang | Bear | Spider, Snake, Lizard | 1 |
| Mỏ | Ironmaw | Troll | Gnoll, Thief, Gnome | 4 |
| Quân sự | Reedhaven | Turtle | Paddle Fish, Harpoon Fish, Panda | 7 |
| Thành trì | Ashen Crown | Minotaur | Skull, Spear Sentinel, Shaman | 10 |

Mỗi phe có thông báo theo ngày, tránh xuất quân khi trung lập và tham chiến khi nhận sát thương. Ironmaw dùng cống nạp và báo cáo trinh sát. Thủ lĩnh chỉ sinh lúc đầu. Khi phá cổng trong chiến dịch, phe dừng tuyển và quân còn sống mất mục tiêu rồi rút khỏi trận. Người chơi có thể phá Thành trì trước ngày 10 bằng cách phá Relic Shrine. Các hạng công thành từ nghiên cứu vẫn được tính.

`GameSceneCompositionRoot` chọn prefab theo chế độ. `EnemyWaveManager.Outposts` nối từng mục trong prefab với ID 1–4 và lệnh ECS. Schema 9 thêm `Wave.RivalCampaign` để phân biệt chiến dịch với Conquest bốn đồn trước đây. Các save schema cũ nâng trường này thành false. Bộ kiểm tra yêu cầu bản đồ năm vùng và bốn đồn khi cờ chiến dịch bật. Khi tải, chế độ lấy từ save để tránh dựng nhầm prefab.

Để kiểm tra, chạy `FourRivalsCampaignProbe.Run` với `strongholdFirst` true và false qua Unity MCP. Probe dùng sát thương trực tiếp để kiểm thứ tự phá đồn, tải sau khi hạ đồn đầu và điều kiện thắng. Chế độ false còn kiểm tuyên chiến ngày 7 và 10. Đo `RTS.DOTS.Tick` và `SwarmAgentJob` với cùng seed và cùng số quân trước khi so sánh CPU. Chưa có số đo Player. [Công cụ kiểm thử](../../../Tools/FourRivalsCampaignProbe.cs) · [Đội hình](FourRivals-R3-Roster.md) · [Kế hoạch](FourRivals-BuildPlan.md)

Unity MCP trên seed 1 đạt cả thứ tự 4–3–1–2 và 1–2–3–4. Hai lượt tải lại sau khi phá đồn đầu và đạt Victory khi còn Hall. Lượt thứ hai xác nhận mốc ngày 7 và 10. Kết quả kiểm luật, chưa đánh giá cân bằng bằng lệnh thủ công.

## Nhật ký và kết quả chiến dịch

Schema 10 lưu `Wave.RivalJournal`. Mỗi sự kiện giữ ID phe, loại sự kiện, ngày và thời gian mô phỏng. Ironmaw đổi lời đòi cống theo tình trạng Wildfang. Phe cuối gửi lời thách thức một lần. Màn kết quả hiển thị seed, thời gian, độ khó Standard, phiên bản luật Four Rivals và thứ tự các phe bị chinh phục từ nhật ký. Đồn đã thấy trong sương có biểu tượng thủ lĩnh trên cổng. Khi mở save chiến dịch schema 9, nhật ký bắt đầu rỗng và ghi tiếp những sự kiện sau thời điểm tải.

## Trinh sát của bốn phe

Trong cấu hình trước đây, Ironmaw cử Thief đánh giá Town Hall và ba phe còn lại tập kết vào hoàng hôn. Prefab chiến dịch giờ chỉ định Spider cho Wildfang, Thief cho Ironmaw, Paddle Fish cho Reedhaven và Skull cho Ashen Crown. Mỗi phe chọn quân từ roster đang sống, chỉ cử trinh sát khi đã tham chiến. Một đồn có thể giữ nhà hoặc mở đợt đánh úp khi báo cáo đủ mới, còn đường đi và đủ quân. Cả bốn dùng ngưỡng 0,60 và tỷ lệ quân giữ nhà tối thiểu 40%. Giết trinh sát trước khi nó thấy Hall sẽ ngăn báo cáo mới của phe đó. Các lệnh Raid từ checkpoint cũ tiếp tục xử lý theo vòng đời hiện có.

`EnemyWaveManager.RivalScouting.cs` và `EnemyWaveManager.RivalAmbush.cs` xử lý từng phe bằng ID và tái sử dụng trường đường tới Hall. Tệp lưu dùng các trường sẵn có cho tối đa một trinh sát và một toán đánh úp trên mỗi phe. Mục tiêu đánh úp vẫn là Hall mà trinh sát thấy. Xem giới hạn và ngưỡng ở [R2](FourRivals-R2-Ambush.md).

Trong Unity Editor, chạy `FourRivalsScoutCampaignProbe.Run` để kiểm cả bốn phe cùng tham chiến, trinh sát đúng prefab, quan sát Hall và điều quân. Probe tua mốc tới ngày 10 để có đủ bốn phe, sau đó để trinh sát và toán đánh úp tự di chuyển. Khi lấy số đo Editor, dùng cùng seed, ngày và quân số. Các chỉ số đêm đầu ở R6 được lấy trước khi mở trinh sát cho cả bốn phe.

Seed 1 và 1543 đều có báo cáo thật từ bốn trinh sát. Quân xuất kích lần lượt là 5/9/10/16 và 5/9/9/17. Cả hai lượt tải lại đúng quân số cam kết và hạn hành quân khi bốn toán cùng hoạt động. Lượt phá Thành trì trước trên seed 1543 vẫn đạt Victory.
