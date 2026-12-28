# Four Rivals R3 — mở chiến dịch bốn vùng

`FourRivalsCampaign.prefab` nối đủ 16 loại quân vào bốn vùng sinh theo seed. Mở `ProceduralGame`, bật **Four Rivals Campaign** trong `GameSceneCompositionRoot` và Play trực tiếp scene. Cấu hình này dùng luật chiến dịch và cơ chế đánh úp của Ironmaw. Four Rivals Preview hai phe tiếp tục dùng cho thử nhanh R1/R2.

| Vùng | Phe | Thủ lĩnh | Đội hình | Ngày gia nhập |
|---|---|---|---|---:|
| Rừng | Wildfang | Bear | Spider, Snake, Lizard | 1 |
| Mỏ | Ironmaw | Troll | Gnoll, Thief, Gnome | 4 |
| Quân sự | Reedhaven | Turtle | Paddle Fish, Harpoon Fish, Panda | 7 |
| Thành trì | Ashen Crown | Minotaur | Skull, Spear Sentinel, Shaman | 10 |

Mỗi phe có thông báo theo ngày, tránh xuất quân khi trung lập và tham chiến khi nhận sát thương. Ironmaw dùng cống nạp và báo cáo trinh sát. Thủ lĩnh chỉ sinh lúc đầu. Khi phá cổng trong chiến dịch, phe dừng tuyển và quân còn sống mất mục tiêu, trở nên không thể chọn rồi rút khỏi trận. Người chơi có thể phá Thành trì trước ngày 10 vì tạm tắt khiên 24 công nghệ cho riêng chiến dịch. Các hạng công thành từ nghiên cứu vẫn được tính.

`GameSceneCompositionRoot` chọn prefab theo chế độ. `EnemyWaveManager.Outposts` nối từng mục trong prefab với ID 1–4 và lệnh ECS. Schema 9 thêm `Wave.RivalCampaign` để phân biệt chiến dịch với Conquest bốn đồn trước đây. Các save schema cũ nâng trường này thành false. Bộ kiểm tra yêu cầu bản đồ năm vùng và bốn đồn khi cờ chiến dịch bật. Khi tải, chế độ lấy từ save để tránh dựng nhầm prefab.

Để kiểm tra, chạy `FourRivalsCampaignProbe.Run` với `strongholdFirst` true và false qua Unity MCP. Probe dùng sát thương trực tiếp để kiểm thứ tự phá đồn, tải sau khi hạ đồn đầu và điều kiện thắng. Chế độ false còn kiểm tuyên chiến ngày 7 và 10. Đo `RTS.DOTS.Tick` và `SwarmAgentJob` với cùng seed và cùng số quân trước khi so sánh CPU. Chưa có số đo Player. [Công cụ kiểm thử](../../../Tools/FourRivalsCampaignProbe.cs) · [Đội hình](FourRivals-R3-Roster.md) · [Kế hoạch](FourRivals-BuildPlan.md)

Unity MCP trên seed 1 đạt cả thứ tự 4–3–1–2 và 1–2–3–4. Hai lượt tải lại sau khi phá đồn đầu và đạt Victory khi còn Hall. Lượt thứ hai xác nhận mốc ngày 7 và 10. Kết quả kiểm luật, chưa đánh giá cân bằng bằng lệnh thủ công.

## Nhật ký và kết quả chiến dịch

Schema 10 lưu `Wave.RivalJournal`. Mỗi sự kiện giữ ID phe, loại sự kiện, ngày và thời gian mô phỏng. Ironmaw đổi lời đòi cống theo tình trạng Wildfang. Phe cuối gửi lời thách thức một lần. Màn kết quả hiển thị seed, thời gian, độ khó Standard, phiên bản luật Four Rivals và thứ tự các phe bị chinh phục từ nhật ký. Đồn đã thấy trong sương có biểu tượng thủ lĩnh trên cổng. Khi mở save chiến dịch schema 9, nhật ký bắt đầu rỗng và ghi tiếp những sự kiện sau thời điểm tải.
