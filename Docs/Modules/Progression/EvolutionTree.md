# Cây công nghệ 50 node và nền Liquid

## Mục tiêu và cách chơi

Trong ProceduralGame, bấm **T** để mở cây. Kéo để di chuyển, lăn chuột để phóng to. Di chuột lên biểu tượng mờ để xem điều kiện tiên quyết. Chọn node rồi bấm **Research** khi Town Hall rảnh và đủ tài nguyên. Mỗi trận chọn tối đa một trong tám công nghệ kết hợp. Monk dùng nhánh tấn công phép.

Giữ 15 ID đầu của [cây ban đầu](SurvivalResearch.md). Bảng dưới gồm 30 nâng cấp thường và 5 kết hợp mới. Cột giá ghi gỗ/vàng. Các node mới dùng 0 thịt. Mức giá và thời gian là cấu hình khởi điểm để chơi thử.

| Công nghệ | Điều kiện | Giá | Giây | Tác dụng |
|---|---|---:|---:|---|
| Triple Shot | Opening Volley | 55/30 | 20 | Thêm hai tên hình quạt, mỗi tên gây 50% sát thương. |
| Piercing Arrow | Opening Volley | 65/35 | 23 | Xuyên tối đa ba mục tiêu tiếp theo, mỗi lần giữ 75% sát thương. |
| Ricochet | Opening Volley | 75/40 | 26 | Nảy thêm một lần sang địch trong bán kính 3, giữ 60% sát thương. |
| Explosive Arrow | Opening Volley | 85/45 | 20 | Phát thứ năm gây thêm 50% sát thương trong bán kính 1,35. |
| Arrow Rain | Opening Volley | 55/50 | 23 | Mỗi tám phát tạo sáu tên rơi quanh cụm địch trong tầm. |
| Arcane Split | Fast Training | 65/30 | 26 | Bắn tối đa ba mục tiêu khác nhau. Đạn phụ gây 50% sát thương. |
| Chain Magic | Fast Training | 75/35 | 20 | Đạn truyền tiếp hai lần, mỗi lần giữ 60% sát thương. |
| Arcane Giant | Fast Training | 85/40 | 23 | Đạn lớn hơn 80%, bán kính nổ tăng 40%, tối đa 5. |
| Gravity Orb | Fast Training | 55/45 | 26 | Mỗi sáu lần thi triển hút địch trúng vùng bán kính 3 về tâm trong 1,5 giây. |
| Magic Nova | Fast Training | 65/50 | 20 | Bắn tám hướng khi có địch trong 1,8 đơn vị, hồi 12 giây. |
| Titan Blood | Hold the Line | 75/30 | 23 | Warrior lớn hơn 25%, tăng 30% HP gốc và 20% tầm quét. |
| Wide Slash | Hold the Line | 85/35 | 26 | Tăng 40% phạm vi quét. |
| Blade Wave | Hold the Line | 55/40 | 20 | Đòn cuối phóng kiếm khí xuyên địch. |
| Earth Splitter | Hold the Line | 65/45 | 23 | Đòn cuối gây chấn động bán kính 2,2 và hất lùi địch. |
| Berserker | Hold the Line | 75/50 | 26 | Khi HP xuống dưới 35%, hồi đòn nhanh hơn 40% trong 5 giây. Cần lên lại ngưỡng trước lần kích hoạt tiếp. |
| Giant Spear | Hold the Line | 85/30 | 20 | Lancer lớn hơn 20%, tầm đâm tăng 40%. |
| Skewer | Hold the Line | 55/35 | 23 | Kéo dài vùng đâm 2,5 đơn vị, giới hạn bốn mục tiêu mỗi đường đâm. |
| Phantom Spear | Hold the Line | 65/40 | 26 | Hai thương phụ lệch 1,05 đơn vị mỗi bên, gây 45% sát thương. |
| Impaling Charge | Hold the Line | 75/45 | 20 | Mỗi bốn đòn trúng đích, lao tối đa 2,6 đơn vị theo lưới và đánh thêm ở phía trước. |
| Shockwave | Hold the Line | 85/50 | 23 | Đâm trúng tạo sóng đẩy lùi sau mũi thương. |
| Twin Turret | Outposts | 55/30 | 26 | Bắn tối đa hai mục tiêu khác nhau. |
| Giant Ballista | Tower Damage | 65/35 | 20 | Đạn lớn hơn 75%, xuyên thêm tối đa ba địch và đẩy lùi. |
| Frost Tower | Signal Tower | 75/40 | 23 | Làm chậm địch trong bán kính 1,25 trong 1,5 giây. Mức giảm tốc thường 25%, Minotaur 10%. |
| Thunder Tower | Tower Damage | 85/45 | 26 | Mỗi năm phát gây thêm sát thương sét và truyền sang hai địch. |
| Overdrive | Supply Depot | 55/50 | 20 | Ít nhất chín địch trong tầm giúp tháp hồi đòn nhanh hơn 60% trong 5 giây, hồi 15 giây. |
| Giant Axe | Larger Loads | 65/30 | 23 | Chặt thêm một cây trong bán kính 2,5 khi có thể. Tổng gỗ vẫn theo sức chứa. |
| Golden Fever | Larger Loads | 75/35 | 26 | 15% cơ hội nhân đôi vàng mỗi lượt khai thác, giới hạn theo sức chứa. |
| Treasure Hunter | Late Shift | 85/40 | 20 | Mỗi 10 lượt khai thác trên cùng cây hoặc mỏ có 25% cơ hội nhận trực tiếp 20 vàng. |
| Adrenaline Rush | Haul Roads | 55/45 | 23 | Dân chạy nhanh hơn 60% nếu địch ở trong 3 đơn vị. |
| Battle Workers | Late Shift | 65/50 | 26 | Dân phản công kẻ vừa đánh mình trong tầm 1,35, gây 8 sát thương và hất lùi, hồi 1 giây. |
| Army of Giants | Titan Blood + Giant Spear | 100/75 | 35 | Warrior và Lancer đạt 150% kích thước, 140% HP gốc. Thay thế hệ số kích thước và HP trước đó. |
| Arcane Cataclysm | Arcane Split + Gravity Orb | 100/75 | 35 | Bắn tối đa năm mục tiêu. Khi lực hút kết thúc, địch bị hút nhận thêm một lần sát thương. |
| Endless Barrage | Triple Shot + Twin Turret | 100/75 | 35 | Archer bắn năm tên, tháp bắn tối đa ba mục tiêu, tăng 60% tốc độ hồi đòn trong 2 giây mỗi 10 giây. |
| Crimson Legion | Berserker + Phantom Spear | 100/75 | 35 | Lính cận chiến kết liễu địch được cộng 5% tốc độ hồi đòn, tối đa năm cộng dồn mỗi lính. |
| Nature's Wrath | Giant Axe + Frost Tower | 100/75 | 35 | Tối đa ba cây từng khai thác gần kho hoặc Town Hall có thể trở thành vệ binh đứng tại chỗ, bắn phép vào ban đêm. |

