# Four Rivals — kế hoạch phát triển Conquest

Các mốc ngày, tên phe, công thức và ngưỡng dưới đây là tham số thử nghiệm. [R0 ghi lại hành vi Conquest hiện tại](FourRivals-R0.md). Mốc chơi thử đầu tiên là R2, khi người chơi có thể tự tạo và hóa giải một cuộc đánh úp.

## Trải nghiệm cần đạt

Người chơi lập quốc ở trung tâm FourFrontiers. Bốn thủ lĩnh đều muốn giành quyền kiểm soát vùng đất này. Mỗi lần xuất quân, người chơi phải cân nhắc đánh nhanh, để lại quân giữ nhà hay chặn trinh sát. Kết quả của lần lựa chọn trước ảnh hưởng đến lời tuyên chiến và mục tiêu tiếp theo.

| Thành phần | Conquest hiện tại | Four Rivals đề xuất |
|---|---|---|
| Bản đồ | Trung tâm và bốn đồn có vị trí xoay theo seed | Mỗi vùng ngoài có một phe cố định theo ID vùng, có lãnh địa từ ngày 1 |
| Xuất quân | Đồn đủ lính tập kết lúc Dusk, đánh Hall lúc Night và về lúc Day | Mỗi phe quyết định theo tin trinh sát, quân dự bị và tình hình tại nhà. Có thể đánh ban ngày |
| Quân số | Tuyển theo bộ đếm và hạn mức tăng theo ngày | Tuyển từ ngân sách hữu hạn, trừ quân đã điều đi, có thể phá nguồn tiếp tế |
| Công thành | Phá cổng, riêng thành trì cần 24 công nghệ gồm một kết hợp | Phá cổng chỉ huy loại phe. Thủ lĩnh tham chiến, hạ thủ lĩnh làm suy yếu phòng thủ. Thử thay khóa 24 node bằng tuyến tiếp tế có thể phá |
| Kết quả | Phá hết cổng và còn Town Hall | Giữ điều kiện trên, thêm ngày, thời điểm và thứ tự hạ phe |

**Quy ước hình ảnh.** Màu quân người chơi tiếp tục biểu thị class. Cả bốn phe dùng sprite trong `Assets/Game/Images/Tiny Swords/Enemy`. Dùng avatar thủ lĩnh trên sự kiện, thông tin mục tiêu và đồn đã khám phá. Giữ hình công trình đồn từ `OutpostRuins`, gắn biểu tượng thủ lĩnh tại cổng. Kiểm tra nhận diện khi tắt màu. Không dùng bộ quân người hay nhà đổi màu để phân phe.

## Bốn chương có thể đổi thứ tự

| Mốc gia nhập | Phe và đội hình | Động cơ, hành động đầu tiên | Nguồn lực và lợi ích khi chinh phục |
|---|---|---|---|
| Ngày 1, Rừng | Nanh Hoang — Bear, Spider, Snake, Lizard | Bear đòi lại rừng. Spider phục kích đường kéo gỗ, Snake áp sát dân, Lizard chặn viện binh | Gỗ quý mở kỹ thuật gia cố và vận chuyển gỗ |
| Ngày 4, Mỏ | Hàm Sắt — Troll, Gnome, Gnoll, Thief | Troll đòi vàng. Nộp một lần để đình chiến một ngày hoặc từ chối và đối mặt toán cướp có Gnoll yểm trợ | Quặng mở luyện kim và công cụ phá giáp |
| Ngày 7, vùng quân sự | Bến Lau — Turtle, Paddle Fish, Harpoon Fish, Panda | Turtle chặn đường tiếp tế. Khiên mai, mái chèo và lao bảo vệ chốt, Panda chặn quân giải vây | Lương khô mở tiếp tế và hồi phục ngoài căn cứ |
| Ngày 10, Thành trì | Vương Miện Tro — Minotaur, Skull, Lancer, Shaman | Minotaur đòi ngai vàng. Skull giữ tuyến, Lancer đánh sườn, Shaman ép quân thủ phân tán | Cổ vật mở công thành nếu chiếm sớm, ghi chiến lợi phẩm nếu là phe cuối |

