# SL7 — Giao diện Save/Load và autosave bình minh

Ngày **25/11/2026**. MainMenu có **Tiếp tục bản lưu**. Pause trong ProceduralGame có **Lưu trận**, **Tải bản thủ công** và **Tải bản bình minh**. Các nút dùng canvas của menu hiện có. Khi tải xong, game dừng ở màn hình pause để người chơi chọn Resume.

## Owner và luồng

- Composition root nối `MatchCaptureService`, `MatchReportService` và catalog vào `GameFlowMenu`. Capture và preflight Unity chạy trên main thread. Worker I/O chỉ nhận DTO rời cảnh và `SaveSlotStorage`.
- Continue chọn thời điểm capture mới nhất trong hai slot đọc được. Load một slot thử primary rồi backup theo hợp đồng storage. Dòng trạng thái ghi thời điểm bản dự phòng đã tải. Khi đọc lỗi cả hai thế hệ, menu vẫn cho bắt đầu trận mới.
- Manual và Dawn lưu riêng trong `Application.persistentDataPath/Saves`. Writer khóa thao tác menu tới khi xong. Quit trong lúc lưu được hoãn qua commit và refresh slot. Temp, checksum và thay file tiếp tục do storage Core quản lý.
- Báo cáo phát `NightClosed` ở bình minh sau khi cập nhật wave và worker. UI owner gộp một yêu cầu autosave đang chờ. Trận kết thúc không ghi Dawn mới. Đêm đã autosave được ghi vào snapshot để giữ qua luồng load và rollback.
- Load từ pause đi qua preflight và checkpoint SL6. Một lỗi trước teardown hiển thị tại menu pause. Lỗi sau teardown giữ thông báo rollback hoặc màn hình lỗi nếu cả hai apply đều thất bại.

## Kiểm thử

Trình kiểm Windows Release dùng slot riêng của lượt chạy. Bài kiểm đi qua raycast và sự kiện pointer của nút thật để kiểm Continue khi chưa có save, double click, quit trong lúc ghi, backup recovery, load từ pause và autosave đúng một lần. Cách build và chạy ở [SL8](SL8-Report.md).

Kết quả Windows x64 Release **PASS**. Hai tiến trình độc lập kiểm Continue vô hiệu hóa khi chưa lưu, một generation khi bấm đúp, generation 2 được commit trước khi thoát và tiến trình mới tải lại generation 1 từ backup khi primary hỏng. Resume mở đúng pause. Bình minh Day 2 tự ghi một lần và giữ đúng generation sau khi tải lại từ pause. [Writer](Evidence/SL9-2026-11-25/UI-Write.json) · [Reader](Evidence/SL9-2026-11-25/UI-Read.json) · [Ảnh màn hình](Evidence/SL9-2026-11-25/Backup.png)

Giới hạn của Save/Load v1 và yêu cầu nghiệm thu người chơi ở [Build plan](BuildPlan.md).
