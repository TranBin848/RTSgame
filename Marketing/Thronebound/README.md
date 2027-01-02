# Thronebound trên itch.io

Mở preview.html trong trình duyệt để xem bố cục mẫu. Nút chơi dẫn về trang thật. Trình phát và phông chữ thực tế do itch.io quản lý.

- Trang đích https://tranbin848.itch.io/rtsgame giữ nguyên URL, khung WebGL 1280 × 720. Đặt Title là Thronebound.
- Short description dùng “Build a village by day, repel night raids and march against four rival strongholds in this pixel art RTS.”
- Cover dùng cover.png (630 × 500). Trong Edit theme, chọn play.png (1280 × 720) cho Embed BG. Để trống Banner. Ảnh thronebound.png cũ cao 500 px nên sẽ lặp khi làm nền game.
- Edit theme dùng forest.png căn giữa, nền #031411, cột #0d1c28, chữ #fff2d6, liên kết và nút #ffcf75. Ưu tiên một cột.
- Tải ảnh lên itch.io trước. Thay các tên file trong src của description.html bằng URL ảnh do itch.io cấp rồi dán đoạn HTML vào chế độ HTML của Description. Không dán preview.html. Kiểm tra lại bố cục sau khi trình soạn thảo lọc HTML.
- Kiểm tra ở cửa sổ khách, chạy game và xác nhận ảnh, GIF, tiêu đề, URL.

## Dựng trang

Chạy từ gốc dự án bằng PowerShell 7 trên Windows.

```powershell
./Tools/RenderThroneboundPage.ps1
./Tools/RenderThroneboundPage.ps1 -Gallery
./Tools/RenderItchCopy.ps1
```

Hai lệnh đầu dùng sprite của dự án để dựng bìa, bảy bảng MultiType, nền chơi và hai bảng quân, quái. Lệnh cuối tạo 12 cặp ảnh Ticketing và in HTML tương ứng. Khi đổi lời, cập nhật cả alt và bản xem trước. Trang dùng Lato 16 px cho chú thích. Giữ từng cặp ảnh trong cùng một đoạn để trình duyệt ngắt dòng ở ranh giới cụm từ. Trước đây dòng chữ bị giới hạn trong 408 px và phần hình trong 704 px. Hiện mỗi cụm hiển thị ở 60% độ rộng ảnh gốc, tăng 20% so với bản trước. Lề dưới bảng chương và lề trên mô tả bằng 0. Tiêu đề mở đầu và tên bốn phe dùng Ticketing. Warrior và Archer dùng Red Units, Lancer dùng Black Units, Monk dùng Purple Units. Lancer được cắt ở đầu giáo để giữ kích thước thân người. Chạy -Gallery sau lệnh cơ bản để có cover.png và play.png với vương miện, phần hình tối đa 1024 px. Hai lưới dùng cột 49% và khe 2%. Tránh dựa vào display trên div vì itch.io loại bỏ thuộc tính này.

## Cảnh quay và kiểm tra

Quay trong Play Mode với ProceduralGame. Các đoạn chiến đấu và tài nguyên dùng camera 640 × 360, ẩn HUD, mở vùng nhìn điện ảnh trong lúc quay. Bốn đồn dùng bản sao SpriteRenderer của cổng và các công trình trong RivalArrival, giữ góc máy cố định và bố trí thủ lĩnh cùng 10 lính tuần tra theo danh sách trong FourRivalsCampaign.prefab. Đường tuần tra được dàn dựng bằng sprite Walk hoặc Run, không dùng để đo AI. Trận mở đầu dùng PreviewPhase để chuyển từ ngày qua hoàng hôn sang đêm. Cây công nghệ dùng ResearchTreePanel.Open, giữ mức zoom tối thiểu, tắt Bloom trong phiên chụp và đóng gói năm khung PNG thành APNG để tránh nhiễu do đổi bảng màu GIF. Đây là hình minh họa cho trang, không thay đổi dữ liệu trận. Các chuỗi PNG đánh số từ 000 trong Temp chỉ tồn tại cục bộ và cần quay lại khi Unity dọn Temp.

```powershell
$clips = @(
    @('WoodHarvest','wood'), @('GoldHarvest','harvest'), @('SheepHarvest','sheep')
)
foreach($clip in $clips){
    ./Tools/PackItchClip.ps1 -Frames "Temp/Wide$($clip[0])" -Width 448 -Count 36 -Start 5 -Name $clip[1]
}
./Tools/PackItchClip.ps1 -Frames Temp/WideCamp0 -Width 448 -Count 30 -Name home
1..4 | ForEach-Object { ./Tools/PackItchClip.ps1 -Frames "Temp/Patrol$_" -Width 464 -Count 32 -Delay 8 -Name "rival-$_" }
./Tools/PackItchClip.ps1 -Frames Temp/DayToNight -Width 416 -Count 46 -Start 3 -Delay 9 -Name combat
./Tools/PackItchClip.ps1 -Frames Temp/WideNightFinal -Width 448 -Count 39 -Start 6 -Name night
node Tools/PackItchTree.cjs  # Temp/TechClean, bản GIF dự phòng có thể dùng PackItchClip.ps1
```

Lưu trực tiếp ở chế độ HTML. Cuộn hết trang để nạp 49 ảnh gồm 12 GIF và một PNG động. Ở 1440 px, mỗi ô rộng khoảng 502 px. Ở 390 px, mỗi ô rộng khoảng 172 px, nhãn đồn vẫn nằm trong cột. Khung chơi cố định 1280 × 720 có thể tràn trên cửa sổ hẹp. Xem [Theme editor](https://itch.io/docs/creators/design).