Ngày là hạn tuyên chiến tự động. Phe chưa tham chiến canh lãnh địa, chưa cử quân đánh xa. Gây sát thương cho quân hoặc công trình của họ sẽ mở chiến tranh ngay, có cảnh báo trước lệnh chủ động. Phe đã tham chiến hoặc đã bị hạ bỏ qua sự kiện gia nhập sau đó. Khi đình chiến, đánh trước sẽ phá hòa ước. Hết thời gian chọn cống nạp thì coi là từ chối. Nạp lại không trừ vàng lần hai.

Ví dụ ngày 4, nếu Bear còn sống, Troll đe dọa cướp vàng khi người chơi bận giữ rừng. Nếu Bear đã thua, Troll nhắc tới tin mất rừng và điều trinh sát trước khi ra giá. Khi phe thứ ba sụp đổ, thủ lĩnh còn lại gửi tối hậu thư, kể cả khi đó là Bear. Lưu từng sự kiện bằng ID và kết quả lựa chọn. Nhật ký kết trận dựng lại câu chuyện theo thứ tự thực tế.

Mỗi thủ lĩnh xuất hiện một lần. Hạ thủ lĩnh chặn kỹ năng đặc trưng của phe đến hết trận. Khi cổng sập, dừng tuyển, hủy cuộc tập kết, cho quân còn lại rút khỏi bản đồ và bỏ mọi mục tiêu chiến đấu. Không đòi người chơi tìm diệt lính lạc. Mất Hall cuối cùng trong cùng bước mô phỏng vẫn ưu tiên Defeat. Có thể thắng trước ngày 10.

## Lộ trình và tiêu chí qua mốc

| Mốc | Việc cần làm | Chơi thử và điều kiện hoàn thành |
|---|---|---|
| R0 · Đối chứng | Ghi cấu hình, seed, ngày, quân xuất phát, thiệt hại, chi phí CPU và checkpoint schema 5. Tách cấu hình thử nghiệm khỏi trận cũ | Chạy lại trận cũ, nạp checkpoint giữa đêm, đối chiếu số đồn, quân và kết quả |
| R1 · Hai phe | Dùng vùng Rừng và Mỏ ở bản thử riêng. Nối Bear, Troll, Thief với Gnoll hiện có. Làm cổng, avatar, cảnh báo, ngày 1 và 4, tuyên chiến sớm, loại phe | Thử đánh Mỏ ngày 2 và chờ ngày 4. Chỉ một lần tuyên chiến. Hạ cổng khi thủ lĩnh đi xa vẫn loại đúng phe. Điều kiện thắng hai phe chỉ có trong kịch bản thử |
| R2 · Đánh úp | Thêm trinh sát, trí nhớ, quyết định giữ nhà/đánh úp, cảnh báo và lệnh rút. Dùng quân trong đồn. Ghi lý do chọn mục tiêu | Chạy ba nhánh từ cùng checkpoint ở phần dưới. Tải lại lúc đang hành quân phải giữ ý định và quân số. Chơi thử thủ công trước khi mở rộng |
| R3 · Bốn phe | Nối 8 loại còn lại chưa có prefab, ghép đủ 16 loại, hoàn thiện ngày 7 và 10, các nhánh hội thoại, bốn thủ lĩnh và màn kết quả | Thắng theo ít nhất hai thứ tự, gồm hạ Minotaur sớm. Mỗi phe có một đòn có dấu hiệu báo trước và cách khắc chế. Thử giết thủ lĩnh trước và sau khi phá tiếp tế |
| R4 · Kinh tế vùng | Thêm điểm tiếp tế, thu nhập, chi phí tuyển, giới hạn dự trữ, phần thưởng chiếm vùng. Thử cơ chế hạ khiên bằng phá tiếp tế | Cắt tiếp tế làm giảm quân bổ sung. Không sinh quân miễn phí khi cạn ngân sách. Kiểm tra đường đến từng mục tiêu và khả năng thắng khi hết tài nguyên vùng |
| R5 · Xây dựng và nghiên cứu | Áp giá theo số nhà cùng loại, giá nghiên cứu theo tiến độ, thêm lựa chọn công nghệ vùng, cập nhật HUD và hướng dẫn | Khớp giá xem trước, chi thực và hoàn tiền. Chơi được cả chiến lược tiến công sớm và phát triển dài. Không cần phần thưởng của chính phe đang đánh để phá phe đó |
| R6 · Nghiệm thu | So sánh với R0, cân bằng qua nhiều seed, kiểm thử save cũ/mới và làm báo cáo trận trong Unity Editor | Qua EditMode, Play Mode, tải lại checkpoint, kiểm thủ công và đo trong Editor. Ghi kết quả và trường hợp thất bại theo từng seed |

