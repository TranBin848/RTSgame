# Sân thử combat

## Cách dùng

Mở `Assets/Scenes/CombatTest.unity`, rồi bấm Play trong Unity. Scene vào thẳng sân cỏ cố định 44 × 28 ô với Town Hall 1.200 HP, 2 Warrior, 2 Archer, 1 Lancer và 1 Monk. Giờ đứng ở ban ngày và toàn sân hiện rõ để dễ so hình đạn, hit flash và animation.

- **Rải quái** (`2`), chọn **Skull** hoặc **Gnoll**, rồi giữ chuột trái và rê trên cỏ. Bút đặt quái theo đường rê, với khoảng cách mẫu 1,25 đơn vị và giới hạn 256 quái. Ô có công trình hoặc quân đứng bị bỏ qua.
- **Cho quái tấn công** hoặc `Space` thả AI. Bấm lại để giữ quái đứng. Quái đứng vẫn có thể được chọn làm mục tiêu; đạn đã bay tiếp tục quỹ đạo.
- **Chọn quân** (`1`), bấm hoặc kéo chuột trái để chọn, bấm đất để đi hoặc bấm quái để đánh. Di camera bằng WASD/phím mũi tên hoặc kéo chuột giữa, cuộn để zoom.
- **Dọn quái** dọn quái/đạn và đưa chế độ quái về đứng chờ. **Làm lại** nạp lại sân với Town Hall và đội hình ban đầu.

## Luồng và tích hợp

`CombatTestArena` cung cấp panel và đổi quyền xử lý chuột giữa bút rải và chọn quân. Scene giữ prefab gameplay gốc. `GameManager` thực hiện chọn quân và gửi lệnh. `SwarmGameBridge` chụp chính Tilemap và gọi đường spawn chuẩn cho quái. Chế độ đứng chờ ngắt di chuyển và đòn đang chuẩn bị của `SwarmAgentJob`; công thức sát thương, đạn, tìm đường và xử lý va chạm dùng chung với trận thật. Sân dùng `WorldDepthPresentation`, `ActionFeedbackPresentation` và palette ban ngày của trận. Các giới hạn sân như giờ cố định, tắt fog và thiếu lịch wave giúp cô lập phép thử.

## Kiểm tra và đo

EditMode có case giữ quái đứng và tiếp tục tiến công sau khi thả. Khi so combat feeling, giữ vị trí camera, số quái, loại quái và chiều dài nét rải giống nhau. Có thể theo dõi `RTS.DOTS.Tick`, `SwarmInstancedRenderer.DrawCalls` và `VisibleInstances` bằng Profiler trong cùng điều kiện. Sân dùng trong Unity Editor; chưa đo hiệu năng hoặc nghiệm thu bản Player.

Nguồn đối chiếu gồm `CombatTestArena.cs`, `GameManager.cs`, `SwarmGameBridge.cs`, `SwarmJobs.cs`, `WorldDepthPresentation.cs` và các prefab trong `Assets/Game/Prefabs/Units`.
