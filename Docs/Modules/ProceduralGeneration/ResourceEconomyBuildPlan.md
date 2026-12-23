# Build plan — Phân bố và cạn kiệt tài nguyên trong Conquest

**Trạng thái** — Đề xuất trước triển khai, đối chiếu mã tại `61b494f8`. Chưa thay đổi gameplay. Các con số dưới đây là tham số thử nghiệm và tiêu chí ra quyết định, chưa phải kết quả đo.

## 1. Mục tiêu và phạm vi

Người chơi có đủ gỗ và vàng để dựng căn cứ, huấn luyện đội phòng thủ và sống qua hai đêm đầu. Khi cụm khai thác gần nhà vơi dần, người chơi có thể chọn mở đường tới rừng tiếp theo, lập kho tiền tuyến hoặc mạo hiểm khai thác gần đồn còn lính. Thành công được đánh giá bằng **lượng hàng thực nhận tại kho và thời điểm người chơi quyết định đi xa**, không chỉ bằng số cây trên bản đồ.

Áp dụng trước cho trận Conquest mới trên FourFrontiers. Giữ nguyên ba loại tài nguyên trong ví, cơ chế cừu, lịch xuất quân và điều kiện thắng. Không bắt buộc phá đồn mới được khai thác. Survival và trận cũ cần có đường chạy tương thích. Không đổi pipeline hoặc chuyển logic kinh tế sang MonoBehaviour.

## 2. Đối chiếu trước và sau

| Điểm kiểm tra | Hiện trạng tại mốc đối chiếu | Mục tiêu |
|---|---|---|
| Map | [FourFrontiersMapSettings](../../../Assets/Game/ProceduralGeneration/Settings/FourFrontiersMapSettings.asset) đặt 30/120 cây, 3/12 mỏ ở nhà | Thử 40/120 cây, 4/12 mỏ. Giữ tổng số điểm để tách ảnh hưởng của phân bố |
| Tài nguyên quý | [GroupOutpostResources](../../../Assets/Game/ProceduralGeneration/Core/StrategicResources.cs) điều chỉnh vị trí. [Enrich](../../../Assets/Game/DOTS/Integration/EnemyWaveManager.Outposts.cs) chọn tối đa 4 cây hoặc 2 mỏ gần đồn theo loại, bỏ qua điểm khởi đầu | Xác định cấp tại bước sinh map, dùng chung cho mô phỏng, hiển thị và lưu trận. Không chọn lại khi đồn sập |
| Khai thác | [GameplayResource](../../../Assets/Game/DOTS/Runtime/GameplayComponents.cs) có Claims, Capacity, Harvests và Richness. Capacity giới hạn chỗ làm, Harvests đếm lượt | Thêm trữ lượng độc lập, trừ đúng lượng đã lấy, xử lý nhát cuối một lần |
| Kho | [GameplayEconomyJob](../../../Assets/Game/DOTS/Runtime/GameplayEconomyJob.cs) đã có FindDepot và bước Deposit | Kiểm tra lại đường tới kho hợp lệ khi xây hoặc mất kho. Chỉ cộng ví khi giao hàng |
| Lưu | [MatchSaveData](../../../Assets/Game/SaveLoad/Core/MatchSaveData.cs) lưu số lượt và chỗ làm, chưa có lượng gỗ/vàng còn lại | Lưu cấp, trữ lượng và trạng thái cạn theo định danh điểm đặt ổn định |

## 3. Cấu hình thử nghiệm đầu tiên

| Vùng | Cây | Mỏ | Vai trò |
|---|---:|---:|---|
| Nhà | 40 | 4 | Cây, vàng thường thành nhiều cụm nhỏ, chừa lối xây kho và đi lại |
| Ngoại ô | 24 | 2 | Cụm tiếp tế thứ hai, thử 2 cây xanh ngọc, còn lại loại thường |
| Đồn 1 | 20 | 0 | Rừng, ít nhất 4 cây xanh ngọc |
| Đồn 2 | 8 | 3 | Khai khoáng, giữ cụm mỏ đặc trưng, ít nhất 2 mỏ xanh |
| Đồn 3 | 16 | 1 | Hỗn hợp, 4 cây xanh ngọc và 1 mỏ xanh. Dùng cừu từ tổng hiện có nếu placement cho phép |
| Đồn 4 | 12 | 2 | Thử 4 cây xanh lam và 2 mỏ tím ở sườn ngoài, có đường vào trước khi hạ cổng |
| **Tổng** | **120** | **12** | Mỗi điểm chỉ tính một lần |

