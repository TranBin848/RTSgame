# Thronebound trên itch.io

Mở preview.html trong trình duyệt để xem bố cục mẫu. Nút chơi dẫn về trang thật. Trình phát và phông chữ thực tế do itch.io quản lý.

- Trang đích https://tranbin848.itch.io/rtsgame giữ nguyên URL, khung WebGL 1280 × 720. Đặt Title là Thronebound.
- Short description dùng “Build a village by day, repel night raids and march against four rival strongholds in this pixel art RTS.”
- Cover dùng cover.png (630 × 500). Trong Edit theme, chọn play.png (1280 × 720) cho Embed BG. Để trống Banner. Ảnh thronebound.png cũ cao 500 px nên sẽ lặp khi làm nền game.
- Edit theme dùng forest.png căn giữa, nền #031411, cột #0d1c28, chữ #fff2d6, liên kết và nút #ffcf75. Ưu tiên một cột.
- Tải ảnh lên itch.io trước. Thay các tên file trong src của description.html bằng URL ảnh do itch.io cấp rồi dán đoạn HTML vào chế độ HTML của Description. Không dán preview.html. Kiểm tra lại bố cục sau khi trình soạn thảo lọc HTML.
- Kiểm tra ở cửa sổ khách, chạy game và xác nhận ảnh, GIF, tiêu đề, URL.

Bìa, banner, logo, nền và năm tiêu đề dựng bằng Tools/RenderThroneboundPage.ps1 từ sprite Tiny Swords của dự án, MenuFace, MenuRim, MenuPanel và hai font Ticketing.ttf (tên game), MultiTypePixel-RegularSC.otf (tiêu đề chương như HUD). Chạy script từ gốc repo bằng PowerShell 7 trên Windows. MenuPlate.cs quy định bảng màu. Trong Edit theme chọn Lato, Size Large (16 px). Bản xem trước dùng Arial nếu thiếu Lato. Chữ trong ảnh giữ nguyên Ticketing và MultiType. Lưu trực tiếp từ chế độ HTML để tránh mất căn giữa khi chuyển sang trình soạn thảo trực quan. Kiểm tra tâm năm bảng và chú thích sau khi tải lại ở 1440 px và 390 px. GIF gồm 11 mốc từ Outputs/ItchWeb/QA-374a541e, mỗi mốc 1,05 giây. Ảnh tĩnh từ cùng phiên WebGL, Screenshots/Gameplay-Silhouette-Final.png và Outputs/QA/TechTree-final.png. Không dùng hình menu mang tên cũ.

Tham khảo [Theme editor](https://itch.io/docs/creators/design) và [Cover images](https://itch.io/docs/creators/getting-started).

## Chữ và chuyển động

Chạy `./Tools/RenderItchCopy.ps1` để dựng bảy đoạn mô tả bằng Ticketing của dự án. itch.io không có Ticketing trong bộ font của trang này. Các ảnh detail-0 đến detail-6 có văn bản tương ứng trong alt. Khi sửa lời mô tả hãy cập nhật cả alt và bản xem trước. Chú thích và chân trang vẫn dùng Lato. Kiểm tra độ rõ trên màn hình hẹp vì chữ trong PNG co theo ảnh.

Chạy `./Tools/RenderThroneboundPage.ps1 -Gallery` trên PowerShell 7 từ gốc dự án. Script gọi `Tools/ThroneboundGallery.ps1` để vẽ nền chơi và hai bảng động từ sprite Idle. Lưới quân có 4 ô, lưới quái có 12 ô. Hai bảng dùng 12 khung, mỗi khung 100 ms.

Các GIF quay trong Play Mode dùng camera 640 × 360, tắt HUD, lấy mỗi hai frame ở Time.captureFramerate 30. Dàn đội hình Warrior, Lancer, Archer, Monk sát Town Hall và gọi nhiều loại địch qua SwarmGameBridge. Đặt pha Night cho cảnh tối. Hai cảnh lao động dùng Worker ở Tree và SheepUnit. Các cảnh minh họa không thay đổi đội hình mặc định của game. Chuỗi 72 PNG đánh số từ 000 nằm trong Temp, cần quay lại nếu Unity đã dọn thư mục. Đóng gói bằng các lệnh sau.

```powershell
./Tools/PackItchClip.ps1 -Frames Temp/ItchDayFinal -Width 448 -Count 41 -Start 7 -Name combat
./Tools/PackItchClip.ps1 -Frames Temp/ItchNightFinal -Width 448 -Count 41 -Start 7 -Name night
./Tools/PackItchClip.ps1 -Frames Temp/ItchWoodHarvest -Width 352 -Count 43 -Start 4 -Name wood
./Tools/PackItchClip.ps1 -Frames Temp/ItchWoolHarvest -Width 352 -Count 43 -Start 4 -Name sheep
./Tools/PackItchClip.ps1 -Frames Temp/ItchHarvest -Width 448 -Count 43 -Start 8 -Name harvest
```

Tám GIF thay cho các cảnh tĩnh trong mô tả. Giới hạn vùng hình ở 704 px, bảng chương 540 px, chữ Ticketing 408 px thay vì 640 px. Lưới tài nguyên dùng hai cột 49% và khoảng cách 2%. Tránh phần trăm thập phân vì itch.io có thể bỏ cả thuộc tính style. Đã kiểm tra 20 ảnh trên trang ở 1440 px và lưới ở 390 px. Khung game vẫn cố định 1280 × 720 nên có thể tràn cửa sổ hẹp.
