# E6 — phản hồi hành động và nghiên cứu

## Phản hồi khi lấy thịt cừu

Khi cừu chết, SheepDead giữ sprite miếng thịt ở frame cuối. Bộ lọc bóng trước đây loại sprite ngay khi Unit chuyển sang Dead. WorldDepthPresentation giờ giữ SheepUnit trong nguồn silhouette và bóng tiếp xúc của các scene dùng fallback, lấy hình trực tiếp từ sprite hiện hành. Bóng dùng cùng vị trí chân, nguồn sáng, mask và giới hạn camera như lúc cừu còn sống.

Frame tiếp xúc của PawnInteractKnife gọi WorkerUnit.TriggerGatherImpact. Sau khi GameplaySimulationSystem.TryGatherAtImpact xác nhận worker lấy được thịt, bridge gọi SheepUnit.Hit thông qua sự kiện phản hồi tài nguyên sẵn có. SpriteHitFlash dùng cường độ chớp 0,42 trong tối đa 0,15 giây và hệ số góc 12° giảm dần trong 0,20 giây, áp dụng qua property block. Bóng silhouette đọc cùng giá trị góc nên nghiêng theo sprite. Tùy chọn Hit Effects điều khiển chớp và rung khi lấy thịt. Vị trí và collider giữ nguyên trong suốt hiệu ứng, kể cả khi nhát tiếp theo tới. Custom/SpriteFlash áp dụng cùng phép xoay cho scene dùng material cũ.

Kiểm tra trong ProceduralGame qua Play Mode bằng cách hạ cừu gần Town Hall rồi cho worker lấy thịt. Fixture xác nhận sprite Meat Resource_0 có quad trong batch bóng nắng, nhát lấy thịt hợp lệ tạo một Gather và cả sprite lẫn bóng đều nghiêng, collider đứng yên và hai giá trị hiệu ứng trở về 0 sau nhát. Gọi contact khi worker chưa có lệnh khai thác không tạo hiệu ứng. RTS.DOTS.Tests đạt 241/241. Bóng dùng lại batch hiện có, mỗi miếng thịt thêm một nguồn chiếu khi nằm trong giới hạn. Chưa đo chi phí trong bản Player.

## Vụ nổ nhỏ trên công trình

Trước đây mọi va chạm dùng cùng dấu chéo ở tâm CombatBody. Khi `SwarmSimulationSystem.ApplyDamage` nhận hit hợp lệ, `PresentationImpact.Target` giữ Entity của mục tiêu đến lúc `ActionFeedbackPresentation.RefreshPresentation` đọc sự kiện. Với nhà của người chơi, `SwarmGameBridge.ViewFor` trả về StructureUnit. Với lõi địch, `EnemyWaveManager.CoreSprite` đối chiếu Entity với danh sách đồn. Khiên thành trì lọc sát thương trước bước phát sự kiện. Không ghi Entity này vào checkpoint.

Hai dải ảnh `Assets/Game/Images/Tiny Swords/Particle FX/Explosion_01.png` và `Explosion_02.png` được cắt lần lượt thành 8 và 10 sprite 192 × 192. `EnvironmentPresentation.asset` lưu khung hình theo thứ tự trái sang phải. Hai clip cũ thiếu liên kết sprite nên phần này đọc trực tiếp danh sách khung hình. Dùng 15 khung hình mỗi giây, không lặp. Mỗi lần chọn một dải, vị trí lệch ngang tối đa 26% chiều rộng, lệch dọc từ −24% đến +16% chiều cao tính từ tâm sprite. Kích thước bằng 48–74% bề rộng nhà, giới hạn 1,1–2,5 đơn vị. Bộ sinh số riêng cho hình ảnh tránh ảnh hưởng RNG gameplay.

Bản tinh chỉnh tăng kích thước hiển thị thêm 20% sau khi áp giới hạn trên, cho bề rộng khoảng 1,32–3 đơn vị. Mỗi nhà chỉ tạo tối đa một vụ nổ trong 0,22 giây. Hiệu ứng dùng lại pool có giới hạn của E6, camera, fog, cài đặt Hit Effects và thời gian tạm dừng. Nếu không còn view công trình thì dùng hiệu ứng hit thông thường. Không thêm nguồn sát thương hay thay đổi tầm bắn.

Kiểm tra riêng trong ProceduralGame bằng cách gửi bốn hit 1 HP lên mỗi nhà trong cùng frame. Town Hall còn 1.196/1.200, Barrack còn 96/100. Có đúng hai sprite Blast đang hiển thị tại các tọa độ khác nhau. [Ảnh Play Mode](../Conquest/Evidence/BuildingBlasts.png). Để kiểm tra hiệu năng, so sánh ActivePulseCount, DroppedCount và CPU của RefreshPresentation trong Profiler khi nhiều nhà bị đánh. Chưa đo chi phí Player.

Kiểm riêng lõi số 1 trên seed 0 với fog tạm tắt để quan sát. Năm hit cách nhau khoảng 0,8 giây mô phỏng làm HP giảm từ 800 xuống 795. Mỗi lần lấy mẫu có một vụ nổ, gồm ba lần Blast1 và hai lần Blast2 với năm vị trí khác nhau. Không dùng các hit thử trong số liệu Conquest.

## Skull gây damage đúng frame thứ tư — 08/12/2026

Kiểm trong Play Mode với năm prefab quân ta bằng cách bước ECS ở 60 Hz và áp dụng snapshot vào view. Sau khi mục tiêu rời rồi quay lại tầm, Warrior và Lancer giảm 200 → 190 → 180 HP, Archer và Monk giảm 100 → 90 → 80 HP. Cả hai hit của mỗi loại đều dùng sprite `Skull_Attack_3`, bật flash và hiện popup `10`. Kiểm riêng Worker với một nguồn sát thương xác nhận 20 → 10 → 0 HP, cả hai hit đều cùng sprite, có flash và popup `10`. Để giữ popup khi kết liễu, `Unit.ApplyDotsSnapshot` gửi số damage trước khi chạy luồng hủy đăng ký của unit chết.

Khi mục tiêu rời tầm sau một hit rồi quay lại trong cooldown, Skull chờ ở Idle cho tới lúc có thể bắt đầu đòn mới. Khi đã bắt đầu đâm, Skull giữ đồng hồ animation tới frame thứ tư và kiểm tầm trên collider mục tiêu ở tick tiếp xúc. Test hồi quy `SkullReenteringRangeWaitsForARealThrust` cho mục tiêu ra/vào tầm sau hit đầu, kiểm trạng thái chờ và HP 200 → 190 → 180 tại hai đòn thật. Unity MCP EditMode chạy đạt 113/113 test DOTS sau bản sửa.

Yêu cầu: khi Skull đâm kiếm ở frame thứ 4, quân ta mất máu, flash và hiện damage cùng lúc. Clip `SkullAttack` có bảy sprite ở 10 fps; frame thứ 4 tính từ 1 là `Skull_Attack_3`, mốc 0,3 giây. Trước sửa, prefab dùng damage delay 0,5 giây; native visual còn lặp clip trong cooldown 1,5 giây, tạo thêm động tác không có hit.

