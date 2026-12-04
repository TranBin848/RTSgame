# Thanh lệnh chung trong ProceduralGame

ProceduralGame và SampleScene dùng prefab SharedActionBar dưới HUD. GameManager chỉ bind dữ liệu trận vào prefab khi khởi động. Hai hàng Production và Construction dùng HorizontalLayoutGroup để canh giữa các nút đang hiện.

| Phím | Lệnh | Điều kiện hiển thị |
|---|---|---|
| F | Huấn luyện Worker | Có TownHall |
| Q | Huấn luyện Archer | Có Archery Range hoàn thiện |
| E | Huấn luyện Warrior | Có Barrack hoàn thiện |
| 1–5 | Đặt Tower, Storage Pit, Granary, Barrack, Archery Range | Chọn riêng một Worker có thể điều khiển |

HUD đọc danh sách công trình của người chơi, chọn nhà sản xuất phù hợp đầu tiên còn hoạt động và đã hoàn thành. Click và phím tắt gọi cùng một hàm. Lệnh huấn luyện chuyển nhà sản xuất vào action hiện có, thanh toán sau khi queue chấp nhận. Với lệnh xây, HUD mở placement, gameplay kiểm tra lại chi phí và trừ khi xác nhận vị trí. Tower cần expansion_tower và Archery Range cần military_archery. Hai action xây mới mặc định dùng 100 vàng, 100 gỗ, 10 giây và vùng đặt 3×3. Có thể chỉnh các asset BuildBarrackAction và BuildArcheryRangeAction trong Inspector.

Di chuột để xem icon và số lượng từng tài nguyên. HUD so với ví hiện tại, đủ hiện xanh, thiếu hiện đỏ. Nhấn một lệnh thiếu tiền giữ tooltip hai giây. Thanh dùng lại các nút có sẵn trong prefab và đối chiếu các lệnh sản xuất với danh sách nhà mỗi frame. Chưa đo chi phí CPU, có thể đo SharedActionBar.Update trong Unity Profiler khi tăng số công trình.

## Thêm nút trong Inspector

1. Mở prefab SharedActionBar trong Assets/Game/Prefabs/UI. Nhân đôi nút có kiểu hiển thị mong muốn trong hàng Production hoặc Construction.
2. Trên SharedCommandButton, gán Action và chọn Key. Thay nhãn Name cho nút chữ. Nút icon lấy hình từ Action. Chọn None nếu nút không dùng phím tắt.
3. Kéo nút lên hoặc xuống trong Hierarchy để đổi thứ tự trong hàng. Dùng phím khác các nút có thể cùng xuất hiện.

BuildActionSo hiện khi chọn riêng một Worker. Action triển khai IProductionAction hiện khi có nhà phù hợp đã hoàn thiện và nhà đó có action trong danh sách Actions. Các action còn lại luôn hiện và chạy qua ActionSO.Excute. Muốn đổi kiểu dáng, chỉnh trực tiếp các GameObject trong prefab.

## Kiểm chứng

### Hiện hàng công trình mỗi lần chọn Worker

Điều chỉnh theo yêu cầu mới: chỉ ReplayReveal khi Refresh chuyển từ không chọn riêng Worker sang chọn riêng Worker. Chuyển thẳng giữa các Worker giữ nguyên tiến độ animation và hàng nút. Kiểm trạng thái tại Refresh tránh sự kiện deselect tạm thời bên trong SetSelectedUnits làm phát lại hiệu ứng. Kiểm chứng trong ProceduralGame: lần mở đầu timer=0, đổi Worker sau khi hiện xong timer=0,28, bỏ chọn rồi chọn lại timer=0.

SharedActionBar đăng ký OnSelectionChanged và chạy ReplayReveal cho từng BuildActionSo khi lựa chọn có đúng một Worker hợp lệ. Năm nút có CanvasGroup lưu trong prefab, fade 0→1 và scale 0,85→1 bằng SmoothStep trong 0,28 giây, trễ lần lượt 0,035 giây theo thứ tự nút. Animation hiển thị độc lập trạng thái đủ giá, click và hover, nên lần chọn sau vẫn có hiệu ứng. Timer chạy bằng unscaledDeltaTime và reset khi chọn lại, không tạo thêm coroutine.

Đã kiểm Unity MCP ba lần chọn Worker liên tiếp. Mỗi lần alpha cả năm nút bắt đầu bằng 0, mẫu sau khoảng 100 ms tăng lần lượt theo stagger (ví dụ 0,37; 0,20; 0,07; 0; 0), sau 500 ms đều bằng 1. Chưa kiểm Player trong lượt sửa này.

### Nút tìm Worker rảnh cạnh Worker

