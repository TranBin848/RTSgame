# Chinh phạt đồn địch

## Mục tiêu và phạm vi

Trận mới trong ProceduralGame dùng Conquest. Người chơi vừa giữ Town Hall vừa phá toàn bộ lõi địch. Mỗi đồn bị hạ ngừng tuyển và không gửi quân mới. Lực lượng đã xuất phát vẫn chiến đấu đến sáng. Lính còn sống có thể canh phế tích. Nếu mất Town Hall cuối cùng cùng lúc hạ lõi cuối thì xử thua. Survival vẫn dùng lịch TacticalNightPlan và thắng sau năm đêm.

Lõi thành trì được bảo hộ đến khi người chơi hoàn tất 18 node, gồm một node kết hợp. Các mốc 6, 12 và 18 tăng sát thương công thành và khả năng sống sót của quân. [Cân bằng cây công nghệ và kết quả theo seed](../Progression/ConquestResearchBalance.md)

## Dữ liệu và tích hợp

GameSceneCompositionRoot chọn chế độ trước khi tạo đồng hồ và giao diện. Bản sao DayNightCycleDefinition riêng có ngày 120 giây, hoàng hôn 30 giây và đêm 60 giây. Không sửa asset gốc. Sau BindScene, EnemyWaveManager.InitializeOutposts lấy vùng ngoài từ StrategicLayout, mỗi vùng một đồn. Four Frontiers có bốn vùng ngoài xoay theo seed. Tâm vùng có đường nối về Start, được điều chỉnh tới vị trí vừa bán kính lõi trên lưới thực tế.

| Vùng | Máu | Đồn trú | Xuất quân cơ sở | Bổ sung mỗi | Tài nguyên |
|---|---:|---:|---:|---:|---|
| Rừng | 800 | 4 | 3 | 6 s | Cây |
| Mỏ | 1600 | 8 | 6 | 6 s | Vàng |
| Quân sự | 1600 | 8 | 6 | 3 s | Cây |
| Thành trì | 3000 | 15 | 10 | 6 s | Cây và vàng |

Lõi là SwarmAgent tĩnh có CombatBody phe 1. Dùng dữ liệu nền Skull trong catalog để lưu, Order.Core phân biệt lõi với lính. AgentRenderJob bỏ qua lõi. Cầu nối hiện cổng thành đổ nát có cờ đỏ và thanh máu khi trong tầm nhìn. Quân và đạn đi qua spatial hash, hit và damage hiện có. Logic di chuyển lưu trong RTS.DOTS, cấu hình prefab, đồng hồ và danh sách Entity theo đồn nằm ở Integration.

## Luồng và thuật toán