`SkullAttackTiming` định nghĩa visual 0, impact frame index 3 và 10 fps. `SwarmAgentJob` chuẩn hóa delay Skull cận chiến về 0,3 giây, kể cả dữ liệu cũ hoặc đường spawn không qua prefab. Với Skull đang Attacking và còn windup, thời gian còn lại được suy từ `AttackDelay - StateTimer`, cùng đồng hồ mà `AgentRenderJob` xuất cho renderer; không dùng hai bộ đếm riêng có thể lệch biên frame. Hit reaction đóng băng cả tiến độ động tác và xử lý windup như trước. Gnoll tầm xa giữ delay phát đạn của nó.

Prefab Skull cũng đặt `m_AutoAttackDamageDelay` = 0,3 để đường authoring/legacy thống nhất. `SwarmVisualLibrary.Visual.Frame` giữ frame cuối của Attack sau khi clip kết thúc, tương tự Dead, thay vì lặp bằng modulo; mỗi lần bắt đầu đòn mới, `StateTimer` reset về 0. Idle/Move tiếp tục loop và giữ phase offset. Cooldown prefab vẫn 1,5 giây.

Không thêm timer cho flash/text. `ApplyDamage` trừ HP trong cùng tick phát hit; `SwarmGameBridge` đồng bộ trong Update/LateUpdate. `Unit.ApplyDotsSnapshot` thấy HP giảm sẽ khởi động flash ngay (coroutine đặt màu trước yield đầu) và gọi popup damage trong cùng lần apply. Snapshot lặp không giảm HP nên không phát lại. Màu popup quân ta giữ thiết kế hiện có; thay đổi này chỉ đồng bộ thời điểm.

Kiểm ngày 08/12/2026: **112/112 RTS.DOTS.Tests PASS**, 0 fail/skip, 4,7978500 giây. Hai test mới chạy bước 1/60 và 0,05 giây, dùng Skull delay đầu vào 0,5 để kiểm chuẩn hóa, đọc sprite thật từ visual library và xác nhận mỗi lần HP giảm đều là `Skull_Attack_3`; có đúng hai hit trong 2,2 giây và không loop Attack khi chờ cooldown.

Fixture Play tại CombatTest tạo Warrior qua bridge và Skull từ settings prefab, pause Editor rồi bước ECS/apply snapshot. Ở age 0,15, sprite `Skull_Attack_1`, HP ECS/view 200, màu thân trắng, chưa có popup. Tại age 0,30000004: sprite `Skull_Attack_3`, HP ECS/view 190, flash màu `(1,0.27,0.25,1)`, một popup `10`. Apply lại cùng snapshot giữ số popup 1 → 1. Đây là kiểm chức năng bằng fixture, không phải đo độ trễ GPU hoặc playtest realtime toàn trận. Đã thoát Play và bỏ fixture runtime.

Cách thử: CombatTest → Play → cho Skull tấn công một unit đứng trong tầm; theo dõi frame đâm thứ tư và HP/flash/text, lặp qua nhiều cooldown. Test thêm khi unit chạy ra khỏi tầm và Skull bị đánh giật lùi giữa windup. Chưa build Player, đo tải lớn hay chạy vòng Save/Load toàn trận cho bản sửa. Nguồn: `SkullAttack.anim`, `Skull.prefab`, `SwarmComponents.cs`, `SwarmJobs.cs`, `SwarmVisualLibrary.cs`, `Unit.ApplyDotsSnapshot` và `SwarmGameBridge`.

## Giật lùi và số damage quái — 08/12/2026

Mục tiêu: mỗi hit trên quái native có số damage trắng viền đen bay lên; tăng nhẹ cảm giác giật lùi khi bị đánh. Áp dụng cho các nguồn damage ECS hiện có, gồm cả hai nhát Warrior nếu quái vẫn trong vùng quét, cung, phép và tháp.

`SwarmAgent.HitTravelDistance` tăng từ 0,32 lên **0,40 world unit**. Giữ thời gian di chuyển 0,16 giây, toàn phản ứng 0,20 giây, hướng từ điểm đánh tới quái và `MoveOnGrid` chặn ô không đi được. Không thêm lần dịch chuyển thứ hai trong presentation. Quái sát rìa vùng chém có thể bị đẩy ra ngoài trước nhát tiếp theo.

`PresentationImpact` bổ sung `Amount` và `ExternalId`. `ApplyDamage` ghi một event cho mỗi hit dương khi body còn sống/targetable, gồm cả hit kết liễu, trước cleanup. Damage vẫn được tổng hợp/trừ HP ở chỗ cũ; `Amount` là damage từng hit, không cap theo HP còn lại. Không phát số từ snapshot HP, không phát lại hit vào xác chết. Capture vẫn có giới hạn 256 event/tick đọc, độc lập với damage.

`ActionFeedbackPresentation` chỉ dùng event faction 1, ExternalId 0 để gọi `GameManager.ShowAmountPopup` với `Color.white`, scale 0,85, điểm xuất phát cao hơn body 0,8 đơn vị. Điều kiện ExternalId tránh lặp popup của view legacy vốn tự hiện damage. Dùng lại `TextPopupController`/`TextPopup`, font MultiTypePixel và material `GatherPopupOutline` (`RTS/UI/Outlined Bitmap Text`, padding 5 atlas pixel): phần chữ trắng, viền đen. Popup bay cong nhẹ và fade trong 0,65 giây theo thời gian game, lấy kiểm camera/fog ở đường `ShowAmount` hiện có. Không tạo prefab/font/material mới.

Pool popup hiện có giới hạn 64; số damage có priority Normal, có thể bỏ bớt khi quá tải hoặc ngoài camera/fog để giữ số GameObject có giới hạn. Không đổi màu popup tài nguyên/command hay popup quân ta. Hiệu ứng tạm không lưu vào checkpoint.

Cách thử: mở CombatTest → Play, tạo Warrior và cụm Skull/Gnoll, ra lệnh đánh; mỗi quái trúng đòn lùi nhẹ và hiện số trắng viền đen. Thử Archer/Monk, hit kết liễu, pause/resume và quái ngoài tầm nhìn. Test mới kiểm Amount của từng event, đòn kết liễu, không lặp qua tick; các test hit reaction hiện có kiểm quãng lùi mới, hướng đạn/cận chiến và đi tiếp từ vị trí tiếp đất. Fixture combo đặt quái đủ gần để còn ở trong vùng cả hai nhát; fixture tiếp đạn giữ mục tiêu trong range sau ba cú đẩy.

