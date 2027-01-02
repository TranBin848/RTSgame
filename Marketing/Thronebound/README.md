# Thronebound trên itch.io

Mở preview.html trong trình duyệt để xem bố cục mẫu. Nút chơi dẫn về trang thật. Trình phát và phông chữ thực tế do itch.io quản lý.

- Trang đích https://tranbin848.itch.io/rtsgame giữ nguyên URL và bản WebGL. Đặt Title là Thronebound.
- Short description dùng “Build a village by day, repel night raids and march against four rival strongholds in this pixel art RTS.”
- Cover dùng cover.png (630 × 500). Tranh chính thronebound.png dùng làm banner, logo.png là bản chữ nền trong suốt dùng thay thế. Không chồng cả hai.
- Edit theme dùng forest.png căn giữa, nền #031411, cột #0d1c28, chữ #fff2d6, liên kết và nút #ffcf75. Ưu tiên một cột.
- Tải ảnh lên itch.io trước. Thay 11 tên file trong src của description.html bằng URL ảnh do itch.io cấp rồi dán đoạn HTML vào chế độ HTML của Description. Không dán preview.html. Kiểm tra lại bố cục sau khi trình soạn thảo lọc HTML.
- Kiểm tra ở cửa sổ khách, chạy game và xác nhận ảnh, GIF, tiêu đề, URL. Gỡ dòng chú thích Crown Wake khi bản WebGL đổi tên.

Bìa, banner, logo, nền và năm tiêu đề dựng bằng Tools/RenderThroneboundPage.ps1 từ sprite Tiny Swords của dự án, MenuFace, MenuRim, MenuPanel và hai font Ticketing.ttf (tên game), MultiTypePixel-RegularSC.otf (tiêu đề chương như HUD). Chạy script từ gốc repo bằng PowerShell 7 trên Windows. MenuPlate.cs quy định bảng màu. Trong Edit theme chọn Lato, Size Large (16 px). Bản xem trước dùng Arial nếu thiếu Lato. Chữ trong ảnh giữ nguyên Ticketing và MultiType. Lưu trực tiếp từ chế độ HTML để tránh mất căn giữa khi chuyển sang trình soạn thảo trực quan. Kiểm tra tâm năm bảng và chú thích sau khi tải lại ở 1440 px và 390 px. GIF gồm 11 mốc từ Outputs/ItchWeb/QA-374a541e, mỗi mốc 1,05 giây. Ảnh tĩnh từ cùng phiên WebGL, Screenshots/Gameplay-Silhouette-Final.png và Outputs/QA/TechTree-final.png. Không dùng hình menu mang tên cũ.

Tham khảo [Theme editor](https://itch.io/docs/creators/design) và [Cover images](https://itch.io/docs/creators/getting-started).