IdleWorkerPanel cũ đã lưu inactive trực tiếp trong cả ProceduralGame và SampleScene. Bong bóng mới là các GameObject được lưu trong SharedActionBar.prefab, đã có prefab instance trong hai scene; runtime chỉ cập nhật hiển thị, animation và logic focus.

Điều chỉnh kích thước sau duyệt: vòng tròn 40 × 40, nhỏ hơn chiều cao 56 của nút Worker; icon 27 × 27. Ba Z ở các vị trí (-31; 2), (-36; 23), (-13; 37), tản về phía trên trái thay vì xếp sát nhau. Đã lưu prefab và cập nhật instance hiện tại qua Unity MCP.

Prefab có Idle worker ping dùng lại IdleWorkerPanelUI và logic FocusNextIdleWorker. RectTransform của nút bám bên trái Worker, cách mép nút 42 đơn vị tới tâm vòng tròn 52 × 52. IdleWorkerBubble vẽ nền xám đen alpha 0,8, viền trắng và glow mỏng 6 đơn vị. Icon lấy từ Pawn_Icon và cập nhật theo Worker rảnh đầu tiên. Ba nhãn Z dùng font MultiTypePixel-RegularSC, dao động vị trí và scale với pha lệch nhau. Khi bấm, content co nhẹ 12% rồi hồi trong 0,28 giây; Button có tint hover/pressed. Không có Worker rảnh thì chỉ ẩn content, controller vẫn tiếp tục refresh.

Instance IdleWorkerPanelUI cũ không có m_WorkerButton sẽ tự tắt GameObject khi Initialize, nên không tạo thêm UI ping cạnh màn hình. Controller mới nằm trong SharedActionBar được composition root inject game/camera qua cùng đường cũ. Thao tác bị chặn khi CanUseSharedBar=false.

Đã kiểm Unity MCP trong ProceduralGame, IsReady=true, UI cũ active=false, UI mới active=true. Ba Worker rảnh cho focus index 1 → 2 → 0 → 1 qua bốn callback Button. Đã xem ảnh Game View với bong bóng cạnh Worker và ba Z. Chưa kiểm phím/chuột vật lý hoặc Player cho lượt sửa này.

Icon Gold/Wood/Meat trong Requirements được hạ anchored Y xuống -4 đơn vị UI để cân với nét chữ amount. Đã lưu prefab và cập nhật instance đang mở bằng Unity MCP.

### Rải Worker sau khi ra cửa

ProductionBuilding có UsesDoorExit chọn điểm đến riêng cho từng lần sinh trong nửa vòng trước và hai bên nhà, bán kính 3,5–6,5 đơn vị. Chuỗi pha khác nhau theo SaveSpawnSequence tạo phân bố đa dạng mà không dùng random toàn cục. Candidate được resolve qua TilemapManager, loại vị trí gần unit sống hoặc điểm đã được producer giữ chỗ dưới 1,2 đơn vị. Tối đa 40 candidate, nếu hết chỗ thì giữ điểm ra cửa hợp lệ làm fallback. Đường đi tiếp tục dùng MoveActor của DOTS. Reservation dọn khi unit chết, rời điểm đứng hoặc producer unbind; khi load, unit đã đứng được tránh qua vị trí hiện tại.

Đã thử Unity MCP gọi SpawnDotsView liên tiếp 5 lần ở ProceduralGame và đối chiếu năm destination ECS khác nhau. Đây là kiểm đường sinh/presentation trực tiếp, chưa kiểm Player hoặc tải lại hàng loạt Worker đang trên đường.

### Worker bước ra cửa Town Hall (03/12/2026)

Thông báo queued/spawned của cả ba loại quân truyền sizeScale=0,65 vào hệ thống TextPopup dùng chung. TownHall.prefab có SpawnPoint ở local (0; -2,05; 0), hướng xuống và scatter bằng 0. Training vẫn hoàn tất qua DOTS và gọi ProductionBuilding.SpawnDotsView như trước.

Footprint navigation phủ cả ô chân cửa. Vì vậy Town Hall chọn vị trí mô phỏng từ điểm phía trước cửa qua TilemapManager.TryResolveWalkableDestination; ProductionSpawnExit nội suy offset hiển thị từ cửa về vị trí mô phỏng trong 0,6 giây. Unit đồng thời nhận MoveActor hướng xuống thêm 0,75 đơn vị. Offset chỉ là dữ liệu render của FootDepth, được reset khi disable và khi animation kết thúc. WorldDepthPresentation đăng ký renderer ngay khi sinh để shader xuất hiện đúng ngay frame đầu. Nếu không tìm được ô hợp lệ, hệ thống dùng điểm yêu cầu phía trước cửa như fallback.