Kết quả ngày 08/12/2026: Unity MCP EditMode **110/110 RTS.DOTS.Tests PASS**, 0 fail/skip, 4,4770356 giây. Fixture Play trong CombatTest gửi hai hit 10/20 tới hai enemy native, HP nhận 90/80 và popup có text `10`/`20`, TMP color `(1,1,1,1)`, shader outlined bitmap, padding 5. Bước ECS trực tiếp 15 tick đo vị trí `(6,-4)` → `(6.4,-4)`, quãng lùi 0,4000001, HP không bị trừ thêm. Refresh presentation lặp giữ ImpactCount 2 → 2. [Ảnh kiểu chữ](Evidence/EnemyDamage-WhiteOutline.png) và [frame sau khi cho player loop chạy ngắn](Evidence/EnemyDamage-CombatFrame.png) xác nhận chữ trắng/viền đen; fixture không phải trận realtime hoặc phép đo hiệu năng, không dùng ảnh này chứng nhận renderer quái. Đã thoát Play và bỏ fixture runtime.

Chưa build Player, đo tải lớn hoặc kiểm lại Save/Load toàn trận cho chỉnh sửa này. Nguồn đối chiếu: `SwarmComponents.cs`, `SwarmSimulationSystem.ApplyDamage`, `ActionFeedbackPresentation.RefreshPresentation`, `TextPopupController`, `TextPopup` và `OutlinedBitmapText.shader`.

