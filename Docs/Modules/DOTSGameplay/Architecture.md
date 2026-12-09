# Kiến trúc ECS cho toàn bộ thực thể gameplay

## Lancer đâm theo mũi giáo

Lancer ước lượng đầu quái ở 0,28 đơn vị trên tâm collider và dự báo vị trí từ độ dịch chuyển ở tick trước. Dự báo tối đa 1,25 đơn vị, với thời gian tới frame hit và thêm thời gian dash khi cần lùi. Ba góc đâm, mỗi góc có năm vị trí mũi giáo lệch dọc hoặc ngang, tạo tối đa 15 điểm đứng để so sánh. Lancer ưu tiên điểm đứng hợp lệ có thể đánh trúng nhiều quái nhất, có tính cả mục tiêu chính. Khi số quái bằng nhau, Lancer ưu tiên quãng di chuyển ngắn, góc và điểm ngắm gần phương hiện tại. Dash lùi thẳng hoặc chéo giữ một pose, tối đa 0,18 giây ở tốc độ 20 đơn vị/giây. Đường vòng dùng pathfinding.

Một đòn dài 0,24 giây, trong đó 0,08 giây đầu là pose Defence. Ở 0,14 giây, ECS dùng vị trí thực trong spatial hash để xác nhận vùng mũi giáo. Nếu vùng trống, ECS hủy đòn trước pose giáo vươn hết và cho Lancer căn lại ngay. Vùng hit là oval xoay theo hướng đâm, kích thước 1,65 × 1,02 đơn vị, có tính bán kính thân quái. Mỗi quái trong vùng nhận một hit với damage prefab và bị đẩy theo hướng giáo tối đa 1,35 đơn vị trên lưới đi được.

Prefab Lancer tham chiếu `slash_effect.png` ở thư mục Particle FX. Frame xác nhận hit hiển thị giáo vươn hết và slash với cùng tâm, góc và kích thước oval của ECS. Slash mờ dần trong phần còn lại của đòn, được tái sử dụng và ẩn ngoài vùng nhìn. Save lưu cờ Lancer, thời gian đâm hoặc dash còn lại và điểm đến đang dùng. Khi nạp save, thời gian đâm được giới hạn theo nhịp mới.

Thử trong CombatTest bằng cách đặt một quái sát Lancer và một cụm quái tại đầu giáo. Quan sát Lancer lùi lấy tầm, hiệu ứng lên tới kích thước lớn nhất cùng frame hit, và quái lùi chung hướng. Dùng Unity Profiler với cùng số Lancer và quái để đo chi phí truy vấn và render. Nguồn đối chiếu là các clip Lancer, `GameplayActorJobs.cs`, `LancerUnit.cs` và `SwarmSimulationSystem.ApplyDamage`.

Bộ test DOTS kiểm tra lùi chéo khi bị chặn, đâm trúng cụm, chừa khoảng khi quái tiến tới và hủy khi mục tiêu thoát vùng. Chi phí chọn góc phụ thuộc mật độ quái trong các ô lân cận. Cần đo bằng Unity Profiler khi nhiều Lancer đồng thời tìm điểm đâm.

**08/12 — Warrior combo:** Warrior dùng hai nhát Attack1 → Attack2, damage vùng từ spatial hash tại frame chém lớn. [Dữ liệu, thuật toán và kiểm chứng](WarriorCombo.md).

**24/11 — E8 commands/logistics:** [BFS/guard/resumption](../GameExperience/E8-ExpansionCommands.md). GameplaySimulationSystem partial có TryLogisticsRoute read-only radius-aware4neighbour, CanRecallWorker/TryRallyActor. Shelter guard worker/hall/path, duplicateAlreadyReturning; LeaveShelter chỉ actor đãSheltered. Worker adapter giữ Entity task để gửi command resumeECS ởdawn; returning chưađến Hall hủy tại chỗ, không ra cửa giả. Root inject service/HUD, query disposed theo match.89/89+scene/A-BPASS; G3manual mở,chưaPlayerE8.

**24/11 — E7 ledger/report:** [định nghĩa và kiểm chứng](../GameExperience/E7-DawnReports.md). WalletEntity có MatchStatistics tách Granted/Deposited/Spent, death Worker/Soldier/Archer, TownHall damage áp dụng cap overkill và research completions. Deposit được đo ở commit của riêng single-writer Economy phase; grant/command/research debit nằm ngoài bracket này. Nếu Economy job có thêm loại giao dịch phải đổi instrumentation, không dùng delta phase như deposit nữa. UI đọc snapshot match-local, chốt Night→Day, không cộng lại khi mở bảng; result freeze cùng cumulative/formatter. Counter không phụ thuộc queue VFX E6.