## Dữ liệu và luồng xử lý

- `EconomyTools.asset` là catalog của scene, `EconomyResearchDefinition.Defaults` cấp giá trị khởi tạo. DFS kiểm tra chu trình và điều kiện. `GameplayResearch` dùng mặt nạ 64 bit theo thứ tự catalog, ánh xạ ID sang cờ `Evolution` khi trạng thái thay đổi.
- `GameplayActorJob` cập nhật chỉ số của quân hiện có và quân mới trong fixed tick. Đòn cận chiến dùng thời điểm tiếp xúc, giới hạn vùng quét và lưới di chuyển. Tốc độ hồi đòn có thể bị giới hạn bởi độ dài animation đã cam kết.
- `EvolutionTargets` tìm địch qua spatial hash, chỉ xét ô đầu tiên của mỗi mục tiêu. `SwarmProjectileJob` chuyển đạn tiếp theo qua hàng đợi. Nhánh xuyên và nhánh nảy có bộ đếm riêng, lưu lịch sử mục tiêu. `SwarmAgentJob` điều khiển hút và giảm tốc. Minotaur kháng lực hút và lực đẩy mạnh.
- `GameplayEconomyJob.HarvestBonus` dùng chung cho tick và animation impact. Tài nguyên hiện giới hạn số người khai thác, chưa có trữ lượng cạn dần. Thưởng vàng dùng hàm băm vị trí và số lần khai thác. Vệ binh gắn với cây, đánh trong tầm 6, gây 14 sát thương mỗi 1,4 giây.
- `ResearchTreePanel` hiển thị icon pixel, đường nối, trạng thái khóa và tiến độ. `ResearchLiquid.shader` làm biến dạng trường nhiễu, trộn ba vùng màu và dùng thời gian thực của UI khi bảng mở. Bloom chỉ lấy viền và nút điều khiển. [Kiến trúc giao diện ban đầu](ResearchTreeUI.md).
- Save schema 3 ghi ID công nghệ, bộ đếm, hiệu ứng và lịch sử xuyên/nảy theo SaveIdentity. Checkpoint schema 2 bị từ chối theo kiểm tra phiên bản của SaveCodec. Dự án cũng kiểm tra fingerprint nội dung.

