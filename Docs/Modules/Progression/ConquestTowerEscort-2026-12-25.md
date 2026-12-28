# Kiểm tra Tower công thành và mốc 24 node Conquest

## Tổ chức thi công

Lần trước bot giao một lệnh xây, sau đó không kiểm tra công trường còn dân làm việc. Bản kiểm tra đầu ở seed 1 xác nhận cử dân thay được và giữ tiến độ sau khi mất người. Cử liên tiếp tới công trường xa có thể làm suy yếu kinh tế. Seed 1 cần chín lượt thay dân trước khi xây xong ngày 14. Tower đã mất cơ hội bắn khi đồn gần đó bị phá từ trước.

Trong [kịch bản hiện tại](../../../Tools/PlaytestConquest.cs), bot chọn ô đã khám phá, kiểm tra footprint và đưa một dân tới điểm có đường đi trước khi đặt móng xa. Cần ít nhất ba quân trong bán kính tám đơn vị để bố trí công trường công thành. Quân ưu tiên địch gần Tower khi hộ tống. Trong ban ngày, bot kiểm tra lại công trường sau mỗi sáu giây mô phỏng. Khi không còn dân đang xây hoặc đang trú và có lệnh xây để quay lại, bot tìm dân thay có đường đến công trường bằng `TryLogisticsRoute`. Bot giới hạn tổng số lần giao dân cho một Tower là bốn và dừng cử thêm nếu đã chuyển sang đồn khác. Lệnh `SendToBuild` dùng lại tiến độ xây sẵn có. Quy tắc người chơi tự chỉ định công trình cho dân vẫn giữ nguyên.

## Chạy lại

Vào Play Mode từ scene `ProceduralGame`, dùng Unity MCP `csharp-exec` chế độ class với `ConquestTrial.Run`, lần lượt truyền seed 0, 1 và 1543. Dùng giá trị mặc định `fresh=true`, `limit=15`, `seconds=265`, `siegeTower=true`, timeout 285 giây. Tốc độ đặt 21 lần. Bot dùng lệnh thật và chi ngân sách thông thường. Bot có quyền đọc vị trí ECS để đánh giá mục tiêu. Tắt autosave trong mỗi lượt. Kết thúc ở Victory, Defeat hoặc bình minh ngày 16. Số phát dựa trên `GameplayActor.Strikes`; số node dựa trên mask hoàn thành. Là kiểm tra kịch bản trên Editor, chưa đo hiệu năng bản Player.

## Lượt đầu

Lượt đầu áp giá và yêu cầu 24 node, chưa áp thưởng tốc độ theo số đồn và chưa giới hạn giao dân thay.

| Seed | Node | Đồn đã phá | Hoàn thành Tower | Phát Tower |
|---|---:|---:|---|---:|
| 0 | 22/50 | 3/4 | Chưa | 0 |
| 1 | 20/50 | 3/4 | Ngày 14 | 0 |
| 1543 | 20/50 | 3/4 | Chưa | 0 |

[Seed 0](Evidence/Conquest24-0.txt) · [Seed 1](Evidence/Conquest24-1.txt) · [Seed 1543](Evidence/Conquest24-1543.txt)

## Lượt xác nhận

| Seed | Chiến thắng | Đêm trọn vẹn đã qua | Node khi thắng | Tower hoàn thành | Phát Tower |
|---|---|---:|---:|---|---:|
| 0 | Đêm 13, giây 58,6 | 12 | 26/50 | Ngày 6, một dân | 0 |
| 1 | Ngày 14, giây 103,0 | 13 | 24/50 | Chưa ghi nhận | 0 |
| 1543 | Ngày 14, giây 44,3 | 13 | 26/50 | Chưa ghi nhận | 0 |

Cả ba lượt phá đủ bốn đồn, mở Army of Giants và giữ Town Hall ở 1.200 HP. Seed 0 phá đồn mục tiêu từ ngày 5, trước khi Tower hoàn thành. Hai seed còn lại đặt móng ngày 12 khi bao vây thành trì. Kết quả thắng trong 15 đêm đạt trên ba lượt đo này. Số phát bằng 0 chưa cho thấy Tower đóng góp vào các chiến thắng.

[Seed 0](Evidence/ConquestTowerEscort-0.txt) · [Seed 1](Evidence/ConquestTowerEscort-1.txt) · [Seed 1543](Evidence/ConquestTowerEscort-1543.txt)

## Kiểm tra giao diện tiếng Anh và khai thác