**24/11 — E6 feedback:** [report và hợp đồng event](../GameExperience/E6-ActionFeedback.md). GameplayEvent nối thêm Gather/ResearchComplete và vị trí phát; Deposit giữ Amount/ResourceType cũ, thêm vị trí depot. ResearchComplete.RequestId là index catalog, không phải request training. Bridge dequeue một lần rồi chuyển bản sao qua PresentationEvent; consumer read-only root-injected, không lấy queue riêng hoặc suy giao dịch từ animation. Không đổi duration/price/modifier/base profile;84/84 EditMode và kiểm scene PASS.

**Bàn giao17/11:** gameplay adapters/scene UI/fog/camera/input hiện nhận dependency theo [D4](../DependencyInjection/D4-Validation.md). Root/legacy composition là ranh giới discovery; native Runtime vẫn độc lập. [MatchFlow](../MatchFlow/Architecture.md) bổ sung outcome/terminal gates, [S9](../Progression/S9-Acceptance.md) có Player chức năng và số liệu riêng phạm vi. Không suy benchmark Swarm thành chi phí toàn GameplaySimulationSystem.

Điểm vào khi quay lại dự án: [Tech Overview](../../TechnicalOverview.md). Khi sửa hoặc thêm tính năng, xem [DOTS Development Guide](../DOTS/DevelopmentGuide.md) để chọn đúng system, command và lifecycle.

## Mục tiêu và phạm vi

Module mở rộng [DOTS / Swarm](../DOTS/Architecture.md) để dân, lính cận chiến, cung thủ, cừu, nhà chính, nhà huấn luyện, tháp và kho tài nguyên có trạng thái mô phỏng trong ECS. Cây và mỏ cũng có Entity quản lý loại tài nguyên và số chỗ khai thác. Quái và đạn tiếp tục dùng hệ thống Swarm hiện có.

Trong scene gameplay có `GameManager`, `TilemapManager` và `SwarmGameBridge`, ECS là nguồn dữ liệu của vị trí, máu, mục tiêu chiến đấu, cooldown, công việc, hàng đang mang, tiền trong kho, tiến độ xây và hàng đợi huấn luyện. Các lớp `Unit`, `WorkerUnit`, `StructureUnit` còn tồn tại để giữ prefab, giao diện chọn quân, Animator, SpriteRenderer, fog và các API gọi từ UI. Chúng đóng vai trò authoring/presentation/command adapter; vòng `UpdateBehaviour`, `AIPawn.Update` và timer công trình cũ không điều khiển những thực thể đã bind Entity.

Đây là mô phỏng ECS với presentation hybrid. Dân, quân người chơi, cừu và công trình vẫn có GameObject hiển thị tương ứng. Quái và đạn dùng renderer instancing của Swarm. Không đồng nhất việc chuyển logic sang ECS với việc loại bỏ mọi MonoBehaviour khỏi dự án.

## Dữ liệu

Code runtime nằm trong `Assets/Game/DOTS/Runtime`, assembly `RTS.DOTS`, không tham chiếu lớp gameplay thuộc `Assembly-CSharp`.

| Dữ liệu | Chủ sở hữu và nội dung |
|---|---|
| `CombatBody` | Vị trí hiện tại/trước đó, collider blob Unity Physics, faction, máu, khả năng nhận sát thương |
| `GameplayActor` | Vai trò, state/task, mục tiêu Entity, destination, di chuyển, stance, cooldown/windup, thông số đạn, chu kỳ ăn cỏ và chạy trốn |
| `GameplayWaypoint` | DynamicBuffer đường đi của từng actor |
| `GameplayWorker` | Node/depot/structure/shelter, giai đoạn công việc, loại và lượng hàng, timer khai thác |
| `GatheringProfileData` | DynamicBuffer cấu hình khai thác theo loại; sao chép từ `WorkerUnitDefinition` |
| `GameplayResource` | Loại tài nguyên, vị trí, bán kính tương tác, capacity/claims, yêu cầu giết trước khi lấy thịt |
| `GameplayDepot` | Bitmask loại có thể nhận và cờ TownHall |
| `GameplayConstruction` | Builder Entity, thời lượng, elapsed, stage và ID liên kết UI |
| `GameplayProducer` / `TrainingRequest` | Thời gian huấn luyện hiện tại và DynamicBuffer FIFO yêu cầu |
| `PlayerWallet` | Singleton số gỗ, vàng và thịt; `GameManager` chỉ đọc/chuyển lệnh và cập nhật HUD |
| `GameplayEvent` | Sự kiện nộp hàng, hoàn tất huấn luyện/xây, đổi sprite giữa kỳ và hiệu ứng đánh tài nguyên |

