# Four Rivals R6 — kiểm thử chiến dịch

Trận mới từ MainMenu dùng Four Rivals Campaign trên `ProceduralGame`. Có thể dùng Inspector để thử chế độ hai phe hoặc Conquest cũ. Checkpoint tự chọn lại chế độ dựa trên dữ liệu lưu. Giá, đội hình và mốc ngoại giao lấy từ prefab và hệ thống gameplay tương ứng.

## Ma trận chức năng

| Seed | Thứ tự hạ đồn | Kết quả |
|---:|---|---|
| 0 | 4–3–1–2 | Victory |
| 1 | 4–3–1–2 và 1–2–3–4 | Victory |
| 1543 | 1–2–3–4 | Victory |
| 137 | 4–3–1–2 | Victory |
| 901 | 1–2–3–4 | Victory |

Các lượt Unity MCP cấp sát thương có kiểm soát lên Shrine, điểm tiếp tế và lõi. Kiểm khiên, ngừng thu nhập, thứ tự sự kiện, phần thưởng không chọn lại, và checkpoint sau đồn đầu. Kết quả này kiểm đúng luật và khả năng tải trong Editor. Tình trạng các mốc trước nằm trong build plan và tài liệu từng đợt.

EditMode đạt 302/302 bài kiểm thử, gồm DOTS 195/195, SaveLoad 72/72 và ProceduralGeneration 35/35.

Unity Editor đọc lại một checkpoint Conquest schema 3 có sẵn ở ngày 2. Checkpoint khôi phục bốn đồn và giữ chế độ Conquest cũ. Lượt thử đọc checkpoint trực tiếp, không ghi lại slot.

## Ngày trên HUD

`WaveProgressPanel.prefab` chứa nhãn Campaign Day, lấy ngày từ `DayNightCycleManager` qua `WaveProgressUI`. Khi bắt đầu hoặc tải chiến dịch, HUD lấy ngày hiện tại. Qua bình minh, callback cập nhật nội dung một lần. Đồng hồ bên phải đếm thời gian còn lại của pha hiện tại. Cảnh báo xuất quân của rival vẫn xuất hiện theo sự kiện thực tế. Các chế độ cũ dùng thanh báo đợt địch như trước.

Play Mode seed 1 kiểm nhãn ở ngày 1, 7 và 10, rồi đối chiếu với ngày đã lưu khi nạp lại checkpoint giữa chiến dịch. Lượt này vẫn kết thúc Victory theo thứ tự 1–2–3–4. Kiểm thêm bằng ảnh Game View 1920 × 1080. Nhãn ngày không tạo dữ liệu lưu riêng hoặc cập nhật chuỗi mỗi frame.

## Hiệu năng và lượt bot

Mẫu Editor seed 1 ở 1920 × 1080, đêm ngày 1, 68 thực thể Swarm. 803 mẫu frame có p50 9,87 ms và p95 15,74 ms. Marker `RTS.DOTS.Tick` có 478 mẫu, p50 1,83 ms và p95 2,18 ms. Đây là một cửa sổ 8 giây trong Game View, đo ở tốc độ mô phỏng 1×.

Bot Conquest dùng chi phí xây động và chuyển mục tiêu sang Relic Shrine khi lõi còn khiên. Lượt seed 1 dừng theo giới hạn 80 giây thực ở ngày 7, còn ba đồn và Town Hall giữ đủ 1.200 HP. Lượt này dùng lệnh gameplay và chạy tăng tốc.

Chạy nối trận seed 1 thêm 47,9 giây thực. Bot thắng ngày 11, vào cuối ban ngày, khi Town Hall còn 1.200 HP và đã hoàn tất 11 công nghệ. Bot phá Shrine trước lõi Thành trì và dùng lệnh giao chiến để hạ các đồn. Đây là một lượt tự động tăng tốc, chưa thay cho lượt nghiệm thu thủ công hoặc cân bằng nhiều seed.

Sau khi mở trinh sát và đánh úp cho [cả bốn phe](FourRivals-R3-Campaign.md#trinh-sát-của-bốn-phe), bot bắt đầu lại seed 1 và thắng ở giây 67,4 ban ngày của ngày 12. Town Hall còn 1.200 HP, đã hoàn tất 11 công nghệ và không cần Tower. Lượt tăng tốc chạy 139,2 giây thực trong Editor. Các số từ lượt trước được giữ để đối chiếu.

## Cách chạy lại

1. Chạy `FourRivalsCampaignProbe.Run` trong Play Mode với `seed` và `strongholdFirst`. Chạy các bộ EditMode DOTS, SaveLoad và ProceduralGeneration.
2. Dùng `FourRivalsPerformanceProbe.Run` để đo cửa sổ đêm đầu trong Game View ở tốc độ 1×. Công cụ lấy p50 và p95 frame và `RTS.DOTS.Tick` khi có marker. Giữ seed, độ phân giải, số quân và chế độ foreground khi lấy mẫu đối chứng. Không gộp số đo Editor và Player.
3. Trong Play Mode, mở New Game từ MainMenu, lưu và tải lại để đối chiếu ngày, trạng thái ngoại giao và các đồn còn lại. Phạm vi nghiệm thu hiện tại là Unity Editor.

Chỉ số tham số chiến dịch và câu hỏi cân bằng xem ở [mục cần duyệt](FourRivals-Review.md). [Build plan](FourRivals-BuildPlan.md)
