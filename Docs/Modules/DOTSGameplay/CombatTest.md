# Sân thử combat

## Cách dùng

Để kiểm tra nhịp bắn, chọn Archer và ra lệnh đánh một quái trong tầm. Frame nhả dây là marker `FireArrowFromAnimationEvent` ở giây 0,50 trong `ArcherAttack`. Archer lấy mốc này làm windup khi đăng ký vào DOTS, rồi lấy tiến độ windup để hiển thị động tác kéo cung và frame nhả dây. ECS vẫn là nơi tạo đạn.

Mở `Assets/Scenes/CombatTest.unity`, rồi bấm Play trong Unity. Scene vào thẳng sân cỏ cố định 44 × 28 ô với Town Hall 1.200 HP, 2 Warrior, 2 Archer, 1 Lancer và 1 Monk. Toàn sân hiện rõ để dễ so hình đạn, hit flash và animation.

- **Rải quái** (`2`), chọn **Skull** hoặc **Gnoll**, rồi giữ chuột trái và rê trên cỏ. Bút đặt quái theo đường rê, với khoảng cách mẫu 1,25 đơn vị và giới hạn 256 quái. Ô có công trình hoặc quân đứng bị bỏ qua.
- **Cho quái tấn công** hoặc `Space` thả AI. Bấm lại để giữ quái đứng. Quái đứng vẫn có thể được chọn làm mục tiêu; đạn đã bay tiếp tục quỹ đạo.
- **Rải quân** (`3`), chọn Warrior, Archer, Lancer hoặc Monk. Bấm trái để đặt một quân hoặc giữ và rê để rải. Giới hạn 128 quân gồm cả đội hình ban đầu.
- **Chọn quân** (`1`), bấm trái vào từng quân hoặc kéo để chọn nhóm. Bấm đất để đi hoặc bấm quái để đánh, dùng được cả chuột trái và chuột phải. Panel đọc từ ECS và hiển thị máu, trạng thái, sát thương, tầm đánh, tốc độ, thời gian hồi đòn, chu kỳ đánh và thời gian chuẩn bị của quân đang xem. Di camera bằng WASD/phím mũi tên hoặc kéo chuột giữa, cuộn để zoom.
- **Dọn quái** xóa quái và đạn phe quái, đưa chế độ quái về đứng chờ. **Dọn quân** xóa đội quân đồng minh và đạn của phe mình, giữ Town Hall. **Làm lại** nạp lại sân với đội hình và ánh sáng ban đầu.
- **Ánh sáng** có thanh giờ 00:00–23:59 và bốn mốc **Sáng**, **Trưa**, **Chiều**, **Đêm**. Giờ giữ ở mốc chọn trong khi giao tranh vẫn chạy. **Glow sprite** bật/tắt ánh màu trên quân; **Bloom** chỉnh cường độ URP từ 0 đến 3. Đổi giờ hoặc bấm **Bloom theo giờ** để dùng lại cường độ từ palette. Đèn Town Hall dùng cùng `StructureNightLighting` với game chính.

## Luồng và tích hợp

`CombatTestArena` cung cấp panel và đổi quyền xử lý chuột giữa hai bút rải và chọn quân. Scene giữ prefab gameplay gốc. `GameManager` thực hiện chọn quân và gửi lệnh. `SwarmGameBridge` chụp chính Tilemap và gọi `SpawnEnemy` hoặc `SpawnGameplay`. Quân mới được đăng ký thêm với `WorldDepthPresentation` ngay sau khi spawn. Chế độ đứng chờ ngắt di chuyển và đòn đang chuẩn bị của `SwarmAgentJob`. Công thức sát thương, đạn, tìm đường và xử lý va chạm dùng chung với trận thật. Giờ xem thử được ánh xạ sang pha và tiến độ giống `PostProcessingPreview` rồi truyền vào đồng hồ và palette độc lập với sim đấu.

## Kiểm tra và đo

Unity EditMode đạt 92/92 test, gồm giữ quái đứng và tiếp tục tiến công sau khi thả. Đã kiểm Play Mode với hai nét rải, chọn sáu quân bằng vùng chữ nhật, ra lệnh đánh qua `GameManager`, thả quái cho tiến công và gây sát thương lên Town Hall, rồi dọn quái. Nút **Làm lại** khôi phục Town Hall về 1.200 HP, đội hình sáu quân và sân trống. Khi so combat feeling, giữ vị trí camera, số quái, loại quái và chiều dài nét rải giống nhau. Có thể theo dõi `RTS.DOTS.Tick`, `SwarmInstancedRenderer.DrawCalls` và `VisibleInstances` bằng Profiler trong cùng điều kiện. Sân dùng trong Unity Editor; chưa đo hiệu năng hoặc nghiệm thu bản Player.