Các enum `GameplayState`/`GameplayTask` có giá trị tương ứng enum presentation để chuyển đổi tại bridge. Runtime không chứa tham chiếu `Unit`, `GameObject`, `Animator`, `ScriptableObject` hoặc chuỗi UI trong component. Cấu hình prefab được đọc trên main thread và sao chép sang struct unmanaged.

## Luồng một tick

`GameplaySimulationSystem` thuộc `FixedStepSimulationSystemGroup`, chạy trước `SwarmSimulationSystem`.

```mermaid
flowchart TD
    Commands[Input / ActionSO / các API Unit] --> Bridge[SwarmGameBridge: chuyển lệnh sang Entity]
    Bridge --> Economy[GameplayEconomyJob: công việc, claims, kho, xây, huấn luyện]
    Economy --> Spatial[BuildSwarmSpatialJob: snapshot CombatBody]
    Spatial --> Actors[GameplayActorJob: AI quân/cừu, combat, di chuyển]
    Actors --> Path[GameplayPathJob: A* cho yêu cầu mới, giới hạn mỗi tick]
    Path --> Combat[SwarmSimulationSystem: quái, đạn, va chạm, tổng hợp damage]
    Combat --> Views[Bridge đọc snapshot và event, cập nhật hình ảnh/UI]
```

Các stage có điểm `Complete()` rõ ràng để chuyển quyền truy cập dữ liệu. Hệ thống dùng Burst và Job System nhưng không tuyên bố mọi stage chạy đồng thời. AI/movement và spatial snapshot chạy jobs song song; kinh tế và path request dùng job một writer. Presentation không được cập nhật Unity objects từ worker thread.

## Thuật toán và quy tắc gameplay

### Điều hướng

Khi dân, quân, cừu và quái di chuyển, sprite lấy hướng theo waypoint hoặc flow field trước khi cộng lực tránh nhau. Lực tránh nhau được giới hạn và giảm khi gần waypoint để unit tiến về điểm cần tới. Nếu bước né của quân không rút ngắn khoảng cách tới waypoint, hệ thống thử bước thẳng đã qua kiểm tra lưới. Animation chạy dựa trên tốc độ di chuyển thực. Sprite giữ hướng khi đứng kẹt, sát waypoint hoặc đi gần thẳng đứng và chỉ lật sau 0,075 giây duy trì hướng ngang mới. Hướng đánh được cập nhật riêng khi vào đòn.

Quái dùng flow field chung như module Swarm. Quân người chơi, dân và cừu cần destination riêng nên dùng A* bốn hướng với Manhattan heuristic và binary min-heap. `GameplayPathJob` dùng chung vùng nhớ scratch được cấp phát khi cấu hình grid; mặc định xử lý tối đa 16 yêu cầu/tick. Con trỏ luân phiên giới hạn việc một nhóm actor chiếm toàn bộ ngân sách. Đường lưu trong `DynamicBuffer<GameplayWaypoint>`; không tính lại toàn bản đồ trên từng frame cho từng actor.

Nếu đích nằm trong công trình/tài nguyên bị chặn, job tìm ô tiếp cận gần đích trong vùng giới hạn. Khi không tới được đích, đường dẫn có thể kết thúc ở ô đã duyệt gần nhất. Movement kiểm tra bán kính trên grid, trượt theo trục khi gặp vật cản và dùng spatial hash để tạo lực separation mềm. Đây không phải bảo đảm không chồng lấn tuyệt đối trong đám đông cực dày. Khi grid thay đổi, actor đang di chuyển được yêu cầu tính lại đường.

### Chiến đấu và vật lý

Khi quân ta mất máu, sprite lóe đỏ trong 0,2 giây theo thời gian game. Nếu nguồn sát thương là quái, Worker và lính còn sống bị đẩy lùi tối đa 0,2 đơn vị trong 0,12 giây. Hướng đẩy lấy theo đạn, tâm nổ hoặc vị trí quái đánh cận chiến. Kiểm tra lưới đi được giới hạn điểm lùi cạnh vật cản. Lệnh đang thực hiện tiếp tục sau nhịp lùi. Công trình vẫn lóe khi mất máu và giữ vị trí.

