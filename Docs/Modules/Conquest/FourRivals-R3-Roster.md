# Four Rivals R3 — bổ sung đội hình

Tạo các prefab Spider, Snake, Lizard, Gnome, Turtle, PaddleFish, HarpoonFish và Panda trong `Assets/Game/Prefabs/Units`. Các prefab cận chiến kế thừa Skull, còn HarpoonFish kế thừa Gnoll và dùng prefab đạn Harpoon. Mỗi loại có sprite hiện ngay khi mở prefab, chân dung riêng và Animator Override Controller. Thư viện Swarm dùng cùng frame Idle, Move và Attack ở 10 FPS. Các loài này dùng khung Idle khi chết và hiệu ứng mờ có sẵn.

| Prefab | VisualId | Máu | Sát thương | Tầm | Thời điểm trúng đòn |
|---|---:|---:|---:|---:|---:|
| Spider | 14 | 75 | 9 | 0,45 | 0,50 s |
| Snake | 15 | 65 | 11 | 0,55 | 0,30 s |
| Lizard | 16 | 105 | 13 | 0,65 | 0,40 s |
| Gnome | 17 | 100 | 18 | 0,55 | 0,50 s |
| Turtle | 18 | 440 | 24 | 0,85 | 0,55 s |
| PaddleFish | 19 | 100 | 14 | 0,65 | 0,30 s |
| HarpoonFish | 20 | 85 | 13 | 5,00 | phóng sau 0,40 s |
| Panda | 21 | 145 | 18 | 0,65 | 0,70 s |
| Harpoon | 22 | | | | theo đạn Projectile |

Các chỉ số dùng cho lượt thử đầu. Unity chuyển prefab sang Entity bằng luồng spawn Swarm hiện có. Catalog bổ sung chín ID và giữ cách dựng lại manifest lịch sử cho các bản đã công bố. Chiến dịch có thể nối các prefab bằng Inspector mà không thay mã spawn. Đòn đặc trưng của thủ lĩnh và cấu hình các vùng được kiểm ở các đợt R3 sau.

Để tạo lại asset thiếu, dùng `AuthorFourRivalsRoster.Run` với `{campaign:true}` trong Unity MCP csharp-exec. Kiểm prefab mặc định, các frame của thư viện và ánh xạ catalog. Lượt authoring đã đạt các kiểm tra đó trong Editor. Khi đo chi phí render, giữ nguyên số quân, so sánh nhóm frame cũ và mới trên cùng scene và ghi CPU/GPU ở bản Player. Chưa đo hiệu năng hoặc cân bằng.

[Công cụ authoring](../../../Tools/AuthorFourRivalsRoster.cs) · [Kế hoạch Four Rivals](FourRivals-BuildPlan.md) · [Kiến trúc DOTS](../DOTS/Architecture.md)