- Ban ngày tuyển từng lính đến giới hạn đồn trú cộng số xuất kích. Mỗi đồn có bộ đếm riêng. Quân Guard tuần tra quanh chỗ riêng, chỉ chọn mục tiêu trong 8 đơn vị tính từ đồn, vượt 9 thì quay về.
- Hoàng hôn chuyển số quân dư sang Rally tại chỗ riêng và quay mặt về phía Town Hall. Hạn mức bằng quân cơ sở nhân min(2,5, 1 + 0,15 × (ngày − 1)), làm tròn riêng từng đồn. Quân chết trong lúc tập kết không được bù ngay.
- Ban đêm chỉ quân Rally của lõi còn sống nhận Raid. Bình minh đổi Raid sang Return, trở lại Guard khi cách nhà tối đa 7 đơn vị nếu đã có chỗ riêng (2,5 nếu chưa có). Máu lõi được giữ qua ngày.
- FlowFieldJob tạo một trường BFS cho Town Hall và một trường mỗi đồn, dùng chung bộ nhớ hàng đợi và chi phí theo thứ tự. Khi lưới thay đổi cần tính lại. Chi phí thời gian và bộ nhớ hướng tỷ lệ với số ô nhân số đích.
- Trước khi đăng ký ECS, GroupOutpostResources thử di chuyển một phần cây và vàng về các góc quanh đồn, tránh đường, nước, footprint và ô dành riêng. Đồn mỏ dùng cụm vàng có sẵn của landmark. Giữ ID placement, tổng số theo vùng và các node khởi đầu. Nếu ValidateSnapshot không đạt thì dùng bố trí gốc. Khi tải, dùng vị trí đã lưu.
- Chọn tối đa bốn cây hoặc hai mỏ gần nhất đúng vùng, loại tài nguyên khởi đầu. HarvestBonus tăng sản lượng cơ sở 1,5 lần (luân phiên làm tròn với số lẻ), riêng vàng thành trì gấp đôi. Giới hạn túi và thời gian vận chuyển vẫn áp dụng. Cây và mỏ trong trận Conquest mới có trữ lượng hữu hạn. Có thể khai thác khi địch còn sống. [Cấu hình B6](../ProceduralGeneration/ResourceEconomyBuildPlan.md#nhật-ký-b6--bật-cho-trận-conquest-mới)
- Checkpoint v4 lưu Wave.OutpostCount, Home, OutpostId, Order và RecruitmentTimer cùng máu, vị trí, trạng thái chiến đấu. Tải lại dựng danh sách từ Entity còn sống, tính lại cụm tài nguyên theo placement. Không tạo lại lõi bị phá. Bản v3 được chuyển sang Survival khi đọc nếu khớp catalog hiện hành hoặc catalog Survival ngay trước thay đổi. Các bản có fingerprint khác vẫn bị từ chối. Sau đêm 5, Conquest tiếp tục báo cáo và yêu cầu tự lưu lúc bình minh.

## Sinh hoạt trong đồn

[OutpostRuins.png](../../../Assets/Game/Resources/OutpostRuins.png) là atlas 2 × 2 tạo bằng ImageGen cho dự án. EnemyWaveManager cắt bốn Sprite dùng chung, ẩn theo tầm nhìn của từng vị trí. Sau khi cổng sập, màu các công trình phụ tối lại. TryPickGate bổ sung vùng chọn thân cổng đang nhìn thấy nếu không trúng lính. Chọn cổng để tấn công như trước.

EnemyWaveManager.FindPost chọn chỗ trên lưới so le trong bán kính 8, loại ô bị chặn, ô sát công trình và chỗ đã có lính. GuardPost là tọa độ tương đối, cấp lại theo vị trí hiện tại khi tải v4. Nếu không còn chỗ hợp lệ, đồn thử tuyển lại ở chu kỳ sau. RecoverBlockedGuards kiểm tra lúc tuyển quân ban ngày. Nếu một lính không giao chiến, cách chốt trên 1 đơn vị và dịch chuyển dưới 1 đơn vị giữa hai lần kiểm tra, đồn ưu tiên chỗ lính đang đứng nếu đủ rộng và ngoài vùng công trình, sau đó mới thử chỗ trống khác trên lưới. Guard đi chậm bằng 52% tốc độ chiến đấu, đổi điểm đứng quanh chỗ riêng sau 7,5 đến 10,3 giây. Rally giữ khoảng cách. Khi về gần đồn, SwarmAgentJob kiểm tra đường thẳng tới chốt, nếu vướng thì tìm đường BFS bốn hướng trên lưới 29 × 29, bước 0,625, bỏ qua các nút trung gian nhìn thấy trực tiếp. CampLayout.Clearance tính khoảng trống theo hình chữ nhật cho bốn công trình. Quy tắc tránh công trình áp dụng cho Guard và Rally, không thay đổi đường Raid hay hiệu ứng đẩy lùi.

WorldDepthPresentation.RegisterOutpost đưa bốn SpriteRenderer vào cùng bước sắp xếp chiều sâu và GameplaySilhouetteShadows với nhà người chơi. Atlas được nhập ở 256 px, lọc Point và nhân màu xám ngả rêu. SwarmSprite loại alpha dưới 0,45 trên sprite lính trước khi áp dụng độ mờ lúc chết, để bỏ bóng vẽ sẵn có alpha 69 hoặc 80 trên 255. Đạn giữ alpha gốc. Kiểm tra lại ngưỡng này nếu thêm quái bán trong suốt.

Để kiểm tra, chạy GuardPatrolsReservedPostAndStopsBetweenTrips và GuardRoutesAroundKeepToOppositePost, sau đó xem đồn 4 trong Play Mode seed 1543 qua các pha. So sánh SwarmAgentJob trong Profiler lúc quân về và khi đứng gác. Chưa đo chi phí Player. Hai lính vẫn có thể đi ngang nhau khi đổi chỗ hoặc giao chiến.

## Cách chạy và kiểm thử

Mở MainMenu, chọn trận mới và seed 1543. Kiểm tra dưới đồng hồ không còn dòng OUTPOSTS. Mở sương ở một vùng ngoài, ra lệnh đánh cổng có cờ đỏ. Thử phá cổng lúc hoàng hôn, lưu và nạp giữa đêm, đối chiếu số đồn, quân đang đi và máu. Sau bình minh kiểm tra quân trở về. Để thử Survival cho trận mới, bật Survival Mode ở GameSceneCompositionRoot của ProceduralGame. Bản lưu quyết định chế độ khi Continue.

Chạy EditMode cho RTS.DOTS.Tests, RTS.SaveLoad.Tests và RTS.ProceduralGeneration.Tests. Đo bằng Profiler trên cùng seed và cấu hình máy, so sánh thời gian FlowFieldJob khi xây công trình, SwarmAgentJob lúc xuất quân, bộ nhớ NativeArray và số quân đến Town Hall trước bình minh. Tách số liệu Editor và Player.

## Kiểm tra phân tán quân đồn trú

Unity MCP, 14/14 EditMode đạt trong nhóm kiểm tra có chọn lọc. Play Mode seed 1543, tắt sương và tự lưu, chuyển pha bằng AdvanceToNextPhase. Khi tập kết có 25 Rally và 35 Guard. Sau khi 25 Raid nhận Return, tiếp tục mô phỏng qua bảng báo cáo. Tại giây 74,71, 64/64 Guard kể cả lính tuyển thêm cách chốt dưới 0,85 đơn vị. Khoảng cách nhỏ nhất giữa hai tâm lính là 1,25 đơn vị, không có tâm nào trong vùng công trình. Đây là số liệu ở một thời điểm trên một seed. Kiểm tra ban ngày ghi nhận 16 sprite đồn trong CollectShadowSprites và batch OutpostRuins hoạt động.

[Ảnh đồn 4 ban ngày trước khi thử rút quân](Evidence/Stronghold1543.png)

## Kiểm tra đồn và móng ngày 23/12/2026

Unity 6000.3.11f1 qua MCP. 13/13 EditMode đạt sau khi chỉnh chỗ đứng gần bếp, gồm GuardVisitsDifferentStationsAndStopsBetweenTrips và ReturningRaidersUseTheirOwnFieldAndStayAtHome. Play Mode seed 1543, tắt sương để quan sát, chặn tự lưu và thông báo sổ tay. Kiểm được 64 agent gồm 4 lõi. Thử chọn tại điểm cao hơn tâm cổng 1,25 đơn vị trả về Core. Barrack xây xong sau 10 giây mô phỏng và worker chuyển về Idle.

[Ảnh đồn rừng](Evidence/Camp1543.png) · [Ảnh worker xây Barrack](Evidence/Worker1543.png) · [Cách tiếp cận móng](../DOTS/Architecture.md)

## Kết quả kiểm tra ngày 23/12/2026

- Unity 6000.3.11f1 qua MCP. Lượt EditMode đầu đạt 255/255 trong ba nhóm DOTS, SaveLoad và ProceduralGeneration. Lượt sau đạt 66/66 gồm SaveLoad và ba trường hợp Conquest. Hai lượt có kiểm thử trùng nhau. Đây là kết quả theo từng thời điểm phát triển.
- Play Mode với seed 1543, tắt tự lưu trong phiên kiểm tra. Tìm thấy 4 lõi, 60 lính đồn, 16 node quý. Đẩy nhanh chuyển pha qua AdvanceToNextPhase. Tại Dusk có 25 Rally. Gửi QueueDamage hạ lõi rừng trước Night, còn 22 Raid. Mã hóa checkpoint 309964 byte trong bộ nhớ rồi RequestLoad. Sau khi nạp lại, kiểm được 3 lõi, 38 Guard và 22 Raid, đúng trạng thái tạm dừng. Sang Day, 22 lính nhận Return. QueueDamage phá ba lõi còn lại cho kết quả Victory.
- Lượt kiểm trên phát hiện hai quái đặt sẵn ngoài danh sách đồn. Đã bổ sung nhánh bỏ qua chúng khi BindScene trong Conquest. Lỗi native lúc làm nóng font ở MainMenu được xử lý bằng cách để UI.Text tự nạp ký tự trong Editor. Player vẫn dùng cơ chế cũ.
- Lượt kiểm sau khi sửa đạt 7/7 EditMode gồm bản đồ 0, 1, 1543, điều kiện thắng/thua, đường về và chuyển v3 với catalog cũ. Play Mode seed 1543 xác nhận 4 Core, 60 Guard, không còn quái tự do ban ngày. Tắt sương và thông báo sổ tay trong phiên quan sát để kiểm ảnh Game View. Checkpoint mới 309307 byte tải lại được 4 lõi, 60 lính và 16 node quý, khoảng cách lớn nhất từ node quý đến đồn gần nhất là 6,41 đơn vị khi làm tròn lên hai chữ số thập phân.
- Sau khi nạp lại trận đủ 4 đồn và đẩy qua hai mốc chuyển pha, có 25 Raid và 35 Guard. Tại 22,71 giây của đêm, khoảng cách gần nhất từ quân mỗi đồn tới tâm mục tiêu Town Hall lần lượt là 4,03 / 5,59 / 4,03 / 3,95 đơn vị. Đây là một lần kiểm đường tiếp cận trong Editor.
- Chuyển pha và cấp sát thương trực tiếp hỗ trợ kiểm tra logic. Chưa có kết quả thắng bằng điều khiển quân thủ công, benchmark Player hay cân bằng nhiều seed.

## Giới hạn

[Playtest Conquest trên bản 16f24d48](Playtest-2026-12-24.md) ghi thời điểm hạ lõi, kết quả trận và số node đã nghiên cứu với tài nguyên hữu hạn.

Các con số là tham số thử nghiệm. Cần playtest kinh tế và thời gian hành quân trên nhiều seed. Lều, bếp và sân tập là cảnh trang trí, không có máu hay collider riêng. Chỉ cổng thành là mục tiêu phá đồn. Khi người chơi chặn hoàn toàn đường về, quân có thể kẹt. Cụm tài nguyên dùng lại placement hiện có.

## Tham khảo

[Kiến trúc DOTS](../DOTS/Architecture.md) · [Sinh bản đồ](../ProceduralGeneration/Architecture.md) · [Lịch và đường tiếp cận](../ProceduralGeneration/S6c-WavesLifecycle.md) · [Lưu trận](../SaveLoad/Architecture.md) · [Mã điều phối](../../../Assets/Game/DOTS/Integration/EnemyWaveManager.Outposts.cs).

Xem thêm [hướng dẫn trận đầu, Field guide và SFX ElevenLabs](../Tutorial/Architecture.md) cho chế độ chinh phạt.

## Prefab cho hình ảnh đồn, thanh máu và hộp thoại

Trước đây mã dựng từng GameObject và thành phần hiển thị cho ba nhóm này. Nay có thể mở các prefab trong Unity để chỉnh bố cục, màu và tham chiếu. Khi vào trận, các lớp runtime nhân bản prefab và gắn dữ liệu theo phe hoặc chế độ.

| Prefab trong Assets/Game/Resources | Dữ liệu gán khi chạy |
|---|---|
| WorldViews/RivalCamp.prefab | `EnemyWaveManager.CreateCampView` gán sprite, màu, vị trí các trạm, biểu tượng thủ lĩnh và nối thanh máu với đồn ECS. Prefab dùng hình Wildfang để xem trực tiếp trong Editor. |
| WorldViews/StructureHealthBar.prefab | `StructureHealthBar.Create` lấy sorting layer của sprite công trình rồi cộng sorting order. Mức máu điều khiển chiều rộng phần đầy và vệt sát thương. Sprite trắng 1 pixel là asset dùng chung. |
| UI/TutorialPanel.prefab | `TutorialPanel` gán font, chân dung, nội dung, nút và chế độ chiếu sáng cho tutorial, cẩm nang hoặc Rival ra mắt. Các thành phần được tham chiếu qua `TutorialPanelView`. |

Kiểm tra bằng Unity MCP trong Play Mode seed 13. Có 4 đối tượng đồn, 12 trạm được gán sprite và 5 thanh máu. Kiểm tra 50% máu cho phần đầy rộng đúng một nửa, gọi riêng nút Next và Skip, và chọn Stand firm để xác nhận Wildfang đổi sang thù địch. Dữ liệu mô phỏng, loại Entity và cấu trúc checkpoint dùng cùng luồng trước đây. Chưa đo FPS sau khi chuyển prefab.
