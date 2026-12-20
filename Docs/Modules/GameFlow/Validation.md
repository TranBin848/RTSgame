# Kiểm chứng Game Flow

## Settings và nút pixel, 20/12/2026

Ở 1920 × 1080 trong Play Mode, MainMenu nhận raycast đúng vào bốn tab. Mỗi lần chọn chỉ một trang hoạt động. Đã kiểm bật tắt Damage numbers, duyệt Windowed sang Fullscreen rồi quay lại, kiểm hai thanh Audio tại 50% có Fill rộng 260 trên 520. Trong ProceduralGame, tab Video hiển thị khi timeScale bằng 0, Post processing đổi được trên camera và được trả về giá trị ban đầu. Back mở lại Pause, timeScale vẫn bằng 0. Đã xem Game View ở MainMenu, Game, Audio, Video và Pause. Chưa thử chuyển màn hình hoặc đổi độ phân giải trong bản desktop.

## Ba slot và tổng kết đêm, 20/12/2026

Unity MCP, Game View 1920 × 1080, thư mục thử riêng trong Temp. Chọn New Game, seed 1543, slot 2. Đã thấy manual.json khi lưu tay và dawn.json sau khi chuyển pha qua API tới ngày 2. Bảng Night 1 survived giữ timeScale bằng 0. Next trả về 1. Continue cho chọn slot 2 với Day 2, seed 1543 và Autosave, khóa hai slot trống. Nút Recall villagers trả về 3 dân nhận lệnh. Đã xem thông báo Gathering Tools bằng sự kiện thử và kiểm tra mesh viền cùng mũi tên bằng marker đặt tạm trong Play Mode.

EditMode đạt 172/172 trong hai nhóm RTS.SaveLoad.Tests và GameplaySimulationTests, gồm đọc dữ liệu thiếu hai bộ đếm mới và kiểm sát thương chí mạng. Chưa kiểm bản Player, toàn bộ năm đêm theo thời gian thật, lỗi ổ đĩa trong UI và thay trận nhiều lần.

**Cập nhật prefab 30/11:** đã thay các Image tài nguyên bằng 12 prefab instance. Kiểm Play ghi đủ 8 frame trên 6 cây và 4 bụi cỏ, đủ 6 frame trên 2 cụm vàng; flash nhận ở cả cây chặt và vàng đào. Kiểm gameplay: 132 resource được khởi tạo và giữ Emission, đổi intensity/radius trên material có tác dụng, flash bật/tắt và ba shader không có lỗi biên dịch. [Chi tiết và giới hạn](../GameExperience/ResourceDecorationPrefabs.md). Đoạn kiểm Image bên dưới là phiên bản trước.

Ngày 30/11, kiểm animation tài nguyên nền MainMenu trong Play Mode trong 2 giây: cả sáu cây đổi qua 8 sprite khác nhau; `Gold seam` và `Small gold seam` đều đổi qua 6 sprite khác nhau. Dữ liệu frame được lấy từ `Tree1Idle`, `GoldStone3` và `GoldStone1`, lưu trên các Image trong scene. Script kiểm tạm đã gỡ sau khi đạt. Chưa kiểm bản Player cho thay đổi animation này.

Ngày 30/11, đã kiểm camera URP trong Edit Mode với material Gold Emission ở cường độ 0 và 4. Ảnh render 960×540 có 2.020 pixel thay đổi độ sáng trên ngưỡng 0,025. Camera có HDR/postprocessing và profile Bloom hoạt động. Material được trả về giá trị ban đầu sau phép kiểm. Material Inspector mới yêu cầu Graphic và các view cập nhật khi thay thuộc tính. Chưa kiểm bản Player cho thay đổi Inspector này.

Đã kiểm bảng seed mở và thu gọn trong cột nút, phục hồi vị trí Continue, từ chối chữ, điền số khi nhấn Random và mở ProceduralGame Ready với seed 1543 qua Enter Game. Đã xem bố cục và glow title Crown Wake ở Game View 1920×1080. Chưa kiểm bản Player hoặc các tỉ lệ khung hình khác cho lần chỉnh này.

## MainMenu Crown Wake

Kiểm qua Unity MCP sau khi chuyển menu sang trắng đen: năm nút có màu hover, selected và pressed trung tính. Gửi sự kiện hover cho New Game trong Play Mode: scale đạt 1,064, sóng chữ lệch 3,31 đơn vị UI rồi về 0,00. Ảnh Game View xác nhận title Ticketing có quầng trắng và viền đen. Đọc lại layout trong Editor xác nhận nhãn trắng nằm dưới Quit 30 đơn vị UI, giữ vị trí bốn nút.

Kiểm trong Unity Editor Play Mode: bốn nút nằm trong Vertical Layout Group, sprite nút có viền 9-slice và material title dùng đúng atlas SDF Ticketing. Probe nút New Game đo scale lên 1,061 rồi trở về 1,000. Sóng chữ lệch đỉnh 3,12 đơn vị UI rồi về gần vị trí gốc (sai lệch 0,01 tại mẫu cuối). Đã xem Ảnh Game View 1920 × 1080 với glow và viền chữ. Phạm vi đợt này là menu trong Editor.