## Kiểm chứng và giới hạn

Ngày 13/12/2026, Unity MCP chạy EditMode đạt 157/157 DOTS và 60/60 SaveLoad. Các ca mới kiểm bit trên 32, số đạn Archer, Monk và Tower, HP quân mới và cũ, giới hạn xuyên, thời gian hút và làm chậm, lưu bộ đếm và lịch sử đạn. Đây là kết quả của các bộ kiểm thử, chưa bao phủ mọi tổ hợp công nghệ.

Trong Play Mode ở ProceduralGame, catalog khớp 50 ID mặc định, có 8 lựa chọn kết hợp. Game View 1920 × 1080 có 50 node và 58 đường nối. Khoảng cách tâm nhỏ nhất là 173 đơn vị trước zoom, mức zoom vừa khung là 0,427. Đã chọn lần lượt 50 node, cấp tạm các điều kiện và tài nguyên, rút ngắn tiến độ Army of Giants, xác nhận hoàn thành và thử mua Arcane Cataclysm nhận MissingPrerequisite. [Ảnh với tám công nghệ mở giả lập](../../../Screenshots/ResearchTreePreview/evolution-liquid.png).

Chạy EditMode trong Unity Test Runner với `RTS.DOTS.Tests` và `RTS.SaveLoad.Tests`. Trong Play Mode, mở ProceduralGame, kiểm tra đủ 50 node, chọn công nghệ ở hai nhánh, thử mở hai kết hợp và kiểm tra khóa chéo. So sánh số đạn, khoảng cách đâm và HP trước/sau nghiên cứu. Kiểm tra checkpoint giữa đòn đánh và khi đạn đang bay.

Để đo hiệu năng, so sánh cùng seed khi đóng và mở bảng ở 1080p, ghi thời gian GPU của lớp nền, CPU của fixed tick, số đạn hoạt động và GC trong Profiler. Cần đo riêng trong Player và chơi đủ năm đêm để kết luận về cân bằng.

## Nguồn đối chiếu

[Catalog](../../../Assets/Game/DOTS/EconomyTools.asset) · [Chiến đấu](../../../Assets/Game/DOTS/Runtime/EvolutionCombat.cs) · [Đạn và di chuyển](../../../Assets/Game/DOTS/Runtime/SwarmJobs.cs) · [Nền](../../../Assets/Game/Resources/ResearchLiquid.shader) · [Kiểm tra checkpoint](../../../Assets/Game/SaveLoad/Core/SaveValidator.cs)