Khi wave sinh quái, `SwarmGameBridge` đọc thông số từ prefab. Skull áp sát còn Gnoll gây áp lực bằng đạn xương.

| Quái | HP | Sát thương mỗi hit | Chu kỳ (giây) | Tốc độ chạy | Tầm đánh | Bán kính phát hiện |
|---|---:|---:|---:|---:|---:|---:|
| Skull | 110 | 10 | 1,5 | 2,1 | 0,5 | 3 |
| Gnoll | 300 | 7 | 1,2 | 2,4 | 4,5 | 5 |

Gnoll thả xương ở frame 6 của clip ném, tại 0,5 giây. ECS dùng cùng đồng hồ cho pose và thời điểm sinh đạn. Xương bay thẳng với tốc độ 12,5 đơn vị/giây.

Trước khi giảm chu kỳ bắn của Gnoll từ 2 xuống 1,2 giây, ba lượt mô phỏng ProceduralGame với wave seed 8001 đều qua 5 đêm và sinh 76 quái mỗi lượt. Seed bản đồ 1 còn 850 HP TownHall khi ưu tiên quân và 474 HP khi ưu tiên kinh tế. Seed 1543 ưu tiên quân còn 323 HP. Với chỉ số trước đó, cùng ba lượt lần lượt còn 652 HP, thua ở đêm 4 và còn 824 HP. Đối chiếu dùng cùng chính sách cho từng cặp lượt và chưa bao phủ các wave seed khác.

Chỉ số cơ bản của quân huấn luyện lấy từ prefab. Chu kỳ tính bằng giây giữa hai lần bắt đầu đòn, trước nâng cấp.

| Quân | HP | Sát thương mỗi hit | Chu kỳ | Tầm đánh | Bán kính phát hiện |
|---|---:|---:|---:|---|---:|
| Worker | 20 | 4 | 1,5 | 0,4 | 3 |
| Warrior | 320 | 10 × 2 nhát | 1,5 | 1 | 5 |
| Lancer | 180 | 20 | 1,5 | theo mũi giáo, ngang khoảng 2,3 | 6 |
| Archer | 60 | 16 | 0,8 | 8 | 10 |
| Monk | 100 | 32 mỗi quái trong vùng nổ | 2,4 | 6,5 | 8,5 |

Worker đánh theo lệnh và tiếp cận công trình trong khoảng 0,75 để xây. Với Lancer, điểm trúng thực tế lấy theo hướng và khung hình của mũi giáo.

Lancer đẩy quái 1,35 đơn vị. Archer và Monk tự lùi tối đa 0,96 đơn vị trong 0,12 giây khi mép collider quái cách tối đa 0,35 đơn vị. Nhịp lùi cần chỗ trống, diễn ra giữa các đòn và hồi sau 4 giây. Unit nhận sát thương bình thường trong lúc lùi. Lệnh di chuyển của người chơi ưu tiên hơn nhịp lùi tự động. Save giữ thời gian lùi và hồi chiêu còn lại.

Lính và cung thủ tìm mục tiêu faction quái từ spatial hash; không tự tìm cừu. Tháp đứng yên. Stance Defensive cho phép đánh mục tiêu trong tầm nhưng không đuổi theo. Lệnh di chuyển của người chơi hủy mục tiêu/công việc và tạm ngăn tự tìm địch cho tới khi hoàn tất đường đi.

Cooldown, windup và thời điểm phát damage/đạn nằm trong ECS. Animator nhận `AttackSequence` để phát hoạt ảnh; Animation Event cũ không tạo thêm đạn cho actor đã bind ECS. Worker chỉ đánh mục tiêu được giao, ví dụ cừu đang săn.

Tất cả sát thương đi qua `SwarmSimulationSystem.QueueDamage` và bộ tổng hợp damage chung. Với `GameplayActor`, hệ thống cập nhật `CombatBody.Health`, nguồn đánh và sequence. Bridge đọc số máu cuối cùng để phát death và popup; cừu bị worker đánh nhận flash trắng từ Animation Event của worker. Flash màu theo snapshot máu được bỏ qua trong 0,5 giây sau flash trắng để tránh nháy thêm lần muộn; ngoài khoảng đó vẫn hoạt động. Không gửi damage trở lại `TakeDamage`, tránh trừ máu hai lần. Collider blob Unity Physics thực hiện truy vấn khoảng cách/swept collision trong Burst. Module không dùng toàn bộ rigidbody solver, không có ragdoll/impulse/gravity. Collider2D còn lại phục vụ chọn đối tượng, placement và capture bản đồ, không phải nguồn tính sát thương đạn.

