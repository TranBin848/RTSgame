# Thronebound trên itch.io

Mở preview.html trong trình duyệt để xem bố cục mẫu. Nút chơi dẫn về trang thật. Trình phát và phông chữ thực tế do itch.io quản lý.

- Trang đích https://tranbin848.itch.io/rtsgame giữ nguyên URL, khung WebGL 1280 × 720. Đặt Title là Thronebound.
- Short description dùng “Build a village by day, repel night raids and march against four rival strongholds in this pixel art RTS.”
- Cover dùng cover.png (630 × 500). Tranh chính thronebound.png dùng làm banner, logo.png là bản chữ nền trong suốt dùng thay thế. Không chồng cả hai.
- Edit theme dùng forest.png căn giữa, nền #031411, cột #0d1c28, chữ #fff2d6, liên kết và nút #ffcf75. Ưu tiên một cột.
- Tải ảnh lên itch.io trước. Thay các tên file trong src của description.html bằng URL ảnh do itch.io cấp rồi dán đoạn HTML vào chế độ HTML của Description. Không dán preview.html. Kiểm tra lại bố cục sau khi trình soạn thảo lọc HTML.
- Kiểm tra ở cửa sổ khách, chạy game và xác nhận ảnh, GIF, tiêu đề, URL.

Bìa, banner, logo, nền và năm tiêu đề dựng bằng Tools/RenderThroneboundPage.ps1 từ sprite Tiny Swords của dự án, MenuFace, MenuRim, MenuPanel và hai font Ticketing.ttf (tên game), MultiTypePixel-RegularSC.otf (tiêu đề chương như HUD). Chạy script từ gốc repo bằng PowerShell 7 trên Windows. MenuPlate.cs quy định bảng màu. Trong Edit theme chọn Lato, Size Large (16 px). Bản xem trước dùng Arial nếu thiếu Lato. Chữ trong ảnh giữ nguyên Ticketing và MultiType. Lưu trực tiếp từ chế độ HTML để tránh mất căn giữa khi chuyển sang trình soạn thảo trực quan. Kiểm tra tâm năm bảng và chú thích sau khi tải lại ở 1440 px và 390 px. GIF gồm 11 mốc từ Outputs/ItchWeb/QA-374a541e, mỗi mốc 1,05 giây. Ảnh tĩnh từ cùng phiên WebGL, Screenshots/Gameplay-Silhouette-Final.png và Outputs/QA/TechTree-final.png. Không dùng hình menu mang tên cũ.

Tham khảo [Theme editor](https://itch.io/docs/creators/design) và [Cover images](https://itch.io/docs/creators/getting-started).

## Chữ và chuyển động

Chạy `./Tools/RenderItchCopy.ps1` để dựng bảy đoạn mô tả bằng Ticketing của dự án. itch.io không có Ticketing trong bộ font của trang này. Các ảnh detail-0 đến detail-6 có văn bản tương ứng trong alt. Khi sửa lời mô tả hãy cập nhật cả alt và bản xem trước. Chú thích và chân trang vẫn dùng Lato. Kiểm tra độ rõ trên màn hình hẹp vì chữ trong PNG co theo ảnh.

Ba cảnh quay bằng camera Unity 640 × 360 trong Play Mode, ẩn HUD và bố trí đơn vị để quay, dùng mô phỏng của game. Hai trận đánh diễn ra gần Town Hall, cảnh khai thác dùng ba Worker tại GoldStone. Ghi 72 PNG đánh số từ 000, lấy mỗi hai frame ở Time.captureFramerate 30. Nội dung thay đổi theo seed. Chọn lại điểm bắt đầu nếu quân bị khuất. Chạy PowerShell 7 từ gốc dự án sau khi có chuỗi PNG.

```powershell
./Tools/PackItchClip.ps1 -Width 448 -Count 44 -Start 4 -Name combat
./Tools/PackItchClip.ps1 -Width 448 -Count 43 -Start 8 -Name harvest -Frames Temp/ItchHarvest
./Tools/PackItchClip.ps1 -Width 448 -Count 44 -Start 16 -Name night -Frames Temp/ItchNight
```

WPF tạo bảng màu cho từng khung. Script kiểm tra số khung và dung lượng tối đa 3 MB mỗi GIF. Bản công khai dùng 7 phần trăm giây mỗi khung, lặp liên tục. Giữ GIF tua nhanh cũ ở chương xây dựng.
