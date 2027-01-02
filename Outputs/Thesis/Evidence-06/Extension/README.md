# Đợt mở rộng thực nghiệm điều hướng ngày 02/01/2027

Phạm vi là Chương 4–7, phần 6.7 và 6.8 của bản thảo trong Outputs/Thesis. Mốc edb87f1f, Unity 6000.3.11f1, cảnh MainMenu ngoài Play Mode. Tệp local-files.txt ghi đường dẫn thay đổi cục bộ, không phải bản sao nội dung. Không thay đổi scene, prefab, cấu hình ngân sách mặc định hay thuật toán trong Assets. Các script C# chỉ chạy qua Unity MCP csharp-exec ở chế độ full class, tên lớp trùng tên tệp, phương thức Run, timeout 180 giây.

## Phân biệt các đợt đo

Đợt đầu trong thư mục cha đo nhóm tối đa 16 quân. Cập nhật này đo tới 128 quân ở mức lập tuyến. Không gộp hai đợt. Không ghi đè routes.csv trong thư mục cha. world ECS được tạo riêng cho từng lượt rồi giải phóng. Chưa thử 128 quân hành quân đến nơi hoặc giao chiến trên WebGL.

## Cách chạy

1. Chạy ThesisScale.cs để nhận tệp CSV dưới Temp. So sánh với scale.csv. Có 2 vòng khởi động và 12 vòng chính thức, 48 tổ hợp mỗi vòng. Cột order bằng 0 là lượt đầu trong cặp. Đơn vị ms là thời lượng sim.Update. Cột new_paths đếm lần đầu cờ yêu cầu đã được xóa và bộ đệm kết thúc đúng điểm, pending là số còn lại. Không đo thời gian phát lệnh, xác minh điểm cuối hoặc tuần tự hóa.
2. Chạy ThesisAtlas.cs để tạo bản đồ 0, 1, 7 và 1543. Hai cột terrain và region_ids là mảng byte 128 × 128 mã hóa Base64, chỉ số bằng y nhân 128 cộng x. Các cột sau là danh sách cặp x-y. Đối chiếu với atlas.csv. AtlasRoutes.cs đọc atlas.csv tại thư mục này để bảo đảm dùng đúng bốn nền đã lưu. Khi thay đầu vào hãy dùng bản sao và sửa đường dẫn đọc. Công cụ tạo tệp dưới Temp. Cột path trong routes.csv chứa chỉ số ô theo thứ tự. Cột direct và searches là số liệu của nhóm lặp trên từng dòng, chỉ cộng một lần khi unit bằng 0.
3. Chạy `python Outputs/Thesis/Evidence-06/Extension/analyze.py` với Python 3.11 trở lên, không cần thư viện bổ sung. Để tính lại một đợt khác, đặt bản sao mã phân tích cạnh ba CSV mới có cùng tên. Các kiểm tra số lượng, số bước và đích trong chương trình áp dụng cho thiết kế này.
4. Mỗi dòng đầu ra lần lượt cho địa hình, quân số, ngân sách, trung vị [T, P] của B, trung vị [T, P, trực tiếp, A*] của C, số cặp C tốn ít thời gian hơn, [trung vị hiệu B trừ C, cận dưới, cận trên] khi được yêu cầu. T là tổng thời gian qua các bước và P là giá trị lớn nhất một bước trong từng lượt. Khoảng bootstrap theo cặp có 10.000 mẫu lấy lại, random.Random(42), hạng 250 và 9750. Đây là phân tích mô tả trong phiên. Phần sau kiểm tra BFS theo seed và chế độ.
5. Cơ sở mã nguồn gồm GameplaySimulationSystem.cs, GameplayActorJobs.cs trong Assets/Game/DOTS/Runtime và ProceduralMapGenerator.cs trong Assets/Game/ProceduralGeneration/Core. Phương pháp BFS và ước lượng được trình bày ở Chương 2. Ảnh menu lấy từ Game View qua MCP. Các ảnh kiểm thử có sẵn của dự án được ghi nguồn riêng trong chú thích.
