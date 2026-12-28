# Four Rivals R4 — dự trữ và điểm tiếp tế

Mỗi đồn chiến dịch có một điểm tiếp tế có thể bị tấn công. Trước đây bộ đếm tuyển quân tự bổ sung tới hạn mức quân số. Bây giờ mỗi lính bổ sung phải có đủ dự trữ ở đồn. Đội hình ngày đầu được cấp theo prefab. Bốn nguồn tiếp tế dùng kho riêng của từng đồn.

| Phe | Điểm tiếp tế | Máu | Kho đầu | Sức chứa | Trữ lượng vùng | Thu ban ngày mỗi giây | Chi tuyển |
|---|---|---:|---:|---:|---:|---:|---:|
| Wildfang | Heartwood cache | 260 | 12 | 60 | 180 | 0,55 | 6 |
| Ironmaw | Ore depot | 380 | 24 | 80 | 290 | 0,65 | 8 |
| Reedhaven | Reedhaven provisions | 350 | 21 | 70 | 250 | 0,70 | 7 |
| Ashen Crown | Relic shrine | 550 | 30 | 100 | 360 | 0,80 | 10 |

Các giá trị thử nghiệm nằm trong `FourRivalsCampaign.prefab`. `EnemyWaveManager.CampaignSupply` chuyển lượng nhỏ từ trữ lượng vùng vào kho khi điểm tiếp tế còn sống và có sức chứa. Không thu ngoài ban ngày. Phá điểm tiếp tế dừng vận chuyển, đồn có thể tiêu phần còn trong kho. `EnemyWaveManager.Outposts` chỉ trừ kho khi ECS xác nhận lính đã sinh thành công. Phá cổng sẽ xóa điểm tiếp tế của phe và loại phe khỏi lượt tuyển.

Điểm tiếp tế là Entity tĩnh mang `OutpostOrder.Supply`, dùng hình trạm thứ ba của đồn đã có. Swarm ẩn hình đơn vị khỏi renderer và xử lý sát thương như mục tiêu chọn được. Lõi Ashen Crown nhận khiên từ Relic Shrine. Phá Shrine mở đường đánh lõi ngay cả đầu chiến dịch. Hai luật trước đó vẫn dùng cho hai chế độ bản thử và Conquest cũ.

Checkpoint schema 11 lưu số kho và trữ lượng theo ID. Máu của điểm tiếp tế lưu trên Entity. Nếu checkpoint đã có kho, điểm tiếp tế bị phá sẽ không được sinh lại. Mở checkpoint chiến dịch trước R4 tạo điểm tiếp tế cho đồn sống và khởi tạo kho theo prefab. Phần thưởng chiếm vùng bằng lựa chọn nghiên cứu thuộc R5.

Unity MCP đạt hai thứ tự chinh phục 4–3–1–2 và 1–2–3–4 sau khi thêm tiếp tế. Thử riêng Wildfang sau khi phá kho và loại bốn lính. Đồn tuyển đúng hai lính với 12 điểm, sau đó không bổ sung trong lượt theo dõi chín giây mô phỏng.

Chạy `FourRivalsCampaignProbe` để kiểm sát thương bị chặn khi Shrine còn sống, ngừng thu khi phá tiếp tế, tải lại và thắng theo hai thứ tự. Để đo CPU, đối chiếu `RTS.DOTS.Tick` trên seed và quân số cố định, ghi thêm số thực thể Supply. Chưa đo hiệu năng hoặc cân bằng. [Kế hoạch](FourRivals-BuildPlan.md) · [Chiến dịch](FourRivals-R3-Campaign.md)
