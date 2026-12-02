# Ánh sáng và bóng realtime — cảnh thử L0

**Cập nhật L2:** đã [tích hợp bóng vào ProceduralGame](GameplayIntegration.md) cho nắng/đuốc, sprite và enemy ECS, có fog/ground mask và thay contacts cũ. Nội dung bản thử bên dưới giữ làm lịch sử riêng; các dòng “chưa tích hợp gameplay” bên dưới là trạng thái trước L2.

**Cập nhật L1 theo ảnh tham chiếu:** LightingLab hiện dùng [bóng silhouette hữu hạn bám gốc](ProjectedSilhouette.md) cho cả nắng và đuốc. ShadowCaster2D native trong lab đã tắt. Nội dung L0 dưới đây giữ làm kết quả thử trước đó, không mô tả cách vẽ đang bật. Chưa tích hợp gameplay.

## Mục tiêu và trạng thái

Người dùng yêu cầu bóng phụ thuộc nguồn sáng, có cả nắng và đuốc ngay từ đầu. L0 đã dựng cảnh thử riêng `Assets/Scenes/LightingLab.unity` bằng URP17.3 Renderer2D hiện có. Đây là kiểm native2D và hình ảnh để chốt cách thể hiện; chưa thay hệ thống bóng trong ProceduralGame hoặc MainMenu. Bóng ellipse cũ trong gameplay vẫn hoạt động cho đến khi tích hợp thay thế hoàn chỉnh.

Không kết luận Crown Siege dùng kỹ thuật nội bộ nào từ hình ảnh. Không nâng Unity, đổi renderer mặc định, pipeline asset hoặc Build Settings.

## Dữ liệu và luồng xử lý

`Assets/Game/Lighting/Preview/RealtimeLightingPreview.cs` chỉ điều khiển Light2D trong cảnh thử. Inspector trên Lighting controls có Mode Sun/Torch/Both, Sun Angle, Torch Position và Animate Torch. Ambient là nguồn global nền; Sun là point2D ở khoảng cách60, inner80/outer100 để xấp xỉ tia song song trong phạm vi cảnh nhỏ; Torch là point2D bán kính9. Sun ở đây không phải Directional Light3D hoặc hệ mặt trời toàn map.

Đất dùng RuleTile cỏ hiện có và Sprite-Lit-Default. Ba cây và một nhà dùng sprite/controller có sẵn trên các fixture SpriteRenderer/Animator, có ShadowCaster2D native. Không mang collider/resource/Unit vào cảnh thử. Material Lit riêng nằm tại Assets/Game/Lighting/Preview; prefab gameplay không bị thay đổi để phục vụ thử nghiệm.

Controller ExecuteAlways điều khiển trạng thái đèn; trong Play, Animate Torch dịch đuốc theo sin và flicker nhẹ bằng Time.time. Các mesh bóng do URP ShadowCaster2D tạo/raster theo hình cản sáng. Không có ellipse, sprite đen vẽ sẵn hoặc collider gameplay làm bóng. Sorting layer mục tiêu là layer0 của fixture/đất.

## Cách chạy

Mở LightingLab trong Editor. Chọn Lighting controls, chuyển Mode để xem Sun, Torch hoặc Both; chỉnh Sun Angle và Torch Position để đổi hướng vùng che sáng. Renderer2D cần một lượt cập nhật khi đổi light; trong phép capture Edit Mode tự động đã phải yêu cầu cập nhật geometry/bounds. Ảnh chứng nhận dưới đây lấy từ Play sau khi mesh/light cập nhật, không dùng ảnh tối chưa cập nhật làm kết quả.

Play mặc định của dự án vẫn là MainMenu như trước. Muốn chạy riêng cảnh thử, đặt Play Mode Start Scene là LightingLab cho lượt thử rồi trả lại. Phiên kiểm Unity MCP đã lưu/khôi phục giá trị Play-start cũ; không thay entry scene của game.

## Kiểm chứng ngày30/11/2026

Trong Play, render512×288, cùng camera và fixture. Với mỗi nguồn, bật/tắt castsShadows trên4ShadowCaster2D, giữ vị trí/ánh sáng và so grayscale từng pixel ngưỡng0,01:

- Sun:45.382pixel tối hơn khi có caster.
- Torch:26.878pixel tối hơn khi có caster.

Các số chỉ chứng minh shadow pass ảnh hưởng ảnh; không phải FPS, benchmark hoặc chất lượng toàn bản đồ. Cần cập nhật LateUpdate của Light2D khi đổi mode trong cùng một script-execute trước capture; không disable/re-enable component caster giữa hai ảnh vì việc đó thay registry trước lượt Update tiếp theo.

[Log](Evidence/native-shadow-pixels.txt). Ảnh Unity MCP: [nắng](../../../Screenshots/LightingLab-Sun-Realtime.png), [đuốc](../../../Screenshots/LightingLab-Torch-Realtime.png), [hai nguồn](../../../Screenshots/LightingLab-Both-Play.png).

## Giới hạn và quyết định tích hợp

ShadowCaster2D tạo vùng che sáng trong mặt phẳng2D; nó không có chiều cao gán theo cây/nhà để tạo bóng nằm hữu hạn trên mặt đất. Do đó ảnh thử có vùng bóng dài, không được gọi là đã đạt bóng mặt trời2.5D kiểu mong muốn. Nguồn Sun xa chỉ phù hợp thử trong phạm vi nhỏ, không đủ cho map128×128. Cần chốt hình bóng trước khi chọn mở rộng native2D hay mô hình bóng theo chiều cao cho gameplay.

Shader FootDepth/SpriteEmission và quân vẽ bằng SwarmInstancedRenderer hiện có là đường render riêng. Tích hợp thực tế phải xử lý nhận sáng, shadow silhouette theo animation/shake, fog không lộ vật thể, sorting/depth/outline/flash/emission, pool/load và native instancing; không chỉ gắn caster vào prefab rồi tuyên bố toàn game nhận bóng. Cần budget caster/đèn trong camera và đo Profiler trước khi mở toàn map. Chưa có số đo CPU/GPU, Player hoặc hồi quy gameplay cho module mới.

Các bước tiếp: chốt dạng bóng nắng/đuốc từ cảnh thử; thiết kế bóng có chiều cao nếu cần bóng in hữu hạn trên đất; tích hợp qua composition root và renderer adapter; nghiệm thu day/dusk/night, fog, pause, load, shader features và Player/performance. Chưa triển khai các bước này.

## Nguồn tham khảo

- Unity6000.3: https://docs.unity.com/en-us/engine/6000.3/manual/unity2d/2d-urp/2d-index/2d-shadows/2dshadows
- Light2D: https://docs.unity.com/en-us/engine/6000.3/manual/unity2d/2d-urp/2d-index/2dlight-properties
- Giới hạn2D/non-physically-based: https://docs.unity.com/en-us/engine/6000.0/manual/unity2d/2d-urp/2d-index/lights-2d-intro
- Source URP17.3 trong PackageCache: Light2D.cs, ShadowCaster2D.cs, ShadowShape2DProvider_SpriteRenderer.cs, Sprite-Lit-Default.shader.
