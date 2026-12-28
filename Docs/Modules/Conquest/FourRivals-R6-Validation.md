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

Mẫu Editor seed 1 ở 1920 × 1080, đêm ngày 1, 68 thực thể Swarm. 803 mẫu frame có p50 9,87 ms và p95 15,74 ms. Marker `RTS.DOTS.Tick` có 478 mẫu, p50 1,83 ms và p95 2,18 ms. Đây là một cửa sổ 8 giây trong Game View, đo ở tốc độ mô phỏng 1×.

Bot Conquest dùng chi phí xây động và chuyển mục tiêu sang Relic Shrine khi lõi còn khiên. Lượt seed 1 dừng theo giới hạn 80 giây thực ở ngày 7, còn ba đồn và Town Hall giữ đủ 1.200 HP. Lượt này dùng lệnh gameplay và chạy tăng tốc.

Chạy nối trận seed 1 thêm 47,9 giây thực. Bot thắng ngày 11, vào cuối ban ngày, khi Town Hall còn 1.200 HP và đã hoàn tất 11 công nghệ. Bot phá Shrine trước lõi Thành trì và dùng lệnh giao chiến để hạ các đồn. Đây là một lượt tự động tăng tốc, chưa thay cho lượt nghiệm thu thủ công hoặc cân bằng nhiều seed.

## Cách chạy lại

1. Chạy `FourRivalsCampaignProbe.Run` trong Play Mode với `seed` và `strongholdFirst`. Chạy các bộ EditMode DOTS, SaveLoad và ProceduralGeneration.
2. Dùng `FourRivalsPerformanceProbe.Run` để đo cửa sổ đêm đầu trong Game View ở tốc độ 1×. Công cụ lấy p50 và p95 frame và `RTS.DOTS.Tick` khi có marker. Giữ seed, độ phân giải, số quân và chế độ foreground khi lấy mẫu đối chứng. Không gộp số đo Editor và Player.
3. Dùng `BuildFourRivalsCampaign.Run` trong Edit Mode để build Windows x64 từ Build Settings vào `.utmp/four-rivals-*`. Tệp `build.json` cùng thư mục ghi kết quả. Chạy file EXE, chọn New Game, sau đó lưu và mở lại tiến trình bằng Continue.

Chỉ số tham số chiến dịch và câu hỏi cân bằng xem ở [mục cần duyệt](FourRivals-Review.md). [Build plan](FourRivals-BuildPlan.md)
