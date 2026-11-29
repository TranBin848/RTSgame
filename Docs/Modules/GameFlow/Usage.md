# Chạy Game Flow

Để chỉnh độ lan riêng của vàng hoặc cây, mở **Gold Emission.mat** hoặc **Pine Emission.mat** trong `Assets/Game/MainMenu/Emission`, chỉnh **Emission Radius (Canvas Pixels)** trong khoảng 0–64. Mặc định vàng 18, cây 10, nhà và nhân vật 12. Giá trị 0 tắt độ lan và giữ độ sáng Emission trên bề mặt. Các object dùng chung Material đổi cùng nhau, có thể xem ngay trong Edit Mode. MainMenu hiện dùng radius theo Material và cường độ Bloom camera bằng 0.

Nhóm Fireflies trong MainMenu hiện có 26 đom đóm sau khi thêm 15 con.

Để chỉnh ánh sáng cảnh làng trong Edit Mode, mở material trong `Assets/Game/MainMenu/Emission` và thay **Emission Intensity**, **Emission Color**, **Use Sprite Color** hoặc **Emission Radius**. Inspector sẽ cập nhật đồ họa và yêu cầu Unity vẽ lại ngay. Xem kết quả trong **Game View** hoặc **Scene View**.

Ở menu, bấm **New Game** để bảng seed trượt xuống trong cột nút. Nhập seed, bấm **Random** để điền seed ngẫu nhiên, hoặc để trống để game tự chọn khi bấm **Enter Game**. Bấm lại **New Game** hoặc nhấn Escape để thu gọn. **Continue** tải bản lưu khi có, **Settings** chỉnh âm lượng và **Quit** thoát game.

1. Nhấn Play trong Unity: mặc định bắt đầu từ `MainMenu`, dù đang mở scene khác. Bản build cũng bắt đầu từ scene này theo Build Settings. Muốn kiểm thử scene đang mở, bỏ chọn **RTS → Game Flow → Bắt đầu Play từ MainMenu**; bật lại sau khi kiểm thử.
2. Bấm **Chơi** để mở bảng seed. Nhập số nguyên từ `-2147483648` đến `2147483647` để chọn bản đồ cụ thể; seed `0` hợp lệ. Để trống để tự tạo seed khi bắt đầu, hoặc bấm **Ngẫu nhiên** để xem seed trước. Bấm **Bắt đầu** để mở `ProceduralGame`; **Quay lại** hoặc `Escape` đóng bảng seed. Dùng nút **II** ở góc trên phải hoặc `Escape` để mở bảng tạm dừng trong trận.
3. **Tiếp tục** hoặc `Escape` để chạy tiếp. **Tùy chọn** mở thanh âm lượng; **Quay lại** trở về bảng trước. **Về Menu** tải lại `MainMenu`; **Thoát Game** dừng Play Mode trong Editor và đóng Player trong bản build.

Các scene `SampleScene` và `SwarmSimulation` vẫn có thể mở trực tiếp để kiểm thử riêng khi tắt tùy chọn bắt đầu từ MainMenu. Khi chạy trực tiếp `ProceduralGame`, seed vẫn lấy từ asset cấu hình (hiện là `1`). **Tiếp tục bản lưu** dùng map đã lưu, không chọn seed mới. Seed thực tế được ghi trong Console `[ProceduralMap] Ready. Seed=...`; nếu generator dùng fallback, cảnh báo ghi cả seed yêu cầu và seed thực tế.

Thẩm tra nhanh: Play → Pause → Options → đổi âm lượng → Quay lại → Tiếp tục → Pause → Về Menu. Kiểm tra bảng Pause che thao tác vào game; trong lúc Pause, chuyển động mô phỏng dừng. Khi sửa UI, kiểm tra lại tỉ lệ Game View hẹp và rộng. Chưa đo hiệu năng UI vì thao tác này không có yêu cầu benchmark; xem [Validation](Validation.md) để biết những bước đã xác nhận.