Trước đây Monk nằm giữa hai nút đỏ, màn kết quả trộn hai ngôn ngữ và mục tiêu phụ vẫn mô tả sinh tồn trong Conquest. Trong `Assets/Game/Prefabs/UI/SharedActionBar.prefab`, đổi thứ tự con của Production để HorizontalLayoutGroup xếp Worker F, Archer Q, Warrior E, Monk G, Lancer R. Giữ nguyên liên kết lệnh, phím và màu. Khi chưa có công trình tương ứng, nút vẫn ẩn. [Ảnh đêm 5](Evidence/TrainingEnglish.png).

MainMenu, DefeatPanel, GameManager, SharedActionBar, ExpansionHud, ExpansionCommandService, DawnReportPresentation và MatchReportService dùng tiếng Anh cho nội dung người chơi thấy. Trong `Assets/Game/DOTS/Integration/MatchSession.cs`, Victory lấy ngày và pha từ DayNightCycleManager, số node đã mở từ ConquestResearch.Completed và tổng số từ GameplayResearch.TechnologyCount. E10ReleaseValidation kiểm tra chuỗi mới. SaveContentCatalog giữ hai mã nội dung v4 trước thay đổi. Không đổi giá hoặc điều kiện mở node.

Trước đây ResourceNodeBase.Hit gọi Animator.SetTrigger cả khi controller của vàng thiếu Hit. Trong `Assets/Game/Scripts/Resources/ResourceNodeBase.cs`, kiểm tra tên và kiểu Trigger khi gặp controller mới, lưu kết quả cho các lần sau và vẫn chạy SpriteHitFlash. Kiểm tra bằng cách cho dân lấy vàng và gỗ rồi so số lần xuất hiện của `Parameter 'Hit' does not exist` trong Editor.log trước và sau trận. Chưa đo chi phí CPU hoặc FPS.

Chạy Tools/PlaytestConquest.cs qua Unity MCP trong ProceduralGame với seed 0, limit 19, seconds 264 và chụp Game View ngày 2, đêm 5, ngày 10. [Log](Evidence/EnglishUI-0.txt) và [màn thắng](Evidence/VictoryEnglish.png) ghi nhận ngày 15 sau 4,4 giây ban ngày, 4 đồn bị phá, 29/50 node, Town Hall còn 1200 HP. Bot chưa đặt móng Tower nên không đo được khả năng bắn. Số cảnh báo Hit giữ nguyên 1200 từ đầu tới cuối trận. Đây là một lượt kiểm tra giao diện, chưa kiểm tra lại việc nạp save cũ.

## Kiểm tra lấy phát bắn đầu

Chạy thêm seed 0 với `letTowerLead=true`, `limit=8`, `seconds=165`. Bot giữ quân ở rìa đồn đầu hoặc cho đánh các mối đe dọa gần công trường, đồng thời chọn ô trong tầm dự kiến của Tower tới lõi. Móng đặt ngày 6, giao dân thay ngày 7 và tháp dựng xong ngày 8. Đồn đầu đã mất trước khi tháp khai hỏa. Dừng ở bình minh ngày 9 với 10/50 node, một đồn đã phá và 0 phát. Lượt này xác nhận dân thay hoàn tất Tower trong trận, còn tác dụng bắn của Tower trong các chiến thuật đã đo vẫn chưa quan sát được. [Log](Evidence/ConquestTowerFirstShot-0.txt)

## Chạy lại sau cập nhật âm thanh Tech Tree

Chạy `ConquestTrial.Run` trong Unity Editor qua MCP với `limit=23`, `seconds=279` và timeout 295 giây. Kịch bản bổ sung số lần đổi việc sau 10 giây Idle với lệnh khai thác còn hiệu lực và số lần gần như đứng yên sau 12 giây có lệnh di chuyển. Hai chỉ số đo hai trạng thái khác nhau. Bản cập nhật kịch bản thử thêm các ô xây Tower kề đường địch đã đi. Có ảnh Game View ở đêm 5, khi đo được lần đầu khai hỏa và lúc kết thúc.

Trong `Assets/Game/DOTS/Runtime/GameplayActorJobs.cs`, A* trước đây chỉ ghép vị trí chính xác vào đường đi khi tới tâm ô đích. Điểm đứng làm việc có thể hợp lệ ngay cả khi tâm ô bị chặn. Nay kiểm tra đoạn cuối tối đa 1,5 ô từ điểm đã tìm được, chia đoạn theo bước 0,1 ô và kiểm tra `SwarmMath.Fits` tại mỗi mẫu. Khi đoạn đi bị chặn, giữ đường tới vị trí thay thế đã tìm được. Chưa đo chi phí CPU. Các lần bot đổi việc ở rìa rừng vẫn còn và cần phân biệt với worker không nhận được lệnh mới.