Đây là ngân sách mục tiêu. Ngoại ô là phần đường nằm ngoài vùng xuất phát và ngoài cụm đồn, không thêm region thứ sáu. Ưu tiên đường đi, hạn mức tại nhà và điểm quý đặc trưng. Có thể chuyển cây thường giữa các vùng ngoài nếu thiếu đất. Ghi lại số lượng thực tế và lý do đổi. Nếu không thỏa điều kiện bắt buộc thì thử lại có giới hạn, sau đó dùng bản dự phòng đã kiểm tra cùng phiên bản.

| Cấp | Gỗ mỗi cây | Vàng mỗi mỏ | Sản lượng mỗi nhát trước nâng cấp |
|---|---:|---:|---:|
| Thường | 80 | 300 | ×1 |
| Xanh ngọc / vàng xanh | 200 | 700 | ×1,5 |
| Xanh lam / tinh thể tím | 350 | 1.200 | ×2 |

Ở nhà có tối đa 3.200 gỗ và 1.200 vàng trong các điểm khai thác, chưa kể ví đầu trận và thưởng. Chưa suy ra ngày cạn từ hai số này. Nếu 40 cây khiến người chơi ở nhà cả trận, thử giảm lượng gỗ mỗi cây trước khi giảm mật độ rừng. Phá đồn cuối kết thúc trận ngay, nên phải thử tiếp cận mỏ từ bên sườn khi đồn còn sống. Đồn 4 cũng có thể bị đánh trước.

## 4. Thứ tự triển khai và điều kiện hoàn tất

Mỗi bước có một thay đổi Git riêng kèm cập nhật Markdown, seed, cấu hình, kết quả và giới hạn. Chỉ bật mặc định cho trận mới sau bước 6. Dùng cấu hình thử riêng trong thời gian phát triển.

### Bước 0 — Đo mốc gốc và khóa kịch bản

- Ghi phiên bản generator, seed, hash cấu hình, loại map dự phòng nếu có, đội hình worker, nâng cấp, thứ tự xây và thời lượng từng pha.
- Chạy seed 0, 1, 1543. Ghi gỗ/vàng giao về mỗi phút, thời gian chuyến khứ hồi, chi phí đội phòng thủ và ngày đầu tiếp cận tài nguyên ngoài nhà. Không gán ngày cạn cho bản khai thác vô hạn.
- Hoàn tất khi có bảng số liệu gốc và cách lặp lại cùng kịch bản. Giữ nguyên thông số khác khi so sánh A/B.

### Bước 1 — Dữ liệu, phiên bản map và checkpoint

- Bổ sung cấu hình theo loại và cấp, có kiểm tra giá trị dương. Dự kiến dùng `InitialStock`, `RemainingStock`, `Richness` và trạng thái cạn suy ra từ lượng còn lại. Dùng chế độ riêng cho tài nguyên vô hạn cũ. Không dùng số 0 cho cả hai nghĩa.
- Tách phiên bản bố trí map khỏi phiên bản save. Kiểm tra các nhánh đang cố định generator v4, đặc biệt GroupOutpostResources, validator và bản dự phòng. Không đổi ý nghĩa seed của snapshot cũ.
- Nâng schema checkpoint dự kiến từ v4 lên v5. Cập nhật capture, restore, validator, codec và catalog. Dùng định danh placement trong snapshot, không dùng Entity.Index. Lưu cả điểm đã cạn để khi tải lại không sinh lại cây. Giữ v4 ở chế độ kinh tế cũ vì Harvests không đủ để suy ra lượng đã lấy. Không bỏ kiểm tra fingerprint.
- Đạt khi tải lại đúng điểm nguyên vẹn, đang khai thác, vừa cạn và worker đang mang hàng. Từ chối lượng âm, vượt mức ban đầu, ID trùng và cấp sai. Kiểm tra tải v3/v4 qua đường tương thích hiện có.

### Bước 2 — Sinh cụm theo đường đi và mức nguy hiểm

