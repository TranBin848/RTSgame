# Kiến trúc DOTS cho AI quái vật, đạn và mô phỏng Swarm

## Săn cừu ở ô bị chặn

Trong seed 1543, cừu tại (-4,50 / 0,50) xuất hiện trong ô không đi được. Worker tới ô liền kề và đứng Idle ngoài tầm đánh trong khi cừu còn 20 HP. `Assets/Game/DOTS/Runtime/GameplayActorJobs.cs` kiểm tra `SwarmMath.Fits` cho cừu còn sống và dùng `GameplayMath.NearestWalkable` sẵn có khi vị trí bị chặn. Thuật toán tìm tâm ô hợp lệ gần nhất trong phạm vi ±16 ô. Cập nhật CombatBody, xóa waypoint cũ và giữ đích nếu cừu đang chạy. Lệnh săn vẫn theo cùng Entity, cùng tầm đánh và nhịp bỏ chạy.

Tái hiện trong Unity MCP bằng seed 1543, gọi AssignResource cho cừu tại tọa độ trên. Sau sửa cừu rời ô bị chặn, worker hạ nó từ 20 về 0 HP rồi mang 10 thịt trong cửa sổ quan sát. Bài `WorkerCanHuntSheepSpawnedInBlockedTile` kiểm tra cả sát thương và thu thịt. GameplaySimulationTests và SwarmSimulationTests đạt 176/176. Chưa đo CPU riêng. Nếu không có ô hợp lệ trong vùng tìm, vị trí giữ nguyên.

## Kiểm tra tutorial, khai thác và tầm giáo

Các đường dẫn dưới đây tính từ `Assets/Game`. Chạy ProceduralGame qua Unity MCP với tutorial đến Build (5/8), chọn cây, giao việc rồi đổi sang lệnh đi. Mở và đóng Technology tree để kiểm tra chuyển nhạc.

- `Scripts/Managers/EnemyWaveManager.cs` từng để hai LineRenderer với hai điểm mặc định ở gốc thế giới khi TutorialHold ngăn cập nhật. ConfigureRangeRenderer tắt và xóa điểm lúc khởi tạo. DrawCircle vẫn cấp lại điểm khi cần.
- `DOTS/Runtime/GameplayEconomyJob.cs` chọn điểm bên trái hoặc phải gốc cây theo hướng worker tới, thử hai bên ở ba khoảng cách với SwarmMath.Fits. Trước đây có thể đứng thẳng dưới cây dù rìu vung ngang. `GameplaySimulationSystem.IsGatherInRange` giữ điều kiện bán kính và kiểm tra độ lệch dọc tối đa `min(0.26, |dx| + 0.08)` khi bắt đầu chặt lẫn khi nhận animation event. Với GatherOnImpact, AxeContact nâng điểm đứng tối đa 0,55 đơn vị (1,28 lần bán kính dân) để bù chân sprite Tree1 có 22 pixel trống và rìu nằm thấp. Nếu hai bên đều bị chặn, thử nửa độ nâng rồi trở về tâm cũ. Lúc thu gỗ, yêu cầu |dx| từ 0,72 lần bán kính cây và độ lệch dọc so với điểm đã nâng tối đa 0,11. Vị trí lưu của cây không thay đổi. Không áp dụng giới hạn dọc cho vàng hoặc cừu.
- `GameplayActorJobs.cs` xử lý trường hợp ô dưới chân bị chặn lại khi nhả tài nguyên. Trước đây bước đầu có thể bị từ chối liên tục. Worker đang di chuyển ở vị trí không hợp lệ được đưa về tâm ô hợp lệ gần nhất bằng NearestWalkable, xóa đường cũ và tìm lại đường tới đích đang có. Dùng phạm vi tìm hiện hữu ±16 ô. Không bảo đảm tìm được đường nếu bị vây kín.
- `ProceduralGeneration/Integration/ActionFeedbackPresentation.cs` bỏ hình thùng vuông từng vẽ cho worker có hàng. WorkerUnit vẫn đặt CarryType cho animator. Giữ dấu nâng cấp Tower. WorldDepthPresentation giảm riêng _DepthFootY một đơn vị cho WorkerUnit ở trạng thái Chopping để cây không che toàn bộ người khi rìu tiếp xúc. Không đổi vị trí bóng hoặc collider.
- `DOTS/Runtime/SwarmJobs.cs` từng dùng bán kính bao cả đường chéo công trình. Giáo địch nay kiểm tra hộp công trình theo vùng elip bán trục 0,85 và 0,57 quanh tâm quét lệch 0,75 theo hướng nhìn và 0,20 theo chiều cao, khi vào đòn và khi trúng. Không thay đổi sát thương cơ bản, vùng quét trên lính hoặc đòn Minotaur.
- `Scripts/UI/CrownAudio.cs` giữ [bản ElevenLabs](../Audio/README.md) trong Resources/CrownAudio/SkillTree.mp3. RMS mẫu giải mã đo qua AudioClip.GetData là 0,0320 so với 0,1566 của Day. Đổi gain riêng từ 0,16 lên 0,78 với thời gian chuyển 0,5 giây theo thời gian thực. Không ghi lại cài đặt âm lượng người chơi.
- SaveContentCatalog giữ mã v4 trước thay đổi. Chưa đo CPU, FPS hoặc thử lại toàn bộ save. Để so hiệu năng, dùng Profiler đo GameplayActorJob và GameplayEconomyJob khi nhiều dân cùng đổi lệnh ở rừng.