TownHall.OnUnitSpawned kích hoạt một nhịp scale/lắc 0,36 giây. Biên độ cấu hình trên prefab gồm scale 0,055 và góc 1,4 độ, giảm dần về trạng thái nghỉ. Shader dùng pivot ở đáy sprite. Bóng silhouette dùng cùng biến đổi và offset. Transform, collider và native simulation của công trình không nhận punch. Các animation dùng deltaTime giới hạn 0,05 giây mỗi frame để vẫn thấy phản hồi khi frame bị khựng; pause giữ nguyên và disable khôi phục.

Đã kiểm Unity MCP trong ProceduralGame với training thật: queued popup có hệ số ngẫu nhiên đã nhân sizeScale, mẫu m_Size=0,647. Worker có vị trí hiển thị đầu đúng cửa (khoảng cách 0), shader FootDepth được gán ngay và không có lỗi compile shader. Worker đi từ vị trí mô phỏng (-12,50; -6,50) đến (-12,50; -7,30), rồi Idle; offset trở về 0. Mẫu TownHall punch scale=1,02846 và tilt=0,00146 rad, transform giữ nguyên; sau animation scale=1 và tilt=0. Chưa kiểm Player hoặc hồi quy Save/Load đầy đủ cho lượt thay đổi này. Animation chỉ là presentation, không đưa thêm trạng thái vào snapshot gameplay.

### Tiến độ trực tiếp trên nút (03/12/2026)

Mỗi nút trong prefab có Image Remaining time, màu đen alpha 0,38, Horizontal Filled từ phải sang trái và tắt raycast. fillAmount bằng 1 trừ tiến độ hoàn thành, nên phần mờ thu dần khi tác vụ chạy. Không tạo đồng hồ mới trong UI.

GameManager giữ bảng command ID → ActionSO, owner Unit và progress. Các API EnqueueActionUI, UpdateActionUIProgress và CompleteActionUI giữ điểm gọi hiện có nhưng cập nhật bảng dữ liệu thay cho ActionQueuePanel. Bridge DOTS vẫn là nguồn tiến độ xây/huấn luyện; fallback legacy vẫn gửi các giá trị timer vốn có. Save restore gán owner và phục hồi progress của training hiện hành; construction restore cập nhật từ GameplayConstruction. UI lấy tiến độ lớn nhất trong các yêu cầu cùng action còn sống, ưu tiên tác vụ đang chạy trước các mục chờ có progress bằng 0. Khi tác vụ hoàn tất, fill biến mất hoặc trở về đầy cho mục tiếp theo. Khi owner bị unregister, các mục tương ứng được dọn. UI ô cũ không còn được gọi và GameManager không giữ reference ActionQueuePanel.

CanBuild kiểm tra các công trình còn sống có ConstructionAction trỏ cùng prefab. Vì guard được dùng ở lúc mở placement, lúc đặt và trong constructor BuildingProcess, mỗi prefab công trình chỉ được có một bản đang xây. Công trình hoàn thiện hoặc bị phá hủy giải phóng điều kiện này. Các loại khác có thể xây song song. ConfirmationBar không còn consumer trong gameplay, scene thiếu component này vẫn khởi tạo được.

Đã kiểm bằng Unity MCP vào ProceduralGame từ MainMenu với 0 ConfirmationBar: IsReady=true. Thuê Worker cho fill 0,995833 tại progress 0,004167 và panel cũ inactive. Tạo Storage Pit qua BuildingProcess, yêu cầu thứ hai ném InvalidOperationException, busy=true và fill hiện. Khi xây đến progress 0,405, pause giữ nguyên giá trị qua hai mẫu cách 300 ms. Sau đổi lựa chọn và chạy tiếp, construction hoàn tất, fill tắt, CanBuild=true; hai lượt thuê hoàn tất tăng số Worker từ 3 lên 5 và không còn mục training. Ảnh minh họa ở Screenshots/SharedActionBarPreview/button-progress.png. Chưa chạy hồi quy Save/Load đầy đủ hoặc Player cho lượt sửa này.

Glow thanh lệnh được thu còn 8 đơn vị UI ngoài mép nút và 40% cường độ preset Soft White (alpha ổn định khoảng 0,212). Hai thông số Glow Padding và Glow Intensity lưu trên từng SharedCommandButton trong prefab. Đã xác nhận cấu hình đủ tám nút bằng Unity MCP.

Glow nền đủ giá dùng trực tiếp preset Soft White và sprite SoftRectangle của nút MainMenu, tint theo màu riêng của cả tám nút. CommandPlate vẽ sprite glow phía sau mặt nút; phím tắt giữ kiểu vẽ hiện có. Chuyển trạng thái tài nguyên nội suy màu trong 0,22 giây và nhún sáng/phóng nhẹ trong 0,45 giây. Hover phóng nhẹ và tăng sáng. Cả callback Button và phím tắt đi qua InvokeCommand, kích hoạt phản hồi co xuống rồi hồi lại trong 0,3 giây; lệnh thiếu tài nguyên hoặc khóa nghiên cứu nháy đỏ và hiện chi phí như trước. Animation dùng unscaledDeltaTime. Button transition đặt None để tránh tint của Selectable ghi đè màu nền.

