# Chỉnh giao diện và phản hồi gameplay trong Editor

| Hạng mục | Trước | Sau |
| --- | --- | --- |
| Settings và độ sáng nút | Web ẩn Video và chừa một ô trống. Nút menu và nút lệnh có nhiều lớp sáng. | Video hiện đủ bốn tab. Trên Web dùng nút fullscreen và kích thước viewport của trình duyệt. Menu bỏ viền bloom và giảm cường độ màu, nút lệnh giữ khoảng 48% độ sáng glow cũ. |
| Mép nước | Foam động nằm dưới ô cỏ ven bờ. Khi khung trong suốt, nền chưa có nước ở ô đó. | Water Tilemap lót cả các ô có foam. Loại địa hình gốc vẫn do MapData và WalkableTilemap quyết định. Minimap ưu tiên cỏ tại ô có hai lớp. |
| Sương mù | Tilemap dùng biên cong, sprite bị cắt hoặc làm mờ theo texture point từng ô. | FogCoverage.hlsl dùng chung phép uốn và ngưỡng mềm. FootDepth dùng kênh explored cho cây, công trình và kênh visible cho quân. SwarmSprite dùng cùng mask visible. |
| Town Hall | Worker có thể biến mất khi mới cách chân nhà một đoạn. Đỏ dùng tint chung; chưa có thanh máu riêng. | Chọn điểm tiếp cận từ đường BFS, tinh chỉnh tối đa 0,35 đơn vị về phía chân nhà nếu lưới cho phép. Sau khi đã vào trạng thái trú ở ECS, view đi thêm một nhịp 0,20 giây rồi ẩn. Town Hall nảy thêm tối đa 2,5% trong 0,24 giây. Flash đỏ 0,18 giây và thanh máu có khung, đầu chốt, phần sáng và màu theo HP. |
| Viền camera minimap | Một sprite bị co nhỏ và có thể cắt mất cạnh ở mép. | Bốn cạnh UI độc lập, 1,6 đơn vị Canvas, có kích thước tối thiểu và giới hạn bên trong minimap. |
| SFX tập kích và vị trí | Kèn dùng chung pool. World SFX chỉ kiểm tra vị trí khi bắt đầu. | RaidHorn dùng AudioSource ưu tiên cho tập kích và đội tiên phong. World SFX lưu vị trí, cập nhật pan theo camera và dừng khi ra ngoài khung hoặc tạm dừng. |
| Đòn của quái | Một số loại dùng đồng hồ riêng cho windup và có thể vào pose khi vẫn cooldown. | Toàn bộ Swarm dùng StateTimer làm mốc windup khi đang đánh. Chỉ vào pose mới khi đến lượt đánh. Turtle lấy contact từ hằng số dùng cho visual. |

## Tích hợp và giới hạn

GameFlowMenu.Settings, MenuPlate và SharedCommandButton quản lý độ sáng UI độc lập với grading của cảnh. ProceduralMapAuthoring áp lớp nước cùng batch SetTilesBlock. FogOfWarManager vẫn giữ trạng thái khám phá theo ô cho input và checkpoint. Texture màu do FogOfWarManager sở hữu, WorldDepthPresentation và SwarmInstancedRenderer lấy mẫu để render. Contact shadow, hiệu ứng phụ và minimap vẫn dùng dữ liệu của module tương ứng.

GameplayLogisticsCommands cung cấp điểm tiếp cận. GameplaySimulationSystem và GameplayEconomyJob giữ Shelter, ReturningToShelter và Targetable trong ECS. WorkerUnit chỉ điều khiển nhịp cuối của hình ảnh; TownHall đọc HP từ Unit snapshot. Các trường save hiện có được giữ lại, gồm destination của worker đang trở về ở checkpoint cũ. Town Hall bị phá hoặc dân chết vẫn dùng đường xử lý hiện có. Kèn dùng clip RaidHorn có sẵn, có nguồn trong manifest Audio. Không thêm bản thu mới.

## Chạy và đối chiếu

Mở ProceduralGame qua Unity Editor. Trong Settings, thử đủ bốn tab. Di camera và đổi zoom sát mép minimap. Cho dân mở sương dọc bờ nước và cây, quan sát vài chu kỳ foam. Gọi dân từ bốn phía, quan sát nhịp vào nhà và cú nảy, cho Town Hall chịu một hit và đối chiếu flash với thanh máu. Kéo camera khỏi tiếng thu hoạch đang phát, sau đó thử kèn tập kích như một cảnh báo toàn trận. Kiểm đòn Skull, Gnoll, Shaman, thủ lĩnh và các quái thường ở tốc độ chậm bằng StateTimer, HP và frame render. Fullscreen Web cần xác nhận trong một lượt build Web sau.

Đo mới nếu cần bằng Profiler trên cùng seed và camera. Lớp nước thêm một tile ở các ô bờ. Shader sprite dùng lại texture fog hiện có cho coverage mềm. Đường vào nhà dùng BFS có sẵn và tối đa năm phép kiểm tra thêm ở một lệnh recall. Chưa có số đo frame time A/B.

## Kết quả xác nhận trong Editor

Bộ RTS.DOTS.Tests ở EditMode đạt 240/240, gồm các bài đối chiếu nhịp animation và sát thương của Skull và các thủ lĩnh. Trong Play Mode của ProceduralGame, bốn dân được gọi về từ bốn hướng đều vào trú, và Town Hall có phát cú nảy nhẹ. Bài kiểm tra trong scene cũng xác nhận bốn tab Settings, bốn cạnh camera minimap, 2.004 ô bờ có nước lót mà vẫn được phân loại là đất, sprite dùng đúng texture fog bilinear của tilemap, flash đỏ và thanh máu cập nhật khi Town Hall mất 100 HP, RaidHorn chạy trên nguồn riêng và World SFX dừng khi camera rời vị trí. Kiểm tra ảnh Game View xác nhận thanh máu và bốn cạnh minimap xuất hiện trong khung hình.