### Khai thác và tài nguyên

Một writer quản lý `Claims`, lượng hàng và ví, tránh mất cập nhật khi nhiều dân nộp cùng tick. Claim bị giới hạn theo capacity. Hủy lệnh, chết hoặc xóa worker giải phóng claim và builder assignment. Node bị xóa khi tái sinh tài nguyên sẽ bị worker phát hiện qua Entity handle; không đọc component trên Entity cũ.

Worker tiến đến node, chờ giết cừu nếu cần, khai thác theo profile, tìm kho phù hợp, di chuyển tới kho, nộp vào `PlayerWallet`, rồi quay lại node còn tồn tại. Khi đổi sang loại tài nguyên khác mà đang mang hàng, worker nộp hàng cũ trước; không đổi nhãn hàng đã mang. Cây/mỏ giữ hành vi nguồn vô hạn của game gốc; thịt có thể tiếp tục lấy từ xác cừu, chưa có cơ chế cạn kiệt mới.

Claim của cây/mỏ được bridge phản chiếu sang collider vật cản và làm bẩn navigation grid. `TriggerGatherHit` trong clip chặt/đào/dùng dao gọi bridge tìm node đang được worker khai thác và phát `SpriteHitFlash` ngay tại khung va chạm. Timer ECS vẫn quyết định lượng hàng; Animation Event chỉ điều khiển hình ảnh. Event `ResourceHit` theo timer đã bỏ để không có flash muộn hoặc trùng. Clip có thể vung nhiều lần trước một tick khai thác nên số flash không biểu thị số tài nguyên nhận được.

### Xây dựng, huấn luyện và trú nhà

Công trình giữ elapsed trong `GameplayConstruction`. Chỉ tăng tiến độ khi builder hợp lệ đang ở state Building và còn được giao đúng công trình. Thiếu builder thì dừng; worker khác có thể nhận lại. Sự kiện giữa kỳ/hoàn tất đổi sprite và cập nhật action queue. Sản xuất và tấn công của tháp chờ xây xong.

Huấn luyện dùng FIFO `TrainingRequest`; mỗi completion phát một event. Bridge tạo prefab hiển thị và đăng ký Entity ngay, sau đó ra lệnh đi khỏi cửa nhà. Worker, Warrior, Lancer, Archer và Monk đi qua cùng luồng này.

Nghiên cứu `military_archery` cho phép xây Archery Range. Khi công trình xây xong, thanh lệnh hiện Archer và Monk. Monk dùng giá mặc định 45 vàng, 35 thịt và 8 giây huấn luyện. Monk có `GameplayKind.Monk` và định danh `monk` trong save catalog. Xem [nhịp hồi máu và đạn phép tím](MonkSpell.md) để đối chiếu cách chọn mục tiêu, animation và lưu trạng thái.

Đã kiểm trong Unity Editor tại `ProceduralGame`: nghiên cứu mở khóa công trình, hai nút hiện sau khi xây xong, Archer và Monk sinh lần lượt theo FIFO và trừ đúng tài nguyên. Monk di chuyển qua DOTS và phát Run. Kiểm riêng Animator xác nhận Heal và hiệu ứng cùng frame, hiệu ứng biến mất khi về Idle hoặc bị Dead ngắt. Chưa thử lưu rồi tải lại hoặc bản Player.

Trong `ProceduralGame`, các nút Warrior (`E`) và Lancer (`R`) xuất hiện trên thanh lệnh khi người chơi có Barrack đã xây xong. Hai action dùng chung hàng đợi Barrack và chỉ trừ tài nguyên khi enqueue thành công. Lancer dùng giá mặc định 30 vàng, 35 thịt và 8 giây huấn luyện. Save catalog ánh xạ `lancer` cùng action huấn luyện để lưu thực thể và yêu cầu đang đợi. Lancer là `GameplayKind.Soldier`: ECS quyết định hướng ngắm, windup và sát thương. `LancerUnit` dùng hướng từ snapshot để phát chuỗi Defence → Attack tương ứng; các clip không phát thêm damage event.