**03/12/2026 — thông báo huấn luyện và cửa Town Hall:** queued/spawned của ba loại quân dùng sizeScale 0,65. Worker có chuyển động hiển thị từ cửa trước tới vị trí navigation hợp lệ; Town Hall punch scale/lắc nhẹ khi sinh thành công. Shader FootDepth và silhouette cùng nhận dữ liệu presentation, collider/native state của nhà giữ nguyên. [Implementation, thông số và kiểm chứng](../SharedActionBar/README.md#worker-bước-ra-cửa-town-hall-03122026).

## HUD tài nguyên và hiệu ứng nộp kho — 02/12/2026

Trong ProceduralGame, `ResourceHud.prefab` thay cụm Resources dưới HUD. VerticalLayoutGroup xếp ba hàng Gold, Wood, Meat. Mỗi hàng dùng sprite viền trắng có quầng sáng nhẹ và lớp nền xám bán trong suốt bên trong viền. Icon hiện có nằm trong vòng tròn. Số dư dùng MultiTypePixel-RegularSC, với sắc vàng ấm, nâu gỗ sáng hoặc đỏ san hô theo icon. Chữ bay khi nộp kho lấy màu từ ô đích.

Bridge chuyển sự kiện Deposit cùng tọa độ depot và số lượng vào `ResourcesDataUI`. HUD quy đổi tọa độ depot sang Canvas, hiện `+số lượng` và bay theo cung 0,55 giây tới ô tương ứng. Nếu depot ngoài màn hình, điểm bắt đầu nằm ở mép khung nhìn. Số dư hiển thị giữ phần đang bay, sau đó đếm lên trong 0,38 giây khi chữ tới đích. Ví gameplay cập nhật ngay để phục vụ lệnh mua, xây và huấn luyện. HUD gộp các hàng đang đếm với số dư thật và khôi phục tức thì khi load checkpoint. Pool HUD có tối đa 24 chữ bay, các cảnh chưa gắn prefab mới tiếp tục dùng popup tại vị trí nộp.

Đã kiểm qua Unity MCP trong Play Mode ở ProceduralGame. Ba lượt nộp ECS vào Town Hall tăng mỗi loại từ 100 lên 119. Trong lúc chữ bay, ví đã ghi 119 còn giao diện giữ 100. Sau khi chữ đến, từng ô có số trung gian rồi chốt 119. Game View 1920×1080 đã xác nhận ba hàng hiển thị bên dưới cụm nút góc trái. Chưa kiểm riêng kho khác, nộp đồng thời hoặc đo hiệu năng.

## Kiểu chữ nổi dùng chung — 02/12/2026

`TextPopup.prefab` gắn trực tiếp atlas MultiTypePixel-RegularSC và material viền đen 5 texel. Chữ khai thác, sát thương, nộp kho, thông báo huấn luyện và xây dựng cùng dùng một chuyển động bật nghiêng 0,65 giây. Nội dung, màu và vị trí vẫn lấy từ caller. Khung chữ rộng hơn để thông báo dài có thể xuống dòng.

Atlas gốc chứa chữ số và ký tự Latin cơ bản. Khi thông báo cần ký tự ngoài atlas, controller tạo một atlas bitmap động dùng chung trong scene từ chính file MultiTypePixel-RegularSC.otf, ví dụ cho dấu trong “Thiếu gỗ hoặc vàng”. Controller giải phóng atlas động khi scene đóng.

## Chữ nổi trên tài nguyên — 02/12/2026

Mỗi nhịp khai thác thành công hiển thị `+số lượng` theo lượng thực tế thêm vào túi, có tính hệ số nghiên cứu và giới hạn sức chứa. Khung chạm rìu, cuốc hoặc dao gọi `TriggerGatherImpact`. Bridge gọi `GameplaySimulationSystem.TryGatherAtImpact` để xác nhận người làm, mục tiêu, khoảng cách và trạng thái, rồi hiện số tại tài nguyên trong cùng callback. Cừu chỉ cho thịt sau khi bị hạ. Worker legacy cũng cộng trực tiếp ở callback của khung chạm.

Kiểu chữ khai thác dùng atlas bitmap MultiTypePixel-RegularSC hiện có và material `GatherPopupOutline` để tạo viền đen. Nếu shader viền không được hỗ trợ hoặc material trỏ sai atlas, popup dùng material gốc của font. Gỗ dùng xanh lá dịu, vàng dùng vàng mật ong, thịt dùng đỏ san hô. Mỗi popup chọn một hướng trái hoặc phải và hệ số cỡ chữ từ 0,85 đến 1,15. Chữ phóng nhẹ, bay lên theo đường cong giảm tốc rồi mờ dần. Hiệu ứng dùng chung pool, lọc theo viewport, giới hạn và ưu tiên kể cả trong trận đông.

Sau phản hồi chữ chặt cây không thấy, kiểm tra fog theo ô của dân đang thao tác trên lưới pathfinding, cùng lưới dùng để cập nhật tầm nhìn. Popup vẫn bật từ tài nguyên, cao hơn tâm 0,5 đơn vị, với cỡ chữ cơ sở tăng 25%. Shader viền vẽ chữ phía trước geometry của bản đồ.

Nhịp lấy tài nguyên theo tốc độ gốc của clip: 0,6 giây/cú với rìu và cuốc, 0,4 giây/cú với dao khi đang thu hoạch liên tục. Bridge bật `GatherOnImpact` cho trận có worker Animator chạy cả khi ngoài camera. Hệ thống ECS độc lập vẫn có chế độ tính theo `GatherTickTime` để mô phỏng khi chạy thiếu presentation. Hai chế độ dùng chung phép tính lượng thêm và chuyển sang nộp kho, rồi phát event `Gather` cho consumer. Hiệu ứng bật kéo dài 0,65 giây, nghiêng ngẫu nhiên 12–21 độ theo hướng bật, có nảy cỡ chữ và hạ nhẹ cuối cung. Viền dùng bán kính 5 texel trên atlas.

Kiểm tra trong ProceduralGame bằng cách giao dân chặt cây, đào vàng và lấy thịt cừu. Đối chiếu số với lượng trong túi sau mỗi nhịp, gồm nhịp cuối khi túi gần đầy. Ba assembly C# biên dịch thành công bằng Roslyn của Unity. Unity batch thoát trước khi chạy EditMode, nên hình ảnh và hiệu năng trong trận vẫn chờ kiểm chứng.

## Chữ nổi trong giao tranh — 02/12/2026

`TextPopupController` quản lý pool theo scene. Chỉnh **Max Visible** trong Inspector của controller ở scene cần dùng, mặc định 64. Pool tạo thêm popup theo nhu cầu. Khi hiệu ứng hết, controller tắt popup và giữ để dùng lại. Mỗi lượt hiển thị đặt lại vị trí, nội dung, màu, cỡ chữ, hướng trôi và thời gian. Prefab dùng Canvas world-space và TMP, đã bỏ GraphicRaycaster và tắt Raycast Target.

Sát thương và số tài nguyên nộp kho đi qua `GameManager.ShowAmountPopup`. Controller kiểm tra vị trí chữ trong viewport và độ sâu của camera, rồi kiểm tra ô fog ở vị trí đơn vị phát sự kiện. Khi fog bật, chỉ ô Visible được phát số. Các kiểm tra chạy lúc nhận sự kiện, trước khi lấy popup và chuyển số sang chuỗi. Chữ đã phát chạy đến hết hiệu ứng dù camera hay tầm nhìn thay đổi. Thông báo lệnh và huấn luyện dùng `ShowTextPopup` tại vị trí thế giới do caller cung cấp.

Khi đủ chỗ, mỗi sự kiện hợp lệ hiện một popup. Khi đầy, số thông thường bị bỏ qua. Số của đơn vị đang chọn có thể thay số thông thường. Thông báo lệnh được ưu tiên cao nhất. Trong nhóm có ưu tiên thấp nhất đủ điều kiện, controller lấy lại popup cũ nhất. Khi toàn bộ là thông báo lệnh, lệnh mới thay lệnh cũ nhất.

Đã biên dịch Assembly-CSharp bằng Roslyn của Unity và chạy kiểm tra logic C# độc lập với camera, fog, TMP mô phỏng. Đợt 1.000 yêu cầu số liên tiếp tạo tối đa 64 instance trong fixture. Kiểm tra lọc, ưu tiên, hết hạn và reset khi tái sử dụng đạt. Chưa có số đo CPU, GPU hoặc GC trong trận thực.

Để kiểm trong Play Mode, mở ProceduralGame, đặt Max Visible = 2 trước khi Play. Cho nhiều đơn vị nhận sát thương đồng thời, chọn một đơn vị rồi ra lệnh huấn luyện. Quan sát thứ tự thay chữ và số con đang active của controller. Để đo hiệu năng, so sánh cùng camera và chuỗi sự kiện trên Development Build, ghi số chữ đồng thời, frame time p95, GC Alloc/frame và batches.

## Rung nhẹ khi cây bị chặt — 30/11/2026

Tree.prefab bật Shake Amplitude=2,5 độ và Shake Duration=0,22 giây trên SpriteHitFlash. Mỗi Play/Hit bắt đầu lại một chu kỳ góc nghiêng sin giảm biên độ về 0, đồng thời flash trắng vẫn kết thúc sau 0,15 giây. Vàng giữ amplitude=0. Chỉnh hai trường này trên SpriteHitFlash trong prefab cây để áp dụng cho cả menu và gameplay.

Góc _HitShake (radian) nằm trong MaterialPropertyBlock. SpriteEmission, FootDepth và WorldSpriteGlow xoay vertex XY quanh local (0,0), chính là pivot sprite: x′=cos(a)x−sin(a)y; y′=sin(a)x+cos(a)y. Vì vậy pivot tại gốc giữ nguyên, phần ngọn nghiêng; không còn dịch ngang cả cây. SpriteGlow chuyển cùng góc sang quad glow. Không đổi Transform, collider, vị trí Entity hoặc navigation; hoạt ảnh sprite gốc vẫn chạy. Dùng Time.deltaTime nên pause dừng rung; hit lặp khởi động lại; disable/pool reset offset và flash về0.

Đã kiểm qua Unity MCP: menu worker chặt tự nhiên có offset âm/dương và flash, vàng không rung; gameplay ResourceNodeBase.Hit trên material E5 giữ transform/collider, glow đồng bộ, hit lặp/pause/disable và settle về0 đều đạt. Ba shader biên dịch không lỗi. [Log kiểm chứng](Evidence/TreeHitShake/validation.txt). Chưa kiểm Player/full regression hoặc đo GPU mới; vertex dùng sincos và ma trận xoay 2D và property block được cập nhật trong coroutine hit đang có.

**Sửa theo phản hồi giữ gốc:** đã xác nhận pivot của cả8frame Tree1Idle=(96,0). [Probe GPU](../../../Tools/ValidateTreePivotShake.cs) chạy với sprite thanh đứng pivot đáy, hai shader thật SpriteEmission/FootDepth: góc±0,08rad làm ngọn dịch ngược hướng≥13,45px trong khi dải sát gốc chỉ dịch≤0,711px (vùng dải có chiều cao>0; chính pivot(0,0) bất biến theo phép xoay). Đây là fixture256×256, không phải số đo trên ảnh menu. Đã kiểm lại menu hit và gameplay Hit, glow/pause/disable/reset; transform/collider giữ nguyên. [Log sửa pivot](Evidence/TreeHitShake/pivot-rotation.txt). Bằng chứng dịch ngang ở validation.txt bên trên là phiên bản trước, không chứng nhận cơ chế xoay hiện tại.

## Bỏ bụi khai thác màu cam — 29/11/2026

Theo yêu cầu người dùng, `ActionFeedbackPresentation` **không còn phát bụi màu cam khi nhận Gather**. Vẫn tăng `GatherCount` cho chẩn đoán; event và giao dịch ECS giữ nguyên. Đã xóa sprite bụi khỏi atlas/lifecycle; atlas còn bốn glyph impact, nộp kho/research, cargo và Fortify. Flash trắng của cây/vàng vẫn chạy từ animation hit, độc lập với event Gather. Giữ phản hồi impact chiến đấu, nộp kho, research và cargo badge.

[Harness](../../../Tools/ValidateSelectionFeedback.cs) và [log](Evidence/SelectionFeedback/integration.txt) đã kiểm hai Gather wood/gold không tăng số pulse, Deposit vẫn tăng pulse. [Kiểm hồi quy flash](Evidence/SelectionFeedback/ResourceFlash/integration.txt) xác nhận worker gather-hit trên cây/vàng vẫn đặt flash, depth giữ material/amount, disable reset; GPU flash và fog vẫn đúng. Harness E6 cũ cập nhật kỳ vọng không có bụi và danh sách owned sprites; chưa chạy lại toàn bộ harness E6 hoặc Player. Mô tả bụi trong các phần bên dưới giữ làm lịch sử E6.

## Sửa flash cây/vàng bị chiều sâu ghi đè — 29/11/2026

**Nguyên nhân đã tái hiện trong Unity:** `TriggerGatherHit` → bridge → `ResourceNodeBase.Hit()` vẫn gọi được `SpriteHitFlash`. Component đổi material sang `Custom/SpriteFlash`, nhưng `WorldDepthPresentation.LateUpdate` gán lại `RTS/Presentation/FootDepth` mỗi frame. FootDepth trước đó không hỗ trợ flash. Đã quan sát trực tiếp chuỗi material `FootDepth → SpriteFlash → FootDepth` qua Hit và refresh depth; hiệu ứng mất trước khi được vẽ.

**Đã sửa:** FootDepth nhận `_FlashColor`/`_FlashAmount`, trộn RGB sang trắng sau fog/alpha/depth stipple. `SpriteHitFlash` dùng `MaterialPropertyBlock` khi material hỗ trợ hai thuộc tính, không đổi shared material. Mỗi lần cập nhật đọc lại block trước khi ghi để giữ dữ liệu depth/fog. Material legacy chưa hỗ trợ flash vẫn dùng nhánh đổi material cũ. Coroutine 0,15 giây dùng thời gian game; hit lặp khởi động lại, disable/pool trả amount về 0. Không sửa animation event, timer khai thác, cargo hoặc giao dịch ECS.

**Cách thử:** MainMenu → Chơi → chọn dân cho chặt cây hoặc đào vàng trong vùng nhìn thấy. Tài nguyên chớp trắng khi animation đánh trúng, rồi trở lại bình thường. Thử nhiều nhịp; flash không được làm lộ tài nguyên trong fog.

**Bằng chứng Editor:** [harness](../../../Tools/ValidateResourceFlash.cs), [kết quả assert](Evidence/ResourceFlash/integration.txt). Chạy `ResourceFlashValidation.Run()` qua `script-execute` ở ProceduralGame Ready, Play paused; cho presentation chạy hơn 0,15 giây rồi gọi `CheckFade()`:

- Worker gather-hit route trên cây và vàng đặt flash=1; refresh depth giữ material và amount. Hit lặp/disable reset đúng; wallet/tick không đổi.
- Probe GPU sprite cây, shader FootDepth thật, 128×128: 1.838 pixel opaque; grayscale trung bình 0,358 → 1,000 khi flash=1; alpha không đổi. Fog đen toàn vùng vẫn không có pixel hiện ra.
- Coroutine qua frame thực trả flash cây/vàng về 0, giữ FootDepth. Nhánh legacy dùng SpriteFlash và khôi phục material gốc khi disable.

Đây là kiểm chức năng/render có fixture, chưa phải playtest tự nhiên toàn trận. Chưa chạy lại Player, Save/Load/full regression hoặc đo CPU/GC/draw calls. Kết quả lịch sử E6 bên dưới không phải kết quả chạy lại cho bản sửa này. Nguồn đối chiếu: `SpriteHitFlash`, `FootDepth.shader`, `WorldDepthPresentation.RefreshPresentation`, `WorkerUnit.TriggerGatherHit` và harness.

Ngày kiểm: **24/11/2026**. **DONE trong phạm vi implementation và Unity Editor**, theo [BuildPlan E6](BuildPlan.md#e6--phản-hồi-hành-động-và-nghiên-cứu). Chưa nghiệm thu thẩm mỹ bởi người chơi hoặc đo Windows Player E6; không đóng G3/G5. Bước kế tiếp là E7.

## Mục tiêu và phạm vi

Giúp người chơi nhận ra hit, nhịp khai thác, nộp kho và research hoàn tất bằng tín hiệu ngắn. `ActionFeedbackPresentation` chỉ đọc kết quả ECS; không áp damage, cộng tiền, debit hoặc tính lại modifier. Scene procedural được root cấp dependency; `SampleScene` giữ đường legacy.

Đã triển khai:

- Dấu impact nhỏ ở vị trí mục tiêu: trắng ở đầu, chuyển xanh cho quân ta hoặc cam đỏ cho phía địch, mờ dần trong 0,23 giây. Flash thân Unit và popup damage sẵn có tiếp tục hoạt động; E6 không gọi lại flash hoặc damage của Unit. Native enemy dùng dấu impact này, không tạo GameObject cho từng enemy.
- Bụi khai thác dạng pixel trong 0,32 giây; vòng nộp kho màu vàng trong 0,6 giây.
- Vòng research trong 0,9 giây và thông báo HUD trong 5 giây. Archery ghi rõ mở Archery Range/Archers; Outposts ghi rõ mở tháp phòng thủ. Toast dùng Canvas order 3100, trên cây công nghệ order 3000, không nhận raycast.
- Hàng đang mang là glyph thùng hàng cạnh tay, đổi màu theo wood/gold/meat. Cargo tăng kích thước glyph từ 0,23 lên 0,32 world unit; đây là dấu nhận biết upgrade, không phải mô phỏng số thùng bằng lượng hàng.
- Tower đã Fortify có dấu gia cố vàng. Công trình chết hoặc worker đã nộp hàng không giữ badge.

Không thêm tech, prefab gameplay, dependency package hoặc thay Unity/render pipeline. Glyph được tạo bằng code pixel và shader Resources; không cần asset hình ngoài.

## Dữ liệu và nguồn authoritative

| Dữ liệu | Điểm phát/đọc | Ý nghĩa |
|---|---|---|
| `GameplayEventKind.Gather` | `GameplayEconomyJob`, sau khi cập nhật `Carried` | Một nhịp khai thác thực sự hoàn tất, vị trí node |
| `Deposit` + `Position` | Cùng nhánh cộng `PlayerWallet` và xóa cargo | Giữ Amount/ResourceType/Entity cũ, thêm vị trí depot tại giao dịch |
| `ResearchComplete` | `TickResearch`, ngay khi commit `UnlockMask` | `Entity` là TownHall đã hoàn tất; `RequestId` là index catalog của tech, tra bằng `GetTechnologyId` |
| `PresentationImpact` | `SwarmSimulationSystem.ApplyDamage`, mỗi hit hợp lệ có Amount > 0 | Vị trí và faction của mục tiêu trước khi cleanup; không suy hit từ projectile animation |
| `GameplayWorker.Carried`, `ResourceType` | Snapshot read-only | Trạng thái badge hiện tại; không phát VFX theo chênh lệch snapshot |
| `IsUnlocked` + `GameplayKind.Tower` | Research service và actor snapshot | Dấu Cargo/Fortify hiện tại |

Các giá trị enum cũ giữ thứ tự; hai loại mới được nối cuối. `SwarmGameBridge` vẫn là bên duy nhất dequeue `GameplayEvent`, rồi chuyển bản sao qua `PresentationEvent`. Consumer không giành queue với xử lý training/construction/deposit hiện có. Nhánh queue cũ và damage accumulation không đổi công thức.

`PresentationImpact` dùng managed queue trên main thread, cấp trước 256 phần tử và không vượt 256. Capture mặc định tắt, chỉ consumer E6 bật. Đây là dữ liệu hiển thị trong `RTS.DOTS`, không tham chiếu `Unit`, `GameManager` hoặc lớp gameplay MonoBehaviour. Reset xóa queue; consumer destroy tắt capture và xóa phần chưa đọc.

## Luồng xử lý và thuật toán

1. Root inject bridge/game/fog/camera/research/palette/native renderer và HUD Canvas, sau khi các dependency đã initialize. Khởi tạo lại với bridge hiện tại không đăng ký listener lần hai.
2. Event gameplay được chuyển đúng một lần ở bước dequeue. Consumer chọn pulse trống; snapshot lặp chỉ cập nhật trạng thái badge. Impact được drain một lần trong presentation refresh.
3. Pool cố định theo `TransientVfxBudget` của palette, mặc định **32**, cho phép cấu hình 0–128. Mỗi slot tái sử dụng một SpriteRenderer; không Instantiate/Destroy khi phát hit. Khi đầy hoặc ngoài vùng nhìn, bỏ VFX, không trì hoãn để phát lại sau.
4. Tuổi pulse/toast dùng delta thời gian gameplay, dừng khi Time.timeScale = 0, simulation pause hoặc match terminal. Pulse tăng nhẹ kích thước, nhích lên tối đa 0,18 world unit và giảm alpha; không dịch transform/collider của actor.
5. Badge lấy từ registry của GameManager và snapshot của các actor còn sống/targetable. Tối đa **128** badge trên màn hình; slot thừa bị disable mỗi refresh. Không giữ tham chiếu worker đã trả pool hoặc Entity từ trận cũ.
6. CPU kiểm camera/current visibility trước khi phát; shader dùng fog texture/bounds của native renderer để chặn từng pixel ngoài vùng đang nhìn thấy. Explored-only không hiện pulse/badge. Sorting order 99, hình nhỏ và thời gian ngắn; không đổi projectile renderer, shader E5, material/MPB hoặc pivot của Unit.
7. Hủy component/scene gỡ listener, tắt capture, xóa buffer và hủy material, texture, 5 Sprite, pool view và toast do E6 sở hữu. Shader Resources là shared asset, không bị hủy. Trận mới khởi tạo counters, badges và thông báo trống.

Giới hạn là **tối đa một pulse cho mỗi event đã chuyển**, trong phạm vi ngân sách và visibility. Khi quá tải có thể thiếu tín hiệu hình ảnh; không có việc nhân đôi damage/debit hoặc phát bù event đã bỏ.

## Cách chạy và kiểm thử

Mở `Assets/Scenes/ProceduralGame.unity`, Play. Cho worker khai thác/nộp kho; kiểm thùng hàng cạnh tay và biến mất khi nộp. Cho quân giao chiến, quan sát dấu impact ngắn. Research sáu tech; hoàn tất khi cây đang mở hoặc đóng, kiểm thông báo và dấu Cargo/Fortify. Pause rồi resume, phá Tower/TownHall và bắt đầu trận mới để kiểm cleanup.

Fixture có thể chạy bằng `script-execute`, full class `GameExperienceE6Validation` từ `Tools/ValidateGameExperienceE6.cs`:

- `Run`: cần trận mới Ready, Play và Editor paused. Dùng tick ECS 0,1 giây, node/vị trí/cargo fixture và funds test; đẩy elapsed research tới sát completion rồi để `TickResearch` commit. **Không phải trận tự nhiên, không phải benchmark**.
- `GpuProbe`: camera/layer riêng và shader thật; kiểm faction tint, alpha và mask hai nửa ảnh.
- `Pause` → Editor step → `CheckPause`; `DestroyComponent` → step → `CheckDestroyAndMenu`; step → `NewMatch` → step → `CheckNewMatch` → `FogAndPool`; `ActiveUnload` → step → `CheckLegacy`.
- `FortifySetup` → step → `FortifyCapture`: probe hình ảnh riêng với unlock mask fixture và Tower thực, không phải bằng chứng hoàn tất nghiên cứu. Luồng hoàn tất thật nằm ở `Run`.

Các fixture chỉ sửa trạng thái Play, không lưu seed, scene hoặc prefab test vào dự án. Thoát Play sau khi chạy.

## Kết quả đã kiểm

| Hạng mục | Kết quả và bằng chứng |
|---|---|
| Regression | **84/84 EditMode PASS**, 0 fail/skip, 6,6024524 giây; gồm 3 test mới về giao dịch/event/impact. [JSON](Evidence/E6/editmode-result.json) |
| Đồng bộ lặp | Initialize lặp giữ 1 listener; 20 snapshot không phát lại, không đổi wallet/tick/RNG hoặc tăng số material. [Integration](Evidence/E6/integration.txt) |
| Khai thác/nộp | Event gather một lần; cargo badge hiện; giao dịch nộp amount 1 làm wallet +1 đúng một lần và xóa badge. [Integration](Evidence/E6/integration.txt) |
| Research | Sáu completion authoritative, xen kẽ cây mở/đóng; debit đúng cost; snapshot lặp không phát lại. Base gathering profile không đổi, queue đã có duration 500 giữ nguyên, projectile đang bay damage 17 giữ nguyên. [Integration](Evidence/E6/integration.txt) |
| Damage/ngân sách | Hit 7 làm HP −7 và 1 impact. Burst 300 hit làm HP −300; queue hình ảnh chỉ nhận 256, pool giữ 32/32, 234 pulse bị bỏ trong fixture có hiệu ứng trước đó. [Integration](Evidence/E6/integration.txt) |
| GPU | Màu ta (0,451; 0,851; 1), địch (1; 0,4; 0,22), alpha giảm đúng; nửa fog bị chặn, nửa visible hiện. [Probe](Evidence/E6/gpu-probe.txt) |
| Vòng đời | Menu pause + step giữ age/color/toast/clock; destroy component giải phóng owned IDs; new match reset; fog zero visibility ẩn cargo; pool trả/reuse đúng instance không giữ badge; direct unload sang SampleScene không giữ consumer/capture. [Lifecycle](Evidence/E6/lifecycle.txt) |
| Công trình chết | Tower được bind thật có Fortify badge; health 0 làm badge biến mất. Test EditMode kiểm TownHall chết không phát research completion. [Integration](Evidence/E6/integration.txt) |

Ảnh world dùng camera 1920×1080; ảnh HUD là Game View thực 1280×720. Các vòng trắng chồng ở ảnh stress là nhiều completion/hit được ép trong cùng fixture khi simulation pause, không phải cách research diễn ra trong trận bình thường.

![Cargo và bụi, frame đầu pulse](Evidence/E6/gather-cargo.png)

![Fortify trên Tower, probe sau một Editor frame](Evidence/E6/fortify-close.png)

![Thông báo trên cây đang mở](Evidence/E6/research-tree-open.png)

![Thông báo khi cây đóng, fixture stress](Evidence/E6/research-tree-closed.png)

## Hiệu năng và giới hạn

Chỉ xác nhận giới hạn pool 32 transient/128 badge và buffer impact 256 bằng fixture. Tái sử dụng view, không tạo material mỗi refresh đã kiểm; **chưa đo GC/frame, draw calls, p95 hoặc Windows Release E6**. Thời gian test runner ở trên không phải frame time.

Badge là glyph pixel giản lược, không thay animation hoặc model mang hàng. Fortify thể hiện bằng dấu gia cố; không đổi sắc đạn hay damage của projectile đang bay. Các glyph tự ẩn ngoài camera/fog; cap có thể bỏ hiệu ứng lúc giao chiến đông. Cần người chơi nghiệm thu độ nổi bật và đo cùng workload Release ở E10/G5, không suy test synthetic thành đạt budget Player.

Unity cuối được trả về ProceduralGame seed 1, scene sạch ngoài Play/pause/compile; xem [trạng thái cuối](Evidence/E6/final-editor-state.txt). [Fingerprint nguồn](Evidence/E6/source-fingerprint.json) là hash source/config, không phải Player build.

## Nguồn đối chiếu

- [Build plan](BuildPlan.md), [E5 ownership/depth/fog](E5-DepthOcclusion.md).
- [DOTS gameplay](../DOTSGameplay/Architecture.md), [DevelopmentGuide](../DOTS/DevelopmentGuide.md), [Research tree UI](../Progression/ResearchTreeUI.md).
- Code dự án: `GameplayEconomyJob`, `GameplayResearch.TickResearch`, `SwarmSimulationSystem.ApplyDamage`, `SwarmGameBridge.SynchronizeGameplay`, `GameSceneCompositionRoot`, `ActionFeedbackPresentation`, `E6Feedback.shader`.
- Source URP đang cài: `Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl`, đặc biệt `SetUpSpriteInstanceProperties` và `unity_SpriteColor`. Kiểm GPU thực tránh trường hợp SpriteRenderer có color/alpha nhưng shader bỏ qua chúng.

## Trữ lượng, lệnh khai thác và phản hồi nộp hàng (30/12/2026)

### Mục tiêu và phạm vi

Trong gameplay DOTS, trước đây cừu có thể cho thịt vô hạn và mỏ ngoài Frontier Economy không có giới hạn. HUD đổi số ngay, nơi nhận hàng phát vòng tròn. Thay đổi này giới hạn nguồn cung và giúp người chơi đối chiếu việc phân công và khoản vừa nhận. Không thay đổi sức mang, giá hoặc trữ lượng cây.

### Dữ liệu và thuật toán

- Trong Assets/Game/DOTS/Integration/GameplayGameBridge.cs, DefaultStock cấp 100 thịt hoặc 300 vàng. EnemyWaveManager.Outposts.cs cấp 700/1200 cho mỏ giàu cấp 1/2 khi tạo bản đồ mới. GameplaySimulationSystem.CollectResource giới hạn lần lấy cuối bằng RemainingStock và cho phép về kho khi chưa đầy. Mỏ cạn dùng ExhaustedGold, thịt cạn tắt GameObject để bỏ hình, bóng và collider, giữ Entity cho tham chiếu và bản lưu. SheepUnit.IsClaimed loại nguồn đã cạn. Không tự săn cừu khác khi hết thịt.
- SaveLoad/Core/SaveValidator.cs cho phép thịt hữu hạn với Richness bằng 0. SaveLoad/Integration/BridgeSaveRestore.cs giữ số dư kể cả 0 nếu InitialStock dương. Với bản lưu cũ có InitialStock bằng 0, cấp trữ lượng mặc định cho thịt và vàng vì không biết lượng đã lấy trước đó.
- DOTS/Runtime/GameplayEconomyJob.cs ghi Source là kho trước khi xóa Depot. Bridge đọc đúng công trình và cộng số dân người chơi còn sống theo ResourceType cho hai pha Gathering và Depositing trong vòng đồng bộ có sẵn. Scripts/UI/ResourcesDataUI.cs hiển thị tối đa bốn chân dung mỗi hàng và phần dư dạng +N. Số tăng chạy 0,32 giây từ giá trị đang thấy, chi tiêu và reset cập nhật ngay. Ví ECS có hiệu lực tức thì.
- Scripts/Managers/GameManager.cs dùng Scripts/Utils/TextPopupController.cs và TextPopup.cs để hiện số kèm icon trong tầm nhìn khi bật Gathering numbers. Cùng vị trí và icon trong 65% đầu vòng đời được gộp. Scripts/Units/TownHall.cs dùng nhịp nảy 0,34 giây, không nhuộm đỏ hay lắc như khi trúng đòn. ActionFeedbackPresentation.cs giữ âm thanh và bỏ vòng tròn nhận hàng.
- Scripts/UI/PointToClick.cs tái sử dụng một dấu lệnh pixel trong 0,5 giây. Cây, vàng và thịt dùng SpriteHitFlash với _SelectionPunch ở shader FootDepth, SpriteEmission và SpriteFlash trong 0,28 giây, không co giãn collider. MenuPlate và GameFlowMenu.Settings giữ viền, ResearchTreeBloom giảm cường độ menu khi focus từ 3,2 còn 1,95, mức nghỉ 1,45. SharedCommandButton giảm phần sáng cộng thêm khi hover.

### Chạy và đối chứng

Mở ProceduralGame trong Unity, phân công 3 rồi 5 dân vào vàng, kiểm tra mặt dân và +1, đổi lệnh và trú đêm. Nhấn mặt đất rồi từng loại tài nguyên. So sánh viền và nền nút trước và trong hover. Cho hai dân về cùng kho, kiểm tra chữ nổi, icon, số ví cuối và so với hiệu ứng trúng đòn. Lưu và tải trước và sau khi nguồn cạn. Dùng EditMode LastPartialLoadCreditsReceivingDepotOnce và FiniteResourceStockRoundTrips để đối chiếu số dư và khoản nộp. Đo CPU và GC.Alloc trong Unity Profiler khi nhiều dân nộp cùng lúc, tách khung đầu tạo icon khỏi các khung dùng lại. Chưa có số đo hiệu năng hay kiểm chứng Web cho thay đổi này.

### Kết quả Editor ngày 30/12

Unity TestResults.xml ghi 321/321 EditMode DOTS và SaveLoad đạt trong workspace, gồm chuyến cuối của vàng/thịt và round-trip số dư. Lượt này chạy trước tinh chỉnh giao diện cuối. Trong Play Mode, đặt một mỏ và một cừu còn 3, ra lệnh cho dân rồi quan sát hai nguồn còn 0, Claims bằng 0, GameObject cừu tắt, ví và HUD vàng/thịt cùng từ 100 lên 103. Dùng MCP gọi riêng hiệu ứng nộp để chụp chữ +10 kèm gỗ và ba mặt dân trên hàng vàng ở 1920×1080. Đặt điểm xuất phát cao hơn đỉnh sprite 0,82 đơn vị để tránh thanh máu. Reload script giữa trận gây lỗi tham chiếu trong các hệ thống đang chạy, không tái hiện khi vào lại Play Mode từ đầu.

### Dấu di chuyển và điểm bật số nộp hàng (30/12/2026)

Thay việc thu nhỏ toàn bộ hình bằng bốn mũi tên dùng chung sprite trong Scripts/UI/PointToClick.cs. Tâm vàng đứng yên. Trong 40% đầu của 0,5 giây, khoảng cách từ mỗi mũi tên đến tâm giảm từ 0,74 còn 0,21 đơn vị theo bình phương thời gian. Sau đó mũi tên nảy nhẹ rồi mờ trước tâm. Các renderer và atlas tạo một lần, lệnh kế tiếp đặt lại thời gian và vị trí.

Trong GameManager.ShowDeposit điểm bật số đổi từ phía trên thanh máu sang 56% chiều cao bounds của SpriteRenderer. Vàng và thịt lệch trái/phải 38% bề rộng, gỗ ở giữa. TextPopup.Show không đặt lại độ nghiêng, hướng hoặc kích thước nữa nên dùng đúng chuyển động ngẫu nhiên của số sát thương và khai thác. Vẫn gộp hai lần nộp cùng loại gần nhau ở cùng kho. Thử trong ProceduralGame, nhấn liên tiếp và quan sát điểm ghim, so sánh các lần nộp ở nhiều hướng và mức zoom. Có thể dùng Profiler kiểm GC.Alloc sau lần đầu tạo marker. Chưa đo hiệu năng.

Trong trận Slot 1 đã tải, kiểm tra tại các mốc 0%, 20%, 40%, 53% vòng đời cho khoảng cách 0,74 / 0,6075 / 0,21 / 0,285. Lần gọi thử ShowDeposit với 10 gỗ cho điểm gốc nằm trong bounds, độ lệch ngang 0,642 và góc ban đầu 19,6 độ. Đây là một mẫu ngẫu nhiên. Ảnh Game View MCP cho thấy chữ và icon ở thân tháp, mũi tên hướng vào tâm vàng.

### Giảm sáng hover menu

ResearchTreeBloom.SetIntensity giảm độ phát sáng khi hover hoặc focus nút menu từ 1,95 xuống 1,65. Giữ mức nghỉ 1,45 và màu nền. Play Mode qua Unity MCP, mở Continue và gọi OnPointerEnter ở Slot 1. Đọc _EmissionIntensity từ MaterialPropertyBlock cho kết quả 1,65 / 1,45 / 1,45. Cả ba slot hiển thị ngày và seed. SaveCodec nhận thêm mã cấu hình schema 13 ngay trước chỉnh sửa UI vì Editor tính lại mã mỗi khi đổi script. Chưa đo độ sáng màn hình hoặc kiểm tra trên Web.

### Phản hồi công trường, HUD và biển ngoài bản đồ

- Trước đây búa chỉ diễn hoạt trên dân. Trong `Animations/Pawn/PawnInteractBuild.anim`, khung chạm 0,1 giây mỗi vòng 0,3 giây gọi `WorkerUnit.TriggerHammerImpact`. Dân đang xây lấy công trình từ GameplayWorker.Structure qua bridge. `Scripts/Utils/ConstructionFeedback.cs` dùng SpriteHitFlash.PlaySelection và luân phiên hai cặp bụi từ `Resources/WorldEffects`. Tâm gỗ thấp hơn tâm sprite móng 29,5% chiều cao. Bán kính bằng 34% chiều rộng. Giới hạn điểm phát về phía dân trong 58% bán kính. Việc đổi sprite giữa chừng không dời tâm gỗ. Các khung Dust_01 và Dust_02 chạy 17 hình/giây, tự tắt sau 8 và 10 hình. Không cộng tiến độ xây từ sự kiện.
- Trước đây Town Hall và đồn rival vẽ hai kiểu thanh riêng. `Scripts/UI/StructureHealthBar.cs` dùng chung khung đồng, vạch mỗi 25%, màu theo máu và vệt vàng lùi 55% chiều dài/giây. Đồn giữ màu khi có khiên. Nhà thường hiện thanh khi được chọn hoặc mất máu sau khi xây xong. Kiểm tra ở 100%, 50%, dưới 25%, lúc phá hủy và khi đồn bị sương che.
- Trong `DOTS/Integration/ResearchTreeGraphic.cs`, SweepTime tăng từ 0,23 lên 0,78 giây, đầu sáng đi theo SmoothStep, vầng sáng mờ ở hai đầu. ResearchTreeLayout nhân độ trễ giữa tầng với 2,45. ResearchTreePanel đồng bộ thời điểm bật nút với lúc vệt sáng tới đích. Thử mở khi đã nghiên cứu nhiều tầng, đóng giữa chừng, mở lại và nâng cấp nhánh kép.
- RivalDiplomacyView chuyển thông báo từ 116 xuống 304 đơn vị canvas tính từ đỉnh, dưới tài nguyên và Recall. Thẻ cao 96 hoặc 142 khi cần lựa chọn, hiện dần trong 0,34 giây theo thời gian thực. WaveProgressUI dùng vị trí ngang -71 khi ẩn biểu tượng địch và giữ tọa độ gốc khi hiện. Kiểm tra thông báo ngắn, cống nạp, thưởng vùng và đồng hồ ba chữ số.
- Trước đây ngoài tilemap thiếu nền. ProceduralMapAuthoring.DecorateCoast dùng sprite ô nước làm nền dưới bản đồ. CameraController giới hạn tâm trong bản đồ, mở rộng nền mỗi phía theo nửa khung nhìn cộng hai đơn vị. Lưới đường đi, vùng nhìn và minimap giữ kích thước cũ. Vùng chưa khám phá trong bản đồ vẫn đen. Rải đá theo hạt giống riêng trên lưới bước 5, xác suất 45%, loại vị trí có cỏ trong 3×3 ô. Bốn prefab WaterRock có 16 khung chạy 8 hình/giây bằng SceneryFlipbook, không có collider.

Đối chứng trên ProceduralGame, Play Mode seed 1 ở 1920×1080. Đặt zoom 15 và đưa tâm camera tới bốn góc, cả bốn điểm ngoài cùng nằm trong nền nước. Có 166 đối tượng đá thuộc đủ bốn biến thể. Khi xây Barrack đã quan sát bốn đối tượng bụi hoạt động cùng lúc. Dùng Profiler theo dõi SceneryFlipbook.Update, số renderer và GC Alloc khi xây nhiều nhà. Chưa đo chi phí Player hoặc kiểm tra WebGL.
