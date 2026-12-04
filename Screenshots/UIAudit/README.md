# Rà soát giao diện ProceduralGame và MainMenu

Ngày 03/12/2026. Đối chiếu với phong cách hiện tại của SharedActionBar, font MultiTypePixel-RegularSC, nền tối/sáng theo trạng thái, glow nhẹ và phản hồi chuyển động. Rà script tạo UI, các component trong scene đang chạy và chụp Game View 1920 × 1080. Đây là báo cáo để người dùng duyệt phương án, chưa sửa thiết kế UI trong lượt này.

## Kết quả

| Nhóm | Phát hiện | Ảnh |
|---|---|---|
| Tạm dừng và Save/Load | Bảng gỗ với font PatrickHand; nhóm nút Save/Load riêng dùng LegacyRuntime, nền xanh chữ nhật. Status lỗi dài và trộn tiếng Việt/Anh, chứa chi tiết kỹ thuật của bản lưu không tương thích cấu hình hiện tại. | [01](01-pause-save-load.png) |
| Tùy chọn trong trận | Font PatrickHand, bảng gỗ, slider và nút quay lại khác bộ nút hiện tại. | [02](02-game-options.png) |
| Cây công nghệ | LegacyRuntime cho nhãn, nút và nội dung chi tiết. Nút launcher đang ẩn nhưng phím T vẫn mở cây qua ResearchTreePanel.Update. | [03](03-research-tree.png) |
| Tổng kết đêm/trận | LiberationSans SDF, nền phẳng, nút chữ nhật và nội dung nhiều dòng nhỏ. Launcher đang ẩn theo cấu hình. | [04](04-hidden-night-report.png), [05](05-hidden-total-report.png) |
| Gọi dân về/tập kết/cho đi làm | LiberationSans SDF, nút chữ nhật và hướng dẫn nhiều dòng. Nhóm này đang ẩn theo cấu hình. | [06](06-hidden-expansion.png) |
| Nghiên cứu hoàn tất | Toast ở trên màn hình dùng LiberationSans SDF cỡ 21, dòng thông báo dài bằng tiếng Anh, chưa cùng font/vị trí với cảnh báo pha. | [07](07-research-toast.png) |
| Thắng/thua | Outcome, thống kê và nút Play again/Main menu dùng legacy Text/LegacyRuntime. Nền xanh đen phủ màn hình, chưa có phong cách nút hiện tại, trộn tiếng Anh và Việt. | [08](08-victory-preview.png), [09](09-defeat-preview.png) |
| Hướng quái có thể xuất hiện | Nhãn POSSIBLE APPROACH và mũi tên ^ dùng LiberationSans SDF, cỡ nhỏ. Logic bình thường chỉ hiện với gateway đã khám phá trong Dusk/Night. | [10](10-approach-markers-preview.png) |
| Lỗi khởi tạo bản đồ | UI OnGUI mặc định, font và kích thước phụ thuộc GUI skin; hộp ở giữa màn hình quá nhỏ so với HUD. | [11](11-map-error-preview.png) |
| MainMenu | Các nút chính đã có font pixel và glow. Đây là mốc so sánh. Bảng nhập seed nhỏ, bố cục và các control con chưa đồng nhất hoàn toàn với nút chính. | [12](12-main-menu.png), [13](13-main-seed.png) |
| Settings MainMenu | Chữ đã là pixel; slider xanh và tay nắm đỏ cùng nền panel còn khác thiết kế nút trắng glow. | [14](14-main-options.png) |
| HUD hiện tại | Tài nguyên, thanh lệnh, bong bóng dân rảnh và cảnh báo pha đã có font pixel. Nút Pause II màu xanh và khung minimap trắng mảnh khác hình thức SharedActionBar. Phần này cần người dùng quyết định có muốn thống nhất tiếp hay giữ riêng. | [15](15-current-hud-selection.png) |
| Thông báo map dự phòng | OnGUI mặc định, nằm sát đáy màn hình, có thể cạnh vùng thao tác thanh lệnh. | [16](16-fallback-notice-preview.png) |
| Lỗi khôi phục trận | Cùng OnGUI mặc định với lỗi tạo map; nhãn và nút chưa cùng bộ UI mới. | [17](17-load-error-preview.png) |

## Cách chụp và giới hạn

01–03 và 12–15 mở qua API của menu, research và selection hiện có. 04–06 bật tạm UI đang ẩn để chụp. 07 gọi consumer sự kiện ResearchComplete để xem toast. 08–09 bật panel kết quả và đặt nội dung xem trước, thống kê lấy từ trận đang chạy; không phải kết quả của lượt chơi hoàn chỉnh. 10 đặt marker vào vị trí xem trước để thấy hai nhãn. 11, 16, 17 kích hoạt trạng thái lỗi/fallback tạm thời trong Play Mode; không phải lỗi phát sinh tự nhiên trong lượt rà soát.

Không ghi save, không thay asset scene/prefab hoặc sửa gameplay trong lượt audit. Sau khi chụp đã rời phiên Play để dọn toàn bộ trạng thái preview. SampleScene không được mở hoặc chỉnh.

UI cũ IdleWorkerPanel đã inactive. ActionQueuePanel không còn consumer tiến độ và không hiện trong ảnh. Không có SelectedUnitsInfoPanelUI trong ProceduralGame runtime kiểm tra lần này; script còn trong repo không có nghĩa là đang xuất hiện trong game.

Đã rà OnGUI, font mặc định và các class tạo UI trong luồng hiện hành. Chưa bao phủ từng nội dung lỗi Save/Load, từng trạng thái sáu công nghệ, mọi tooltip ở mọi độ phân giải hoặc Player build. Các biến thể thông báo dùng chung template được đánh giá theo template chụp, không tạo từng lỗi I/O thật.

[Ảnh tổng hợp](overview.png)
