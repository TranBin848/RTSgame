# Công trình và bóng đổ của Four Rivals

## Mục tiêu và phạm vi

Trước đây cả bốn phe dùng cùng bốn ô của `OutpostRuins` và lớp màu xám. Khi camera mở vùng nhìn trong cảnh giới thiệu, phép kiểm sương mù ở CPU và shader vẫn chặn bóng. Nay chiến dịch dùng cùng bộ Tiny Swords với công trình người chơi, mỗi phe có màu mái và tổ hợp nhà riêng. Conquest cũ và preview hai phe vẫn dùng atlas cũ. Vị trí, vùng chọn, máu, tiếp tế và AI giữ nguyên.

## Dữ liệu và luồng hiển thị

Trong `Assets/Game/Resources/FourRivalsCampaign.prefab`, mỗi phần tử của `m_Rivals` có bốn tham chiếu Sprite bắt buộc. Nguồn là `Assets/Game/Images/Tiny Swords/Buildings`. Thành trung tâm dùng Castle cùng hình dáng để dễ nhận ra mục tiêu chính.

| Phe | Bộ màu | LeftWing | RightWing | SupplyBuilding |
|---|---|---|---|---|
| Wildfang | Red | House1 | Archery | House2 |
| Ironmaw | Black | Barracks | Tower | House3 |
| Reedhaven | Yellow | Archery | House2 | House1 |
| Ashen Crown | Purple | Tower | Barracks | Monastery |

Trong `Assets/Game/DOTS/Integration`, `FourRivalsPreview.Load` kiểm tra tham chiếu. `GameSceneCompositionRoot` bỏ qua tải atlas cũ trong chiến dịch. `EnemyWaveManager.Outposts.CreateCampView` gắn sprite vào bốn renderer có sẵn, giữ màu gốc khi còn nguyên và làm tối trạm bị phá. Import Single, Full Rect, Point, không mipmap, không nén. Castle dùng 112 px/đơn vị và pivot (0.5, 0.27), Monastery dùng 136, còn lại 96 với pivot (0.5, 0.18). Tower đen cũng được dùng làm chòi trang trí trên bản đồ.

`RivalDiplomacyView` đặt và gỡ cờ `_CinematicCampSprite` cùng hoạt ảnh. `ProceduralGeneration/Integration/WorldDepthPresentation` chép cờ vào `DOTS/Runtime/SpriteShadowFrame` mỗi khung hình. `Lighting/Scripts/GameplaySilhouetteShadows` cho riêng các sprite này qua kiểm tra tầm nhìn và ghi cờ vào kênh đỏ của màu đỉnh. `Lighting/Shaders/GameplaySilhouetteShadow.shader` dùng cờ để bỏ kiểm tra fog cho bóng tương ứng, vẫn kiểm tra mặt đất và alpha. Không ghi vào bản đồ khám phá. Bóng phụ thuộc tùy chọn Shadows, góc nắng và nguồn sáng trong cảnh.

## Đối chứng và giới hạn

Mở ProceduralGame, bật Four Rivals và Shadows, xem các ngày 1, 4, 7, 10. So màu và vị trí với bảng trên. Quan sát bóng khi nhà mọc lên, sau khi trả lời và khi quân tới trại. Tắt Shadows để so sánh. Kiểm tra khi phá kho chỉ kho đổi màu trước khi thành thất thủ.

Đã kiểm tra bằng Unity MCP trong Play Mode ban ngày, đặt CurrentDay lên 10 sau cảnh đầu để gọi lần lượt các cảnh còn lại. Mỗi cảnh có 4 sprite được đánh dấu và 4 bóng nắng. Sau cảnh cuối còn 0 renderer có cờ, kể cả đối tượng ẩn. Xem trực tiếp Game View 1920 × 1080 ở Wildfang và [Ashen Crown](../../../Screenshots/FourRivals-AshenCamp.png). HUD ngày trong ảnh vẫn ghi ngày 1 vì phép thử đặt ngày trực tiếp.

Chưa đo FPS, bộ nhớ Player hay kiểm tra cảnh đêm trong lượt này. Để đo chi phí, so sánh cùng seed, giờ và góc máy trong Unity Profiler, theo dõi Texture Memory, số batch và thời gian RefreshPresentation khi bật và tắt Shadows. Mỗi texture riêng có thể thêm batch.

Tham khảo [luồng ra mắt](FourRivals-Arrivals.md) và [bóng trong gameplay](../Lighting/GameplayIntegration.md).