1. Tạo địa hình và vùng như hiện nay. Dùng BFS trên ô đi được từ lối ra Town Hall. Đo tới ô worker có thể đứng cạnh tài nguyên, tránh đo xuyên nước hoặc tường.
2. Phân loại vùng theo thứ tự nhà, cụm đồn theo region và khoảng cách tới cổng, rồi ngoại ô. Chọn tâm cụm bằng seed, rải điểm quanh tâm. Dùng thứ tự ô ổn định để phân xử khi đồng điểm.
3. Giữ trống footprint mỏ, đường nối, cửa đồn, chỗ đứng lính, đất xây ban đầu và ít nhất một phía khai thác được. Kiểm lại đường đi sau khi đặt. Không cộng thêm tài nguyên ngoài ngân sách khi nâng cấp một điểm.
4. Chuyển Enrich thành bước đọc cấp đã sinh cho map mới. Giữ nhánh cũ khi tải legacy. Cấp không phụ thuộc thứ tự tạo GameObject hay số đồn còn sống.

Đạt khi cùng seed và cấu hình cho cùng danh sách tọa độ, loại, cấp và trữ lượng. Không có điểm quý ở nhà, không có điểm cô lập, đủ tổng và còn đường tới tất cả đồn. Kiểm tra cả đường sinh thường và dự phòng.

### Bước 3 — Trừ trữ lượng và giải phóng điểm khai thác

- Dùng chung một phép thu hoạch cho [TryGatherAtImpact](../../../Assets/Game/DOTS/Runtime/GameplaySimulationSystem.cs) và nhánh theo thời gian trong GameplayEconomyJob. Mỗi nhát chỉ đi qua một nhánh. Kiểm tra mục tiêu, tầm với, chỗ trống trong túi và trữ lượng trước khi thay đổi dữ liệu.
- Tính lượng yêu cầu sau hệ số cấp và nâng cấp. Lấy giá trị nhỏ nhất giữa yêu cầu, chỗ trống và lượng còn lại. Cập nhật túi và điểm tài nguyên trong cùng thao tác có thứ tự. Ví dụ còn 3 vàng, hai worker cùng xin 5 thì tổng nhận là 3, chỉ phát một sự kiện cạn. Không phát thưởng cho nhát lấy 0.
- Giữ quy tắc làm tròn ×1,5 theo lượt hữu hiệu. Kiểm riêng GiantAxe với cây phụ, GoldenFever, TreasureHunter, thưởng kho và kỹ năng gọi hộ vệ. Ghi thưởng sinh thêm vào cột riêng để kiểm toán. Với GiantAxe, cây phụ phải còn trữ lượng và bị trừ đúng lượng thực lấy từ nó.
- Khi cạn, ngừng nhận việc, nhả từng claim đúng một lần, giữ hàng đã lấy, bỏ mục tiêu cũ và cập nhật ô bị chặn. Gom thay đổi lưới trong một tick. Giữ bản ghi cạn ngay cả khi đã dọn GameObject.

Đạt khi số dư luôn trong giới hạn, lượng ban đầu bằng lượng còn lại cộng lượng đã lấy từ điểm, không nhân đôi hàng khi đổi lệnh hoặc tải trận. Không làm thay đổi hành vi cừu.

### Bước 4 — Worker, kho và vùng an toàn

- Ưu tiên giao hàng đang mang. Tìm điểm cùng loại còn chỗ, có đường đến, đã khám phá và thuộc vùng làm việc an toàn. Thử bán kính 8 ô đường đi từ điểm cũ. Không tự đi vào vùng đồn đang hoạt động hoặc vượt vùng được giao. Lệnh trực tiếp của người chơi cho phép khai thác mạo hiểm.
- Khi không có điểm, trở về kho hợp lệ hoặc nhà, chuyển chờ và báo một lần theo cụm. Nếu mất mọi đường về, giữ hàng và báo bị chặn. Tránh quét toàn bản đồ mỗi frame.
- So sánh hai kho theo quãng đường thực. Kiểm tra kho mới xây, kho bị phá, đổi lệnh và Recall lúc gần cạn. Không tự tạo công trình kho mới nếu kho hiện tại đã đáp ứng.

Đạt khi worker không kẹt ở điểm cạn, không mất hàng, không tự xuyên vào đồn. Cùng một cụm xa phải đo được hiệu quả có và không có kho tiền tuyến.

### Bước 5 — Phản hồi cho người chơi