R0 → R1 → R2 là phạm vi ưu tiên. Từ R1, mỗi mốc đi kèm dữ liệu lưu, kiểm thử hồi quy và báo cáo trong thư mục Conquest. R3 cần thử đường vào thành sớm với khóa 24 node tắt riêng cho bản thử. R4 mới quyết định cách thay khóa sau khi so sánh.

Mỗi đợt được kiểm thử, commit và push riêng. [Đợt đầu R1](FourRivals-R1-Preview.md) thêm cấu hình thử riêng dạng prefab và vòng đời hai phe. [Đợt đội hình R1](FourRivals-R1-Roster.md) nối prefab Bear, Troll và Thief với DOTS và Save/Load. [Đợt sự kiện R1](FourRivals-R1-Diplomacy.md) nối chân dung vào thông báo tuyên chiến và xử lý cống nạp. R2 gồm [trinh sát](FourRivals-R2-Scouting.md) và [quyết định đánh úp Town Hall](FourRivals-R2-Ambush.md).

## Thử nghiệm trọng tâm ở R2

Tạo checkpoint sau khi cả hai phe đã tuyên chiến. Người chơi có 30 quân. Troll còn đủ lực lượng giữ nhà và phái Thief đi quan sát. Ba lượt dùng cùng seed và ngân sách.

1. Đưa 25 quân đánh Bear, để Thief nhìn thấy quân rời căn cứ và trinh sát được Hall. Troll cử toán đánh úp khi đủ quân, hiển thị cảnh báo khi người chơi phát hiện toán đó.
2. Giữ 15 quân tại Hall. Với cùng lực lượng phía Troll, điểm đánh Hall phải giảm. Troll có thể giữ quân hoặc đánh một kho đã thấy và ít được bảo vệ.
3. Đưa 25 quân đi nhưng chặn Thief trước khi tiếp cận căn cứ, bắt đầu với trí nhớ trống. Troll thiếu tin về Hall nên tiếp tục dò đường. So sánh nhật ký quyết định với lượt 1.

Sau khi toán đánh úp xuất phát, thử đưa quân về, phục kích đoàn quân hoặc đánh thẳng vào cổng của Troll. Đối thủ phải có thời gian phản ứng và quãng đường hành quân thực. Người chơi có thể dùng quân nhử. Khi hai phe cùng thấy cơ hội, mỗi phe tự cân nhắc và trả chi phí riêng.

### Quyết định của một phe

- Kiểm tra mỗi 2 giây mô phỏng, lệch pha theo ID. Ghi vị trí, lực lượng ước tính, thời điểm quan sát cuối và độ tin cậy. Tin hết hạn sau 30 giây. Chỉ đọc những gì quân phe đó nhìn thấy. Cuộc tấn công vào cổng kích hoạt phòng vệ ngay.
- Lọc hành động không hợp lệ theo hòa ước, đường đi, quân dự bị, mục tiêu đã biết và thời gian nghỉ. Thử giữ tối thiểu 40% quân tại nhà. Quân đang làm nhiệm vụ thuộc đúng một đội.
- Chấm điểm từ 0 đến 1 cho từng yếu tố. Điểm đánh úp thử nghiệm bằng 0,35 × mức sơ hở + 0,25 × lợi thế quân + 0,20 × giá trị mục tiêu + 0,20 × độ tin cậy − 0,20 × chi phí đường đi. So với ngưỡng 0,60. Thiếu tin thì dò đường. Cổng nguy cấp ưu tiên phòng thủ. Chỉ đổi mục tiêu khi điểm tăng ít nhất 0,15 hoặc lệnh mất hiệu lực.
- Thực thi qua các trạng thái tập kết, hành quân, giao chiến, rút lui và phòng thủ. Ban đêm có thể tăng xu hướng xuất kích. Bình minh đánh giá lại nhiệm vụ. Ghi đầu vào, điểm, quyết định và nguyên nhân hủy để tái hiện.
- R2 dùng đường tới Hall hiện có. Với kho xa ở R3, giới hạn số trường đường đi phụ, cập nhật khi đích hoặc lưới đổi. Nếu bị chặn, chọn lại đích hợp lệ hoặc rút quân. Tránh tạo một BFS cho từng lính.

