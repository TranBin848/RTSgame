# Thronebound

[**Chơi trên itch.io**](https://tranbin848.itch.io/rtsgame) · [Chạy trong Unity](#chạy-trong-unity) · [Tài liệu kỹ thuật](Docs/TechnicalOverview.md)

Thronebound là game chiến thuật thời gian thực 2D dành cho một người chơi. Từ một Town Hall giữa màn sương, bạn phân công dân làng đốn gỗ, đào vàng và kiếm thức ăn. Đưa thêm một người đi xây trại lính cũng có nghĩa là bớt một người khai thác trước khi đêm xuống.

![Quân giữ đường vào làng từ ban ngày qua hoàng hôn đến đêm](Marketing/Thronebound/combat.gif)

## Đội hình phòng thủ

![Warrior, Lancer, Archer và Monk](Marketing/Thronebound/ranks.gif)

Warrior và Lancer giữ tuyến đầu. Đặt Archer phía sau để bắn từ xa và giữ Monk gần những đơn vị cần hồi máu. Khi đưa quân đi đánh đồn, hãy để lại một nhóm canh đường về Town Hall.

## Chiến dịch Four Rivals

Bản đồ được sinh theo seed. Bạn có thể chơi lại cùng địa hình để thử một tuyến khai thác khác hoặc đổi thứ tự tấn công các đồn. Mỗi phe có cách trinh sát và giữ quân riêng. Khi một đồn bị hạ, những toán quân đã xuất phát vẫn có thể đánh vào làng.

| Phe | Điểm cần chú ý |
| --- | --- |
| Wildfang Clan | Spider dò xem nhà chính có bị bỏ trống khi quân chủ lực rời làng. |
| Ironmaw Dominion | Thief thăm dò căn cứ trong khi một phần quân ở lại giữ mỏ. |
| Reedhaven Alliance | Phe này giữ chặt tuyến tiếp tế và chờ có lợi thế mới xuất quân. |
| Ashen Crown | Nghiên cứu đủ 12 công nghệ để đạt Siege II và phá Relic Shrine để hạ khiên thành trì. |

| Wildfang Clan | Ironmaw Dominion |
| --- | --- |
| ![Bear cùng Spider, Snake và Lizard](Marketing/Thronebound/rival-1.gif) | ![Troll cùng Gnoll, Thief và Gnome](Marketing/Thronebound/rival-2.gif) |
| **Reedhaven Alliance** | **Ashen Crown** |
| ![Turtle cùng PaddleFish, HarpoonFish và Panda](Marketing/Thronebound/rival-3.gif) | ![Minotaur cùng Skull, SpearSentinel và Shaman](Marketing/Thronebound/rival-4.gif) |

Các cảnh tuần tra được dàn dựng trong Unity để giới thiệu quân từng phe. Vị trí đồn và diễn biến giao tranh thay đổi theo bản đồ và quyết định của người chơi.

## Cây công nghệ

Nhấn **T** để mở 50 công nghệ thuộc ba nhánh Economy, Military và Expansion. Chẳng hạn, Triple Shot giúp cung thủ bắn tỏa ra nhiều hướng, còn Arrow Rain gây sát thương lên cụm địch. Mỗi trận chỉ được chọn một nâng cấp kết hợp (synergy).

![Cây công nghệ và các nhánh nâng cấp trong trận](Marketing/Thronebound/tech-tree.png)

## Điều khiển

| Thao tác | Tác dụng |
| --- | --- |
| Nhấp vào quân hoặc kéo khung | Chọn một đơn vị hoặc một nhóm |
| Nhấp vào đất, tài nguyên hoặc địch | Di chuyển, khai thác hoặc tấn công theo mục tiêu |
| WASD hoặc phím mũi tên | Di chuyển camera |
| Con lăn chuột | Phóng to, thu nhỏ |
| T / Esc | Mở cây công nghệ / đóng bảng đang mở hoặc mở menu |

## Chạy trong Unity

1. Mở thư mục gốc dự án bằng Unity Hub, chọn **Unity 6000.3.11f1** và chờ trình quản lý gói hoàn tất. Dự án dùng URP 2D.
2. Mở [MainMenu.unity](Assets/Scenes/MainMenu.unity), nhấn Play rồi chọn **New Game** để đi theo luồng của bản phát hành. Game tải [ProceduralGame.unity](Assets/Scenes/ProceduralGame.unity).
3. Vào trận, chọn một Worker và giao việc khai thác. Kiểm tra tài nguyên thay đổi, mở cây công nghệ bằng T và quan sát màn ra mắt đối thủ đầu tiên.

Để kiểm tra riêng mô phỏng quái và đạn, mở [SwarmSimulation.unity](Assets/Scenes/SwarmSimulation.unity). Kết quả benchmark của cảnh này chỉ phản ánh phần mô phỏng được đo. Xem [hướng dẫn chạy test và benchmark](Docs/Modules/DOTS/Usage.md) trước khi so sánh các bản build.

## Kiến trúc và tài liệu khóa luận

Đây là dự án khóa luận tốt nghiệp. Module `RTS.DOTS` xử lý logic đơn vị, quái, đạn, tài nguyên, xây dựng và huấn luyện. GameObject và prefab đảm nhiệm cấu hình, hiển thị, chọn đối tượng và nối UI với Entity qua [Integration](Assets/Game/DOTS/Integration).

- [Tổng quan kỹ thuật](Docs/TechnicalOverview.md) · [Danh mục tài liệu](Docs/README.md) · [Quy ước dự án](AGENTS.md)
- [Hướng dẫn phát triển DOTS](Docs/Modules/DOTS/DevelopmentGuide.md) · [Kiểm tra Entity và view](Docs/Modules/DOTSGameplay/Usage.md)
- [Sinh bản đồ](Docs/Modules/ProceduralGeneration/Architecture.md) · [Đối thủ và trinh sát](Docs/Modules/Conquest/FourRivals-Arrivals.md) · [Cân bằng chiến dịch](Docs/Modules/Conquest/FourRivals-Day15-Balance.md)
- [Cây công nghệ](Docs/Modules/Progression/EvolutionTree.md) · [Giao diện nghiên cứu](Docs/Modules/Progression/ResearchTreeUI.md)
- [Build WebGL](Docs/Modules/GameExperience/ItchWeb.md) · [Ảnh và bố cục itch.io](Marketing/Thronebound/README.md)