- Phân biệt cấp bằng màu và hình dạng lá hoặc tinh thể. Chọn điểm để xem loại, lượng còn lại/tối đa và hiệu suất. Không thêm dòng cố định dưới đồng hồ.
- Cây đổ để lại gốc, mỏ vỡ thành đá vụn. Phần trang trí không còn collider chặn xây. Đồng bộ sương mù, minimap và trạng thái đã khám phá, không tiết lộ cạn kiệt ngoài tầm nhìn.
- Thử cảnh báo một lần khi cụm còn 20% và khi cạn. Tận dụng CrownAudio trước khi tạo thêm SFX. Cập nhật tutorial về kho và tài nguyên xa, dùng Ticketing/MultiType theo quy ước đang có.

Đạt khi hình ảnh, âm thanh, lệnh chuột, minimap và trạng thái ECS thống nhất trước và sau khi nạp lại.

### Bước 6 — Cân bằng và phát hành

- So sánh A là bản gốc, B chỉ thay phân bố, C thêm cạn kiệt, D thêm kho tiền tuyến vào chiến thuật của C. Giữ cùng seed và kịch bản. Chạy riêng chiến thuật thủ tại nhà và chủ động mở rộng. Phân biệt hàng giao kho với số dư ví sau chi tiêu.
- Mục tiêu thử là đủ phòng thủ ngày 1–2, có động lực đi xa ngày 3–4, lập kho hoặc chiếm đồn ngày 5–6. Không ép cạn theo đồng hồ. Nếu người chơi kẹt trước khi xây được quân, điều chỉnh trữ lượng hoặc khoảng cách cụm tiếp tế. Nếu đi xa ít lợi, kiểm tra thời gian vận chuyển trước khi tăng thưởng.
- Chỉ phát hành khi qua kiểm thử tính đúng, đường đi, lưu trận và cân bằng. Nếu phải tắt tính năng, chỉ đổi cấu hình cho trận mới, tiếp tục đọc đúng luật của trận đã lưu.

**Sau bản chính** — Thử kỹ năng trồng lại cây có chi phí, thời gian chờ và kiểm tra ô trống. Không cho vàng tái sinh. Tách thử nghiệm này để không làm sai phép đo kinh tế hữu hạn ban đầu.

## 5. Kiểm thử và bằng chứng cho khóa luận

| Nhóm | Cách chạy dự kiến | Dữ liệu phải giữ |
|---|---|---|
| Map | Unity Test Runner, EditMode. Mở rộng [ProceduralMapGeneratorTests](../../../Assets/Game/ProceduralGeneration/Tests/Editor/ProceduralMapGeneratorTests.cs). Chạy 0, 1, 1543 hai lần rồi quét 0–99 | Hash placement, số điểm theo vùng/cấp, khoảng cách BFS, số lần thử, lý do fallback |
| Kinh tế | Mở rộng GameplaySimulationTests. Thử 1 và nhiều worker, hai chế độ thu hoạch, nâng cấp, kho bị phá, nhát cuối lẻ | Stock trước/sau, hàng trong túi, hàng giao, thưởng, claims, số sự kiện cạn |
| Save | Mở rộng SaveLoadTests và Play Mode. Lưu trước nhát cuối, sau nhát cuối và khi đang vận chuyển | Schema, ID, cấp, số dư, hàng và ô đi được trước/sau tải |
| Trải nghiệm | MainMenu → New Game → seed 1543. Thử đi gần, đi xa, đặt kho, Recall, phá đồn, thắng | Ảnh cùng vị trí, thời điểm mở rộng, lý do đổi chỗ, thời gian worker chờ |
| Hiệu năng | Unity Profiler trên cùng máy, bản Player cùng cấu hình. Đo sinh map riêng. Sau khởi động đo 3 lượt 60 giây cho từng kịch bản, gồm nhiều điểm cùng cạn | Thời gian sinh, CPU p50/p95, GC Alloc/frame, số lần tìm đường và cập nhật lưới, phiên bản build và phần cứng |

Lưu CSV, ảnh và báo cáo kiểm thử trong `Evidence/ResourceEconomy/<commit>/`. Mỗi dòng ghi seed, biến thể, ngày, số worker, loại tài nguyên, lượng nhận/phút, lượng còn ở nhà, thời điểm đi xa, số chuyến và thời gian chờ. So sánh từng cặp cùng seed trước khi tổng hợp. **Chưa có số đo cho thiết kế này.**

## 6. Tài liệu liên quan

[Thuật toán sinh map](HowItWorks.md) · [Phân bố và topology](S5-ResourcesTopology.md) · [Kiến trúc đồn](../Conquest/Architecture.md) · [Quy ước DOTS](../DOTS/DevelopmentGuide.md) · [Validator checkpoint](../../../Assets/Game/SaveLoad/Core/SaveValidator.cs)