Nguồn đối chiếu gồm `CombatTestArena.cs`, `GameManager.cs`, `SwarmGameBridge.cs`, `SwarmJobs.cs`, `WorldDepthPresentation.cs` và các prefab trong `Assets/Game/Prefabs/Units`.

Kiểm tra bổ sung trong Play Mode xác nhận bút rải được cả bốn loại quân, nội suy khi kéo và đăng ký quân mới vào DOTS. Đã bấm chọn một Monk vừa rải, ra lệnh di chuyển bằng chuột phải và đối chiếu bảng thông số trong Game View.

Đã kiểm trong Play Mode hai nút dọn đúng quân và đạn của từng phe, Town Hall giữ nguyên 1.200 HP. Ở 12:00, Bloom mặc định bằng 0. Ở 22:00, đèn Town Hall hoạt động và Bloom mặc định là 1,4. Đã kiểm override Bloom về 0, tắt quầng sprite độc lập và khôi phục theo giờ.

Warrior và Archer dùng hai sắc đỏ của trang phục, Lancer dùng vàng, Monk dùng tím. Shader FootDepth dò các màu này trên frame hiện tại trước bước chỉnh màu toàn cảnh. Nút Glow sprite điều khiển cả phần màu nhấn và viền sáng theo màu quân. SpriteGlow lấy alpha của frame hiện tại để tạo quầng ngoài bán kính 4 pixel nguồn. Viền mạnh hơn về đêm và Bloom khuếch tán ánh viền. Phần thân giữ độ sáng gốc. Lúc Monk tấn công, sắc tím trên áo tăng nhẹ. Có thể đối chiếu cùng một nhóm quân ở 12:00 và 22:00 bằng cách bật/tắt Glow sprite.
### Hướng nhìn khi đi theo nhóm — 10/12/2026

Đã tái hiện Lancer đảo trái/phải tối đa 9 lần trong 420 tick (7 giây mô phỏng) khi 32 quân chen nhau đi chéo phải trên grid trống. Hướng nhìn cũ lấy vector từ body tới waypoint gần nhất; né nhau có thể đưa body lệch qua trục waypoint, khiến vector chỉnh ngang đảo dấu dù tuyến đường vẫn tiến về cùng một phía.

`GameplayActorJob` lấy hướng đoạn từ waypoint hiện tại tới waypoint kế tiếp để cập nhật `Facing` khi đang đi; bước cuối dùng hướng tới đích như trước. Đây là đường di chuyển chung của actor, nên áp dụng cả quân khác dùng cùng job. Giữ nguyên A*, vị trí/né nhau, tốc độ, điểm đến, ngưỡng dừng và bộ lọc lật sprite `MovementFacing`. Khi ra đòn hoặc lùi lấy đà, Lancer vẫn dùng hướng ngắm do combat tính; không đổi hitbox hoặc nhịp đâm.

Test `CrowdedLancersKeepFacingAlongTheirRoute` kiểm 32 Lancer trong 7 giây với hai tuyến đối xứng trái/phải: không lật lặp lại, vẫn tiến tới đích. Trong probe tuyến phải sau sửa, mỗi quân đổi hướng tối đa một lần ở đoạn cuối thay cho tối đa chín lần trước sửa. Unity MCP EditMode đạt **143/143 RTS.DOTS.Tests**, 0 fail/skip, 6,1370362 giây; gồm các test Lancer áp sát, lùi, hướng đâm và sát thương. Đây là fixture mô phỏng, không phải phép đo hiệu năng hoặc nghiệm thu toàn bộ trận realtime. Nguồn đối chiếu: `GameplayActorJobs.cs`, `SwarmMath.MovementFacing`, `Unit.ApplyDotsSnapshot` và test trên.

### Ánh sáng đạn và va chạm

Trong PostProcessingPreview có thể chọn Arrow, Monk Bolt hoặc Monk Impact và tua frame để xem màu. Arrow dùng đỏ, hai phép dùng tím và vụ nổ có quầng rộng nhất. Mỗi prefab và mẫu trong gallery dùng chung material tương ứng trong `Assets/World-Glow/Materials`. Gameplay DOTS dựng sprite theo batch và áp màu và bán kính riêng cho quầng theo VisualId của đạn. Cả prefab lẫn DOTS dùng màu gốc của sprite ở phần thân. Trong CombatTest có thể rải Archer, Monk và một mục tiêu để quan sát khi đạn bay và khi va chạm.
