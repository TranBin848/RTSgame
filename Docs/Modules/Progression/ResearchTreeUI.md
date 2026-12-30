# Giao diện cây công nghệ toàn màn hình

## Cây đối xứng khi chơi

Trước đây vị trí trong prefab quyết định bố cục. Nay ResearchTreePanel.BindView gọi [ResearchTreeLayout.cs](../../../Assets/Game/DOTS/Integration/ResearchTreeLayout.cs) một lần. Kiểm tra bằng Play Mode vì Prefab Mode chỉ hiện bố cục gốc. Không đổi ID, giá hay điều kiện nghiên cứu.

- Trên vùng 3760 × 2000, Economy và Expansion mỗi bên 9 nút cách trục Military 1250 đơn vị. Military có 4 nút chung và 4 hàng con đặt cạnh nhau, mỗi nhóm 5 nút. Tám Synergy ở hàng cuối. Các nhãn dùng tiếng Anh.
- [ResearchTreeGraphic.cs](../../../Assets/Game/DOTS/Integration/ResearchTreeGraphic.cs) lưu các điểm gấp khúc và độ dài. CaptionBands chừa khoảng cho chữ. Khi thay hàng cần kiểm tra cả khoảng trống và các lối đi giữa nhóm. Chọn hoặc trỏ vào Synergy để thấy hai điều kiện. Mỗi trận vẫn chỉ chọn được một Synergy.
- RevealTree dùng thời gian thực. Panel hiện trong 0,24 giây, từng nút phóng lên trong 0,25 giây. Vệt sáng mất 0,23 giây mỗi đường, trễ giữa tầng 0,23 giây. Lần hướng dẫn quét 42 đường thường, giữ khóa phần chưa học. Khi mở lại chỉ quét các đường dẫn đến công nghệ đã học, gồm cả hai đường nếu đã có Synergy. Đóng sớm hủy vệt cũ.
- Đối chiếu [hướng dẫn](../Tutorial/Architecture.md). Kiểm tra T, Esc, mở lại, kéo và zoom, chọn Nature’s Wrath và xem cả hai nút yêu cầu. Kiểm tra lưu cũ bằng SaveCodec với dấu nhận dạng nội dung v13 trước thay đổi. Không thay định dạng lưu cho cây.
- Khi đo, dùng Unity Profiler so sánh CPU, GC Alloc và Canvas.BuildBatch trong hai giây đầu và sau khi ổn định ở cùng độ phân giải. Chưa đo hiệu năng. Bố cục cố định theo 50 ID hiện có, khi thêm công nghệ phải thêm vị trí và kiểm tra đường nối.

### Căn cây và phản hồi khi nhấn

- Trước đây có thể thu tới 0,16 và cửa sổ giữ zoom cũ. Nay ResearchTreePanel.OpenTree gọi ResearchTreeViewport.ResetView mỗi lần mở. Khi vùng hiển thị đổi kích thước cũng tính lại. MinZoom lấy tỷ lệ nhỏ hơn giữa chiều rộng và chiều cao sau khi trừ FitPadding so với kích thước cây, giới hạn 0,01 đến 1. Ở mức này luôn căn giữa. Phóng to tối đa 1,6 và kéo để xem chi tiết.
- Town Hall dùng đỏ san hô. ResearchTreeBloom giữ camera HDR riêng, Bloom intensity 1,35 và scatter 0,36. Viền node phát sáng ở mức 1,95 và 2,65 khi trỏ vào. Không bật ảnh quầng thay thế khi thiếu HDR. Menu chính giữ thông số cũ.
- ResearchTreeNodeButton.OnPointerDown phát xung khi nhấn chuột trái. ResearchTreeEvolutions dùng bán kính 0,54 lần chiều rộng khung sau zoom, chuẩn hóa theo chiều cao overlay. Resources/ResearchLiquid.shader cho sóng đi 0,52 chiều cao mỗi giây, tắt sau 0,42 giây thay vì 0,8. Nhả chuột mới xác nhận chọn. Kéo từ node vẫn thấy xung nhấn.
- Chạy Skip tutorial, đợi hết phần vào trận rồi mở cây, thu hết mức, phóng lớn và kéo, đóng mở lại. Unity MCP Play Mode 1920 × 1080 với GuideRequested bằng false xác nhận cây đóng, không bắt buộc mở và tiến độ 0/50. Zoom 1,3 lệch tâm trở về 0,427 tại (0,0). Bloom hoạt động. Gọi OnPointerDown trên Archery cho tuổi xung bằng 0 cùng khung hình. Tools/ValidateResearchTree.cs có kiểm tra căn lại. Chưa đo độ trễ thiết bị hoặc hiệu năng GPU trên Web.