Khi triển khai từng phần, bổ sung vào tài liệu module tương ứng mô tả trước/sau, cấu hình thực tế, đường dẫn mã, commit, cách tái hiện, kết quả đã đo và giới hạn. Giữ bản kế hoạch này làm mốc đối chứng.

## Nhật ký B0 — đối chứng tại 61b494f8

Unity MCP, FourFrontiersMapSettings, TryGenerate rồi GroupOutpostResources thành công cả ba lần. Khoảng cách dưới đây là Manhattan từ tâm vùng 0 tới điểm đặt khởi đầu, không phải độ dài đường đi. Thời gian dùng Stopwatch, một lượt trong Editor, gồm cả bước gom đồn.

| Seed | Cây gần–xa | Mỏ gần–xa | Sinh và gom (ms) | Giây mô phỏng | Gỗ/phút | Vàng/phút |
|---|---|---|---:|---:|---:|---:|
| 0 | 12–16 | 19–22 | 283 | 61,76 | 58,29 | 38,86 |
| 1 | 9–16 | 19–19 | 286 | 62,35 | 57,74 | 38,49 |
| 1543 | 11–16 | 17–22 | 127 | 52,70 | 68,31 | 45,54 |

Cả ba map có 30/120 cây và 3/12 mỏ tại nhà. Trong ProceduralGame, tắt tự lưu, xếp ba worker theo tọa độ X tăng dần, giao hai người đầu lần lượt tới cây và mỏ gần nhất theo khoảng cách thẳng từ vị trí từng người. Người thứ ba đứng chờ. Không xây, không chi tiêu, không nâng cấp. Mỗi lượt ví tăng từ 100/100 lên 160/140, tính tốc độ bằng chênh lệch ví nhân 60 chia thời gian từ lúc giao việc. Seed 1543 chạy tốc độ 2, hai seed còn lại tốc độ 3. Các chuyến giao rời rạc và cửa sổ đo khác nhau nên không xếp hạng seed. Chưa đo chi phí phòng thủ hai đêm, từng chuyến hoặc quyết định mở rộng của người chơi.

## Nhật ký B1 — dữ liệu và checkpoint

Schema 5 lưu InitialStock, RemainingStock và Richness trong bản ghi resource theo ID đối tượng ổn định. InitialStock bằng 0 biểu thị kinh tế cũ. Điểm cạn có InitialStock dương và RemainingStock bằng 0. Codec điền giá trị legacy khi đọc v3/v4 và tiếp tục đối chiếu fingerprint. Bốn kiểm thử Unity đạt, gồm lưu và đọc điểm còn 17 đơn vị hoặc đã cạn, từ chối số dư vượt mức, đọc v3 và kiểm tra catalog tương thích. Chưa gắn trữ lượng vào lượt khai thác ở bước này.

## Nhật ký B2 — cấu hình phân bố thử

FrontierEconomy trong ProceduralMapSettings bật mức 40 cây và 4 mỏ gần nhà trên FourFrontiers, giữ tổng 120 và 12. Bốn vùng ngoài lần lượt nhận 26/14/22/18 cây và 0/4/1/3 mỏ, đã gộp ngân sách ngoại ô vào từng vùng vì bản đồ hiện có bốn vùng ngoài. Khoảng cách và khả năng tiếp cận tiếp tục dùng BFS cùng kiểm tra footprint và đường rộng. Editor chạy 6/6 bài mới và cũ trên seed 0, 1, 1543, gồm lặp placement sau khi gom đồn. Khi cấu hình thử hết lượt, generator thử seed 1543 với chính hạn mức mới. B2 để cấu hình thử tắt mặc định. Cấp tài nguyên tiếp tục dựa trên cụm đồn, sẽ gắn vào giao dịch hữu hạn ở B3.

## Nhật ký B3 — khai thác hữu hạn

Cấu hình thử khởi tạo trữ lượng từ cấp cây và vàng lúc bắt đầu trận mới. Hai nhánh thu hoạch dùng CollectResource để chặn nhát cuối theo sức chứa và lượng còn lại. GiantAxe trừ lượng thực nhận trên cây phụ. Worker còn hàng quay về giao trước khi dừng việc và điểm cạn từ chối yêu cầu khai thác mới. Unity chạy đạt 8/8 bài nhóm trữ lượng, thời điểm animation và luồng giao hàng, gồm hai worker chia 3 gỗ ở cả hai chế độ. Thay đổi hiển thị và tự giao điểm mới thuộc bước sau.

