# Công trình và bóng đổ của Four Rivals

## Mục tiêu và phạm vi

Trước đây cả bốn phe dùng cùng bốn ô của `OutpostRuins` và lớp màu xám. Khi camera mở vùng nhìn trong cảnh giới thiệu, phép kiểm sương mù ở CPU và shader vẫn chặn bóng. Bản đầu chuyển sang bốn bộ màu Tiny Swords nhưng thành chính vẫn giống nhau. Bản mới thay cả hình dáng, kết cấu và biểu tượng của từng phe. Conquest cũ và preview hai phe vẫn dùng atlas cũ. Vị trí, vùng chọn, máu, tiếp tế và AI giữ nguyên.

## Dữ liệu và luồng hiển thị

Trong `Assets/Game/Resources/FourRivalsCampaign.prefab`, mỗi phần tử của `m_Rivals` có bốn tham chiếu Sprite bắt buộc. Bốn atlas PNG trong `Assets/Game/Images/RivalCamps` được tạo bằng ImageGen dựa trên các bộ Red, Black, Yellow và Purple từ `Assets/Game/Images/Tiny Swords/Buildings`. Mỗi atlas có bốn vùng cắt riêng trong Sprite Editor, tránh chia đều cắt ngang mái nhà.

| Phe | Keep | LeftWing | RightWing | SupplyBuilding |
|---|---|---|---|---|
| Wildfang | Cọc gỗ, sọ sói và nanh | Lều săn | Bãi tập cung | Kho gỗ |
| Ironmaw | Cổng hàm sắt và lò nung | Trại thợ rèn | Tháp bọc thép | Xe quặng và cần trục |
| Reedhaven | Mái lau và chim diệc | Trường cung tre | Nhà sàn phơi lưới | Kho lúa |
| Ashen Crown | Vương miện gãy và đá tím | Tháp pha lê | Trại lính | Đền thánh tích |

Trong `Assets/Game/DOTS/Integration`, `FourRivalsPreview.Load` kiểm tra tham chiếu. `GameSceneCompositionRoot` bỏ qua tải atlas cũ trong chiến dịch. `EnemyWaveManager.Outposts.CreateCampView` gắn sprite vào bốn renderer có sẵn, giữ màu gốc khi còn nguyên và làm tối trạm bị phá. Import Multiple, Full Rect, Point, không mipmap, không nén. Theo thứ tự bảng trên, mỗi atlas dùng 258, 230, 245 và 258 px/đơn vị. Pivot thành (0.5, 0.26), nhà phụ (0.5, 0.18). Giữ tỉ lệ ảnh khi co giãn hai cánh vào khung 2.1 × 2.25 và kho vào 1.7 × 1.85 đơn vị. Thanh máu cao hơn đỉnh sprite 0.05 đơn vị.

`RivalDiplomacyView` đặt và gỡ cờ `_CinematicCampSprite` cùng hoạt ảnh. `ProceduralGeneration/Integration/WorldDepthPresentation` chép cờ vào `DOTS/Runtime/SpriteShadowFrame` mỗi khung hình. `Lighting/Scripts/GameplaySilhouetteShadows` cho riêng các sprite này qua kiểm tra tầm nhìn và ghi cờ vào kênh đỏ của màu đỉnh. `Lighting/Shaders/GameplaySilhouetteShadow.shader` dùng cờ để bỏ kiểm tra fog cho bóng tương ứng, vẫn kiểm tra mặt đất và alpha. Không ghi vào bản đồ khám phá. Bóng phụ thuộc tùy chọn Shadows, góc nắng và nguồn sáng trong cảnh.

## Đối chứng và giới hạn

Mở ProceduralGame, bật Four Rivals và Shadows, xem các ngày 1, 5, 10, 15. So màu và vị trí với bảng trên. Quan sát bóng khi nhà mọc lên, sau khi trả lời và khi quân tới trại. Tắt Shadows để so sánh. Kiểm tra khi phá kho chỉ kho đổi màu trước khi thành thất thủ.

Đã kiểm tra bằng Unity MCP trong Play Mode ban ngày, đặt CurrentDay lên 10 sau cảnh đầu để gọi lần lượt các cảnh còn lại. Mỗi cảnh có 4 sprite được đánh dấu từ đúng atlas của phe và 4 bóng nắng. Sau cảnh cuối danh sách bóng không còn sprite được đánh dấu. Xem [Wildfang bản mới trong Game View 1920 × 1080](../../../Screenshots/FourRivals-WildfangMod.png). Ảnh [Ashen Crown bản cũ](../../../Screenshots/FourRivals-AshenCamp.png) ghi lại giai đoạn dùng bộ màu gốc.

Chưa đo FPS, bộ nhớ Player hay kiểm tra cảnh đêm trong lượt này. Để đo chi phí, so sánh cùng seed, giờ và góc máy trong Unity Profiler, theo dõi Texture Memory, số batch và thời gian RefreshPresentation khi bật và tắt Shadows. Mỗi texture riêng có thể thêm batch.

Tham khảo [luồng ra mắt](FourRivals-Arrivals.md) và [bóng trong gameplay](../Lighting/GameplayIntegration.md).
