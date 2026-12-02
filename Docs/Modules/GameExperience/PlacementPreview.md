# Lưới xem trước khi đặt công trình

Chọn dân rồi chọn một công trình trong thanh hành động. Ở vùng đã khám phá, lưới dấu cộng hiện các ô trống màu xanh lam nhạt và các ô bị chặn màu đỏ. Viền tối mảnh giúp dấu cộng nổi trên cỏ, còn các dấu ở rìa mờ dần. Một viền trắng bao quanh footprint, với dấu cộng vẫn hiện bên trong. Sprite công trình chuyển xanh lá khi footprint hợp lệ và đỏ khi có ô bị chặn. Nếu footprint chưa được khám phá toàn bộ, sprite dùng màu trung tính và viền trắng được ẩn. Chuột phải hoặc Escape để hủy.

`GameManager` đặt bán kính mặc định 5 ô (vùng 11 × 11) và cho chỉnh bằng `Placement Grid Radius` trong Inspector. `PlacementProcess` lấy `BuildingSize` và `OriginalOffset` từ `BuildActionSo`. Anchor được làm tròn như luồng đặt nhà hiện tại. Camera xử lý pan và zoom trước khi preview lấy vị trí chuột trong `LateUpdate`. Sprite tiến đến anchor bằng `SmoothDamp` với tham số 0,05 giây, giới hạn độ lệch hình ở nửa ô. Viền footprint dùng một sprite có ruột trong suốt, tạo một lần mỗi lượt đặt rồi đặt lên biên ô thật qua `Tilemap.CellToWorld`.

Các màu và ba mức alpha được dựng thành Tile dùng lại trên Overlay Tilemap. Vùng lưới được kiểm tra khi đổi anchor và mỗi 0,12 giây để cập nhật vật cản di động hoặc fog. Chỉ các ô có thay đổi mới được ghi vào Tilemap. Vật cản dùng truy vấn `OverlapBox` lấy một kết quả, vì kiểm tra đặt nhà chỉ cần biết ô có bị chặn hay không. Khi bấm đặt, kiểm tra lại footprint và chỉ dọn preview sau khi trừ tài nguyên thành công. Thiếu tài nguyên giữ preview và báo tại vị trí đặt. Bảng logistics E8 vẫn cập nhật theo nhịp riêng.

## Kiểm chứng và đo

Ở bản lưới ban đầu, Unity MCP `script-execute` xác nhận StoragePit, Granary và Tower trả đúng anchor và từ chối đặt ngay khi một ô footprint bị chặn. Unity MCP `tests-run` chạy 83/83 bài EditMode của `RTS.DOTS.Tests` thành công. Cảm giác rê chuột, pan/zoom và số liệu Profiler cần kiểm trong Game View.

Với bản viền trắng, Unity MCP `csharp-exec` xác nhận cả ba công trình có viền đúng kích thước và vị trí footprint, dấu cộng bên trong, sprite xanh/đỏ theo trạng thái, và từ chối đặt khi một ô bị chặn. Kiểm tra dùng scene tạm trong Editor.

- Trong `ProceduralGame`, thử StoragePit/Granary (2 × 2) và Tower (2 × 3). Rê chuột chậm, rê nhanh, pan và zoom, quan sát dấu cộng bám ô và footprint khớp vị trí móng sau khi bấm.
- Thử cạnh nước, cây, mỏ, công trình và ngoài vùng đã khám phá. Cho dân đi vào vùng preview khi giữ nguyên chuột để kiểm tra đổi màu. Thử thiếu tài nguyên, hủy và mở preview lần nữa để kiểm tra dọn lưới.
- So sánh Unity Profiler trước/sau cho cùng seed, cùng công trình và camera. Đo CPU frame time và GC Alloc khi đứng yên, rê liên tục và pan. Việc dùng lại Tile và giảm ghi overlay là thay đổi implementation, số đo hiệu năng cần được ghi sau khi capture.

Tham chiếu thiết kế là ảnh lưới Geometric Placement do người dùng cung cấp. Tích hợp đường đi và chi phí xem tại [E8](E8-ExpansionCommands.md).
