# Frontier Chronicles

## Mục tiêu và phạm vi

Hiển thị cảnh nhỏ có chuyển động trong lúc đi từ MainMenu vào ProceduralGame. New Game và Continue dùng chung giao diện. Khi mở trực tiếp scene, thử lại, nạp đè trận đang chơi hoặc khôi phục checkpoint, luồng cũ vẫn hoạt động.

## Chỉnh màn hình tải trong Unity

Mở [LoadingScreen.prefab](../../../Assets/Game/Resources/LoadingScreen.prefab) trong Prefab Mode. Đây là Canvas dùng chung cho cả hai luồng. Đừng đặt thêm bản sao vào MainMenu hoặc ProceduralGame.

- `Background` chứa LiquidBackground và Particles. Chất liệu Liquid chuyển động khi vào Play Mode. Các hạt lấy vị trí ban đầu từ RectTransform.
- `Header` chứa dòng tiêu đề và viền trang trí. `ProgressBar` chứa Frame, Track, Fill, Spark, StatusText và Percentage. Giữ pivot trái của Fill. Runtime dùng chiều rộng gốc để tính phần đã tải.
- `Island/Terrain` là nền đảo dùng chung. `Island/StoryDeck` chứa tám instance của [các prefab minh họa](../../../Assets/Game/Prefabs/UI/LoadingStories). Khi xem trước, bật một instance và tắt các instance còn lại. Lúc chạy, LoadingScreen lấy cả instance đang tắt và điều khiển độ trong suốt theo thứ tự Hierarchy.
- Mở prefab con để kéo nhân vật trong Characters, chỉnh Decorations và Foreground, hoặc thay Text ở StoryContent/Title và StoryContent/Description. Nếu muốn xem vị trí so với đảo, chỉnh trong prefab chính và áp dụng override lên prefab con khi cần.
- Trên LoadingActor, Clip chọn chuỗi frame và Cycle quy định số giây mỗi vòng. Travel là độ dời từ vị trí tác giả đặt. Tia phép dùng thêm FlightPeriod, LaunchPhase và FlightFraction. Game cập nhật texture và UV của các RawImage gắn LoadingActor.
- Muốn thêm cảnh, nhân đôi một prefab con rồi thả bản mới vào StoryDeck. Muốn bỏ cảnh, gỡ instance khỏi StoryDeck. Luôn giữ ít nhất một cảnh. StorySeconds là giới hạn trên của mỗi lượt, bao gồm FadeSeconds cuối lượt. Không cần sửa code hay chạy lại công cụ tạo dữ liệu để thay bố cục hoặc câu chuyện.

## Dữ liệu và hình ảnh

- `LoadingArt.asset` chứa tham chiếu texture, UV từng frame, vùng bao pixel có alpha của toàn clip, font Ticketing, shader ResearchLiquid, settings và prefab tài nguyên lấy từ ProceduralGame.
- Trong Unity chọn **Tools > Game > Rebuild Loading Art** sau khi thay các clip hoặc prefab. `LoadingArtBuilder` lấy thứ tự sprite theo key của clip, đọc PNG gốc để tính vùng bao và dùng preview scene để đọc cấu hình. Sprite Shaman được xếp theo trục X. Cách này giả định sheet không bị thu nhỏ khi import, các frame cùng kích thước và cùng điểm neo. Nhịp phát được đặt riêng cho cảnh minh họa.
- LoadingScreen chọn ngẫu nhiên vị trí bắt đầu và số cảnh từ MinimumStories đến MaximumStories (mặc định 3–4), giới hạn theo số prefab có sẵn. System.Random độc lập với seed gameplay. Mỗi cảnh gồm thời gian đọc và 0,85 giây hòa sang cảnh kế. Cảnh cuối giữ nguyên đến khi vào trận. Animation và hạt vẫn tiếp tục chạy.

## Luồng xử lý