Trong `GameplaySimulationSystem.AxeContact`, nếu các vị trí chặt quen dùng bị vướng, thử nâng thêm 0,22 đơn vị để tránh phần bán kính worker chạm hàng ô bị chặn. Điều kiện nhận gỗ tiếp tục dùng chính điểm đứng này. Lượt tái hiện riêng trên seed 0 giao worker chặt cây tại (-15,48 / -12,35). Trước sửa worker dừng Idle gần (-14,50 / -12,43) và không lấy được gỗ. Sau sửa worker di chuyển tới cạnh gốc, vào Chopping và mang được 18 gỗ trong cửa sổ đo khoảng 13 giây mô phỏng.

Các lượt thử trước khi thêm điểm đứng cho rừng dày:

| Seed | Kết quả | Node lúc dừng | Tower | Đổi việc |
|---|---|---:|---|---:|
| 0 phòng thủ | Ngày 24 còn 1 đồn | 43/50 | Xây ngày 7, bắn 25 lần | 19 |
| 0 phòng thủ lần 2 | Ngày 24 còn 1 đồn | 43/50 | Chưa đặt móng | 17 |
| 0 công thành | Thắng hoàng hôn ngày 13 | 26/50 | Chưa xây xong | 18 |
| 1 phòng thủ | Thắng đêm 20 | 28/50 | Chưa đặt móng | 21 |
| 1 phòng thủ lần 2 | Ngày 24 còn 2 đồn | 39/50 | Chưa đặt móng | 29 |
| 1543 công thành | Thắng ban ngày ngày 13 | 25/50 | Chưa xây xong | 5 |

[Log phòng thủ seed 0](Evidence/ConquestQA-0-defense.txt) · [Lượt 2](Evidence/ConquestQA-0-defense-retry.txt) · [Log thắng seed 0](Evidence/ConquestQA-0-victory.txt) · [Log thắng seed 1](Evidence/ConquestQA-1-before.txt) · [Lượt 2](Evidence/ConquestQA-1-defense-retry.txt) · [Log thắng seed 1543](Evidence/ConquestQA-1543.txt)

Các lượt sau khi thêm điểm đứng cho rừng dày:

| Seed | Kết quả | Node lúc dừng | Tower | Đổi việc |
|---|---|---:|---|---:|
| 0 | Thắng trước đêm 14 | 28/50 | Hoàn thành ngày 5, bắn 4 lần | 0 |
| 1 | Thắng trước đêm 14 | 26/50 | Đặt móng ngày 6, chưa xây xong | 3 lần săn cừu |
| 1543 | Ngày 24 còn 1 đồn | 43/50 | Đặt móng ngày 6, chưa xây xong | 1 lần săn cừu |

Không có lượt nào trong bảng cuối ghi nhận worker có lệnh đi và đứng gần như yên tại chỗ quá 12 giây theo ngưỡng của bot. Seed 1543 dùng `closeRally=true`. Chạy nối seed 1543 từ bình minh ngày 24 với `fresh=false`, `closeRally=false`, tạm dừng mua công nghệ để bổ sung quân và đánh đồn còn lại. Khi dừng ở bình minh ngày 34 vẫn còn đồn cuối. Cả lượt thắng và lượt chạy nối dùng kinh tế của trận.

Ảnh lúc Tower ở seed 0 bắn lần đầu cho thấy camera lộ một dải xanh ngoài biên fog. Camera trong `Assets/Scenes/ProceduralGame.unity` chuyển màu nền từ xanh sang đen để khớp fog ở rìa bản đồ. Có thể kiểm tra bằng cách đưa camera tới vị trí Tower (-64 / -4).

[Seed 0](Evidence/ConquestQA-0-final.txt) · [Seed 1](Evidence/ConquestQA-1-final.txt) · [Seed 1543](Evidence/ConquestQA-1543-final-segment.txt) · [Lượt chạy nối](Evidence/ConquestQA-1543-resume.txt)

