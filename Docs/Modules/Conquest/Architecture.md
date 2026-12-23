# Chinh phạt đồn địch

## Mục tiêu và phạm vi

Trận mới trong ProceduralGame dùng Conquest. Người chơi vừa giữ Town Hall vừa phá toàn bộ lõi địch. Mỗi đồn bị hạ ngừng tuyển và không gửi quân mới. Lực lượng đã xuất phát vẫn chiến đấu đến sáng. Lính còn sống có thể canh phế tích. Nếu mất Town Hall cuối cùng cùng lúc hạ lõi cuối thì xử thua. Survival vẫn dùng lịch TacticalNightPlan và thắng sau năm đêm.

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

- Ban ngày tuyển từng lính đến giới hạn đồn trú cộng số xuất kích. Mỗi đồn có bộ đếm riêng. Quân Guard ghé các điểm sinh hoạt và hai chốt gác, chỉ chọn mục tiêu trong 8 đơn vị tính từ đồn, vượt 9 thì quay về.
- Hoàng hôn chuyển số quân dư sang Rally ở phía hướng về Town Hall. Hạn mức bằng quân cơ sở nhân min(2,5, 1 + 0,15 × (ngày − 1)), làm tròn riêng từng đồn. Quân chết trong lúc tập kết không được bù ngay.
- Ban đêm chỉ quân Rally của lõi còn sống nhận Raid. Bình minh đổi Raid sang Return, trở lại Guard khi cách nhà tối đa 2,5 đơn vị. Máu lõi được giữ qua ngày.
- FlowFieldJob tạo một trường BFS cho Town Hall và một trường mỗi đồn, dùng chung bộ nhớ hàng đợi và chi phí theo thứ tự. Khi lưới thay đổi cần tính lại. Chi phí thời gian và bộ nhớ hướng tỷ lệ với số ô nhân số đích.
- Trước khi đăng ký ECS, GroupOutpostResources thử di chuyển một phần cây và vàng về các góc quanh đồn, tránh đường, nước, footprint và ô dành riêng. Đồn mỏ dùng cụm vàng có sẵn của landmark. Giữ ID placement, tổng số theo vùng và các node khởi đầu. Nếu ValidateSnapshot không đạt thì dùng bố trí gốc. Khi tải, dùng vị trí đã lưu.
- Chọn tối đa bốn cây hoặc hai mỏ gần nhất đúng vùng, loại tài nguyên khởi đầu. HarvestBonus tăng sản lượng cơ sở 1,5 lần (luân phiên làm tròn với số lẻ), riêng vàng thành trì gấp đôi. Giới hạn túi và thời gian vận chuyển vẫn áp dụng. Không có trữ lượng hữu hạn. Có thể khai thác khi địch còn sống.
- Checkpoint v4 lưu Wave.OutpostCount, Home, OutpostId, Order và RecruitmentTimer cùng máu, vị trí, trạng thái chiến đấu. Tải lại dựng danh sách từ Entity còn sống, tính lại cụm tài nguyên theo placement. Không tạo lại lõi bị phá. Bản v3 được chuyển sang Survival khi đọc nếu khớp catalog hiện hành hoặc catalog Survival ngay trước thay đổi. Các bản có fingerprint khác vẫn bị từ chối. Sau đêm 5, Conquest tiếp tục báo cáo và yêu cầu tự lưu lúc bình minh.

## Sinh hoạt trong đồn

[OutpostRuins.png](../../../Assets/Game/Resources/OutpostRuins.png) là atlas 2 × 2 tạo bằng ImageGen cho dự án. EnemyWaveManager cắt bốn Sprite dùng chung, ẩn theo tầm nhìn của từng vị trí. Sau khi cổng sập, màu các công trình phụ tối lại. TryPickGate bổ sung vùng chọn thân cổng đang nhìn thấy nếu không trúng lính. Chọn cổng để tấn công như trước.

CampLayout dùng chung tọa độ cho phần hiển thị và SwarmAgentJob. Mỗi lính Guard không có mục tiêu chọn một trong năm điểm theo RandomSeed và StateTimer. Chu kỳ 7,5 đến 10,3 giây, tốc độ đi thường bằng 52% tốc độ chiến đấu. Lính tìm đường vòng qua cổng, dừng và quay mặt về vị trí sinh hoạt khi tới nơi. Hai chốt nhìn ra ngoài. Phát hiện mục tiêu, xuất quân và rút lui ưu tiên hơn sinh hoạt. Các điểm đứng không có cơ chế đặt chỗ, lính đông vẫn có thể che nhau. Dùng Profiler đối chiếu SwarmAgentJob và số lần vẽ sprite giữa 4 đồn còn sống và khi phá hết đồn. Chưa đo chi phí Player.

## Cách chạy và kiểm thử

Mở MainMenu, chọn trận mới và seed 1543. Quan sát chỉ số OUTPOSTS, mở sương ở một vùng ngoài, ra lệnh đánh cổng có cờ đỏ. Thử phá cổng lúc hoàng hôn, lưu và nạp giữa đêm, đối chiếu số đồn, quân đang đi và máu. Sau bình minh kiểm tra quân trở về. Để thử Survival cho trận mới, bật Survival Mode ở GameSceneCompositionRoot của ProceduralGame. Bản lưu quyết định chế độ khi Continue.

Chạy EditMode cho RTS.DOTS.Tests, RTS.SaveLoad.Tests và RTS.ProceduralGeneration.Tests. Đo bằng Profiler trên cùng seed và cấu hình máy, so sánh thời gian FlowFieldJob khi xây công trình, SwarmAgentJob lúc xuất quân, bộ nhớ NativeArray và số quân đến Town Hall trước bình minh. Tách số liệu Editor và Player.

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

Các con số là tham số thử nghiệm. Cần playtest kinh tế và thời gian hành quân trên nhiều seed. Lều, bếp và sân tập là cảnh trang trí, không có máu hay collider riêng. Chỉ cổng thành là mục tiêu phá đồn. Khi người chơi chặn hoàn toàn đường về, quân có thể kẹt. Cụm tài nguyên dùng lại placement hiện có.

## Tham khảo

[Kiến trúc DOTS](../DOTS/Architecture.md) · [Sinh bản đồ](../ProceduralGeneration/Architecture.md) · [Lịch và đường tiếp cận](../ProceduralGeneration/S6c-WavesLifecycle.md) · [Lưu trận](../SaveLoad/Architecture.md) · [Mã điều phối](../../../Assets/Game/DOTS/Integration/EnemyWaveManager.Outposts.cs).

Xem thêm [hướng dẫn trận đầu, Field guide và SFX ElevenLabs](../Tutorial/Architecture.md) cho chế độ chinh phạt.
