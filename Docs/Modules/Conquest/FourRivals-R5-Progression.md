# Four Rivals R5 — giá và công nghệ vùng

Giá công trình trong chiến dịch trước đây lấy thẳng từ BuildAction. Bây giờ `GameManager.QuoteConstruction` tính giá từng tài nguyên bằng giá gốc nhân 1,35 mũ số nhà cùng loại còn sống. Tower dùng 1,50. Công trình và móng đã sinh được nhận diện bằng SaveDefinitionTag. Giá làm tròn tới số nguyên gần nhất. Tooltip, khả năng chi trả và xác nhận xây dùng cùng nguồn báo giá. Lệnh xây kiểm lại ví ngay trước khi tạo móng và trừ tiền sau khi tạo thành công. Hủy xem trước không trừ tiền. Game hiện chưa có lệnh hủy móng đã đặt để hoàn tiền.

`GameplayResearch.ResearchQuote` tăng giá hiện tại 10% sau mỗi năm công nghệ hoàn tất, tối đa 60%. UI và mô phỏng dùng cùng phép tính. Nghiên cứu đang chạy tiếp tục theo thời lượng đã lưu và tiền đã trừ. Cây gốc vẫn có 50 node.

Khi một vùng bị chinh phục, UI hiện lựa chọn vĩnh viễn sau thông báo chiến dịch. Dữ liệu schema 12 mã hóa mỗi vùng bằng hai bit, một lựa chọn duy nhất. Bộ kiểm tra save từ chối lựa chọn của phe còn lõi. World nạp lại các hệ số từ dữ liệu đó. Phe cuối là chiến lợi phẩm trên màn kết quả khi trận đã kết thúc.

| Vùng | Lựa chọn 1 | Lựa chọn 2 |
|---|---|---|
| Rừng | Gỗ +15% | Giá xây −10% |
| Mỏ | Thời gian huấn luyện −15% | Công suất tháp +20% |
| Quân sự | Sức chứa khi khai thác +15% | Tốc độ xây +15% |
| Thành trì | Giá nghiên cứu −10% | Tốc độ nghiên cứu +20% |

Chạy `CampaignResearchQuotesAndChargesTheSameProgressivePrice` và `FourRivalsCampaignProbe`. Kiểm giá hai hoặc ba công trình cùng loại bằng HUD và ví. Đo chi phí làm mới action bar ở Editor và Player với cùng số công trình. Các hệ số trên là tham số thử nghiệm, chưa có số đo hiệu năng hoặc cân bằng trận.

[Kế hoạch](FourRivals-BuildPlan.md) · [Tiếp tế R4](FourRivals-R4-Supply.md)

Unity kiểm ba móng Barracks liên tiếp qua đường đặt công trình. Báo giá và số tiền trừ lần lượt là 85 gỗ/35 vàng, 115/47 và 155/64. EditMode kiểm giá sau năm nghiên cứu tăng từ 100 lên 110, rồi còn 99 khi chọn giảm giá từ Thành trì. Lựa chọn thứ hai bị bỏ qua và khởi động nghiên cứu trừ đúng 99.

Hai lượt chinh phục 4–3–1–2 và 1–2–3–4 xác nhận phần thưởng đầu tiên giữ nguyên sau khi tải. Bản đầu từ chối save vì lõi đang phát hiệu ứng chết vẫn nằm trong snapshot. Bộ kiểm tra giờ chỉ từ chối phần thưởng nếu lõi còn máu. Cả hai lượt đạt sau khi sửa. [Các quyết định cần duyệt](FourRivals-Review.md)