Lượt thắng sau cùng của seed 1543 dùng `siegeTower=true`, `closeRally=false` và sát cánh tiến công đến hết trận. Thắng lúc 5,5 giây ban ngày ngày 13, 26/50 node và Town Hall 1.200 HP. Tower có hai lượt giao dân, chưa xây xong. Bot đổi việc một lần khi săn cừu và không ghi nhận đứng yên với lệnh đi. [Log](Evidence/ConquestQA-1543-victory-final.txt)

Unity MCP xác nhận Camera có màu nền RGBA (0, 0, 0, 1) sau khi nạp lại scene. GameplaySimulationTests và SwarmSimulationTests đạt 175/175, gồm bài mới `WorkerReachesValidDestinationWhenItsCellCenterIsBlocked`.

## Ưu tiên Tower sớm sau bản sửa săn cừu

Chạy `ConquestTrial.Run` với `earlySiege=true`, `siegeTower=true`, `limit=23`, `seconds=279` và timeout 295 giây. Bot tập kết khi có bốn quân, thử xây từ ngày 3 khi có ba Warrior hoặc Archer và đã mở Tower cùng Archery Range. Đội hộ tống áp sát đồn đầu và chờ cơ hội khai hỏa tới hết ngày 6. Lấy mốc xây và phát đầu từ log, số lần khai hỏa từ `GameplayActor.Strikes`, số node từ trạng thái nghiên cứu ECS. Chiến thuật bot dùng lệnh và tài nguyên của trận. Thay đổi trong Tools/PlaytestConquest.cs.

Biến thể `preferCoreSite=true` dò rộng hơn một ô và trong sáu ngày đầu ưu tiên vị trí mà lõi đồn nằm trong tầm dự kiến của Tower.

| Seed | Vị trí xây | Móng / hoàn thành | Phát Tower | Thắng | Node |
|---|---|---|---:|---|---:|
| 1 | Gần lính gác | Ngày 5 / 6 | 0 | Đêm 15, sau 2,3 giây | 27/50 |
| 1 | Ưu tiên gần lõi | Ngày 5 / 7 | 0 | Ban ngày ngày 15 | 26/50 |
| 1543 | Gần lính gác | Ngày 13 / chưa xong | 0 | Đêm 13 | 27/50 |
| 1543 | Ưu tiên gần lõi | Ngày 8 / 8 | 5 | Ban ngày ngày 13 | 26/50 |

Biến thể gần lõi ở seed 1543 ghi phát đầu vào hoàng hôn ngày 8. Cả bốn lượt đều không ghi nhận bot phải giao lại việc do Idle khi khai thác hoặc đứng yên đủ 12 giây khi đang có lệnh đi. Kết quả phụ thuộc vị trí xây và thời điểm đồn bị phá.

[Seed 1, gần lính gác](Evidence/SheepAndEarlySiege-1.txt) · [Seed 1, gần lõi](Evidence/SheepAndCoreSiege-1.txt) · [Seed 1543, gần lính gác](Evidence/SheepAndEarlySiege-1543.txt) · [Seed 1543, gần lõi](Evidence/SheepAndCoreSiege-1543.txt)

Thử thêm seed 1 với `firstTowerHoldDay=8` và `preferCoreSite=true`. Móng đặt ngày 7, tháp chưa hoàn thành và chưa bắn. Tới bình minh ngày 24 còn một đồn và mở 43/50 node. Bot không phải giao lại việc vì worker kẹt trong lượt này. [Log](Evidence/SheepAndCoreSiege-1-hold8.txt)

## Chẩn đoán Tower seed 1

Ở lượt cũ gần lõi, số đồn sống giảm từ bốn xuống ba ở đầu ngày 7, trước khi Tower ở (-14 / 47) báo hoàn thành. Lượt dựng ở (-16 / 42) hoàn thành sớm hơn khi đồn còn sống, nhưng log cũ chưa đo khoảng cách tới từng địch. Lượt kiểm tra giữ đội hộ tống sát lõi đặt móng ngày 5 rồi thắng đêm 15 với 27 node khi Tower vẫn đang xây. [Log giữ đội tại đồn](Evidence/TowerSeed1-HoldCore.txt)

Kịch bản `siegeApproach` ghi các ô địch xuất kích đi qua ban đêm cách đồn 5–15 đơn vị, rồi chọn vị trí xây đã khám phá trên tuyến đó khi có hộ tống. Khi Tower hoàn thành, log ghi đồn còn sống hay đã mất, khoảng cách từ tháp tới collider địch gần nhất và số địch trong tầm. Seed 1 ở (-11 / 42) xây xong ban ngày ngày 6 khi lõi còn sống. Địch gần nhất cách 4,15 so với tầm 2, nên tháp chưa có mục tiêu. Đến đêm 6 có địch đi vào tầm và Tower bắn hai lần. Lượt đó còn một đồn và 43 node lúc dừng đêm 23. [Log tuyến tiếp cận](Evidence/TowerSeed1-Approach.txt)