## Nhật ký B4 — đổi điểm khai thác

Sau khi trả hàng, worker rời điểm hết trữ lượng và bridge tìm điểm cùng loại còn chỗ. Chỉ xét trong 8 đơn vị quanh điểm cũ, đã khám phá, có đường xác nhận và chiều dài đường từ worker tối đa 12 đơn vị. Bỏ đường đi vào bán kính 8 quanh đồn còn hoạt động. Khi không chọn được điểm, worker đi về cạnh Town Hall nếu có. Lệnh trực tiếp vẫn cho phép mạo hiểm. Kho dùng tuyến nộp hàng hiện có. Unity đạt 5/5 bài hồi quy trữ lượng và kho. Đo đường đi và lựa chọn điểm trong Play Mode thuộc B6.

## Nhật ký B5 — trữ lượng và phản hồi

Bấm vào điểm khai thác trong tầm nhìn để đọc số còn lại trên tối đa. Dưới 20% và khi cạn phát phản hồi theo từng điểm trong khung hình. Dùng Fall và Rubble từ CrownAudio. Khi cạn, đổi hình sang gốc cây hoặc đá và tắt collider, lưu thực thể để nạp lại đúng trạng thái. Tài nguyên quý dùng xanh ngọc ở vùng ngoài, xanh lam và tím ở thành trì. Unity đạt 8/8 bài hồi quy trữ lượng, sự kiện và sinh map. Cảnh báo hiện theo điểm tài nguyên, chưa gộp theo cụm.

## Nhật ký B6 — bật cho trận Conquest mới

FourFrontiersMapSettings bật FrontierEconomy. Authoring lấy luật Survival từ scene và chỉ dùng bản đồ chuẩn bị trước nếu khớp tùy chọn. Checkpoint lấy cấu hình đã áp dụng. Tutorial nhắc kiểm tra trữ lượng và dùng kho ở vùng xa. Animator tài nguyên dừng khi cạn để giữ hình gốc cây hoặc đá vụn.

Quét Unity Editor MCP seed 0–99, sinh map và gom tài nguyên gần đồn. 100/100 thành công trong số lượt thử cấu hình. Thời gian Editor cho hai bước có trung vị 80,39 ms và p95 232,25 ms theo hạng 95/100. Không dùng số này làm ngân sách Player. Play Mode seed 1543 có 40 cây và 4 mỏ ở nhà, 16 điểm quý. Thử đặt cây thường đang có 80 gỗ xuống còn 3 để tăng tốc kiểm tra nhát cuối. Một worker thu đúng 3 gỗ, ví từ 100 lên 103, claims về 0 và collider tắt. Checkpoint v5 317.979 byte tải lại trong bộ nhớ và giữ đúng một cây cạn, 103 gỗ và đủ bốn đồn. Phép thử cưỡng bức trữ lượng chỉ thực hiện trong phiên kiểm tra.

Các mốc ngày trong thiết kế vẫn là mục tiêu playtest. Chưa đo A/B theo chiến thuật cả trận, chi phí đội phòng thủ, lợi ích kho tiền tuyến trên nhiều kịch bản hoặc hiệu năng Player. Ngân sách ngoại ô hiện nằm trong hạn mức bốn vùng ngoài, cấp quý dựa trên cụm đồn. Cảnh báo theo từng điểm, chưa có cảnh báo tổng theo cụm hoặc kỹ năng trồng lại cây.

Lượt kiểm sau khi tắt Animator xác nhận sprite ExhaustedTree. Giới hạn đường đi từ vị trí worker tăng lên 32 đơn vị để tính cả chặng quay lại từ kho. Điểm thay thế vẫn phải trong 8 đơn vị quanh điểm cũ.

Bộ hồi quy Unity EditMode đạt 78/78 bài về checkpoint, khai thác, sinh map và kho. Giới hạn 32 đơn vị là thay đổi sau lượt EditMode.

Lượt Play Mode cuối trên seed 1543 xác nhận worker chuyển sang Entity tài nguyên khác sau khi giao hết 3 gỗ. Ví đạt 123 gỗ sau chuyến tiếp theo. Cây cạn giữ sprite ExhaustedTree và 0 collider bật.
