# Sân đá Town Hall và đường Four Frontiers

## Mục tiêu

Thay vòng vàng ban đêm bằng họa tiết lát nền cố định quanh nhà chính. Đường liên vùng có bề mặt đất nện và rìa chuyển dần sang cỏ. Các lối đi và sân đá dùng họa tiết pixel được vẽ từ mã của dự án.

## Dữ liệu và luồng xử lý

Trong bản trước, `EnemyWaveManager` vẽ vòng theo bán kính điều phối wave, mặc định 8 đơn vị. `ProceduralMapPresentation.PaintGround` phủ màu nâu theo từng ô tuyến. Bản mới ẩn `LineRenderer` ở bản đồ có `StrategicLayout`, vẫn tính bán kính cho wave. Scene legacy dùng hiển thị cũ.

`ProceduralMapPresentation.Paving` vẽ đường từ `Connections` và `Gateways` với mật độ 16 pixel mỗi ô. Hai đoạn thẳng được nối bằng một đoạn Bézier bậc hai tại góc. Bề rộng nửa đường khoảng 0,55–1 ô, mép lệch nhẹ theo nhiễu, hạt sỏi và màu đất thay đổi theo seed. Mặt nạ `Routes` và terrain cỏ giới hạn vùng có thể vẽ. Nền vẫn dùng tint sinh cảnh.

Sau khi đăng ký thực thể, `GameSceneCompositionRoot` đọc tâm và `Range` của Town Hall trong ECS. `PaintTownHallPaving` rải viên đá tối màu, có đứt quãng và độ lệch, quanh sân 8 đơn vị. Các cụm nhỏ hơn gần nhà dùng tầm bắn thực từ ECS. Tầm hiển thị chỉ là chỉ dấu, phép đánh thật đo tới bề mặt mục tiêu và còn phụ thuộc phát hiện địch. Hai lớp SpriteRenderer dùng material nền của map và nằm dưới fog. Không có collider và không tham gia nav grid. MapData, địa hình, tuyến dự trữ và schema bản lưu giữ nguyên. Texture và sprite được thu hồi khi rời trận.

## Kiểm tra

Mở ProceduralGame trên seed 1, quan sát Town Hall trong Day và Night. Phóng ra để kiểm tra các nhánh, phóng gần để xem biên rải đá và mép đất. Bật fog để so sánh phần đã khám phá và phần tối. Khi kiểm hiệu năng, đo riêng thời gian sinh texture ở lúc tải và draw calls của hai overlay. Bản đồ 128 × 128 tạo texture đường 2048 × 2048 RGBA32, xấp xỉ 16 MiB trên GPU. Chưa đo thời gian tải trong Player.

Unity MCP đã mở ProceduralGame ở seed 0, 1 và 1543. Cả ba có bốn tuyến kết nối, hai lớp lát nền và vòng vàng tắt. SortingGroup của hai lớp nằm trên cỏ và dưới fog. Ảnh ngày tắt fog tạm thời để quan sát bốn nhánh gần nhà. Ảnh đêm giữ fog.

Unity MCP chạy 279/279 ca Edit Mode đạt. Kết quả này và các lượt vào scene kiểm tra thay đổi ở đây. Các lượt Conquest từ đầu tới Victory chưa chạy lại sau thay đổi.

[Ban ngày, seed 0](Evidence/TownHallStonePavingDay0.png) · [Ban đêm, seed 1](Evidence/TownHallStonePavingNight1.png)

[Tổ chức bản đồ Four Frontiers](Architecture.md) · [Kiến trúc Conquest](../Conquest/Architecture.md)