Đã kiểm trong Unity Editor Play Mode tại `ProceduralGame`: hai nút ẩn trong lúc xây và hiện khi hoàn tất, hai lượt mua trừ tổng 40 vàng và 60 thịt, Warrior và Lancer sinh theo thứ tự FIFO. Lancer được bind ECS và gây đúng một đòn 10 sát thương cho mỗi mục tiêu thử ở năm hướng, gồm một hướng chéo trái dùng lật sprite. Phép thử xác nhận ánh xạ action và prefab trong save catalog. Chưa chạy vòng lưu rồi tải lại hoặc bản Player cho thay đổi này.

Khi đêm tới, API `ReturnToTownHall` chuyển worker sang ReturningToShelter. Khi đến nơi, Entity vẫn tồn tại nhưng `Targetable=0`; bridge ẩn sprite/collider. `LeaveTownHallAtDaybreak` phục hồi targetable, đặt vị trí ở cửa và gửi lệnh đi ra. Cừu dùng timer ăn cỏ và hướng chạy trốn trong ECS; cừu chết giữ Entity tài nguyên cho công việc lấy thịt.

## Tích hợp và đường sinh thực thể

- `SwarmGameBridge` tự cài vào scene có `GameManager`, cấu hình hai simulation system từ cùng Tilemap.
- `GameplayGameBridge.cs` là phần partial của bridge, giữ registry presentation, body offset, request ID và binding UI.
- `Unit.Start` đăng ký cả thực thể đặt sẵn và thực thể sinh sau đó; `AIPawn` được tắt khi bind. `Unit`/resource `OnDestroy` dọn Entity và claims.
- `EnemyWaveManager` đã gọi `SpawnEnemy` ECS. Ngoài ra một `EnemyUnit` được `Instantiate` trực tiếp trong scene gameplay cũng được chuyển thành Entity tại lifecycle đăng ký, rồi trả GameObject nguồn về pool hoặc hủy view tạm. Nếu vị trí authoring sát vật cản không đủ chỗ cho bán kính quái, bridge tìm vị trí hợp lệ gần nhất trong vùng giới hạn trước khi spawn. Nếu không tìm được, hệ thống báo lỗi và không để lại AI legacy chạy song song.
- `ProductionBuilding`, `BuildingProcess` và `ResourceSpawner` gọi `SpawnGameplay`; prefab gốc được giữ làm authoring/presentation.
- Input, UI, camera, fog, lịch ngày/đêm và lịch wave vẫn là lớp điều phối MonoBehaviour. Việc giữ các lớp này không tạo một bản sao logic actor độc lập.
- Scene mô phỏng Swarm độc lập không cấu hình gameplay system nên không chạy stage kinh tế/path của RTS.

## Giới hạn và hướng phát triển

Rendering hybrid của quân người chơi/cừu/công trình còn chi phí Animator, SpriteRenderer, collider và GameObject. Kết quả 5.000/10.000 quái trong bằng chứng Swarm trước đây không phải kết quả đo 5.000/10.000 worker hoặc toàn bộ nền kinh tế. Cần benchmark riêng trước khi viết thành kết quả khóa luận.

A* giới hạn request tạo độ trễ nhận đường khi có nhiều lệnh đồng thời. Grid được chụp từ Unity và cập nhật có nhịp, nên có thể có khoảng chờ ngắn khi vật cản thay đổi. Event spawn cần main thread tạo presentation. Chưa có networking, save/load Entity, baking/SubScene cho toàn bộ prefab hay rendering instancing cho mọi loại quân. Các mở rộng này cần tài liệu và số đo riêng.

## Nguồn tham khảo

- [Unity Entities 1.4: Dynamic buffer components](https://docs.unity3d.com/Packages/com.unity.entities@1.4/manual/components-buffer-introducing.html): lưu waypoint, cấu hình khai thác và FIFO huấn luyện.
- [Unity Entities 1.4: System update order](https://docs.unity3d.com/Packages/com.unity.entities@1.4/manual/systems-update-order.html): FixedStep group và thứ tự gameplay/combat.
- API/source package đã khóa trong `Packages/packages-lock.json`: Entities 1.4.8, Burst 1.8.29, Collections 2.6.8 và Physics 1.4.7.
- [Kiến trúc Swarm và vật lý](../DOTS/Architecture.md) mô tả broadphase, collider cast và renderer dùng chung.
