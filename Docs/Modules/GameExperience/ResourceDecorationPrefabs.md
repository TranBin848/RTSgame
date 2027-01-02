# Prefab decoration và Emission dùng chung

## Quân canh và quái trong Main Menu

Trước đây, `Vinland Landscape` trong `Assets/Scenes/MainMenu.unity` chỉ có một Warrior xanh tuần tra cùng dân và cừu. Nay Warrior dùng `WarriorRun` đỏ. Hai Archer đỏ, Lancer đen và Monk tím canh làng. Hai Gnoll và Minotaur xuất hiện gần rừng và bờ sông. Màu quân lấy từ sprite của các clip trong `Assets/Game/Animations`, đối chiếu với `Assets/Game/Prefabs/Units`.

`Assets/Game/Scripts/UI/MenuVignetteActor.cs` phát các khung hình đã gán trong scene theo thời gian không phụ thuộc tốc độ game. Gnoll `Bank patrol` đi qua lại theo vector (−156, 34) trong 4,2 giây mỗi chiều. Các nhân vật mới còn lại phát Idle. Các Image mới tắt Raycast Target và không tham gia mô phỏng ECS.

Để đối chứng, chạy MainMenu ở 1920×1080, quan sát ít nhất 8,4 giây để kiểm tra đổi hướng, màu quân, khoảng trống quanh tiêu đề và các nút. Nếu thay sprite gameplay, kiểm tra lại cả mảng Frames vì menu giữ tham chiếu riêng. Chưa đo chi phí của bảy nhân vật mới. Có thể so sánh CPU và số batch UI trong Profiler với nhóm này bật và tắt ở cùng độ phân giải.

## Mục tiêu và phạm vi

Tái sử dụng cùng prefab SpriteRenderer/Animator trong menu và gameplay; bỏ bản Image cây/vàng riêng của menu. Không thay chỉ số khai thác, collider gốc, ECS simulation, pipeline hay Unity version. Bốn prefab bụi cỏ được rải trong gameplay bằng presentation sau sinh map; xem [Bush Decoration](../ProceduralGeneration/BushDecoration.md).

## Dữ liệu và cách dùng

- `Assets/Game/Prefabs/Decorations/Bush1.prefab` đến `Bush4.prefab`: SpriteRenderer và Animator, không collider hoặc gameplay behavior. Mỗi prefab có clip Idle và controller trong `Assets/Game/Animations/Decorations`, 8 frame đã cắt của Bushe tương ứng, 10 fps, loop 0,8 giây.
- `Assets/Game/Prefabs/TerrainObjects/Tree.prefab` và sáu prefab `GoldStone`: giữ Animator, resource behavior, collider và fog; thêm/gán `SpriteGlow`, `SpriteHitFlash` và material Emission.
- `Assets/World-Glow/Materials/Pine Emission.mat` và `Gold Emission.mat`: nguồn cấu hình chung cho menu và gameplay. Shader `RTS/Presentation/SpriteEmission`. Các material Pine/Gold cũ trong MainMenu/Emission dành cho UI cũ, không điều khiển các prefab mới.

Kéo Bush prefab vào scene để dùng. Chỉnh tốc độ Animator hoặc clip nếu cần. Chỉnh Enable Emission, Emission Color, Use Sprite Color, Emission Intensity, Mask Threshold và Radius trên material Pine/Gold. Radius tính theo pixel sprite, không phải pixel màn hình; kích thước hiển thị còn phụ thuộc scale và zoom. Enable Emission bằng 0 tắt cả emission thân và quầng lan.

## Luồng xử lý và thuật toán

