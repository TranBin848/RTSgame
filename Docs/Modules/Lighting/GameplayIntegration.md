# Bóng silhouette trong gameplay — L2

## Mục tiêu và phạm vi

Đã tích hợp kiểu bóng in hình sprite được duyệt từ LightingLab vào ProceduralGame: cây, vàng, cừu, đơn vị/công trình có SpriteRenderer và quái vẽ bằng ECS instancing. Có bóng nắng theo pha ngày và bóng theo đèn công trình ban đêm. Quái ECS có thêm bóng tiếp xúc bầu dục nằm ngang lấy FootOffset làm mốc và nâng tâm lên 12% chiều rộng bóng để sát gót, tách biệt với bóng chiếu. Bóng dùng batch ContactShadow, rộng 34% khung hình sau scale, giới hạn 0,48–1,18 đơn vị. Tùy chọn Shadows và mask sương cũng áp dụng cho bóng miếng thịt cừu. Xem [phản hồi khi lấy thịt](../GameExperience/E6-ActionFeedback.md#phản-hồi-khi-lấy-thịt-cừu). Worker và warrior giữ bóng có sẵn. [Ảnh trong Unity](../Conquest/Evidence/FootShadows1543.png). Kiểm tra ContactInstances khi camera nhìn đồn và chuyển tùy chọn Shadows. Không thay AI, damage, tài nguyên, command, collider, navigation, schema save, prefab gameplay hoặc render pipeline. MainMenu/SampleScene giữ đường hiển thị hiện có.

Đây là phép chiếu2.5D silhouette lên đất; không phải shadow map3D che khuất bề mặt nhà. Không kết luận Crown Siege dùng cùng kỹ thuật nội bộ. Bush decoration nhỏ không được đăng ký vào registry body E5 nên chưa có bóng mới riêng.

## Dữ liệu và cách chỉnh

Asset **Assets/Game/Lighting/Settings/Gameplay Shadows.asset**, class GameplayShadowSettings, được EnvironmentPresentation.asset giữ bằng field SilhouetteShadows. Đây là nguồn thông số runtime; màu/cutoff trên material clone được đọc từ config mỗi refresh.

- Enabled: tắt/bật bóng mới. Tắt bằng field này không làm ellipse cũ hiện lại.
- MorningAngle300°/EveningAngle335° là hướng nguồn nắng, bóng vươn ngược nguồn. NoonLength0,75, HorizonLength0,85, DuskLength1,1 là hệ số chiều cao ra độ dài bóng.
- DawnFraction0,2: bóng nắng trở lại trong phần cuối Night đồng bộ hướng chuyển sang Day.
- TorchRadius6 world, TorchHeight7, TorchOpacity0,85, tối đa2bóng đèn/caster. Radius cũng cập nhật Light2D thật của StructureNightLighting; số đèn vẫn chịu LocalLightBudget≤8 cũ.
- ShadowColor mặc định RGB(0,025;0,045;0,015), alpha0,3; AlphaCutoff0,75 loại nền trong suốt và phần shadow bán trong suốt đã vẽ trong art.
- MaxCasters1024, miền32–1536; MaximumLength8 giới hạn vươn và margin camera. Native xuất tối đa1023frame caster đang gần camera, độc lập số enemy thực tế còn được vẽ/mô phỏng.

Material giữ shader asset **Gameplay Silhouette Shadow.mat** → GameplaySilhouetteShadow.shader để build không chỉ dựa Shader.Find. Scene generator gọi ConfigureSilhouetteShadows, tạo khi thiếu và giữ thông số người dùng đã author. Không cần gắn một component bóng vào từng prefab.

## Kiến trúc và ownership

GameSceneCompositionRoot tạo GameplaySilhouetteShadows tại map presentation, truyền trực tiếp settings, WorldDepthPresentation, StructureNightLighting, SwarmInstancedRenderer, clock/fog/camera/tilemap/generator. Consumer không tìm singleton/Find trong runtime. Root expose SilhouetteShadows cho kiểm chứng.

RTS.DOTS chỉ thêm SpriteShadowFrame và bộ xuất snapshot tùy chọn trong renderer đang có. Struct chứa dữ liệu presentation managed (texture, UV, rect, matrix, foot, flip, height/opacity), không phải ECS component/Burst data hoặc dữ liệu save. Assembly RTS.DOTS tiếp tục không tham chiếu Unit/GameManager/controller ánh sáng. Không tạo GameObject/Animator/collider cho enemy để có bóng.

WorldDepthPresentation tiếp tục giữ depth/fog/outline/fade/emission; nó cung cấp snapshot sprite của registry body hiện có. Cây dùng pivot gốc đã author, các body khác lấy chân collider hiện có. MaterialPropertyBlock để đọc HitShake được tạo trong Initialize trên main thread Unity, không tạo native Unity buffer trong field initializer của MonoBehaviour.

Controller sở hữu một mask đất, các mesh/material/view theo texture và buffer tái sử dụng. Khi tắt config, renderer bóng tắt và contacts vẫn tắt. Khi component bị gỡ/owner unload, trả lại flags/radius trước đó và dọn mesh/material/mask; legacy scene không có controller giữ behavior cũ. Contacts material E5 vẫn được giữ làm cờ mode depth/native và fallback, nhưng không vẽ ellipse trong ProceduralGame khi module hoạt động.

## Luồng và thuật toán

1. StructureNightLighting ở execution order50 xuất các đèn thật đang bật/còn sống/hoàn tất và trong vision. x/y là nguồn, z là radius, w là strength night/flicker. WorldDepth ở150 cung cấp Mono sprite, SwarmInstancedRenderer ở200 xuất đúng frame hiện đang vẽ, controller ở220 dựng bóng.
2. Lọc nguồn theo camera+margin, active renderer/alpha, state sống và ô chân đang Visible. Không đổ bóng cho projectile, corpse native hoặc fallback không có sprite. Không đổi thứ tự job/simulation hoặc UnityEngine.Random.
3. Đổi sprite thành chiều ngang tại chân và chiều cao: base=LocalToWorld(localX,footY), h=max(0,(localY−footY)×scaleY+HeightOffset). Áp flip và góc HitShake trước chiếu để bóng cây nghiêng cùng thân.
4. Nắng: base+awayFromSun×h×length. Day thay hướng và ngắn hơn giữa ngày; Dusk dài dần và fade; Night tắt nắng đến cửa sổ bình minh. Tất cả lấy CurrentPhase/CurrentPhaseProgress của clock đang có, không thêm timer.
5. Đèn: tia(Lxy,H) qua(base,h) cắt đất tại Lxy+(base−Lxy)×H/(H−h). Chặn h≤0,85H, vươn≤MaximumLength, bỏ nguồn ngoài radius và giảm alpha theo khoảng cách. Chỉ xét tối đa2đèn phù hợp/caster.
6. Gom theo texture. Nắng dùng quad4vertex, đèn dùng8hàng/18vertex để xấp xỉ phối cảnh; màu/strength và lamp data theo vertex. Mỗi texture có một mesh renderer order20, dưới body25; Z−0,8 và ZTestLEqual giữ bóng dưới body native đã ghi depth. Body instancing cũ không bị thay shader.
7. Fragment lấy alpha texture cho hình silhouette, rồi clip theo mask grass/world bounds và fog Visible từng pixel. Không vẽ lên nước/ngoài map hoặc vùng chưa thấy dù source nằm sát biên vision. Mask đất lấy từ map đã gen; nếu sau này thay địa hình runtime cần cập nhật mask.

Bộ đệm list/mesh dùng lại; không clone material mỗi frame. Batches không còn nguồn bị ẩn, cache theo texture tồn tại tới unload để dùng lại khi đổi animation/pool. Dừng game bằng pause giữ clock, sprite/hit và vị trí bóng; controller vẫn được phép cập nhật camera/fog khi paused.

## Cách chạy và tái kiểm

Play MainMenu → New Game → nhập seed → Enter Game. Quan sát bóng cạnh cây, chân quân, nhà; cho worker chặt cây để thấy flash/nghiêng và bóng cùng thay đổi. Theo dõi Day/Dusk/Night hoặc dùng harness ở Play. Chỉnh config asset trong Play để xem live; giá trị asset được lưu cho trận sau. Để fog bật mặc định.

[Harness](../../../Tools/ValidateGameplayShadows.cs), class ValidateGameplayShadows.Run: tạo1Skull qua bridge làm fixture native, đóng băng simulation, điều khiển clock bằng API restore, so ảnh bật/tắt bóng, kiểm black fog/ground masks và dữ liệu map. Fixture chỉ trong phiên Play và mất khi Exit Play; không ghi checkpoint. Nếu seed không có cây trong vision, bỏ riêng hit/tilt check cho seed đó để không ép lộ fog; các seed khác đã kiểm route này. Đây là integration test tự động, không phải đã chơi đủ chuỗi build/load bằng input.

## Kết quả30/11/2026

[Log integration](Evidence/gameplay-silhouettes.txt). Cấu hình cuối NoonLength0,75:

| Seed | Mono/native trong phép kiểm | Bóng Day | Bóng Torch Night | Pixel Day/Night tối hơn (960×540) |
|---|---:|---:|---:|---:|
|1|8/1|9|5|1716/725|
|0|6/1|7|5|1188/726|
|1543|8/1|9|5|1969/720|

Cả3: source ECS có frame, contacts Mono/native=0, Dusk dài/fade, Night sun=0, nguồn đèn thật1. Black fog=0 và black ground=0 pixel bóng. Terrain/resource placements khớp Core generation, NavigationVersion và transform resource giữ nguyên. Hit flash + HitShake export đạt ở1/1543; seed0 không có cây trong vision nên skip riêng kiểm hit. Log giữ cả vòng hiệu chỉnh sơ bộ để phân biệt số đo theo cấu hình.

Config Enabled=false: batches0 và contacts vẫn0. [RTS.DOTS EditMode regression](Evidence/dots-regression.txt):83/83Passed,0Failed/Skipped,3,0711787giây. Không diễn giải thời lượng TestRunner thành FPS.

Ảnh Unity MCP: [Day có fog](../../../Screenshots/Gameplay-Silhouette-Day.png), [Night có fog](../../../Screenshots/Gameplay-Silhouette-Night.png), [góc tổng thể đã hiệu chỉnh](../../../Screenshots/Gameplay-Silhouette-Final.png), [cận bóng tán cây](../../../Screenshots/Gameplay-Silhouette-Tree-Close.png). Hai ảnh tổng thể/cận tắt fog tạm để xem hình; chỉ là debug view trong Play. Exit Play dọn fixture/debug state; scene và seed asset không lưu fog-off.

## Hiệu năng đã đo và giới hạn

Đo riêng RefreshPresentation trong Editor paused, seed1,8Mono+1native,7texture batches, sau5warmup,40samples bằng Stopwatch.GetTimestamp. Median0,0829ms, p950,1028ms; GetAllocatedBytesForCurrentThread delta0B cho40lượt. Loại khỏi phép đo: xuất frame native, world-depth scan, Light2D update, renderingGPU và phần còn lại của frame. Không coi đây là benchmark trận, Player hoặc khả năng1024caster. Muốn nghiệm thu tải lớn: Profiler/FrameDebugger cùng camera, số đèn, wave và config cố định, đo cả GPU và GC trong Player.

Chưa Player/full regression SaveLoad hoặc đo FPS/GPU ở crowd lớn. Bóng chỉ in lên đất, không tạo self-shadow3D trên mặt nhà; vùng chồng bóng có thể đậm thêm. Điểm đèn/caster có budget và clip camera. Chưa hỗ trợ sprite atlas tight/rotated ở đường Mono. Native spinning/rotate-with-velocity ngoài projectile chưa có kiểm hình riêng; các native kiểm bằng Skull dùng frame hướng trái/phải. Không claim pixel-perfect mọi loại art. Bush nhỏ và projectile chưa nhận bóng này. Không thay đổi vật lý vì hiệu ứng.

## Nguồn đối chiếu

Ảnh Crown Siege người dùng gửi làm yêu cầu hình ảnh; công thức và implementation nội bộ: GameplaySilhouetteShadows.cs, GameplayShadowSettings.cs, GameplaySilhouetteShadow.shader, SpriteShadowFrame.cs, SwarmInstancedRenderer.cs, WorldDepthPresentation.cs, StructureNightLighting.cs, GameSceneCompositionRoot.cs và ProceduralMapEditorTools.cs. Xem [L1](ProjectedSilhouette.md) cho phép chiếu thử trước khi tích hợp và [DOTS Architecture](../DOTS/Architecture.md) cho ranh giới runtime/integration.
