# SL9 — Windows Release và bàn giao kiểm chứng

Ngày **25/11/2026**. Bài kiểm Windows dùng build x64 Release và lưu/đọc từ tiến trình khác nhau. Quy trình tạo build, chạy lại và dọn source kiểm thử nằm trong [SL8](SL8-Report.md).

Harness khởi động ở MainMenu, đọc slot, chọn generation tốt và đi qua API load dành cho menu. Kiểm tra canonical diễn ra ở trạng thái pause trước Resume. Sau đó fixture đẩy tiến trình đang dở qua writer gameplay hiện hành và đối chiếu completion.

Lượt UI dùng menu tiếp tục đã bổ sung ở SL7. Harness dispatch pointer qua EventSystem và raycast vào các nút thật. Nghiệm thu người chơi cần xác nhận từ người dùng trên build chạy thật. [Luồng SL7](SL7-Report.md) · [Gate](BuildPlan.md) · [Tiến độ](Progress.md)

## Kết quả kỹ thuật

- Build Windows x64 Mono non-Development thành công, **0 lỗi, 0 cảnh báo**. Trình kiểm chỉ chạy theo tham số opt-in. Mở executable bình thường vẫn đi vào MainMenu và dùng kho lưu người chơi. ZIP chứa executable và gameplay DLL đã đối chiếu hash với bản chạy thử. [Build](Evidence/SL9-2026-11-25/Build.json) · [Hash ZIP](Evidence/SL9-2026-11-25/Package.json) · [File ZIP bàn giao](../../../Outputs/SaveLoad/SL89/RTSgame2026-SL9-Windows-x64.zip)
- Writer và reader có PID riêng cho seed 0/1/1543. Sau Continue bằng UI trên seed 1, cargo nộp 7 đơn vị, xây xong một công trình, hoàn tất một nghiên cứu, tạo worker và warrior đúng loại, giữ request còn lại, đạn gây 9 damage và windup gây 4 damage. [Tiến trình và hash](Evidence/SL9-2026-11-25/Summary.json) · [Kết quả UI và gameplay](Evidence/SL9-2026-11-25/UI-Read.json)
- Fixture Release kiểm lại Dusk, giữa Night wave, bình minh, delay giữa wave Day 2 và rollback. Gateway đã khám phá giữ trạng thái, gateway còn lại vẫn ẩn. Khi cả hai lần apply lỗi, mô phỏng giữ chặn và có đường quay về menu. [Timeline](Evidence/SL9-2026-11-25/Timeline.json)
- Ảnh lấy từ Player 1280 × 720. [Continue](Evidence/SL9-2026-11-25/Continue.png) · [Backup](Evidence/SL9-2026-11-25/Backup.png) · [Lưu thủ công](Evidence/SL9-2026-11-25/Manual.png)

## Nội dung đưa vào khóa luận

Save/Load tuần tự hóa DTO schema 2 từ ECS và scene owners tại fence cuối frame. Import dựng bảng SaveId, tạo đối tượng trước rồi nối quan hệ qua bảng này. Storage xác minh checksum và schema trước khi hydrate, giữ generation trước làm backup khi thay file. Live load giữ checkpoint DTO và khôi phục nếu apply lỗi. Tách số đo capture khỏi thời gian đọc/ghi và thời gian dựng scene. Báo cáo kết quả trong phạm vi fixture tự động trên một máy Windows. [Kiến trúc](Architecture.md) · [Phép đo](SL8-Report.md)

Nghiệm thu tự chơi và video của lượt chơi vẫn mở.