Shader thân lấy texture/tint, tạo mask brightness bằng smoothstep threshold→1, cộng màu HDR tùy chọn màu sprite/custom theo intensity. Flash trắng được áp sau emission. `SpriteGlow` đọc material, đổi radius từ sprite pixel sang local bằng PPU, tạo quad mở rộng. Shader quầng dùng 17 mẫu texture, có mask brightness, tránh lấy ngoài UV sprite. Quad rebuild khi sprite frame, flip hoặc radius đổi; dùng material runtime chung và property block theo object. `ExecuteAlways` và ShaderGUI gọi RefreshPresentation trực tiếp rồi yêu cầu player loop/repaint khi chỉnh material để xem Edit Mode.

Trong ProceduralGame, `WorldDepthPresentation` dùng material depth chung để giữ sorting, outline, fade và fog. Nó đọc thông số Emission từ `SpriteGlow.EmissionMaterial` vào property block mỗi refresh; không tạo material mới mỗi frame. Fog/depth context tiếp tục cấp cho quầng; vùng không nhìn thấy không phát halo. Renderer gốc và ECS vẫn là nguồn dữ liệu hiện có.

Trong MainMenu, 12 instance ở `Menu Resource Prefabs`; override tắt resource behavior/collider/fog trên 8 resource, không apply các override này ngược prefab gameplay. Animator UnscaledTime vẫn chạy. Canvas nhân vật/Hall order202, resource201, cây tiền cảnh204, đom đóm205. Nút/title giữ UI glow riêng. Worker Image dùng nhịp clip để gọi SpriteHitFlash trên resource thật; không đổi animation event của gameplay.

## Kiểm chứng ngày 30/11/2026

Thực hiện qua Unity MCP CLI, script-execute, screenshot-camera và screenshot-game-view; không điều khiển desktop.

- Đọc prefab identity: đủ 12 instance, resource behavior/collider tắt tại menu.
- Play trong 2,4 giây: sáu cây và bốn bụi cỏ đều ghi nhận đủ 8 sprite khác nhau; hai vàng đủ 6. Cả Woodcutting pine và Gold seam nhận flash từ worker.
- Đi từ menu vào ProceduralGame: đủ 132 resource khởi tạo, có component glow và emission được chuyển qua material E5.
- Trên cây đang thấy: đổi material intensity về0 làm depth property nhận0; đổi radius4→20 tăng bounds mesh halo. Khôi phục giá trị nguồn sau phép kiểm. Cây bị fog che không rebuild halo khi đổi radius cho đến khi hiện lại, nên phép kiểm radius phải chọn cây đang thấy.
- Gameplay SpriteHitFlash đặt FlashAmount lên1 rồi về0 sau300ms. Ba shader SpriteEmission, WorldSpriteGlow và FootDepth không báo lỗi ShaderUtil.
- Ảnh Unity MCP: [Edit Mode](../../../Screenshots/MenuResourcePrefabs-Edit.png), [Game View](../../../Screenshots/MenuResourcePrefabs-Play.png). [Ảnh cuối sau reload và dọn Image](../../../Screenshots/MenuResourcePrefabs-Final.png). Log: [animation và flash](Evidence/ResourcePrefabs/menu-animation.txt), [gameplay/material/Edit Mode](Evidence/ResourcePrefabs/gameplay-emission.txt).

## Hiệu năng, giới hạn và đối chiếu

Chưa đo CPU/GPU, chưa chạy full regression hoặc bản Player. Mỗi resource bật glow thêm quad/renderer và chi phí lấy mẫu quầng; 132 resource không phải kết quả chứng nhận FPS. Khi tăng số lượng/radius cần đo bằng Profiler và Frame Debugger. Không phải Light2D chiếu sáng lên mặt đất. Hỗ trợ SpriteRenderer Simple, sprite rời hoặc atlas chữ nhật không xoay; tight/rotated atlas cần tích hợp riêng.

Nguồn đối chiếu: SpriteGlow.cs, WorldSpriteGlow.shader, SpriteEmission.shader, MenuVignetteActor.cs, WorldDepthPresentation.cs, FootDepth.shader, bốn texture Bushe đã import và clip/controller của Tree/GoldStone hiện có trong repository.