## Tham số kinh tế cần thử

[R4 — Dự trữ và điểm tiếp tế](FourRivals-R4-Supply.md) ghi cơ chế bổ sung quân, số liệu trong prefab và cách phá khiên Thành trì.

[R5 — Giá và công nghệ vùng](FourRivals-R5-Progression.md) ghi luồng báo giá, thanh toán và phần thưởng sau chinh phục.

**Phe địch.** Mỗi vùng có một nguồn dự trữ riêng, thu theo nhịp từ điểm tiếp tế đang hoạt động. Mỗi lần tuyển phải đủ tiền, chỗ và thời gian. Chỉ ghi chi khi sinh quân thành công. Phá điểm tiếp tế dừng thu, quân có sẵn vẫn chiến đấu. Giai đoạn đầu mô phỏng sản lượng theo vùng. Dân địch tự khai thác, xây lại nhà, thủy chiến và chiến tranh giữa các rival là các hướng mở rộng.

**Người chơi.** Giữ ví gỗ, vàng, thịt. Thử bốn đặc sản dưới dạng quyền mở công nghệ theo vùng đã chiếm. Có thể phát triển thành hàng hóa tiêu hao sau khi đo nhịp kinh tế. Bến Lau hoạt động trên đất liền vì FourFrontiers chưa bảo đảm bờ nước ở vùng 3.

**Giá xây.** Với từng tài nguyên, thử làm tròn gần nhất của giá gốc × hệ số mũ n, với n là số nhà cùng loại còn tồn tại, gồm móng đã được chấp nhận. Ví dụ giá gốc 100, hệ số 1,35 cho ba lần đầu là 100, 135, 182. Tính riêng từng loại nhà. Mất nhà hoặc hủy móng giải phóng một bậc. Khóa giá thực trả vào móng để tính hoàn theo quy tắc hủy. Hai lệnh cùng khung xử lý tuần tự, kiểm tra lại giá và số dư trước khi trừ. Thử House chỉ khi loại nhà này có gameplay.

**Tech tree.** Lấy 50 node làm nền. Thử tăng 10% giá gốc sau mỗi 5 node hoàn tất, cộng tuyến tính, trần +60%. So với phương án tăng theo ngày trên cùng seed để phát hiện trường hợp người chơi chậm không thể phục hồi. Mỗi vùng thử hai lựa chọn loại trừ nhau, ví dụ gỗ nhẹ tăng vận chuyển hoặc gia cố tăng độ bền. Dùng dữ liệu riêng cho lựa chọn vùng, kiểm tra giới hạn bit của mask nghiên cứu và save trước khi mở thêm node. Tách thử nghiệm giá nhà và giá tech trước khi ghép.

## Tích hợp và lưu trận

[Đội hình R3](FourRivals-R3-Roster.md) ghi thông số và cách tái tạo các prefab bổ sung. [Chiến dịch bốn vùng](FourRivals-R3-Campaign.md) nối đội hình với ngoại giao, thắng trận và lưu trận. [Đòn thủ lĩnh](FourRivals-R3-Leaders.md) ghi dấu hiệu lấy đà và thời điểm trúng đòn.

