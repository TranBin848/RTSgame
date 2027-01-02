# Dữ liệu các chương 6 và 7

Ngày 02/01/2027, Unity 6000.3.11f1, mốc Git 6e4ca771. Trong lúc đo có thay đổi cục bộ chưa commit. local-files.txt liệt kê đường dẫn được theo dõi đã thay đổi trong Assets/Game, không chứa bản sao các thay đổi. Không coi checkout mốc này là bản sao tuyệt đối của môi trường đo. Xem environment.txt để biết thiết bị, bộ đếm và phiên bản. Giờ trong tệp môi trường là UTC.

## Đọc dữ liệu

Chạy `python Outputs/Thesis/Evidence-06/summarize.py` bằng Python 3 với thư viện chuẩn từ gốc dự án. Tệp đọc trực tiếp các CSV bên cạnh nó. Đơn vị thời gian hiệu năng là ms, thời gian mô phỏng trong march.csv tính bằng ticks/30. Số thập phân trong CSV dùng dấu chấm. Chỉ số seed, map, unit, pair và attempt bắt đầu từ 0.

- Bảng 6.1 mô tả thiết kế. Bảng 6.2 và 6.3 dựa trên tests.csv cùng mã các ca kiểm tra. duration ở định dạng giờ, phút, giây.
- Bảng 6.4 và Hình 6.1 dùng maps.csv. Cột attempt là chỉ số phương án được chấp nhận, nên số lần thử bằng attempt + 1.
- Bảng 6.5 mô tả Tools/NavBench.cs. Bảng 6.6, 6.7 và Hình 6.2 dùng timings.csv. A = reset, B = stamp, C = shared. Mỗi tổ hợp có 30 mẫu. P95 lấy hạng 29. Mỗi biểu đồ nhỏ có thang riêng.
- Bảng 6.8 dùng routes.csv. reference_steps bằng -1 khi không thể tới đích. direct_in_batch và fields lặp lại 16 lần cho mỗi nhóm, chỉ cộng một lần trên mỗi map.
- Bảng 6.9 và Hình 6.4 dùng march.csv. pair trong hình hiển thị bằng chỉ số CSV cộng một. order bằng 0 là lần chạy trước. replan_ms bằng 0 ở Open và Bridge vì hai bố cục đó không đổi lưới.
- Hình 6.3 minh họa bố cục của ThesisMarch.cs. Bảng 6.10–6.13 và Hình 6.5–6.8 sử dụng [đợt mở rộng](Extension/README.md).
- Bảng 6.14 trích hồ sơ WebGL cũ tại [ItchWeb.md](../../../Docs/Modules/GameExperience/ItchWeb.md), mục 374a541e. Không ghép các mẫu đó với mẫu Editor.
- Hai tệp có tiền tố pilot- lưu đợt thăm dò, trùng thời gian chạy bộ kiểm thử lưu tải. Đợt chính bắt đầu lúc 04:42:20 UTC, sau mốc kết thúc kiểm thử 04:41:56 UTC. Không gộp hai đợt.

## Tái lập trong Unity

1. Mở đúng dự án trong Unity Editor và thoát Play Mode. Chờ biên dịch xong. Dùng Unity MCP tests-run với testMode EditMode, includePassingTests bật, chạy riêng RTS.DOTS.Tests, RTS.ProceduralGeneration.Tests và RTS.SaveLoad.Tests. Chờ hoàn tất trước khi đo hiệu năng.
2. Dùng Unity MCP csharp-exec ở chế độ full class. Gửi toàn văn từng tệp C# bên dưới, tên lớp trùng tên tệp không có đuôi, phương thức Run, thời gian chờ 125 giây. Không đưa các tệp này vào Assets. Kết quả được tạo trong Temp, không tự ghi đè bộ CSV đã lưu.
3. ThesisMaps.cs tạo 100 cặp bản đồ từ cấu hình mặc định FourFrontiers. CheckNav.cs trong thư mục này là biến thể của Tools/CheckNav.cs với seed 20270102, 200 lưới và 30 vách chắn. Hai tác vụ kiểm tra tính đúng này không được dùng để tính thời gian.
4. [NavBench.cs](../../../Tools/NavBench.cs) ghi timings.csv và environment.txt. ThesisMarch.cs dùng phần mô phỏng của [FormationComparison.cs](../../../Assets/Game/DOTS/Editor/FormationComparison.cs), thêm hai cặp làm nóng và đảo thứ tự cho 20 cặp trên mỗi địa hình. Cả hai chạy World riêng, không dùng trận đang chơi.
5. Để so sánh đợt mới, sao chép thư mục dữ liệu ra vị trí khác, cập nhật CSV của bản sao và chạy lại summarize.py. Duy trì schema, số lần lặp và tên tệp nếu dùng nguyên mã tổng hợp. Điều kiện kiểm tra trong mã tổng hợp có thể báo lỗi nếu dữ liệu mới khác tiêu chí. Các trung vị thời gian có thể thay đổi theo tải máy.
