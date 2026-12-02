# Bóng silhouette hữu hạn bám gốc — bản thử L1

**Cập nhật L2:** đã [tích hợp bóng vào ProceduralGame](GameplayIntegration.md) cho nắng/đuốc, sprite và enemy ECS, có fog/ground mask và thay contacts cũ. Nội dung bản thử bên dưới giữ làm lịch sử riêng; các dòng “chưa tích hợp gameplay” bên dưới là trạng thái trước L2.

## Mục tiêu và phạm vi

Theo ảnh tham chiếu Crown Siege người dùng gửi30/11: bóng có hình cây/nhà, nghiêng trên mặt đất và bám chân; không phải vùng che sáng dài tới mép đèn của bản native2D L0. LightingLab đã đổi sang bóng chiếu silhouette của sprite. Đây là mô hình2.5D dùng hình alpha và chiều cao giả lập, không suy ra kỹ thuật nội bộ của Crown Siege từ ảnh. Chưa gắn vào gameplay/MainMenu, chưa thay contact shadow E5 hoặc native ECS renderer.

## Dữ liệu, cấu hình và cách chạy

- Scene `Assets/Scenes/LightingLab.unity`, object `Lighting controls`: Mode Sun/Torch/Both, SunAngle (nguồn sáng), SunShadowLength0,65, TorchHeight7, TorchPosition và AnimateTorch. Góc nắng315° đặt nguồn dưới-phải, bóng chiếu lên-trái như định hướng ảnh mẫu.
- `Assets/Game/Lighting/Scripts/ProjectedSpriteShadow.cs`: một component trên mỗi fixture, FootPivot local của gốc và HeightScale. Ba cây dùng pivot(0,0), nhà dùng đáy sprite. Transform/collider gốc không bị chỉnh bởi hiệu ứng.
- Material `Assets/Game/Lighting/Settings/Projected Silhouette Shadow.mat`: màu/alpha bóng0,32 và cutoff alpha0,75 để loại phần trong suốt, tránh chiếu cả nền chữ nhật/bóng bán trong suốt đã vẽ trong sprite.
- Shader `Assets/Game/Lighting/Shaders/ProjectedSpriteShadow.shader`. Script đọc sprite/frame/flip và tint của renderer nguồn, dùng textureRect/textureRectOffset/pivot đã import. Bóng nằm ở sortingOrder source−1 trong cảnh thử, trên đất và dưới thân các vật thể.

Chọn Lighting controls để đổi nguồn và độ dài. Chọn fixture ProjectedSpriteShadow để chỉnh gốc/chiều cao giả lập. Light2D tiếp tục tạo ánh sáng trên Sprite-Lit; ShadowCaster2D native đã tắt trên4fixture và shadow flag của nguồn tắt để không cộng vùng bóng dài cũ.

## Thuật toán

Quy đổi tọa độ sprite thành chiều ngang tại chân và chiều cao h: baseXY=TransformPoint(localX, FootPivot.y), h=max(0,localY−FootPivot.y)×scaleY×HeightScale. Giá trị HitShake radian được đọc từ property block và xoay local vertex theo cùng pivot trước khi chiếu, dành cho nguồn có hiệu ứng nghiêng cây.

Bóng nắng: ground=baseXY+awayFromSun×h×SunShadowLength. Pixel đúng FootPivot có h=0 nên luôn giữ chân. Bóng đuốc: tia từ đèn tại(Lxy,H) qua điểm(baseXY,h) cắt mặt đất h=0: ground=Lxy+(baseXY−Lxy)×H/(H−h). Chặn h≤0,85H và độ vươn không quá radius để tránh phép chia gần0/bóng vô hạn. Ngoài bán kính đèn thì ẩn; shader giảm alpha về mép vùng đèn.

Mesh dùng12hàng để xấp xỉ phép chiếu phối cảnh đuốc; mỗi bóng26vertex/24triangle, hai mesh khi có cả nắng/đuốc. UV theo frame hiện tại, alpha texture cung cấp hình tán cây/công trình. Material asset dùng chung; texture/strength qua property block. Không tạo texture runtime mới mỗi frame. Khi disable, mesh và view DontSave được dọn. Renderer nguồn tắt hoặc alpha0 làm bóng tắt.

## Kiểm chứng30/11

[Harness](../../../Tools/ValidateProjectedShadows.cs), class ValidateProjectedShadows.Run, chạy script-execute khi LightingLab đang mở. Kiểm bản thử trong Edit Mode bằng camera URP thật,640×360, cùng ánh sáng/camera khi bật/tắt bóng:

- Sun:2.834pixel tối hơn khi bóng bật.
- Torch:3.863pixel tối hơn khi bóng bật.
- Cả4điểm FootPivot chiếu về đúng vị trí chân, sai số≤0,0001world.
- Đảo hướng nắng hoặc đổi đuốc từ trái sang phải làm đầu bóng đổi phía; bóng đuốc hữu hạn trong radius.
- Đổi Tree1Idle frame0→1 làm UV bóng thay đổi. Tắt renderer nguồn tắt cả mesh bóng. Transform nguồn giữ nguyên; tất cả ShadowCaster2D cũ đã tắt.

[Log](Evidence/projected-silhouette.txt). Ảnh Unity MCP: [nắng](../../../Screenshots/LightingLab-Silhouette-Sun.png), [đuốc](../../../Screenshots/LightingLab-Silhouette-Torch.png). Đã xem trực tiếp ảnh nắng có hình tán cây hữu hạn nghiêng lên-trái. Chưa được người dùng nghiệm thu thẩm mỹ; số pixel chỉ chứng minh phép chiếu tạo ảnh, không phải đo hiệu năng.

## Giới hạn và bước tích hợp tiếp

Chưa Player/benchmark hoặc tích hợp map thật, fog từng pixel, pool, SaveLoad, shader depth/outline của gameplay và quân native instancing. Trong lab chỉ theo enabled/alpha của renderer; nếu đem vào map ngay, bóng có thể vươn qua vùng fog chưa biết. Màu/độ dài/chiều cao là thông số mỹ thuật. Đây là bóng hình sprite lên mặt phẳng ảo, không phải shadow map3D tính che khuất lẫn nhau trên bề mặt nhà. Bóng của các nguồn có thể đậm hơn ở vùng chồng nhau; chưa có mask union để giới hạn độ đậm. Chưa hỗ trợ tight/rotated sprite atlas hoặc sprite cơ thể3D. Chi phí thêm2mesh/renderer mỗi caster trong lab; không áp cách một component/object này cho hàng nghìn quân ECS khi chưa batch/đo.

Đường tích hợp gameplay cần nhận registry/clock/fog/camera từ composition root, culling/budget và batch silhouette cho native renderer, kiểm cả nắng/đuốc theo pha, ánh sáng không lộ fog, animation/shake và depth sorting. Giữ dữ liệu ECS/nav, nguồn texture và prefab đang có. Chưa triển khai/đo các bước đó.

Nguồn đối chiếu: ảnh người dùng cung cấp, ProjectedSpriteShadow.cs/shader, RealtimeLightingPreview.cs và dữ liệu sprite/pivot Tree1Idle của repository. L0 trong Architecture.md là phép thử native trước đó; hình vùng bóng dài L0 đã bị thay trong LightingLab.