1. Lúc mở MainMenu, coroutine Warmup tải và tạo sẵn LoadingScreen, chuẩn bị font, material và các nhân vật. Instance dự phòng vô hình, không nhận raycast và vẫn thuộc menu. Khi xác nhận seed hoặc bắt đầu đọc slot, Show chuyển instance sang DontDestroyOnLoad, khóa điều hướng và tăng độ hiện của nền cùng tiêu đề trong EntranceSeconds (0,85 giây). Nếu bấm trước khi chuẩn bị xong, Show tự lấy prefab.
2. Với New Game, sao chép dữ liệu cấu hình trên main thread và chạy ProceduralMapGenerator bằng Task.Run. Scene tải bằng LoadSceneAsync. Trong khi chờ kích hoạt, tạo prefab dưới một root bất hoạt. Sau mỗi lượt khoảng 3 ms kiểm tra để nhường frame, một lần Instantiate vẫn có thể vượt ngân sách.
3. ProceduralMapAuthoring chỉ lấy kết quả đã chuẩn bị khi settings, seed và preset khớp. Mỗi view được kiểm tra theo prefab và chỉ số placement, đặt vào tọa độ thật rồi chuyển sang root của scene. Nếu thiếu, dùng Instantiate tại chỗ. Khi tác vụ không trả map, hoặc WebGL ngoài Editor, dùng đường sinh và fallback hiện có.
4. Continue đọc và kiểm tra bản lưu trước khi chuyển scene. Nếu đọc lỗi, hủy lớp phủ và trả thông báo về menu. Khi hợp lệ, bootstrap dùng bản đồ và snapshot đã lưu, bỏ qua bước sinh mới.
5. Scene kích hoạt dưới nền đã hiện đầy đủ. GameSceneCompositionRoot báo IsReady sau khi bind hoặc hoàn tất phục hồi trong LateUpdate. Đảo và thanh tiến độ hiện dần trong 0,7 giây khi đã sẵn sàng, hoặc sau 1,5 giây chờ kể từ lúc nền phủ kín nếu tải chậm.
6. Thanh biểu thị tiến độ trình chiếu. TargetSeconds đặt mục tiêu tổng 15,2 giây cho 3 cảnh và 17,8 giây cho 4 cảnh. Khi bắt đầu trình chiếu, StartStories trừ thời gian đã dùng để chuẩn bị, khoảng giữ 100% và thời gian mờ cuối rồi chia đều phần còn lại cho số cảnh. Mỗi cảnh được giới hạn trong 2,75–4,5 giây ở cấu hình mặc định. Máy chậm có thể vượt mục tiêu vì cần đợi gameplay. Đồng hồ dùng unscaledDeltaTime, giới hạn 50 ms mỗi frame để tránh nhảy sau frame dài. Với t là tỷ lệ thời gian đã chạy, tỷ lệ lấp đầy bằng 0,65 × t + 0,35 × SmoothStep(0, 1, t). Nếu chờ gameplay quá lâu, chặn đồng hồ ở 94% thời lượng. Khi sẵn sàng, tiếp tục từ đó. Chữ mô tả theo nhịp trình chiếu, không phải số liệu đọc tệp.
7. Giữ 100% trong 0,55 giây. Trong ExitSeconds (1,1 giây), tranh, chữ và hạt mờ hết ở mốc 40%, nền Liquid giữ kín đến 50% rồi tan dần để lộ bản đồ. Shader ResearchLiquid lấy độ trong suốt từ `_Flow.y`, nên tắt cullTransparentMesh trên LiquidBackground để giữ nền khi CanvasGroup đã về 0. Kiểm tra cả khi tắt Loading stories. Camera và thao tác chọn quân bị chặn trong lúc trình chiếu. Khi lớp phủ trong suốt, New Game khởi động lại timeScale và SwarmSimulationSystem. Continue vẫn ở Pause.

## Kiểm thử và giới hạn

Mở MainMenu trong Play Mode. Chọn New Game, nhập seed, kiểm tra log seed, đối chiếu số con của Procedural Resources với GeneratedMap.Resources.Count. Lưu thủ công, quay lại menu và chọn Continue. Kiểm tra Pause, Resume và trạng thái tài nguyên. Để đo trên Player, ghi log `[KingdomLoading]` và dùng Unity Profiler xem Main Thread từ khi cho phép kích hoạt đến sau khung hình đầu. So sánh nhiều lần trên cùng máy, cùng seed và tách riêng lượt đầu.

Kích hoạt scene, áp Tilemap, tạo navigation và bind ECS vẫn chạy trên main thread. Trong một frame dài, animation và thanh tải có thể đứng tạm thời. Thời gian từ activation đến sau frame đầu gồm nhiều công đoạn, không phải số đo độ dài frame tệ nhất. Không suy diễn mức cải thiện FPS từ log này.