| Nơi đối chiếu | Thay đổi dự kiến |
|---|---|
| `Assets/Game/ProceduralGeneration/Core/StrategicLayout.cs` | Ánh xạ ID vùng, kiểm tra điểm đặt và đường đi, giữ cấu trúc bốn tuyến |
| `Assets/Game/DOTS/Integration/GameSceneCompositionRoot.cs`, `EnemyWaveManager.Outposts.cs` | Cấp cấu hình phe, thay luật đổi lệnh theo pha cho trận mới, bảo đảm mỗi đồn chỉ có một nơi phát lệnh |
| `Assets/Game/DOTS/Runtime/SwarmComponents.cs`, `SwarmJobs.cs`, `SwarmSimulationSystem.cs` | Dữ liệu phe, trí nhớ, mục tiêu đội, chiến đấu và xử lý thủ lĩnh trong RTS.DOTS. Bridge phụ trách prefab, sprite, âm thanh và HUD |
| `SwarmVisualLibrary`, `SwarmEditorTools`, `Assets/Game/Prefabs/Units` | Cắt sheet, đăng ký VisualId ổn định, kiểm tra thời điểm trúng đòn và đạn. Giữ ánh xạ Lancer địch sang SpearSentinel |
| `GameplayGameBridge.cs`, `GameplayEconomyJob.cs`, `GameplayResearch.cs`, `GameplayMatch.cs`, `MatchSession.cs` | Dùng chung phép tính giá giữa UI và mô phỏng, cập nhật kết quả và thời gian thắng |
| `Assets/Game/SaveLoad/Core`, `Assets/Game/SaveLoad/Integration/SaveContentCatalog.cs` | Phiên bản dữ liệu và mã nội dung riêng. Save cũ chọn luật cũ. Kiểm tra số phiên bản mới nhất trước khi cấp mã |

Lưu trạng thái phe, ngân sách, trinh sát và tuổi tin, đội đang đi, đích, hồi chiêu, thủ lĩnh, sự kiện đã xử lý, hòa ước, giá móng, lựa chọn vùng và thời gian chinh phục. Dùng ID lưu ổn định, ánh xạ lại Entity khi tải. Kiểm tra giữa sự kiện, sau khi trả cống, giữa đường đánh úp và ngay sau khi phá cổng. Đối chiếu số quân, số dư, lệnh tiếp theo và sự kiện phát lại. Bảo toàn Survival và checkpoint Conquest cũ.

## Cách chạy và đo

[R6 — Kiểm thử chiến dịch](FourRivals-R6-Validation.md) ghi ma trận seed, cách build và tình trạng kiểm.

[Đo nhịp ngày thắng và số node](FourRivals-R7-Playtest.md) dùng lệnh gameplay trong trận mới. [Tutorial Four Rivals](../Tutorial/Architecture.md#tutorial-chiến-dịch-four-rivals) hướng dẫn đọc mốc tham chiến và cách đánh từng phe.

[Màn ra mắt và chiến thuật](FourRivals-Arrivals.md) cập nhật ngoại giao lúc đến hạn tham chiến và tỷ lệ phòng thủ của từng phe.

1. R0 mở MainMenu → ProceduralGame trên seed 0, 1, 1543. Dùng cùng cấu hình máy và tốc độ mô phỏng. Ghi mốc ngày, số quân, tổn thất, HP Hall và thứ tự phá đồn. Dành seed 137, 901 để kiểm tra sau khi chốt thông số.
2. Từ R1, chọn cấu hình thử tại composition root trong Editor. Kiểm tra tay ở tốc độ 1× và mở rộng [bot Conquest](../../../Tools/PlaytestConquest.cs) để chạy lại kịch bản. Chạy EditMode cho DOTS, SaveLoad và ProceduralGeneration.
3. So sánh AI theo lịch và AI mới với cùng quân số, ngân sách và bản đồ trước khi bật giá mới. Đo tỷ lệ đánh vào căn cứ sơ hở, số lần đánh nhầm tin cũ, thời gian phản ứng, tỷ lệ rút về, thiệt hại và ngày thắng. Ghi cả trận thua.
4. Dùng Profiler đo p50/p95 thời gian khung hình, CPU chấm điểm, FlowFieldJob, SwarmAgentJob, GC và bộ nhớ trường đường đi ở cùng số quân trong Editor. Các số đã đo nằm trong báo cáo R6.
5. Màn thắng ghi ngày, thời gian trong ngày, tổng giây mô phỏng, seed, độ khó, phiên bản luật và thứ tự chinh phục. Xếp theo tổng thời gian mô phỏng tăng dần trong cùng seed, độ khó và phiên bản. Tạm dừng không làm tăng thời gian.

## Tài liệu đối chiếu

[Conquest hiện tại](Architecture.md) · [Quy ước DOTS](../DOTS/DevelopmentGuide.md) · [Kiến trúc DOTS](../DOTS/Architecture.md) · [FourFrontiers](../ProceduralGeneration/FourFrontiers-Implementation.md) · [Mốc 24 công nghệ](../Progression/ConquestTowerEscort-2026-12-25.md) · [Save/Load](../SaveLoad/Architecture.md)