Nguồn đối chiếu là [kiến trúc DOTS](../DOTS/Architecture.md), [DOTS Gameplay](../DOTSGameplay/Architecture.md), [bản đồ thủ tục](../ProceduralGeneration/Architecture.md) và [checklist âm thanh](../AudioChecklist.md).

## Khựng hình và dân tìm việc sau khi tài nguyên cạn

Khi một nút cạn và dân đã nộp hết hàng còn lại, bridge nhận sự kiện ResourceExhausted. Trước đây RedistributeWorker gọi A* đồng bộ tối đa tám lần cho mỗi nút thay thế. Khi một điểm đứng nằm trên ô bị chặn hoặc ở phần lưới tách rời, A* có thể duyệt cả vùng liên thông rồi mới trả đường dở dang. Trong lúc đó cả mô phỏng và hình ảnh chờ trên main thread.

RedistributeWorker lọc theo loại tài nguyên, sức chứa, vùng đã khám phá và bán kính 8 đơn vị quanh nút cạn như trước. GameplaySimulationSystem.MeasureWorkerRoutes duyệt BFS một lượt trên lưới bốn hướng với bán kính thân dân và giới hạn 32 đơn vị. Bridge chấm điểm tám điểm đứng quanh mỗi nút dựa trên số bước lưới và đoạn tiếp cận cuối. Các điểm và đoạn bị chặn hoặc đi vào vùng cách tâm trại địch dưới 8 đơn vị bị loại. BFS tái sử dụng mảng khoảng cách và hàng đợi của nhóm lệnh hậu cần. Nếu không có nguồn hợp lệ, dân vẫn về gần Town Hall và chờ lệnh. Cơ chế không yêu cầu thay đổi dữ liệu checkpoint.

Kiểm thử trên ProceduralGame trong Editor:

- Đo riêng lời gọi RedistributeWorker tại cùng tám vị trí, với fog tắt trong fixture để có ứng viên. Trước sửa mất 55–4.002 ms mỗi lượt. Sau sửa mất 1,98–11,70 ms. Đây là thời gian của thao tác tìm việc trên main thread, chưa phải số đo FPS của bản Web.
- Chạy thử 44 dân trên các cây khác nhau. Sau khoảng 11 giây, lấy hai mẫu vị trí cách nhau 3,5 giây. Không ghi nhận dân đang di chuyển hoặc ở pose Idle, vẫn có việc và đứng nguyên giữa hai mẫu.
- Trong trận mới, đặt sáu cây còn một đơn vị gỗ. Cả sáu dân nộp hàng và nhận cây thay thế qua sự kiện ResourceExhausted thật. Marker RTS.Worker.ResourceReassignment đạt tối đa 4,78 ms trong phép thử này. Marker RTS.RefreshNavigation riêng vẫn đạt tới 16,89 ms khi collider thay đổi.
- RTS.DOTS.Tests đạt 241/241. Bài kiểm thử mới đối chiếu đích gần, ô bị chặn, đường vòng vượt ngân sách và dải cấm nằm giữa dân với tài nguyên.

Mã liên quan ở GameplayGameBridge.cs, GameplayLogisticsCommands.cs và GameplaySimulationTests.cs trong module DOTS. Nguồn đối chiếu là [kiến trúc hậu cần ECS](../DOTSGameplay/Architecture.md) và [hướng dẫn DOTS](../DOTS/DevelopmentGuide.md).

## Cây trong cụm dày có thể làm dân đứng yên

Lượt bot seed 1 ghi nhận dân nhận lệnh chặt nhưng đứng Idle hơn 10 giây quanh các cây gần (-10,48, -12,35). Trước bản sửa, Economy chọn một phía dựa trên việc thân dân có lọt ở chính vị trí đó. Nếu ô đại diện ở lưới không nối tới điểm vung rìu, A* có thể trả về đường dở dang và dân lặp lại cùng đích.

GameplayPathJob thử hai phía của thân cây từ các ô A* đã tới được và kiểm đoạn cuối trên lưới với bán kính worker. Điểm đứng dùng cùng độ cao thân cây với frame vung rìu. Khi lưới chưa cho đường tới, dân thử lại một lần sau 0,35 giây để chờ cập nhật collider. Nếu vẫn không có chỗ đứng, dân nộp hàng còn mang rồi nhả claim và tìm nguồn khác. Bridge dùng cùng các điểm vung rìu để sàng lọc cây thay thế. Khi hết lựa chọn hợp lệ, dân về gần Town Hall.

Test WorkerWalksAroundBlockedGroveToAnAxeContact dựng vùng bị chặn phía gần, xác nhận dân vòng tới bên kia rồi nhận gỗ ở frame tiếp xúc. RTS.DOTS.Tests đạt 242/242. Kiểm tốc độ bằng RTS.DOTS.Tick khi nhiều dân cùng gặp cụm cây, giữ seed và số worker như nhau. Bản sửa không có phép đo A/B riêng cho marker này.

Mã liên quan là GameplayActorJobs.cs, GameplayEconomyJob.cs, GameplaySimulationSystem.cs và GameplayGameBridge.cs trong DOTS. Đối chiếu [kiến trúc hậu cần ECS](../DOTSGameplay/Architecture.md).