### Kiểm tra 3 và 4 cảnh

Unity MCP, Play Mode, New Game. Đặt số cảnh trên từng instance thử để đo hai đầu khoảng. Theo dõi độ rộng Fill mỗi frame qua EditorApplication.update. Cả hai lần thanh đạt 100%, không ghi nhận bước lùi và game giữ timeScale bằng 0 khi hiển thị các cảnh.

| Số cảnh | Tổng thời gian | Số mẫu | Bước tăng lớn nhất (điểm %) |
|---|---:|---:|---:|
| 3 | 15,15 s | 1984 | 0,287 |
| 4 | 17,76 s | 2353 | 0,237 |

### Kết quả cũ trước khi rút xuống 3–4 lượt

Trong Editor, đếm từng cảnh khi alpha vượt 0,99, lấy mẫu độ rộng Fill từ EditorApplication.update tối đa một lần mỗi frame và so sánh các mẫu liên tiếp. New Game chọn ngẫu nhiên 4 cảnh. Đặt riêng instance Continue thành 5 trong Play Mode để kiểm tra nhánh còn lại. Dùng thư mục tạm cho bản lưu.

| Luồng | Cảnh thấy đủ | Mẫu | Bước tăng lớn nhất (điểm %) | Thời gian tổng |
|---|---:|---:|---:|---:|
| New Game | 4/4 | 2894 | 0,181 | 21,88 s |
| Continue | 5/5 | 3518 | 0,258 | 26,21 s |

Cả hai lần đã chuẩn bị sẵn prefab, không có mẫu giảm, đạt 100% và giữ timeScale bằng 0 khi đang trình chiếu. Đây là hai lượt trong Editor. Việc đo thanh tiến độ không chứng minh không có frame dài. Kích hoạt tới sau frame đầu vẫn mất lần lượt khoảng 1,22 và 1,05 giây dưới nền chuyển cảnh.

### Kiểm tra prefab trước khi chỉnh nhịp chuyển cảnh

Prefab chính có 8 instance minh họa, 40 LoadingActor và không có component bị mất. Trong phiên bản đó, gọi Draw ở tám mốc hiển thị và tám mốc chuyển tiếp, kiểm tra lần lượt đủ tám cảnh và đúng hai CanvasGroup có alpha 0,5 tại mỗi điểm giữa. Ở 62%, Fill rộng 401,76 trên 648. [Ảnh Game View](../../../Screenshots/GameFlow/LoadingScreenPrefab.png).

Đã thử New Game, lưu thủ công vào thư mục riêng trong Temp, về menu và Continue. Cả hai lần vào ProceduralGame đều có 150 đối tượng tài nguyên, lớp phủ đã đóng. New Game có timeScale 1, Continue khôi phục thành công và giữ timeScale 0. Chưa kiểm tra bản Player.

### Kết quả Play Mode trước khi chuyển sang prefab

Seed 2026, một lần mỗi luồng, dùng thư mục lưu riêng trong Temp. Thời gian sẵn sàng tính từ lúc mở lớp phủ đến sau frame đầu, trước khi mờ đi.

| Luồng | Sẵn sàng | Kích hoạt đến sau frame đầu | Số view trong Procedural Resources | timeScale sau chuyển cảnh |
|---|---:|---:|---:|---:|
| New Game | 2,521 s | 1493,2 ms | 150 | 1 |
| Continue | 2,192 s | 1203,5 ms | 150 | 0 |

New Game dùng 104,9 ms cho sinh dữ liệu, 168,7 ms cho terrain, 16,9 ms cho gắn tài nguyên và 17,6 ms cho navigation. Continue khôi phục cùng seed. Chưa đo bản Player. Ảnh minh họa được chụp khi giữ lớp phủ ở mức 62% bằng MCP để kiểm tra bố cục.

## Tham khảo trong dự án

- [Game Flow](Architecture.md) và [kiểm chứng](Validation.md)
- [Tích hợp DOTS](../DOTS/DevelopmentGuide.md)
- [Điều phối tải trận](../../../Assets/Game/Scripts/UI/KingdomLoading.cs) và [sinh bản đồ](../../../Assets/Game/ProceduralGeneration/Integration/ProceduralMapAuthoring.cs)