### Phản hồi trong cây và trên HUD

Trước đây tên Military nằm sát gốc, trạng thái dựa nhiều vào màu viền, Synergy chỉ nhấn mạnh điều kiện trực tiếp và thông báo nghiên cứu chỉ có chữ. Phiên bản mới giữ nguyên catalog, chi phí, thời gian nghiên cứu và logic DOTS. Các đường dẫn bên dưới tính từ Assets/Game.

- DOTS/Integration/ResearchTreeLayout.cs đặt tên Town Hall trên điểm chia nhánh. Bảy ribbon bung ngang từ tâm. ResearchTreeMarks.cs vẽ ribbon và ký hiệu bằng mesh UI, không nhận raycast. Góc trắng chỉ lựa chọn, ổ khóa chỉ điều kiện chưa đạt, dấu tick chỉ đã học. Khi đang học, vệt sáng chạy quanh viền và thanh nhỏ dùng Elapsed / Duration. Khung kim cương có hạt sáng khi đủ điều kiện.
- ResearchTreePanel.cs nối Parent và Other theo ID khi bind. MarkPath lần theo cả hai nhánh và dừng tại nút đã đánh dấu. Refresh cập nhật khoảng 10 lần mỗi giây và khi tương tác. Độ phức tạp duyệt đường dẫn O(V + E). ResearchTreeEvolutions.cs và Resources/ResearchLiquid.shader kết hợp màu trỏ chuột với tiến độ nhánh và dịch nền theo thao tác kéo.
- ResearchTreeViewport.cs giảm vận tốc kéo theo exp(-10 × deltaTime), giới hạn 1200 đơn vị mỗi giây. Cuộn, chọn node hoặc reset dừng quán tính. Nhấn đúp nền trống để căn lại. Kiểm tra kéo thả nhanh, kéo dừng rồi thả, cuộn quanh con trỏ, chọn sát biên và đóng mở lại.
- ProceduralGeneration/Integration/ActionFeedbackPresentation.cs dùng sự kiện ResearchComplete sẵn có. Khi mở cây, Celebrate chạy sáng đường tới node, sau 0,23 giây phát xung, âm thanh, dấu tick và hạt pixel. Node con vừa đủ điều kiện nảy lần lượt cách nhau 0,055 giây. Khi đóng cây, thông báo Research Complete kèm icon dùng lại HUD trong 4 giây. Thử cả hai tình huống với Gathering Tools và Archery. Hover Nature's Wrath để kiểm tra đường qua hai nhánh.
- Scripts/UI/CrownAudio.cs dùng Magic, Scroll, Click, Splash, Deny, Research, Unlock và Burst có sẵn. ResearchCharge.mp3 được tạo bằng [ElevenLabs Sound Effects v3](https://elevenlabs.io/app/flows/zVQPcMqUphPmTJrQMAzR) và nạp trước. Đối chiếu mã bản thu trong [danh mục âm thanh](../Audio/ElevenLabs.csv).
- Hiệu ứng chạy theo thời gian thực của UI. Dùng Profiler so sánh chi phí dựng mesh và GC khi mở, rê liên tục và khi có nâng cấp hoàn tất. Chưa đo GPU hoặc tốc độ bản Web. Cần đối chiếu độ rõ ký hiệu ở các tỉ lệ màn hình khác.

Kiểm thử Editor bằng Unity MCP ở 1920 × 1080, gọi handler và tăng tiến độ bằng TickResearch trong trận thử. Bỏ qua tutorial có 47 khóa, 1 nút đang học sau khi chọn Gathering Tools và 1 dấu hoàn thành sau sự kiện. Đóng cây và hoàn thành Archery nhận đúng icon Archer_Icon_0 cùng dòng Research Complete — Archery. Nhấn đúp qua PointerEventData trả zoom từ 1,4 về 0,427. Qua bài hướng dẫn có 3 nút đã học, 42 đường quét và 57 CanvasRenderer cho 50 nút cùng 7 ribbon. Không đo độ trễ âm thanh hoặc kiểm thử trình duyệt.

## Chỉnh giao diện bằng prefab

Trong `ProceduralGame`, tìm `ResearchTree` dưới HUD. Object này là instance của [ResearchTree.prefab](../../../Assets/Game/Prefabs/UI/ResearchTree.prefab). Mở prefab trong Prefab Mode và bật `SkillTreeOverlay` để xem trước. Bật thêm `Tooltip` nếu cần căn chỉnh bảng mô tả. Tắt lại hai object khi xong để giữ trạng thái ban đầu trong Editor. Khi chạy, panel tự đóng trước khi nhận input.

```text
ResearchTree
├── Open research tree
└── SkillTreeOverlay
    ├── Background
    │   ├── LiquidBackground
    │   └── Particles
    ├── Tech tree bloom
    ├── SkillTreeViewport
    │   ├── Tree navigation area
    │   └── Tree content
    │       ├── Connections
    │       └── Nodes
    ├── Header
    │   ├── Wallet
    │   └── CloseButton
    ├── ResearchControls
    ├── Controls guide
    └── Tooltip
```

- Chỉnh khung, vùng click và bố cục chung trong [SkillNode.prefab](../../../Assets/Game/Prefabs/UI/SkillNode.prefab). Có 50 instance và một Town Hall riêng trong Nodes. Các thuộc tính đã override trên instance được ưu tiên.
- Khi chạy, LayoutBranches ghi đè tọa độ prefab. Chỉnh Row trong ResearchTreeLayout.cs để dời node và cập nhật đường nối tương ứng. Giữ hai nhóm Nodes và Connections cùng hệ tọa độ, điểm neo giữa. ResearchTreeGraphic cập nhật hai đầu từ anchoredPosition. Các nút kết hợp có thêm SecondaryConnection. Pan và zoom tác động lên Tree content.
- Trên SkillNodeView, sửa Description và BranchColor. Đổi ảnh riêng tại Visual/Icon. TechnologyId phải duy nhất và trùng khóa của catalog. Thay đổi ID hoặc thêm công nghệ cần cập nhật dữ liệu, điều kiện, đường nối và hành vi tương ứng. Dữ liệu nâng cấp và bản lưu vẫn thuộc các module cũ.
- Sửa font, màu và cỡ chữ trên Text. Với Best Fit, kiểm tra cả Max Size. Các số lượng, trạng thái, màu khóa, tiêu đề và chi phí do code cập nhật. Nền Liquid và Bloom chạy khi chơi. `SkillIcons.asset` chứa các sprite pixel vẽ sẵn cho 35 nâng cấp mới.

### Luồng xử lý

GameSceneCompositionRoot truyền service vào ResearchTreePanel.Initialize. BindView gắn listener một lần, tra định nghĩa theo ID và khởi tạo hiệu ứng. Mở bằng T, đóng bằng Esc hoặc CloseButton. Kích thước hiển thị được tính lại ở lần mở đầu. Thay đổi trong Play Mode chỉ có hiệu lực tạm thời.

### Kiểm chứng

Để đo chi phí mở cây, so sánh frame khởi tạo scene và frame mở lần đầu trong Profiler, xem CPU Timeline và GC Alloc. Chưa đo chênh lệch hiệu năng trên Player.

Unity MCP đã xác nhận 50 ID riêng biệt, đủ icon và 58 liên kết. Trong Play Mode đã kiểm tra tooltip, chọn Gathering Tools, đóng và mở lại ở zoom 0,7, tiến độ 13,7/20 giây và kết quả 1/50. Dời node thử nghiệm rồi kiểm tra lại đầu nối. [Ảnh Game View](../../../Screenshots/ResearchTreePreview/skill-tree-prefab.png).

## Lịch sử các phiên bản trước

**13/12 — [Cây công nghệ 50 node](EvolutionTree.md)** bổ sung 30 nâng cấp thường, 5 lựa chọn kết hợp, nền Liquid và checkpoint phiên bản 3.

**04/12.** Cây hiện tại có 15 công nghệ. Town Hall nằm ở tâm, ba nút gốc nằm trên một tam giác đều, cùng bán kính và cách nhau 120°. Ba nhánh dùng chung bố cục với các tọa độ xoay quanh tâm. Ba nút kết hợp nằm giữa các cặp nhánh, với hai đường nối theo điều kiện thực tế. Khi mở lần đầu, viewport căn tâm và tính mức zoom từ kích thước vùng cây.

Toàn bộ giao diện dùng tiếng Anh và font `Ticketing`. Node dùng sprite `ResearchNodeOctagon.png`, là khung gần vuông với bốn góc vát ngắn. Node khóa hiển thị dấu `?` và tắt quầng sáng. Công nghệ đã hoàn thành hoặc đã đủ điều kiện tiên quyết hiện icon. Công nghệ còn khóa ẩn tên, hiệu ứng và chi phí, kể cả khi rê chuột.

Viền sprite được nới vào phía trong để giữ cùng kích thước ô và góc vát. Mesh nền UGUI vẽ 58 tàn lửa hổ phách và cam rơi phía sau cây. Chuyển động dùng `Time.unscaledTime` và pha riêng của từng hạt. Lớp này nằm sau node và tooltip, không nhận input và chỉ cập nhật khi cây mở.

Tiêu đề, ví, bảng **Controls** và các nút nằm ngoài vùng `Tree content` nên giữ nguyên vị trí và kích thước khi kéo hoặc zoom. Bảng **Controls** minh họa kéo bằng chuột trái và zoom bằng con lăn. Thao tác kéo và cuộn bắt đầu trong vùng giữa màn hình quanh cây, rộng 53% và cao 79% khung nhìn. Khoảng kéo ngắn ở mức zoom ban đầu và tự nới khi phóng lớn để vẫn xem được các nút ở rìa.

Khi hover, phần hình của node nghiêng và rung nhẹ theo dao động tắt dần, còn vùng nhận chuột giữ nguyên. Tooltip bo góc, hiện dần và phóng nhẹ. `ResearchTitleWave` dịch các glyph của tiêu đề theo sóng sin. Lõi dây nối dày 5,8 đơn vị canvas, với hai lớp biên đậm hơn ở các đường đang mở.

Rê chuột lên công nghệ đã lộ để xem hiệu ứng, chi phí và thời gian. Hàng chi phí căn giữa theo tổng chiều rộng của các cặp icon và số lượng. Thời gian nằm ở dòng riêng dưới đường phân cách. Tên lấy màu của nhánh, số hiệu ứng dùng xanh ngọc và giá thiếu tài nguyên chuyển đỏ. Tooltip ẩn khi rời nút hoặc kéo cây. Bấm nút để chọn, sau đó xác nhận bằng nút **Research** ở góc dưới bên phải. Cấp đạn dùng **Supply tower arrows** tại vị trí đó. Công cụ `RTS/Progression/Configure Research Tree UI` gán font, sprite và preset glow cho scene khi thiết lập lại giao diện.

Play Mode ở 1920 × 1080 xác nhận 12/15 nút ẩn khi bắt đầu. Raycast trúng vùng cố định của node trong khi hình node dịch chuyển. Mesh tiêu đề thay đổi theo thời gian và tooltip đóng khi rời nút. Tooltip công nghệ khóa giấu chi phí, còn lệnh **Research** cho Gathering Tools trừ 40 gỗ. Đo trên mesh xác nhận lõi dây nối rộng 5,8 đơn vị canvas. [Ảnh Game View](../../../Screenshots/ResearchTreePreview/octagon-node-hover.png). Chưa kiểm tra Player build hoặc độ phân giải khác.

Kiểm tra bố cục chi phí ở 1920 × 1080 cho Gathering Tools xác nhận hàng 40 gỗ, 15 vàng, 0 thịt nằm giữa tooltip và đường kẻ tách dòng 20 sec. [Ảnh Game View](../../../Screenshots/ResearchTreePreview/centered-research-costs.png).

## Bloom hậu kỳ cho viền node

`ResearchTreeBloom` đồng bộ vị trí, tỷ lệ và góc xoay của các viền đã lộ và các nút đang tương tác được sang một camera trực giao. Bản sao sprite dùng `SpriteEmission` để tạo vùng sáng HDR. Hai nút **Close** và **Research** dùng nền tối và viền cam như bảng **Controls**. Khi hover, phần hình của nút nảy nhẹ, mặt chuyển trắng và trở thành nguồn Bloom. Ô nhận chuột giữ nguyên vị trí. Camera dùng một Volume cục bộ có Bloom của URP 17.3 và render ra RenderTexture ARGBHalf. Shader `ResearchTreeBloomComposite` cộng ảnh này vào nền chung. Chữ, icon và tooltip vẫn do Canvas overlay vẽ ở độ phân giải gốc.

Ở bản cũ Bloom dùng cường độ 3,15. Mức phát sáng của viền tăng từ 3,1 lên 4,65 khi hover.

Ảnh cập nhật ở 1920 × 1080 cho thấy viền dày hơn và tàn lửa phân bố trên cả bốn vùng của nền. So sánh mesh qua hai thời điểm kiểm được 58 hạt, với 57 hạt đi xuống và một hạt quay lại đầu chu kỳ. Đóng cây tắt lớp nền và camera Bloom. [Ảnh Game View](../../../Screenshots/ResearchTreePreview/embers-and-stronger-bloom.png).

Camera chỉ chạy lúc cây mở. RenderTexture dùng nửa độ phân giải của lớp overlay và được giới hạn ở 1024 × 576. Khi HDR hoặc shader cần thiết không khả dụng, node và nút dùng lại quầng UI từ `UIGlowImage`. Chưa đo chi phí GPU của camera phụ trên Player build.

Play Mode 1920 × 1080 dùng texture 936 × 427. Kiểm tra A/B trên camera phụ xác nhận các điểm ảnh ngoài viền chỉ sáng lên khi bật post-processing. Đầu trận có bốn sprite phát sáng gồm Town Hall và ba nút gốc. Kiểm tra hover sau zoom xác nhận viền HDR bám vị trí node, tooltip vẫn hiện, và đóng cây tắt camera phụ. [Ảnh Game View](../../../Screenshots/ResearchTreePreview/urp-bloom-preview.png) · [Tham khảo Bloom của Unity URP](https://docs.unity3d.com/6000.0/Documentation/Manual/urp/post-processing-bloom.html).

Sau khi chuyển sang nền toàn màn hình, texture hậu kỳ đo được 960 × 540 ở 1080p. So sánh A/B xác nhận quầng quanh **Close** đến từ hậu kỳ. Nút **Research** tắt emitter khi không thể mua và chỉ hiện thanh tiến độ khi đang nghiên cứu.

Play Mode 1920 × 1080 xác nhận vùng thao tác khoảng 1018 × 853. Kéo hoặc cuộn bên ngoài vùng này không di chuyển cây. Ở mức zoom ban đầu, kéo đến biên dừng ở 168 đơn vị ngang và 108 đơn vị dọc tính từ tâm. Bảng **Controls** giữ nguyên vị trí. [Ảnh Game View](../../../Screenshots/ResearchTreePreview/compact-controls-guide.png).

Hai icon chuột dùng ô vuông có kích thước nguyên pixel. Điểm gốc của lưới cũng bám pixel màn hình để phần cam không lọt lên đường viền. Đã kiểm tra tọa độ đỉnh ở 1080p, kể cả khi dịch bảng một phần pixel. [Ảnh Game View](../../../Screenshots/ResearchTreePreview/pixel-aligned-controls.png).

Kiểm tra 1080p cho hai nút **Close** và **Research** xác nhận tâm nút không phát sáng trong lớp HDR, quầng nhẹ vẫn xuất hiện ngoài viền khi bật Bloom và toàn bộ mặt nút vẫn nhận thao tác. [Ảnh Game View](../../../Screenshots/ResearchTreePreview/dark-buttons-rim-bloom.png).

Ở bản hover mới, đo được hai nút phóng lên khoảng 12% lúc nảy, rồi trở về kích thước ban đầu. Nút **Research** ở trạng thái sẵn sàng không hiện dòng nhắc riêng. Khi bắt đầu nghiên cứu, nút ngừng phát Bloom và trạng thái tiến độ vẫn hiện. [Ảnh Game View](../../../Screenshots/ResearchTreePreview/amber-controls-hover.png).

Cách cấp đạn tại kho và điều kiện của 15 công nghệ được mô tả trong [Cây công nghệ sinh tồn](SurvivalResearch.md). Các mục bên dưới ghi nhận phiên bản sáu nút ngày 23/11.

Ngày 23/11/2026. Phạm vi: thay giao diện nghiên cứu sáu panel trên HUD bằng cây công nghệ có kéo/zoom. Giữ nguyên sáu ID, prerequisite, giá, thời gian, modifiers và command ECS. Các hub lĩnh vực là phân nhóm trực quan, không phải công nghệ mua thêm.

## Mục tiêu và hình thức

Tham khảo cách trình bày graph trên nền tối, đường nối phát sáng và điều hướng drag/zoom trong [Crown Siege trên Steam](https://store.steampowered.com/app/4310440/Crown_Siege/) cùng hai ảnh người dùng cung cấp. Dùng icon Tiny Swords hiện có của dự án, không sao chép asset của game tham khảo.

Node TownHall ở giữa nối ba hub: Kinh tế màu xanh lục, Quân sự màu xanh lam và Mở rộng màu tím. Ba chuỗi công nghệ hiện có là Tools/Cargo, Archery/Training và Outposts/Fortify. Tên tiếng Việt chỉ là presentation, ID runtime giữ nguyên. Chọn node mở thông tin bên phải và bấm Nghiên cứu để gửi lệnh.

## Dữ liệu, owner và tích hợp

- `ResearchTreePanel` nhận `IResearchService`, `GameManager`, `CameraController` qua `Initialize` từ `GameSceneCompositionRoot`. Catalog definition được đọc khi tạo sáu node. UI không giữ ví, unlock hoặc timer authoritative riêng.
- `ResearchTreeViewport` giữ vị trí và tỷ lệ hiển thị của graph. `ResearchTreeGraphic` dựng mesh UGUI cho khung, vòng sáng, đường nối và nền. Glow dùng mesh alpha nhiều lớp, không cần đổi URP hoặc bật bloom trên camera.
- `ResearchTreeEditorTools.Configure` cấu hình icon/reference trong scene và vô hiệu panel cũ. Công cụ tạo lại scene procedural gọi cùng hàm để không quay về bố cục cũ. Panel cũ được giữ trong scene ở trạng thái inactive.
- `GameManager` được cấp reference cây để chặn selection/placement khi overlay mở và trong frame vừa đóng. Camera giữ khóa cũ rồi khôi phục khi đóng. `GameFlowMenu` không nhận tiếp Escape đã dùng để đóng cây. Không có global/static service theo scene mới.

Trận vẫn chạy khi mở cây, không đổi `Time.timeScale`. Điều này cho phép nhìn tiến độ nghiên cứu ngay trong panel, đồng thời người chơi vẫn chịu áp lực wave. Nhãn trong bảng chi tiết nói rõ hành vi này. Nếu đang pause, không mở cây mới; khi trận kết thúc cây đóng và result UI hiện ra. Close/disable/unload khôi phục khóa camera.

Lệnh nghiên cứu ưu tiên TownHall đang chọn nếu hợp lệ, nếu không dùng TownHall đã hoàn thành, còn sống, đã bind ECS trong registry của GameManager. UI không tự chọn một Unit hoặc Find manager. `ResearchService.Start` và command ECS vẫn kiểm tra tính hợp lệ cuối cùng, prerequisite, tiền và slot trước debit.

## Thuật toán điều hướng

Zoom giới hạn 0,45–1,6. Với pivot con trỏ `p`, pan mục tiêu `t`, scale cũ `z` và scale mới `z'`, pan mới là `p - (p - t) * z' / z`. Nhờ đó điểm graph dưới con trỏ giữ vị trí mục tiêu. Pan và scale hiển thị dùng cùng hệ số `1 - exp(-16 * unscaledDeltaTime)` để chuyển mượt, không phụ thuộc tốc độ mô phỏng.

Drag dùng tọa độ local của viewport để tôn trọng CanvasScaler. Sau khi vượt drag threshold, bỏ `eligibleForClick` để kéo trên node không đồng thời chọn hoặc mua tech. Pan có giới hạn để có thể tìm lại cây. Nút Về trung tâm fit bố cục hiện tại vào viewport.

## Cách chạy

1. Mở `ProceduralGame` hoặc vào từ MainMenu. Nếu cần cấu hình lại reference, dùng `RTS/Progression/Configure Research Tree UI` ngoài Play Mode. Không cần tạo lại toàn scene.
2. Bấm **Công nghệ [T]** hoặc phím **T** để mở/đóng.
3. Kéo chuột trái hoặc giữa trên vùng cây. Cuộn chuột hoặc bấm +/− để zoom. Home hoặc Về trung tâm reset view.
4. Chọn một trong sáu node, đọc prerequisite/giá/hiệu ứng rồi bấm Nghiên cứu. Esc đóng cây, không đồng thời bật menu pause.

## Kiểm thử và bằng chứng

`Tools/ValidateResearchTree.cs` là fixture tích hợp chạy một lần trong Play Mode trận mới. Nó kiểm node/reference, modal/camera, init lặp, prerequisite không debit, zoom pivot/clamp/NaN, drag không click, chọn Hall tự động và giao dịch nghiên cứu không debit hai lần. Fixture có bắt đầu Tools và thay selection, vì vậy thoát Play sau khi chạy. `Tools/ValidateS3.cs` chấp nhận cây mới hoặc sáu panel legacy và vẫn kiểm toàn bộ unlock/modifier.

Kết quả thực chạy, ảnh và giới hạn nghiệm thu sẽ được bổ sung sau khi kiểm Unity. Chưa có số đo hiệu năng mới của overlay. Kết quả allocation của `ResearchPanel` cũ trong S9 không áp dụng cho panel graph này.

## Giới hạn và hướng phát triển

Sáu công nghệ chỉ tạo ba chuỗi hai cấp, không phải cây hàng trăm nâng cấp. Hub và root không có cost/level hoặc hiệu ứng mới. Chưa có nâng cấp nhiều level, refund, save/load hoặc thay đổi cân bằng. Desktop mouse drag/scroll là phạm vi điều hướng chính, chưa bổ sung pinch gesture riêng.

UI tạo khi composition, không dựng lại mỗi frame. Trạng thái refresh tối đa 10 Hz khi mở; mesh không tham gia simulation DOTS. Chưa benchmark lượng node lớn hoặc mọi aspect ratio. Nếu mở rộng catalog, cần chuyển layout/metadata hiện cố định sang cấu hình và đánh giá lại graph, mask và tooltip.

Nguồn implementation: `ResearchTreePanel.cs`, `ResearchTreeViewport.cs`, `ResearchTreeGraphic.cs`, `ResearchTreeEditorTools.cs`, `GameplayResearch.cs`, `ResearchService.cs`, `EconomyTools.asset`. Tài liệu liên quan: [kiến trúc progression](Architecture.md), [cách chạy](Usage.md), [DI](../DependencyInjection/Architecture.md).


## Tên phòng thủ của Town Hall

Trước thay đổi, Town Hall là actor Building và chỉ phục vụ huấn luyện, nghiên cứu và nộp tài nguyên. Trong ProceduralGame, GameplayGameBridge hiện đăng ký Town Hall như actor đứng yên có thể tự chọn địch trong tầm. Job ECS dùng cùng prefab tên, quỹ đạo và âm bắn với Tower. Công trình đang xây bị chặn ở đầu bước combat. Town Hall bỏ mục tiêu đã ra khỏi tầm để có thể chọn kẻ địch khác.

| Công trình | Tầm bắn | Sát thương gốc | Khoảng cách hai lần bắn | Sát thương với Fortified Archers |
|---|---:|---:|---:|---:|
| Town Hall | 1,8 | 4 | 2,25 giây | 5 |
| Tower | 2,0 | 10 | 1,5 giây | 13 |

Node Fortified Archers trong nhánh Mở rộng dùng ID expansion_fortify, cần Outposts, 95 gỗ và 65 vàng, thời gian 40 giây. Hệ số ×1,25 áp dụng lúc tạo tên và làm tròn theo quy tắc sát thương hiện có. Kỹ năng dành riêng cho Tower như đạn tiếp tế và hiệu ứng tiến hóa tiếp tục dùng nhánh Tower. Save đã có node này nhận hiệu ứng mới khi tải. Restore đọc chỉ số tên từ prefab khi gặp bản ghi Town Hall cũ thuộc loại Building.

Kiểm tra bằng Unity EditMode với TownHallAutomaticallyFiresWithinRangeWithFortify, FortifyAffectsOldAndNewTowerShotsWithoutMutatingBaseDamage và ConquestRequiresFinalCoreAndLivingHall. Cả 5 trường hợp đạt. Hai ca tự bắn xác nhận mục tiêu trong tầm mất 4 hoặc 5 máu, mục tiêu ngoài tầm giữ nguyên máu. Chưa đo ảnh hưởng đến nhịp độ nhiều đêm trong Player.

Play Mode seed 1543 xác nhận Town Hall dùng prefab Arrow, tầm 1,8 và tự bắt đầu tấn công khi có địch. ProceduralGame bỏ hai giá trị ghi đè cũ để tầm bắn và phát hiện lấy từ prefab. Checkpoint v5 319.196 byte tải lại thành công và giữ actor TownHall cùng chỉ số bắn.
