# Đối chiếu góp ý với bản khóa luận bổ sung

Bản đọc là [Khoa-luan-Chuong-1-7-Bo-sung.docx](Khoa-luan-Chuong-1-7-Bo-sung.docx). [Bản trước khi sửa](Khoa-luan-Chuong-1-7.docx) và các chương rời được giữ nguyên. Phạm vi biên soạn gồm nội dung học thuật và tích hợp vào một bản sao. Không thay đổi Unity hoặc chạy thêm thực nghiệm. Không tìm thấy HTML của khóa luận trong các tệp dự án được theo dõi.

| Vị trí | Lý do và nội dung bổ sung | Nguồn đối chiếu |
|---|---|---|
| 1.2.2, 7.2–7.3 | Xác định phần tác giả thiết kế, phân biệt tính nhất quán của giao dịch với phản hồi HUD | Mục 1.3, Bảng 6.2–6.3, [tests.csv](Evidence-06/tests.csv) |
| 2.5.4, 2.6.3 | Phân biệt ký hiệu B và b, đối chiếu sáu nghiên cứu trong Bảng 2.2 | [2]–[5], [8] và [công trình ORCA của nhóm tác giả](https://gamma-web.iacs.umd.edu/ORCA/) [10] |
| 4.4.2, 5.3.7 | Giải thích vòng đời bộ nhớ, giới hạn ngân sách và chi phí theo (5.4a) | [GameplaySimulationSystem](../../Assets/Game/DOTS/Runtime/GameplaySimulationSystem.cs), [GameplayActorJobs](../../Assets/Game/DOTS/Runtime/GameplayActorJobs.cs), [NavBench](../../Tools/NavBench.cs) |
| 6.5.2 | Giải thích chênh lệch hai bước và độ tập trung của mẫu ở 43 bước | [CheckNav](Evidence-06/CheckNav.cs), [routes.csv](Evidence-06/routes.csv) |
| 6.6.2 | Tách trung vị hiệu khỏi hiệu hai trung vị, tách thời gian thực thi khỏi thời gian mô phỏng | [ThesisMarch](Evidence-06/ThesisMarch.cs), [march.csv](Evidence-06/march.csv) |
| 6.7–6.9, Phụ lục A | Đối chiếu điểm dừng, cách lấy mẫu theo cặp và phạm vi địa hình tĩnh | [Hồ sơ mở rộng](Evidence-06/Extension/README.md), [phân tích](Evidence-06/Extension/analyze.py), [WebGL](../../Docs/Modules/GameExperience/ItchWeb.md) |
| 7.4 | Đề xuất truy vết, độ nhạy, điều hướng thích ứng, WebGL, phân bố tài nguyên và HUD | Các giới hạn ở 6.9 và 7.2. Chưa có kết quả cho các thiết kế này. |

## Kiểm tra số liệu

- Trong [routes.csv](Evidence-06/routes.csv), nhóm theo reference_steps cho 496 giá trị −1, 2.370 giá trị 43, 242 giá trị 45, 66 giá trị 47 và 26 giá trị 49. Loại −1 khi so độ dài. Năm ngoại lệ đều tăng từ 43 lên 45. Không có cờ lựa chọn đường riêng cho từng đơn vị.
- Trong [march.csv](Evidence-06/march.csv), lọc layout = Block, ghép stamp với shared theo pair. Trung vị replan_ms lần lượt là 3,32335 và 0,72630. Tỷ lệ giảm tính từ các số chưa làm tròn là 78,15%. Hiệu hai trung vị là 2,59705 ms. Trung vị 20 hiệu là 2,4484 ms. Mọi cặp chênh 393 − 386 = 7 tick.
- Các tập pilot được giữ nguyên ngoài phân tích. Đã chạy lại [summarize.py](Evidence-06/summarize.py) và [analyze.py](Evidence-06/Extension/analyze.py) trên dữ liệu lưu sẵn. Có thể tính lại các thống kê từ CSV, chưa thể tái tạo tuyệt đối trạng thái mã nguồn vì hai lần đo có thay đổi cục bộ.