Đây là thay đổi kịch bản thử nghiệm trong `Tools/PlaytestConquest.cs`. Tầm, sát thương và bộ chọn mục tiêu của Tower dùng cấu hình hiện hành. Chưa đo hiệu năng riêng của kịch bản.

Lượt tiếp theo dùng thêm `closeRally=true` để kiểm tra đường đi tới điểm tập kết cạnh đồn cuối. Tower vẫn bắn hai lần, nhưng ở bình minh ngày 24 cả 17 quân đang có lệnh tiến quân đều không đạt `SwarmMath.Fits` tại chỗ đứng. `GameplayActorJobs.cs` trước đó chỉ áp dụng thoát ô chặn cho worker đang di chuyển và cừu. Mở rộng nhánh đó cho đơn vị có lệnh đi và tốc độ dương. Khi gặp ô chặn, dùng `GameplayMath.NearestWalkable` tìm tâm ô hợp lệ gần nhất, giữ đích lệnh và tính lại đường. Bài `MobileUnitLeavesNewBlockerAndKeepsPlayerOrder` chạy chung tình huống cho Worker, Warrior, Archer và Monk. Chưa đo chi phí CPU riêng. [Log quân kẹt](Evidence/TowerSeed1-BlockedArmy.txt)

Sau khi sửa, seed 1 xây Tower ngày 4, hoàn thành ngày 5 và bắn hai lần từ đêm 5. Trận kết thúc Victory lúc bắt đầu hoàng hôn ngày 16, mở 27/50 node. Khiên đồn cuối hạ vào hoàng hôn ngày 14. [Lượt thắng có Tower bắn](Evidence/TowerSeed1-MobileRecovery.txt)

Tower được dùng chủ yếu để bảo vệ Town Hall. Kịch bản `homeDefense=true` lấy hướng tiến của địch từ các ô chúng đi qua vào ban đêm, dò chỗ dựng tháp cách nhà khoảng 4–8 đơn vị và giữ quân trong căn cứ cho tới phát đầu hoặc hết ngày 6. Qua mốc đó, quân tiếp tục tiến công các đồn. Lượt seed 1 dựng Tower ở lối nam (-13 / -11) vào ngày 4. Khi xây xong, địch gần nhất cách 37,18 đơn vị so với tầm 2. Tháp ghi 0 phát trong lượt này. Khi dừng ở bình minh ngày 24, Town Hall còn nguyên 1.200 HP, đã mở 43/50 node và còn một đồn. [Log phòng thủ seed 1](Evidence/TowerSeed1-HomeDefense.txt)

Lượt phòng thủ seed 0 ở phần trên đã ghi nhận Tower bắn 25 lần. Bài `TowerDropsOutOfRangeTargetAndHitsEnemyInRange` kiểm tra tháp bỏ mục tiêu ngoài tầm và bắn trúng mục tiêu gần. Các phép thử tách khả năng tự động phòng thủ khỏi việc một vị trí xây cụ thể có địch đi qua.

Ở biến thể sau, bot chọn công nghệ thời gian ngắn khi đã có node kết hợp và khiên còn bật. Điểm tập kết đồn cuối cách lõi khoảng sáu đơn vị. Lượt tự chọn tuyến thắng lúc 11,2 giây ban ngày ngày 15 với 26/50 node. Khi Tower hoàn thành, lõi đồn đó đã mất và địch gần nhất cách 5,33. Lượt có `siegeSiteX=-11`, `siegeSiteY=35` thắng lúc 34,2 giây ban ngày ngày 15 với 27/50 node. Bot chuyển sang đồn thứ hai trước khi đặt tháp ở điểm chỉ định vì điểm đó vẫn phải qua kiểm tra đặt móng, khám phá và hộ tống. Tower dựng ở (-58 / -2), địch gần nhất cách 5,13 khi xây xong. Hai lượt thắng trước đêm 15 ghi 0 phát Tower. [Log tự chọn tuyến](Evidence/TowerSeed1-Day15.txt) · [Log chỉ định vị trí](Evidence/TowerSeed1-PinnedSite.txt)