Đã kiểm Unity MCP trong SampleScene, ảnh đủ giá cho cả tám nút, mua Worker trừ đúng 10 thịt và kích hoạt pulse; ví 0 từ chối mua và bật rejected; sau cấp tài nguyên, lấy mẫu blend 0,442, statePulse 0,784 trong quá trình animation. Đây là kiểm callback và lấy mẫu runtime, chưa kiểm phím vật lý hoặc Player cho lượt sửa này.

Mỗi lần refresh, thanh so sánh cả Gold, Wood và Meat với giá của từng action. Đủ giá thì Worker dùng nền trắng ngà, Archer và công trình dùng xanh lá, Warrior dùng xanh dương; tên quân chuyển đen với material tắt glow. Thiếu một loại thì phục hồi màu nền, chữ và material ban đầu. Màu đủ giá, nhãn tên và material chữ đen được gán trên SharedCommandButton trong prefab, nên nút thêm mới có thể cấu hình riêng. Màu này phản ánh tài nguyên; điều kiện nghiên cứu vẫn được kiểm tra khi thực thi lệnh. Đã kiểm trong SampleScene qua Unity MCP bằng ví đủ cả ba loại rồi đưa ví về 0, đối chiếu tám nút và ảnh Game View. Chưa kiểm trên Player.

Trong prefab, nút huấn luyện có kích thước 150 × 56 và cách nhau 46 đơn vị UI. Nút xây có kích thước 60 × 58 và cách nhau 14 đơn vị. Khi chọn riêng một dân, tâm hàng xây nằm trên tâm nút Worker, kể cả sau khi mở thêm nút huấn luyện. Nếu mất nhà huấn luyện Worker, hàng xây dùng tâm hàng huấn luyện làm mốc.

Mở MainMenu, vào ProceduralGame. Trong Play Mode đã kiểm tra trạng thái ban đầu chỉ có Worker, chọn dân hiện đủ năm lệnh xây, mua Worker trừ 10 thịt vẫn giữ dân đang chọn, và lệnh Barrack vào placement. Với 0 thịt, callback nút Worker hiển thị tooltip đỏ. Kiểm tra tích hợp qua API dựng hai nhà bằng BuildingProcess và gọi callback hoàn thành của DOTS để đối chiếu nút trước và sau, rồi mua Archer trừ 20 vàng và 30 thịt. Đây là kiểm tra callback, chưa chạy đầy đủ chuỗi người chơi đặt từng nhà và chờ xây xong bằng chuột. Đã xem Game View 1920×1080. Chưa đo benchmark hoặc kiểm trên Player.

Nguồn trong dự án gồm SharedActionBar, SharedCommandButton, các Spawn action, GameManager và [kiến trúc gameplay DOTS](../DOTSGameplay/Architecture.md).

Nút quân dùng nền bo góc và chữ san hô có ánh sáng tán mềm theo nét chữ. Phím bát giác có cạnh dưới xám và ánh sáng tán từ tâm. Tên nút và nhãn phím có Y bằng 0 trong RectTransform. Tên nút và phím dùng atlas SDF tạo từ MultiTypePixel-RegularSC, căn theo nét chữ với margin bằng 0. Material tên quân dùng glow nhẹ và Outline Width bằng 0. Đã đối chiếu tâm của vùng pixel chữ với tâm nút và mặt phím trên ảnh Game View 1920×1080. Hàng xây hiển thị năm icon lấy từ action. Khi hover hoặc mua thiếu, cụm icon và số tài nguyên hiện ngay dưới nút huấn luyện hoặc nổi nhẹ phía trên nút xây. Tên nút, nhãn phím và số tài nguyên dùng font MultiTypePixel-RegularSC. Khi bấm lệnh chưa mở khóa, điều kiện nghiên cứu hiện cạnh Worker.

Sau khi chuyển sang prefab, đã chạy cả hai scene trong Editor. ProceduralGame ban đầu có F, chọn một Worker hiện thêm năm lệnh xây. Callback F trừ 10 thịt, callback phím 4 mở placement Barrack, thiếu thịt hiện chi phí đỏ. Một bản sao prefab có thêm nút phím 6 tự dàn thành sáu cột ở hàng xây. SampleScene có ba nhà huấn luyện đặt sẵn nên hiện cả ba nút huấn luyện khi bắt đầu.