## MainMenu Vinland

Đã xem cảnh làng dùng Tilemap ở 1920×1080, có bọt nước dọc mép cỏ. Trong Play Mode, shader trên cả cây và vàng tăng flash lúc worker vung công cụ rồi trở về 0. Đom đóm đổi vị trí và mờ dần theo chu kỳ. Chưa kiểm các hiệu ứng này trong bản Player.

Đã xem Game View 1920×1080 trong Unity Editor và kiểm tra tiêu đề Ticketing, cột nút trắng có quầng sáng, bảy nhân vật nền và lính tuần tra di chuyển giữa hai thời điểm. Settings mở bảng âm lượng và Back về menu. New Game mở bảng seed, từ chối seed chữ, Cancel về menu và bắt đầu được ProceduralGame Ready với seed 1543. Khi kho lưu trống, Continue bị khóa và hiện thông báo. Lượt này chưa tải một bản lưu có sẵn, chạy bản build Player hoặc kiểm tỷ lệ màn hình khác.

## Seed và scene khởi đầu — 29/11/2026

Đã compile và kiểm qua Unity Editor, gọi `Button.onClick` thực tế của UI; các bước có assert về scene, seed và trạng thái composition:

| Trường hợp | Kết quả |
|---|---|
| Mở ProceduralGame ở Edit Mode rồi nhấn Play | MainMenu được tải nhờ `playModeStartScene` |
| Nút Chơi | Mở bảng seed, chưa tải gameplay |
| Nhập `abc`, `1.5`, `2147483648`, `-2147483649` rồi Bắt đầu | Giữ MainMenu, hiện lỗi; không bắt đầu trận |
| Nút Ngẫu nhiên | Điền một số nguyên không âm vào ô nhập |
| Quay lại rồi mở lại | Bảng đóng/mở đúng, có thể nhập seed mới |
| Seed `0`, hai trận qua menu | Cả hai composition Ready; seed yêu cầu/thực tế = 0; toàn bộ mảng terrain và danh sách resource `(Kind, VariantId, X, Y, ClusterId, IsStartingResource)` giống nhau |
| Ô chỉ có khoảng trắng | Tạo seed tự động `992082845`, actual seed cùng giá trị, không fallback; composition Ready |
| Seed `-2147483648` | Requested/actual cùng giá trị, không fallback; composition Ready |
| Tải trực tiếp ProceduralGame sau trận seed âm | Dùng lại seed asset `1`, composition Ready; pending seed không rò sang trận sau, asset vẫn seed 1 |

Đã xem [ảnh bảng seed 1920×1080](Evidence/SeedSelection-2026-11-29.png): chữ tiếng Việt, ô nhập và ba nút nằm gọn trong bảng. Build Settings đã có MainMenu đầu tiên, không cần đổi thứ tự. Luồng Load snapshot vẫn giữ nhánh cũ; chưa chạy lại hồi quy Save/Load hoặc build Player cho thay đổi này. Chưa kiểm chuột/phím thật, Escape qua input thật, độ phân giải khác hoặc domain reload bị tắt. Không đo hiệu năng mới; UI chỉ tạo bảng một lần khi mở. Các kết quả cũ dưới đây là lịch sử, nút Chơi nay mở bảng seed trước.

## Đã thực hiện ngày 05/11/2026 trong Unity Editor

Trong Play Mode, gọi đúng `Button.onClick` của các nút scene để kiểm tra dây nối và trạng thái runtime:

| Bước | Kết quả quan sát |
|---|---|
| Play từ `MainMenu` | Scene đang chạy chuyển sang `ProceduralGame` |
| Pause | Có 1 listener, bảng Pause bật và `Time.timeScale = 0` |
| Options, slider, Quay lại | Options bật, Pause ẩn; slider đổi `AudioListener.volume` và `PlayerPrefs`; Quay lại mở Pause |
| Resume | Pause ẩn, `Time.timeScale = 1` |
| Về Menu | Scene trở về `MainMenu`, `Time.timeScale = 1` |
| Thoát tại Menu trong Editor | Nút có 1 listener và Play Mode dừng |

Ảnh Game View 1920×1080 của `MainMenu` đã được xem trực tiếp; phụ đề được dời khỏi đường nối của nền gỗ. Ảnh gameplay cùng độ phân giải xác nhận nút Pause đã được dời khỏi đồng hồ ngày/đêm. Ảnh được dùng để kiểm tra bố cục trong phiên làm việc và không lưu vào repository.

## Chưa kiểm chứng

Chưa kiểm tra thao tác chuột thật hoặc các độ phân giải khác. Ảnh gameplay chụp từ Editor không phản ánh bảng Pause vừa bật vì Game View chưa cập nhật frame trong lúc gọi công cụ; trạng thái bảng đã được xác nhận bằng component runtime nhưng bố cục Pause cần xem trực tiếp khi Game View đang chạy. Chưa chạy bản build Player hoặc kiểm chứng `Application.Quit` ngoài Editor. Chưa đo CPU/memory của UI. Các kết quả trên là kiểm tra logic qua Unity Editor, không phải số đo hiệu năng hoặc kiểm thử toàn bộ gameplay RTS.