**Đối chứng**. Unity MCP EditMode chạy GameplaySimulationTests và SwarmSimulationTests đạt 174/174, gồm AxeRequiresSideContactBeforeCreditingWood, WorkerLeavesNewBlockerAndKeepsPlayerOrder và SpearOnlyDamagesHallWithinVerticalReach ở hai khoảng cách. Đo sát thương lên proxy công trình kích thước Town Hall, chưa quan sát lại toàn bộ đợt địch trong ảnh. Play Mode seed 0 ở Build cho thấy cả hai đường đều tắt và có 0 điểm. Khi mở cây, nguồn SkillTree phát ở 0,78 với tín hiệu khác 0, khi đóng thì dừng và Day/Forest trở về 0,16/0,09. Chưa kiểm tra bằng tai trên máy người chơi.

[Ảnh bước Build](TutorialBuild.png) và [ảnh worker nhận gỗ](WorkerChop.png) chụp từ Game View. Seed 0, lệnh đi sau khi nhận một gỗ đưa worker về cách điểm yêu cầu 0,072 đơn vị và WorkPhase.None. Các phép thử trên chưa loại trừ nguyên nhân kẹt khác.

## Chọn mục tiêu cho Tower

Tower có thể từng giữ một mục tiêu hợp lệ về phe và HP ngay cả khi mục tiêu đã ra ngoài tầm. Trong `GameplayActorJob`, Tower nay lọc theo khoảng cách tới collider ngay khi duy trì mục tiêu và lúc quét mục tiêu mới, dùng chung quy tắc với Town Hall. Tầm, sát thương và nhịp quét tiếp tục lấy từ dữ liệu sẵn có. Bài EditMode `TowerDropsOutOfRangeTargetAndHitsEnemyInRange` ra lệnh đánh mục tiêu ở xa rồi xác minh mục tiêu trong tầm mất HP. Chưa đo chi phí CPU riêng của thay đổi.

## Khoảng cách làm việc và phản hồi HUD ngày 22/12/2026

- Khi đăng ký hoặc nạp lại cây và mỏ, `ResourceNodeBase.DotsRadius` lấy nửa cạnh dài của capsule ở chân tài nguyên theo tỉ lệ thế giới, tối đa bằng `InteractionRadius`. Dùng kích thước gốc vì khi có dân nhận việc, collider có thể bị tắt. Cừu giữ bán kính riêng. `IsGatherInRange` kiểm tra khe hở tối đa 0,08 đơn vị cả khi bắt đầu làm và lúc animation phát sự kiện thu hoạch.
- Trong `GameplayEconomyJob`, khi khe hở tới collider công trình còn tối đa 0,75 đơn vị, dân dò tiếp từng 0,1 đơn vị về phía tâm bằng `SwarmMath.Fits`. Nếu còn bước hợp lệ, dân tiếp tục di chuyển. Khi lưới chặn bước kế tiếp, dân có thể xây từ mép ô vì ô chặn có thể rộng hơn collider. Đây là phép dò theo hướng tâm, chưa tìm điểm gần nhất trên toàn chu vi.
- Trong `WaveProgressUI`, sau đợt quái cuối, biểu tượng quái ẩn và đồng hồ đếm đến bình minh. `SharedActionBar` dùng chữ LANCER cùng material với WARRIOR khi đủ tài nguyên. Nền xám thép và chữ trắng báo đủ chi phí, nền nâu sẫm và chữ cam báo thiếu.

Kiểm tra bằng Unity EditMode với `GameplaySimulationTests`, gồm `WorkerMustReachResourceBeforeImpact` và `BuilderClosesGapUntilContactOrBlockedCell`. Trên prefab tạm, mốc đêm 03.25, 00.50, 00.00 chuyển sang ngày 90.00 theo cấu hình hiện tại. Khi thử trong trận, quan sát dân ở cả cạnh và góc công trình, kiểm tra Lancer quanh ngưỡng 30 vàng và 35 thịt. Chưa đo chi phí CPU của thay đổi này.

**08/12 — Skull contact:** frame thứ tư (`Skull_Attack_3`, 0,3 giây) dùng cùng StateTimer cho hình và hit; Attack không loop trong cooldown. Flash/text quân ta giữ đường snapshot ngay sau apply damage. [Thiết kế và kiểm chứng](../GameExperience/E6-ActionFeedback.md#skull-gây-damage-đúng-frame-thứ-tư--08122026).

**08/12 — hit feedback:** tăng quãng lùi quái lên 0,40; impact mang damage từng hit cho popup trắng viền đen từ pool UI hiện có. [Luồng dữ liệu và giới hạn](../GameExperience/E6-ActionFeedback.md#giật-lùi-và-số-damage-quái--08122026).

**30/11 — xuất frame bóng theo tùy chọn:** SwarmInstancedRenderer có snapshot presentation SpriteShadowFrame cho tối đa1023enemy gần camera; controller ở Lighting gom mesh/đèn/fog ngoài RTS.DOTS. Không thêm MonoBehaviour gameplay vào runtime assembly hoặc đổi jobs/state. Contact flag mặc định giữ legacy. [Thiết kế và83test](../Lighting/GameplayIntegration.md).

**24/11 — E9 wave integration:** [plan và kiểm chứng](../GameExperience/E9-TacticalNights.md). TacticalNightPlan ởIntegration,rootcấpcho EnemyWaveManager; chọnprefab/gateway bằnghashseed/index và dùngbridgeSpawnEnemy hiệncó. Không sửa AI,job,componentlayout,damage hoặc prefabstats native. Spawn record làdiagnostic sau thànhcông,khôngđổi quota khi fail/retry; dawnretreat cũgiữ.89/89+16matrix+realtimeEditorPASSphạmvitechnical; holdoutEconomythua/balance/manual/Playercònmở.

**24/11 — E7 combat counters:** [hợp đồng ledger](../GameExperience/E7-DawnReports.md). ApplyDamage chuyển target/body trước hit và tổng damage batch sang GameplaySimulationSystem.RecordCombatStatistics trước khi ghi HP. Chỉ quân ta còn HP dương; TownHall damage cap ở HP trước batch, death chỉ một lần cho Worker/Soldier/Archer, không đếm building/sheep/pool despawn. Không đổi damage/target/cooldown, không phụ thuộc presentation impact cap256; RTS.DOTS tiếp tục độc lập với lớp gameplay MonoBehaviour.

**24/11 — E6 impact presentation:** [report](../GameExperience/E6-ActionFeedback.md). ApplyDamage ghi position/faction của hit Amount > 0 vào managed queue main-thread tối đa256, chỉ khi consumer bật capture. Không đổi damage accumulation, target hoặc projectile snapshot; queue đầy chỉ bỏ hình ảnh. Reset/consumer destroy xóa queue; Integration sở hữu consumer/VFX, RTS.DOTS không tham chiếu gameplay MonoBehaviour.84/84 EditMode, burst300hit vẫn −300HP và lifecycle/legacy PASS; chưa Player/performance E6.

**24/11 — E5 presentation:** [Depth/occlusion và kiểm chứng](../GameExperience/E5-DepthOcclusion.md). SwarmInstancedRenderer nhận optional Material/contact stretch, giữ sprite instancing và thêm một contact mesh batch order20 tối đa1023quad. Visual.FootOffset là metadata render, chỉ dùng khi mode E5 bật; point/pixel snap và depth theo chân kết hợp SpriteRenderer tại Integration. Không đổi component/job/simulation AI, damage hoặc navigation; RTS.DOTS không tham chiếu Unit/GameManager. Khi không được cấp material E5, legacy queue/sampling/depth giữ đường cũ. GPU/real scene group96/pool/unload/legacy và81regression đã kiểm, chưa Player E5/G5.

Để định hướng phát triển tiếp, đọc [Tech Overview](../../TechnicalOverview.md) và [DOTS Development Guide](DevelopmentGuide.md). Tài liệu này tập trung vào thuật toán/runtime Swarm; phần gameplay RTS nằm trong [DOTS Gameplay](../DOTSGameplay/Architecture.md).

## 1. Bối cảnh và mục tiêu

Dự án dùng Unity 6000.3.11f1, URP 2D, Tilemap và C#. Trước khi chuyển đổi, mỗi quái có `EnemyUnit`/`EnemyRangerUnit`, `AIPawn`, `Animator`, `SpriteRenderer` và collider. `AIPawn.CalculateSeperation` duyệt toàn bộ danh sách quân cho từng đối tượng; với N quái, bước này có thể thực hiện xấp xỉ N² phép so sánh mỗi frame. Quái tìm đường A* riêng, còn đạn dùng MonoBehaviour, coroutine và sự kiện Physics2D.

Module mới chuyển dữ liệu và logic quái/đạn sang ECS; chạy các vòng lặp lớn bằng Job System và Burst; dùng cấu trúc không gian để giới hạn số ứng viên va chạm. Scene `SwarmSimulation` dùng cùng runtime với trận RTS để kiểm tra tải lớn độc lập.

Phần chuyển đổi tiếp theo đã đưa logic Worker, quân người chơi, công trình, cừu và trạng thái tài nguyên sang ECS, mô tả riêng trong [DOTS Gameplay](../DOTSGameplay/Architecture.md). UI, lịch ngày/đêm và presentation prefab vẫn là MonoBehaviour. Tài liệu này tập trung vào runtime quái/đạn và Swarm.

## 2. Cấu trúc module

```text
Assets/Game/DOTS/
  Runtime/             assembly RTS.DOTS, component, system, jobs, renderer, demo
  Integration/         SwarmGameBridge, liên kết với Unit và GameManager
  Editor/              tạo asset từ animation clip, tạo scene và build demo
  Resources/DOTS/      sprite library và shader instancing
  Tests/Editor/        kiểm thử chức năng trong Unity Test Framework
```

Assembly `RTS.DOTS` không tham chiếu `Unit`, `GameManager` hoặc các lớp gameplay cũ. `SwarmGameBridge` nằm trong Assembly-CSharp, có thể truy cập cả gameplay cũ và API module mới. Việc tách này cho phép dùng Swarm trong scene riêng và mở rộng sang module sinh bản đồ sau này.

Package được ghim trong manifest: Entities 1.4.8, Unity Physics 1.4.7, Burst 1.8.29, Collections 2.6.8 và Mathematics 1.3.3. Không sử dụng API conversion cũ như `ConvertToEntity`.

## 3. Mô hình dữ liệu ECS

| Kiểu | Vai trò |
|---|---|
| `CombatBody` | Vị trí XY hiện tại/trước đó, bán kính broadphase, máu, phe, khả năng bị chọn, collider blob và ID ngoài ECS |
| `SwarmAgent` | Mục tiêu entity, vận tốc, thông số AI/đánh, cooldown, windup, trạng thái và visual ID |
| `SwarmProjectile` | Chủ sở hữu, mục tiêu, vị trí, quỹ đạo, damage, tuổi, thời gian sống và scale |
| `ProjectileParameters` | Tốc độ, kiểu bay, độ cao cung, xoay, scale và giới hạn thời gian bay lấy từ prefab |
| `TargetSnapshot` | Bản sao dữ liệu mục tiêu chỉ đọc trong một bước tính toán |
| `DamageEvent` | Yêu cầu gây damage, sinh từ job hoặc cầu nối gameplay |
| `ProjectileRequest` | Yêu cầu tạo đạn sau khi job AI hoàn thành |
| `SwarmRenderData` | Snapshot phục vụ hiển thị; không chứa GameObject/Animator |
| `ExternalDamage` | API tương thích cho body ngoài gameplay; không echo damage của `GameplayActor` về MonoBehaviour |

Phe 0 là người chơi/mục tiêu demo; phe 1 là quái; phe 2 là cừu trung lập; phe -1 là vật cản. AI quái chỉ tự tìm phe người chơi, trong khi đạn có thể tương tác với proxy cừu khi săn bằng Archer. Collider được chia sẻ bằng `BlobAssetReference<Unity.Physics.Collider>` và cache theo kích thước. System sở hữu các blob do runtime tạo và giải phóng chúng khi World bị hủy.

`Entity` chứa cả index và version. Mọi API truy vấn kiểm tra entity tồn tại và còn targetable; không lưu riêng index để dùng lại sau despawn.

Entity runtime được tạo theo archetype bằng `SwarmSimulationSystem`. Các prefab GameObject cũ cung cấp thông số authoring qua `Unit.GetDotsSettings()`, nhưng không được instantiate thành GameObject cho từng quái. Animation clip được công cụ Editor chuyển thành sprite frame library. Module không yêu cầu SubScene hay một pipeline baking prefab riêng.

## 4. Luồng thực thi và Job System

`SwarmSimulationSystem` nằm trong `FixedStepSimulationSystemGroup`. Những truy cập UnityEngine/GameObject được thực hiện ở cầu nối trên main thread; job chỉ làm việc với component và dữ liệu native.

```mermaid
flowchart TD
    A[Bridge: snapshot quân, công trình và bản đồ] --> B[Flow field khi bản đồ hoặc goal đổi]
    A --> C[BuildSwarmSpatialJob: snapshot đầu tick]
    B --> D[SwarmAgentJob: AI, steering, di chuyển]
    C --> D
    D --> E[Dựng lại snapshot sau di chuyển]
    E --> F[SwarmProjectileJob: sweep collision]
    F --> G[Gom damage theo entity và áp dụng]
    G --> H[Tạo đạn và snapshot hiển thị]
    H --> I[ECB cleanup entity hết vòng đời]
    I --> J[Bridge nhận damage và renderer vẽ theo lô]
```

Các job có `[BurstCompile]` và chạy qua `ScheduleParallel`. Dependencies được truyền rõ giữa các bước. Có các điểm `Complete()` tại ranh giới snapshot, damage/structural changes và xuất dữ liệu render. Đây là đánh đổi hiện tại để đảm bảo an toàn dữ liệu và hỗ trợ cầu nối MonoBehaviour; không tuyên bố toàn bộ pipeline bất đồng bộ không có đồng bộ main thread.

Lưới, bảng mục tiêu, hàng đợi sự kiện, flow field và render list được giữ bằng allocator Persistent. Capacity tăng khi cần rồi tái sử dụng. Entity Command Buffer được dùng cho cleanup; quá trình tạo entity/đạn hiện thực hiện ở ranh giới tick trên main thread. Nếu spawn thành nút thắt ở tải cao, có thể chuyển sang instantiate theo lô hoặc ECB playback theo ngân sách.

## 5. Spatial hash và tránh chồng lấn

**29/12/2026.** Nhánh di chuyển của SwarmAgentJob đã bổ sung bước chiếu khoảng trống và tách cụm đông. Phần mô tả bên dưới ghi nền tảng spatial hash và steering trước bước chiếu. [Thuật toán và kiểm chứng](SwarmCrowdAndAudio.md).

Không gian XY được chia thành ô 1.5 world units. Khóa ô là `int2`, tránh nhầm các ô khác nhau do tự ghép khóa hash thiếu kiểm tra. Mỗi body được đưa vào các ô giao với vùng bao phủ vị trí cũ/mới và bán kính broadphase.

AI đọc hàng xóm từ các ô gần vị trí. Lực separation đẩy quân ra khi khoảng cách nhỏ hơn tổng bán kính cộng khoảng đệm. Lực này kết hợp với hướng di chuyển và được làm mượt thành vận tốc. Vị trí hàng xóm lấy từ snapshot; job không đọc một body đang bị job khác sửa.

Số ứng viên được giới hạn trong vùng quá đông để tránh quay lại chi phí N². Vì vậy đây là steering kinematic với separation mềm: đám đông rất dày có thể còn chồng lấn. Không phải bộ giải rigidbody bảo đảm tách mọi tiếp xúc, và không bảo đảm độ phức tạp tuyến tính tuyệt đối ở mọi phân bố mật độ.

## 6. Flow field và cập nhật bản đồ

Quân người chơi dùng [A* với Generation Stamp và Flow Field cho đội hình](GroupPaths.md). Phần bên dưới mô tả trường dùng cho quái.

Grid lưu ô đi được bằng byte. Khi mục tiêu đổi ô hoặc map thay đổi, `FlowFieldJob` dùng BFS bốn hướng để tạo integration cost, rồi chọn hướng giảm cost trong tám hướng. Đi chéo bị cấm nếu một trong hai ô cạnh góc bị chặn. Steering hướng tới tâm ô tiếp theo để quân có bán kính thực đi qua mép tường trước khi rẽ.

Nếu goal nằm trong công trình, thuật toán seed vòng walkable gần nhất ở nhiều phía. Nhiều quái dùng chung field hướng tới căn cứ, giảm việc tìm đường A* riêng cho từng đối tượng. Với mục tiêu gần và đoạn đường đã kiểm tra thông thoáng, agent có thể đi trực tiếp.

`TilemapManager.NavigationVersion` thay đổi khi walkability cập nhật hoặc lưới được tái tạo. Bridge chụp lại grid khi version đổi, có giới hạn tần suất. Vị trí mới được kiểm tra bằng các bước ngắn và vùng bán kính; khi gặp ô chặn, di chuyển được thử riêng từng trục để trượt dọc vật cản.

Giới hạn: field chính hướng về một mục tiêu dùng chung. Những mục tiêu phụ xa/vòng qua nhiều chướng ngại chưa có cache field riêng. Grid giả định ô vuông và mặt phẳng XY phù hợp với map hiện tại. Scene demo có ba layout xác định trước; chúng không phải module procedural generation. Seed tái tạo bố trí spawn ban đầu; thứ tự cập nhật hash/job và phép tính float không bảo đảm mô phỏng giống từng bit giữa mọi máy.

## 7. AI và chiến đấu

Trạng thái quái gồm Moving, Attacking, Dead và Retreating. Tìm mục tiêu chạy khoảng mỗi 0.25–0.33 giây, phân pha theo entity. Agent ưu tiên mục tiêu hiện tại còn hợp lệ, có thể tìm quân người chơi lân cận, rồi dùng Town Hall làm mục tiêu chung.

Khi vào tầm, quái dừng, đếm cooldown và windup. Quái cận chiến phát `DamageEvent`; quái tầm xa phát `ProjectileRequest`. Gameplay không phụ thuộc Animation Event của hàng nghìn Animator. Visual attack dùng cùng thông tin thời gian để chọn frame.

Damage từ nhiều nguồn được cộng theo mục tiêu trước khi sửa máu. Một projectile được đánh dấu consumed khi trúng nên không gây damage nhiều lần. Quái chết ngừng tham gia target query, phát animation chết rồi được cleanup. Khi trời sáng, bridge gửi lệnh Retreating; quái không targetable, đi ra vòng ngoài và despawn, có timeout khi không tìm được đường ra.

## 8. Va chạm Unity Physics trong Burst

Module sử dụng collider queries của `com.unity.physics`, không gọi `Physics2D` từ job. Broadphase là spatial hash của module; narrowphase là `Collider.CastCollider` của Unity Physics với sphere đạn. Không xây thêm một PhysicsWorld broadphase trùng lặp.

Đạn quét từ vị trí trước đến vị trí mới. Truy vấn được thực hiện trong hệ tọa độ tương đối với vị trí cũ/mới của mục tiêu để nhận biết mục tiêu đang chuyển động cắt qua đường đạn. Chọn hit có fraction nhỏ nhất để vật cản gần hơn có thể chặn đạn. Chủ sở hữu và cùng phe bị loại khỏi ứng viên.

Quỹ đạo cung có vị trí gameplay XY và độ cao hiển thị riêng. Sprite Arrow xoay theo tiếp tuyến của parabol hiển thị nên ngẩng lên lúc rời cung và chúi xuống khi đến gần mục tiêu. Arrow phe người chơi gây sát thương lên mục tiêu đã ngắm khi chạm điểm rơi. Sweep trên mặt phẳng gameplay vẫn xử lý các collider chắn đường khác. Tốc độ, đạn thẳng/cung, xoay và giới hạn thời gian bay được đọc từ prefab legacy. Projectile mất mục tiêu hoặc hết lifetime sẽ được loại bỏ.

Nav grid xử lý quân với địa hình; separation xử lý quân với quân. Collider queries xử lý đạn với body/vật cản. Không có gravity, impulse solver, bật nảy, ragdoll hay rigidbody dynamic. Collider2D không tự tương tác với collider DOTS: bridge tạo proxy box cho quân/công trình, proxy cho tài nguyên và strips cho địa hình. Hình dạng proxy là xấp xỉ collider cũ.

## 9. Hiển thị số lượng lớn

Module dùng `Graphics.DrawMeshInstanced` với quad chung, sprite sheet và UV/color theo instance. Mỗi quái/đạn không cần một GameObject, SpriteRenderer hoặc Animator. Sprite frame được chọn từ library đã tạo từ các animation clip hiện có; vật thể ngoài camera được loại khỏi danh sách vẽ. Kích thước quad, pivot và UV được lấy từ mesh/UV thực của sprite để không phóng to phần hình đã trim; scale từ prefab/instance được giữ trong dữ liệu ECS. Atlas có xoay UV chưa nằm trong phạm vi hỗ trợ.

Shader `RTS/DOTS/SwarmSprite` dùng URP và pass unlit; giữ renderer 2D hiện có, không bắt toàn dự án chuyển sang Forward+. Đây là renderer custom sử dụng dữ liệu ECS, không phải Entities Graphics. Độ sâu Z được tính từ Y và shader alpha clip/depth write hỗ trợ thứ tự trong nhóm sprite ECS. Bộ đếm DrawCalls đếm số lần gửi `Graphics.DrawMeshInstanced`; số draw/pass thực trên GPU cần xem bằng Frame Debugger/Profiler.

Fog được bridge xuất thành texture visibility theo ô; shader đọc texture này để ẩn quái. Màu môi trường lấy từ chu kỳ ngày/đêm. Đây là mô phỏng màu ánh sáng toàn cục, không nhận đầy đủ mọi Light2D cục bộ. Việc trộn sprite ECS với sorting layer của SpriteRenderer/Tilemap cần đánh giá khi thêm nội dung nghệ thuật mới.

## 10. Cầu nối với RTS

`SwarmGameBridge` tự gắn vào GameManager khi scene gameplay tải. Unit người chơi, cừu và công trình đăng ký thành Entity có `GameplayActor` và `CombatBody`; ECS giữ vị trí/máu/hành vi, GameObject giữ presentation. Quái GameObject có sẵn hoặc được tạo sau đó được chuyển thành agent và trả GameObject về pool hoặc hủy view tạm. `EnemyWaveManager` gọi API spawn ECS và retreat; các danh sách quái GameObject cũ không còn là nguồn dữ liệu của swarm.

`GameplayActor.Target` giữ mục tiêu ECS; `Unit.DotsTarget` là snapshot cho adapter. Warrior/Archer/Tower auto-acquire, chase/cooldown/windup trong jobs hoặc nhận click attack qua command adapter. Lệnh move của người chơi hủy mục tiêu ECS. Đạn được tạo trực tiếp bằng API ECS; `Projectile.Initialize` còn chuyển các đường gọi legacy sang projectile ECS khi bridge khả dụng.

Damage được tổng hợp vào `CombatBody.Health`; với `GameplayActor`, bridge chỉ đọc snapshot để phát hiệu ứng và cập nhật UI, không trừ máu lần nữa trong Unit. Fog, minimap và cursor đọc snapshot/API module thay vì tạo collider GameObject cho từng quái. UI, Animator của các view gameplay và bridge vẫn có chi phí main thread, cần đo riêng ở kịch bản gameplay đầy đủ. Xem [luồng kinh tế/xây dựng/huấn luyện](../DOTSGameplay/Architecture.md).

## 11. Nguồn tham khảo

- [Unity Entities 1.4: ECS](https://docs.unity3d.com/Packages/com.unity.entities@1.4/manual/index.html).
- [IJobEntity và ScheduleParallel](https://docs.unity3d.com/Packages/com.unity.entities@1.4/manual/iterating-data-ijobentity.html).
- [Unity Physics và collision queries](https://docs.unity3d.com/Packages/com.unity.physics@1.4/manual/collision-queries.html).
- [Burst Compiler](https://docs.unity3d.com/Packages/com.unity.burst@1.8/manual/index.html).
- [Graphics.DrawMeshInstanced](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Graphics.DrawMeshInstanced.html).

Tài liệu giải thích thiết kế thực tế trong repo; khả năng của Unity được tham khảo từ tài liệu chính thức. Kết quả kiểm thử/benchmark được ghi riêng trong `Validation.md`.

### Phản hồi khi quái trúng đòn

Hướng hiện tại của sprite được lưu riêng với vận tốc. Trong nhịp bật, quái giữ hướng nhìn và frame tấn công đang phát. Hướng lực đánh chỉ điều khiển cú bật.

Khi quái nhận damage, sprite chớp trắng khoảng 0,06 giây. Trong nhịp bật 0,20 giây, vị trí ECS dịch tới tối đa 0,32 đơn vị theo hướng lực đánh qua `MoveOnGrid`. Tốc độ bật tăng rồi giảm theo `smoothstep`. Sprite nhấc nhẹ lên rồi đáp xuống tại vị trí mới. Sau khi đáp, quái tăng tốc từ 0 bằng logic di chuyển thường để tiếp tục đuổi mục tiêu. Trong CombatTest, quái đang ở chế độ đứng yên sẽ giữ điểm đáp đến khi bật chế độ tấn công. Nhiều đòn trong cùng tick được cộng hướng trước khi chuẩn hóa.

## Khoảng cách khai thác cây và vàng

`GameplaySimulationSystem.IsGatherInRange` dùng tâm và bán kính collider gốc của tài nguyên. Trước đây cộng toàn bộ bán kính body của dân vào tầm làm việc. Bây giờ cây và mỏ chỉ cộng 55% bán kính body và dung sai 0,08 đơn vị, để dân áp sát thêm trước lúc phát animation và tính hit. Cả `GameplayEconomyJob` và callback `TryGatherAtImpact` dùng chung ngưỡng. Đường tiếp cận vẫn hướng tới vành tương tác, còn cừu dùng ngưỡng trước đây. Kiểm tra bằng `WorkerMustReachResourceBeforeImpact` và `WorkersApproachResourceInteractionPerimeterAfterClaimOpensTile`.

Unity MCP gửi lệnh từ `WorkerUnit.TryAssignResourceNode` và đo từ tâm body dân tới tâm collider lúc dân bắt đầu mang hàng. Seed 1 đo 0,750 đơn vị với cây và 0,694 với vàng. Seed 1543 đo 0,753 và 0,536. Lượt đầu seed 0 nhận vàng nhưng chưa nhận gỗ trong cửa sổ 42 giây mô phỏng. Lượt chạy lại nhận cả hai ở 0,752 và 0,511 đơn vị. Các phép đo dùng hai lệnh riêng lẻ gần căn cứ.

## Worker tiếp cận móng xây dựng

Năm BuildAction hiện cùng dùng Tower_Foundation. Móng gỗ nằm ở phần dưới sprite, cách tâm collider của nhà hoàn thiện. BuildingProcess.BindFoundation tính lại FoundationCenter và FoundationRadius theo kích thước sprite và transform lúc xây mới hoặc nạp lại. Tâm hạ xuống 29,5% chiều cao, bán kính bằng 34% chiều rộng. Nếu đổi hình móng, cần đo lại các tỷ lệ này.

GameplayEconomyJob dùng đường đi chung tới sát công trường. Trước đây worker chỉ được đi đoạn cuối khi cách collider của công trình tối đa 0,75 đơn vị. Ở seed 1, worker đứng tại ô đi được ngoài Archery Range và vẫn cách collider 0,836 đơn vị dù đã đến gần phần gỗ của móng. Hiện nay ngưỡng 0,75 được tính theo khe hở nhỏ hơn trong hai khe hở tới collider và tới móng. Worker vẫn đi nốt đoạn cuối theo tốc độ của actor và chỉ chuyển sang Building khi khe hở tới móng tối đa 0,04 đơn vị.

Lưới chung vẫn chặn công trình. Lúc hoàn thành, hủy hoặc mất công trường, GameplayMath.NearestWalkable đưa worker về ô trống gần nhất nếu đang đứng trong vùng chặn. Bước ra này có thể đổi vị trí ngay trong một tick. Công trình không có thông tin móng giữ cơ chế tiếp cận collider. Bản sửa tính khe hở tới móng sớm hơn trong bước xây, dùng cùng schema bản lưu. Kiểm tra `BuilderAtBlockedFootprintCanReachTimberOutsideColliderReach` và chạy lại móng `(-18, -3)` trên seed 1. Phép thử này kiểm tra tính đúng của đường xây. Chi phí CPU Player cần phép đo riêng.

Kiểm tra bằng BuilderReachesTimberAndLeavesReservedCells, hai tình huống hủy và hoàn thành. Play Mode seed 1543 với Barrack ở (-18, -6), worker từ phía trên. Khi bắt đầu xây, khe hở đo được 0,0054 đơn vị. Kiểm bằng Game View thấy worker đứng sát vành gỗ. Đo chi phí khi nhiều worker đồng thời hoàn thành bằng Profiler tại GameplayEconomyJob, chưa có benchmark Player.

## Điều khiển, săn cừu và trú đêm

Trong `Scripts/Managers/GameManager.cs`, H đưa camera đến Town Hall còn sống gần tâm camera nhất khi cho phép điều khiển bản đồ. Giữ nguyên zoom và đội hình đang chọn. Trước đây cây có thể nhận cú nhấp dù che cừu. Khi trỏ vào cây, ưu tiên collider của cừu trong tầm nhìn ở cùng điểm. `ProceduralGeneration/Integration/WorldDepthPresentation.cs` lưu vùng bao của cừu đang nhìn thấy mỗi khung hình. Tán cây mờ theo cơ chế của lính được chọn khi chân cừu cao hơn chân cây trên 0,05 đơn vị và vùng bao giao tán. Không cần chọn cừu trước.

Trước đây bộ đếm tấn công và clip dao chạy độc lập. Khi bật `GatherOnImpact`, `GameplayActorJobs.cs` chỉ đưa dân vào tầm và quay về phía con mồi. `PawnInteractKnife.anim` gọi `WorkerUnit.TriggerGatherImpact(2)` ở giây 0,2 mỗi vòng 0,4 giây. `GameplaySimulationSystem.TryGatherAtImpact` kiểm tra công việc, mục tiêu, trạng thái và tầm đánh trước khi xếp một lần sát thương bằng Damage của dân. Giá trị trả về chỉ báo có thu tài nguyên. Nhát hạ cừu chưa thu thịt. Mô phỏng tắt sự kiện animation vẫn dùng bộ đếm cũ. Khi nhấp, cừu sống cũng dùng PlaySelection. Khi mất máu, SheepUnit phát hiệu ứng trúng đòn.

Trước đây dân chỉ về Town Hall. Khi đêm xuống hoặc gọi dân về, `WorkerUnit.TryRecallNearestShelter` so sánh chiều dài đường đi từ `GameplayLogisticsCommands.RecallRoute` đến các nhà đã xây xong, còn máu, cùng phe. Ngoài nhà chính, kho gỗ và vàng (ResourceMask 3) và kho lương (4) đều hợp lệ. Dùng lại trường Shelter trong bản lưu. Sáng hôm sau dân ra ô đi được và tiếp tục việc đã lưu nếu còn hợp lệ. Khi kho bị phá, GameplayEconomyJob đưa dân ra ngoài và cho phép bị tấn công lại. Trong SwarmJobs, nhóm rival đi săn dân cũng có thể chọn kho gần mình. Tiên phong Ashen Crown vẫn bám mục tiêu nhà chính.

Đối chứng trong Unity Edit Mode bằng KnifeContactsReplaceTimedDamageOnLiveSheep, StorageSheltersWorkersUntilDestroyed và LaterRaidsDivertToNearbyWorkersOrStorage. Trong Play Mode, kéo camera rồi nhấn H, chọn dân và nhấp chỗ cừu trùng cây, đối chiếu hai lần dao chạm với hai lần giảm máu. Xây mỗi loại kho gần dân hơn nhà chính, qua đêm rồi thử cả lúc sáng và lúc mất kho. Đo CPU và GC Alloc tại RefreshPresentation và lúc gọi dân về bằng Profiler khi tăng số cây, cừu và kho. Chưa đo hiệu năng Player cho thay đổi này.

## Tuần tra đêm và trinh sát theo cặp

Trước đây Four Rivals chỉ tập kết khi có tin trinh sát hoặc khi phe mới ra mắt. Trinh sát đi theo trường hướng tới tận tâm nhà chính trong lúc chờ kiểm tra đường nhìn mỗi 2 giây. Lính do thám bị đánh không có nhánh phản công.

### Dữ liệu và luồng xử lý

- Trong `DOTS/Integration/EnemyWaveManager.Outposts.cs`, Wildfang còn sống và thù địch gọi tối đa 3, 4, 5, 5 quân ở chạng vạng ngày 1–4. Chuyển Guard sang Rally rồi Raid khi vào đêm và Return khi bình minh. Giữ ít nhất hai lính tại đồn, bỏ qua thủ lĩnh và người có mục tiêu. Không sinh lính miễn phí. `EnemyWaveManager.RivalAmbush.cs` chừa quân cho buổi tối, không lập thêm đội đánh úp mới trong chạng vạng và đêm này. Từ ngày 5 trở về quy tắc cũ.
- Trong `DOTS/Runtime/RivalCombatBalance.cs` và `SwarmJobs.cs`, Raid hoặc Ambush trong chiến dịch tách cánh khi (ngày + 2 × mã phe) chia 3 dư 1. Quái thường không thuộc đồn tách cánh vào ngày 2, 5, 8… Vai trò trái, giữa, phải dựa vào RandomSeed đã lưu của từng lính. Khi còn cách mục tiêu chung từ 14 đến 4 đơn vị, hai cánh pha thêm hướng tiếp tuyến, quân có đồn giảm dần độ lệch khi cách trục đồn–thành 5 đơn vị. Ba mẫu cách nhau 0,45 đơn vị kiểm tra lối đi. Gặp vật cản hoặc trường hướng đang vòng đường thì tiếp tục theo đường chung. Tách cánh phụ thuộc địa hình và quân còn sống.
- `EnemyWaveManager.RivalScouting.cs` phái tối đa hai lính đúng loại Scout nếu đủ quân dự bị. Hai cánh quan sát từ khoảng 7,25 đơn vị, dừng 2–4 giây, hiện chữ ngắn khi nằm trong tầm nhìn của người chơi. Vẫn phải kiểm tra tầm nhìn 8 đơn vị và vật cản mới gửi được tin. Một trinh sát có cơ hội 1/5 thử một đòn vào nhà chính sau khi quan sát thành công. Thời hạn tiếp cận 6 giây.
- `SwarmSimulationSystem.ApplyDamage` nhận nguồn sát thương từ DamageEvent và giao mục tiêu phản công cho trinh sát. Dùng nhịp ra đòn và đạn sẵn có. Hết 7 giây, mất mục tiêu, xa hơn 12 đơn vị hoặc đã ra một đòn thì quay về. `SaveLoad/Core/SaveValidator.cs` giới hạn hai Scout mỗi phe trong chiến dịch và một trong Preview. ScoutWing là vai trò tạm thời gán lại khi dựng danh sách quân sau tải trận.

### Đối chứng

Chạy Edit Mode cho RivalCombatBalanceTests và SwarmSimulationTests. So ngày có tách cánh với ngày thường, lối rộng với hành lang một ô, kiểm tra sát thương quay về đúng người tấn công. Trong Play Mode chọn Stand firm, không công đồn Wildfang, ghi số lính Rally, Raid, khoảng cách nhỏ nhất tới tâm nhà chính và vị trí Scout. Đo CPU bằng RTS.DOTS.Tick ở cùng số quân và cùng góc camera. Chưa đo hiệu năng bản WebGL sau thay đổi này.


Kết quả Unity Editor sau chỉnh sửa, 96/96 ca của hai bộ chiến đấu đạt. Play Mode chiến dịch seed 1, tốc độ ×8, lính khởi đầu giữ vị trí, không ra thêm lệnh. Bốn đêm lần lượt có 3, 4, 5, 5 quân xuất phát và tới cách tâm nhà chính gần nhất 1,80–1,91 đơn vị. Đầu ngày 5 nhà chính mất tổng cộng 854/1200 máu. Hai trinh sát đứng quan sát cách tâm 7,22–7,24 đơn vị, khoảng cách giữa hai lính đạt 5,61. Trong lượt khác ở ×15 với lính mặc định, lính đuổi tới đồn và Wildfang đã mất vào ngày 3. Các lượt này minh họa hành vi, chưa đủ kết luận về cân bằng ở tốc độ thường.
