# Phát hành Unity Web trên itch.io

Gói HTML5 dùng Unity 6000.3.11f1, WebGL 2 và URP 2D. Gói mở vào `MainMenu` rồi tải `ProceduralGame` bằng luồng hiện có. Simulation, dữ liệu checkpoint và định nghĩa gameplay dùng chung với bản Windows.

## Hiển thị, điều khiển và HUD

| Hạng mục | Trước | Bản Web |
|---|---|---|
| Canvas | Template mặc định | Canvas 16:9 vừa viewport, giới hạn 1280 × 720 và DPR 1,25 với con trỏ cảm ứng, 1920 × 1080 và DPR 1,5 với chuột. Màn hình dọc có gợi ý xoay máy. |
| Thao tác chạm | Chạm và kéo đi chung đường chọn quân bằng chuột | `WorldTap` chỉ phát lệnh với một ngón bắt đầu và kết thúc ngoài UI, dịch chuyển dưới 1,5% chiều cao canvas, tối thiểu 8 pixel. Kéo nền lia camera, chụm hai ngón thu phóng. `GameManager` dùng lại lệnh chọn, điều quân, khai thác và đặt nhà. |
| Minimap | Gọi `SetPixel` cho từng ô địa hình | Ghi liên tục theo hàng vào buffer RGBA32, vẽ tiếp landmark và dấu địch theo fog rồi tải texture một lần. |
| Thẻ thông tin quân | Tạo và hủy thẻ khi đổi lựa chọn, định dạng sát thương mỗi frame | Tái sử dụng thẻ đã cấp phát, chỉ định dạng lại số sát thương khi giá trị đổi. |
| Cài đặt hiển thị | Tab Video điều khiển màn hình và độ phân giải Windows | Web dùng tab Video cho chế độ toàn màn hình của trình duyệt. Trên mobile, bóng chiếu và hậu kỳ mặc định tắt, có thể bật trong Graphics. |

Nguồn ở `Assets/Game/Scripts/UI/`, `Assets/Game/Scripts/Utils/` và `Assets/Game/Scripts/Managers/GameManager.cs`. Khung trang nằm ở `Tools/ItchWeb.html`.

## Checkpoint

`GameFlowMenu.SaveLoad.cs` đọc và ghi checkpoint trên luồng chính trong Web Player. Bản native vẫn thực hiện I/O qua `Task.Run`. Template bật `autoSyncPersistentDataPath` để đồng bộ IndexedDB khi trình duyệt cho phép. Unity ghi nhận Safari có giới hạn IndexedDB trong iframe. Checkpoint lớn có thể làm khựng hình khi đọc/ghi trên luồng chính.

## Quy trình build và kiểm thử cho mỗi bản

### 1. Chuẩn bị và build Unity Web

1. Đối chiếu phiên bản trong `ProjectSettings/ProjectVersion.txt`. Editor cần có **Web Build Support** của đúng phiên bản. Nếu thao tác qua Unity MCP, kiểm tra kết nối vào đúng project `RTSgame2026` và đợi Editor thoát Play Mode, hoàn tất import và biên dịch script.
2. Kiểm tra `git status --short --branch` và ghi mã commit để biết chính xác nguồn của bản build. Unity build từ workspace hiện tại, gồm cả thay đổi chưa commit trong các file được đưa vào Player.
3. Mở **File → Build Profiles**, chọn **Web** và chuyển platform nếu Editor đang ở Windows. Dùng cấu hình Release với **Development Build** tắt, **Web Template** đặt **Default**, **Compression Format** đặt **Brotli**, **Decompression Fallback** và **Native C/C++ Multithreading** đều tắt.
4. Chỉ đưa `Assets/Scenes/MainMenu.unity` và `Assets/Scenes/ProceduralGame.unity` vào Scene List, theo thứ tự đó. Chọn **Build** và dùng một thư mục đầu ra mới trong `Outputs/ItchWeb/` để tránh trộn tệp từ hai lượt build. Các lệnh dưới đây dùng `Outputs/ItchWeb/Player-001` làm ví dụ.
5. Đợi Build Report thành công. Khi gọi build qua Unity MCP, cuộc gọi có thể hết thời gian chờ trong khi Unity vẫn chạy. Trên Windows, xem các dòng mới trong `%LOCALAPPDATA%\Unity\Editor\Editor.log`. Lần build lạnh trước đã mất nhiều thời gian ở IL2CPP, liên kết WebAssembly và nén Brotli. Xác nhận kết quả cuối và đủ `index.html`, loader, framework, data và WASM có dung lượng lớn hơn 0 trước khi đóng gói.

### 2. Đóng ZIP và giải nén bản cần kiểm thử

Chạy từ thư mục gốc repo bằng PowerShell 7. Đổi `001` cho mỗi bản mới. Script giữ nguyên ZIP đã tồn tại, thay trang mặc định bằng `Tools/ItchWeb.html` trong bản đóng gói và kiểm tra giới hạn tệp của itch.io.

```powershell
$player = 'Outputs/ItchWeb/Player-001'
$zip = 'Outputs/ItchWeb/RTSgame2026-itch-001.zip'
$hosted = 'Outputs/ItchWeb/Hosted-001'
./Tools/PackItchWeb.ps1 -BuildDirectory $player -ZipPath $zip
tar -tf $zip
Get-FileHash -LiteralPath $zip -Algorithm SHA256
Expand-Archive -LiteralPath $zip -DestinationPath $hosted
```

Kết quả `tar -tf` có `index.html` ở gốc, các tệp Player trong `Build/` và `StreamingAssets/` nếu có. Ghi lại SHA-256 để đối chiếu đúng ZIP mang đi test và upload.

### 3. Mở ZIP qua HTTP local

Tiếp tục trong cửa sổ PowerShell vừa chạy bước 2. Đoạn dưới dùng Node.js 22 trở lên để phục vụ đúng thư mục đã giải nén trên loopback, gửi `Content-Encoding: br` cho Brotli và `application/wasm` cho WASM. Mở [http://127.0.0.1:8000/?metrics=1](http://127.0.0.1:8000/?metrics=1) trong Chrome hoặc Edge. Dùng Ctrl+C để tắt server sau khi test.

```powershell
@'
const http = require('node:http');
const fs = require('node:fs');
const path = require('node:path');
const root = path.resolve(process.argv[2]);
const mime = {
  '.html': 'text/html; charset=utf-8',
  '.js': 'application/javascript',
  '.wasm': 'application/wasm',
  '.json': 'application/json'
};
http.createServer((req, res) => {
  const url = new URL(req.url, 'http://127.0.0.1');
  const file = path.resolve(root, url.pathname === '/' ? 'index.html' : '.' + decodeURIComponent(url.pathname));
  if (!file.startsWith(root + path.sep) || !fs.statSync(file, { throwIfNoEntry: false })?.isFile()) {
    res.writeHead(404).end();
    return;
  }
  const ext = path.extname(file);
  const encoding = { '.br': 'br', '.gz': 'gzip' }[ext];
  const type = encoding ? path.extname(file.slice(0, -ext.length)) : ext;
  if (encoding) res.setHeader('Content-Encoding', encoding);
  res.setHeader('Content-Type', mime[type] ?? 'application/octet-stream');
  fs.createReadStream(file).pipe(res);
}).listen(8000, '127.0.0.1', () => console.log('http://127.0.0.1:8000/'));
'@ | node - $hosted
```

### 4. Kiểm gameplay, HUD, checkpoint và FPS

| Hạng mục | Cách kiểm và bằng chứng cần lưu |
|---|---|
| Khởi động | Mở gói ZIP đã giải nén qua HTTP trên Chrome hoặc Edge PC. Kiểm tra DevTools Network cho loader, framework, data và WASM. Từ `MainMenu` tạo trận ở một slot thử nghiệm, nhập seed để lặp lại và ghi seed từ log `[ProceduralMap] Ready`. |
| HUD và gameplay | Chọn dân, ra lệnh khai thác, đặt công trình và đối chiếu tài nguyên trước/sau. Kiểm tra minimap, đồng hồ, cảnh báo chạng vạng và đợt địch đầu. Lưu ảnh ban ngày và lúc địch xuất hiện. |
| Cảm ứng | Thử viewport ngang 844 × 390 CSS pixel, DPR 2, bật giả lập touch trong Chrome DevTools. Chạm chọn dân và đặt nhà, kéo trên nền, chụm hai ngón để zoom. Kiểm tra thao tác bấm HUD và kéo camera không phát lệnh nhầm. Test lại các thao tác trên Chrome Android và Safari iPhone thật. |
| Checkpoint | Tạm dừng, bấm **Save Game**, đợi báo đã lưu. Tải lại trang ở cùng URL, chọn **Continue** và mở đúng slot. Đối chiếu seed, tài nguyên, công trình và đồng hồ. Lặp lại trên bản được nhúng ở itch.io, đặc biệt trên Safari. |
| Hiệu năng | Trên URL có `?metrics=1`, gọi `getGameMetrics()` từ console của frame game. Ghi `movingAverageFps` sau ít nhất 10 giây ổn định ban ngày và trong đợt địch. Ghi thiết bị/GPU, trình duyệt, seed, độ phân giải render, tùy chọn Graphics, WASM heap và thời gian tải lạnh. Đo từng phiên riêng, ghi lại các khựng hình và tránh chụp ảnh trong cửa sổ đo. Mốc đề xuất trên mobile mục tiêu là 30 FPS trong đợt tấn công. |

Giữ ảnh, log, SHA-256 và ghi chú số đo trong thư mục bản build nếu cần đối chứng. Đánh dấu riêng kết quả trên PC, trên giả lập cảm ứng và trên điện thoại thật. Nếu loader hoặc WASM lỗi, kiểm tra đường dẫn tương đối, header `Content-Encoding`, MIME và việc ZIP có lồng thêm thư mục gốc. Nếu FPS giảm, đo lại cùng seed và pha sau khi giảm bóng hoặc hậu kỳ trong **Graphics** để khoanh vùng.

### 5. Kiểm trên itch.io trước khi phát hành

Chọn **HTML** khi tạo project itch.io. Upload đúng ZIP đã kiểm và đánh dấu **This file will be played in the browser**. Mở trang thử nghiệm, chạy lại bước 4 trong iframe và chế độ toàn màn hình. Chỉ bật **Mobile Friendly** sau khi Android và iPhone thật vượt bài thử điều khiển và hiệu năng. Ghi rõ tình trạng lưu trận trên từng trình duyệt, vì hỗ trợ IndexedDB trong iframe phụ thuộc trình duyệt.

## Giữ chi tiết khi zoom xa và giảm chi phí minimap

Mục tiêu là tránh mất chi tiết do phóng lớn framebuffer nhỏ, nhất là lúc FPS giảm vì CPU. Tools/ItchWeb.html bắt đầu ở 100% vùng render sau giới hạn DPR và kích thước thiết bị. Desktop dùng 100%, 87,5%, 75%, sàn 1280 px hoặc chiều rộng gốc nếu nhỏ hơn. Mobile giữ sàn 640 px và mức 62,5%. Sau hai mẫu 3 giây dưới 48 FPS (mobile 55), thử giảm một mức. Nếu không tăng ít nhất 3 FPS và 10%, quay về mức trước và chờ 60 giây. Sau năm mẫu đạt 59 FPS tăng một mức rồi chờ 12 giây. Không đổi khi đang nhấn chuột. Mô phỏng callback 40 FPS xác nhận 1280 giữ nguyên, 1920 thử 1680 rồi trở lại 1920. Chi tiết sprite vẫn bị giới hạn bởi số pixel vật lý khi zoom xa.

Nhấn F8 trong game để xem FPS rAF, khoảng cách lớn nhất giữa hai callback trong mẫu và kích thước render. Đọc GPU từ WEBGL_debug_renderer_info của chính canvas Unity nếu trình duyệt cho phép. Tên GPU không phải tỷ lệ sử dụng. Đối chiếu GPU Engine của Chrome trong Task Manager và theo dõi đúng GPU. Có thể xem thêm getGameMetrics() khi dùng ?metrics=1. Tham khảo [MDN](https://developer.mozilla.org/en-US/docs/Web/API/WEBGL_debug_renderer_info).

Assets/Game/Scripts/UI/MinimapFogUI.cs trước đây truy vấn Tilemap cho từng ô mỗi lần OnFogUpdated (0,15 giây). Nay lưu loại địa hình cố định bằng một byte mỗi ô khi tạo texture, tạo lại khi đổi kích thước hoặc gốc. Vẫn làm mới sương mù và marker ở cùng tần suất. Nếu về sau thay địa hình tại chỗ cần làm mới cache. Trên bản đồ 128 × 128, Unity MCP Play Mode đo Stopwatch sau một lần làm nóng, 25 lần RefreshMinimap mỗi lượt. Hai lượt trước 6,75 và 6,46 ms/lần, sau 0,56 và 0,50 ms/lần. Đối chiếu cache với ba hàm truy vấn Tilemap, 0 sai lệch trong 16384 ô. Bộ nhớ thêm 16 KiB cho dữ liệu ô. Chưa đo bản Web chứa sửa đổi C#.

ZIP thử RTSgame2026-itch-12a441a5-v02-clarity.zip chỉ đóng gói lại Player v02 theo quy trình trên. So sánh SHA-256 từng tệp Build khớp. Chrome headless hồ sơ riêng, seed 1, zoom xa tại làng, 1280 × 720, ANGLE Intel Iris Xe D3D11. Mẫu 6 giây trang mới đạt 63,1 callback/giây, p95 24,3 ms, xấu nhất 78 ms. Còn khung chậm. Không kết luận tăng FPS từ hai lượt khác thời điểm. Ảnh và log nằm trong Outputs/ItchWeb/QA-clarity. Chưa kiểm chứng CPU toàn máy 100% hay iframe itch.io thực tế.

## Tối ưu độ phân giải theo FPS ở phiên bản cũ

Trước đây, trang dùng kích thước framebuffer theo viewport, DPR và giới hạn thiết bị. Nay `Tools/ItchWeb.html` giữ bố cục CSS 16:9 và đổi kích thước vùng render theo các mức 100%, 87,5%, 75% và 62,5%. Desktop bắt đầu ở 87,5%, thiết bị cảm ứng ở 100%. Nếu chiều rộng gốc đủ lớn, framebuffer giữ tối thiểu 640 px. Trên viewport hẹp hơn, gói dùng chiều rộng sẵn có. Mỗi mức vẫn theo tỷ lệ 16:9.

Trang đếm callback `requestAnimationFrame` theo thời gian thực và xét cửa sổ khoảng 3 giây. Hai cửa sổ dưới 55 FPS giảm một mức. Năm cửa sổ từ 59 FPS phục hồi một mức. Nếu cửa sổ sau khi giảm vẫn dưới 55 FPS và tăng dưới 3 FPS, trang quay về mức trước rồi chờ 15 giây. Quy tắc hạn chế việc làm mờ HUD khi giảm độ phân giải không giải quyết được điểm nghẽn. Trang ngưng lấy mẫu khi tab ẩn, mất focus hoặc có con trỏ đang nhấn trong canvas.

`getGameMetrics()` bổ sung `renderScale`, `renderWidth`, `renderHeight` và `browserFrameFps` để đối chiếu với FPS Unity. FPS browser là tốc độ callback trong cửa sổ ngắn, còn `movingAverageFps` là số làm mượt do Unity cung cấp. Bản cập nhật được đóng lại từ cùng Unity Player, với checksum từng tệp loader, framework, data và WASM khớp bản trước. Thiết bị nghẽn ở CPU hoặc đợt địch đông vẫn có thể dưới 55 FPS.

### Đối chứng FPS của gói tối ưu

Chrome headless, Windows, Intel Iris Xe, HTTP loopback. Hai ZIP lần lượt khôi phục cùng checkpoint seed 1379161423 rồi bấm Resume ở 1×. Mỗi 5 giây đọc FPS rAF của cửa sổ trước đó khoảng 3 giây và số Unity làm mượt. Bảng ghi trung vị các mẫu trong mỗi khoảng thời gian tính từ Resume. Ảnh cuối lượt 1080p xác nhận địch đã tới Town Hall ở đêm đầu.

| Viewport và khoảng đo | ZIP cũ, trung vị rAF | ZIP tối ưu, trung vị rAF | Khoảng rAF ZIP tối ưu |
|---|---:|---:|---:|
| 1080p, 10–55 giây | 55,3 | 62,7 | 54,9–66,5 |
| 1080p, 60–95 giây | 59,0 | 57,8 | 51,8–60,1 |
| 720p, 10–55 giây | 73,2 | 73,3 | 62,9–77,8 |
| 720p, 60–90 giây | 73,0 | 69,5 | 48,9–72,5 |

Ở 1080p, ZIP tối ưu hạ framebuffer xuống 1680 × 945 trong các mẫu 10–20 giây rồi trở lại 1920 × 1080. Trung vị FPS Unity ở 60–95 giây là 58,9, so với 57,4 của ZIP cũ. Một lượt mỗi cấu hình chưa đủ kết luận mức tăng ổn định, và số rAF ở cửa sổ muộn vẫn có lúc dưới 55. Kiểm thử JavaScript xác nhận hạ mức, phục hồi, trả lại mức trước khi hạ không hiệu quả, dừng lấy mẫu khi mất focus hoặc đang chạm, và sàn framebuffer 640 px. Chưa đo FPS trên thiết bị thật, iframe itch.io hoặc trận cuối chiến dịch.

Gói `RTSgame2026-itch-fps.zip` có 39.893.744 byte, SHA-256 `3C815DA42DC2A39A2BA675A881FFE93870ECDBDC83643406D7B84B56010920D6`.

### Kiểm tra điều kiện thắng Four Rivals

Trong Unity MCP, vào Play Mode ở ProceduralGame, chạy `Tools/PlaytestConquest.cs` bằng `csharp-exec` full class với `className: ConquestTrial`, `methodName: Run`, `timeout: 290` và tham số sau.

```text
{ seed: 1, limit: 22, seconds: 270, siegeTower: false, requireRivalCampaign: true, skipTowerResearch: true }
```

Probe dùng các lệnh gameplay, chọn Stand firm cho bốn phe, chạy ở 21× và tạm tắt autosave trong phiên Editor thử nghiệm. Thu các dòng `end`, `captureOrder`, `result` và ảnh màn kết quả ở `Temp/qa-end-1.png`. Thoát Play Mode sau khi thu kết quả. Dùng trình duyệt ở 1× để đo FPS.

Lượt seed 1 thắng ban ngày ngày 15, sau 14 đêm và 50 phút 37 giây mô phỏng. Hạ lần lượt các phe vào ngày 4, 6, 10 và 15. Hoàn tất 29/50 kỹ năng, diệt 75 địch, mất 2 đơn vị, khám phá 5.857 ô và Town Hall còn 710/1.200 HP. Thu 3.042 gỗ, 1.170 vàng, 787 thịt. Tiêu 2.217 gỗ, 748 vàng, 684 thịt. Ví cuối trận là 925 gỗ, 522 vàng, 203 thịt.

### Kết quả local bản Web đầu ngày 29/12/2026

- Unity tạo bản Release Brotli. ZIP cuối có 6 tệp, 39.893.064 byte. Loader, framework, data và WebAssembly sau giải nén trùng byte với gói dùng để kiểm tra desktop. Bản giả lập cảm ứng dùng trực tiếp ZIP cuối.
- Chrome headless trên Windows, GPU Intel Iris Xe, HTTP loopback. Desktop render 1280 × 720. Seed 1379161423 vào được trận, hiển thị HUD và minimap, chọn dân, đặt công trình, lưu rồi tải lại trang và dùng Continue để khôi phục trận. Trung bình 10 giây khoảng 57 FPS ban ngày sau khi lưu và 32–44 FPS ở hai mốc đêm đầu khi cửa sổ giả lập chạy cùng máy. Có khung hình chậm trong các lần đo.
- Khung giả lập Chrome Android ngang 844 × 390 CSS pixel, DPR 2, render 864 × 486. Seed 217230160 vào được trận, đọc HUD, chạm chọn dân, đặt công trình, kéo camera và chụm hai ngón để zoom. Cửa sổ ban ngày trong làng đạt khoảng 75 FPS trung bình 10 giây trên GPU của máy kiểm thử.
- Phạm vi chưa xác nhận gồm Android và iPhone thật, iframe itch.io, đợt địch đông cuối chiến dịch và thời gian tải qua mạng của người chơi.

### Kiểm bản Web v02 với seed 1

Unity 6000.3.11f1 build Release Brotli trong 20 phút 50 giây, 0 lỗi và 0 cảnh báo trong Build Report. Player dùng mã sửa worker ở commit `62b03837` và các thay đổi khác có sẵn trong workspace, gồm công việc đang làm về xây dựng và checkpoint. ZIP `RTSgame2026-itch-12a441a5-v02.zip` có 39.968.919 byte, 6 tệp ở đúng cấp thư mục và SHA-256 `35AEBCE1C2668A59FB5A14AD98A26CB2609E5DBB2453077275EDEC112141E410`.

- Bot sử dụng các lệnh gameplay trên bản sao Unity, chạy tăng tốc và thắng Four Rivals ở ngày 15. Hạ Wildfang ngày 4, Ironmaw ngày 6, Reedhaven ngày 10 và Ashen Crown ngày 15. Town Hall còn 875/1.200 HP, 27/50 kỹ năng, 84 địch bị hạ, 2 đơn vị bị mất.
- Chrome desktop qua HTTP loopback mở đúng ZIP đã giải nén. Network trả 200 cho loader, framework, data và WASM. WASM dùng `application/wasm` và `Content-Encoding: br`. New Game seed 1, HUD và minimap hiển thị trong ngày đầu. Lưu slot 1 rồi reload xác nhận Continue nhận đúng ngày và seed.
- Checkpoint ngày 15 từ lượt bot dùng cùng phiên bản nội dung với v02, chép nguyên file vào slot 3 của hồ sơ Chrome thử nghiệm. Continue giữ 242 vàng, 276 gỗ, 140 thịt và 55,43 giây ở đồng hồ ngày 15. Sau Resume, Chrome tiếp tục trận đang chạy tới VICTORY và hiện đủ bốn đồn đã bị hạ. Đây là lượt thắng hoàn chỉnh trong bot Unity và đoạn kết ở tốc độ thường trên Web.
- Gói v01 trong cùng đợt kiểm đã qua khai thác, xây dựng, lưu/tải lại, cảnh bị đánh lúc chạng vạng và chọn dân, lia camera, chụm zoom ở Chrome giả lập cảm ứng ngang 844 × 390, DPR 2. Chưa kiểm điện thoại thật hoặc bản nhúng trên itch.io. Ở Chrome headless, kết quả nút fullscreen chưa nhất quán.
- DOTS EditMode đạt 242/242, gồm bài hồi quy đường vòng tới vị trí chặt cây. Lượt bot tăng tốc vẫn ghi 34 lần đổi lệnh khi thấy worker ở Idle trong lúc có mục tiêu khai thác và 0 lần đứng lâu trong trạng thái Moving. Chỉ số Idle này còn cần đối chiếu ở tốc độ thường nên chưa dùng để kết luận đã hết mọi trường hợp dân dừng.

Bằng chứng local nằm dưới `Outputs/ItchWeb/QA-12a441a5-v02` gồm `desktop-day-15-loaded.png`, `desktop-victory.png` và log Chrome. Log bot ở `Outputs/ItchWeb/QA-12a441a5-v01/bot-seed-1.txt`.

Nguồn. [Tương thích trình duyệt Unity 6.3](https://docs.unity.com/en-us/engine/6000.3/manual/platform-specific/webgl/intro/browsercompatibility), [cấu hình Web template](https://docs.unity.com/en-us/engine/6000.3/manual/platform-specific/webgl/building-distribution/templates/web-templates-build-configuration), [itch.io HTML5](https://itch.io/docs/creators/html5).

## Kiểm thử bản 374a541e ngày 31/12/2026

Unity 6000.3.11f1 build WebGL với BuildOptions.None, Brotli và hai scene MainMenu, ProceduralGame. Build Report ghi thành công, 0 lỗi, 0 cảnh báo, 30 phút 38 giây. Nguồn là workspace tại 374a541e, có cả các thay đổi chưa commit ghi trong `Outputs/ItchWeb/QA-374a541e/workspace.txt`. Gói `RTSgame2026-WebGL-374a541e.zip` có 39.977.491 byte. SHA-256 `D04CEDA07CC6057AB33C4FEDFBA324423E5E07A64822302BD204B7ED0B94A300`.

Chrome 159 headless trên Windows, GPU Intel Iris Xe D3D11, canvas 1280 × 720, DPR 1. Tải gói qua localhost với cache trình duyệt mới. Loader, framework, data và WASM đều HTTP 200, các tệp Brotli có header đúng. Khung đầu tiên theo Unity xuất hiện sau 3,18 giây. Trận mới seed 13 tải hết phần giới thiệu sau 17,75 giây. Resume khôi phục trạng thái tạm dừng ở ngày 1 với 74,64 giây trên đồng hồ và 85 vàng, 50 gỗ, 100 thịt. Đã đặt móng, lưu khi đang thi công, tải lại trang, chọn Continue, rồi tiếp tục tới khi công trình hoàn tất. Đã thấy phục kích ban ngày và địch áp sát nhà chính trong đêm đầu.

| Mẫu đo rAF | Giây | Khung | FPS | P95 khung (ms) | Chậm nhất (ms) |
|---|---:|---:|---:|---:|---:|
| Đầu ngày 1 | 15 | 614 | 40,9 | 34,8 | 152,8 |
| Đầu đêm 1 | 17 | 750 | 44,1 | 34,7 | 41,8 |
| Địch sát nhà chính | 12 | 492 | 40,9 | 34,8 | 55,5 |

Đo khoảng cách callback requestAnimationFrame trong tab có focus ở tốc độ 1×, không chụp ảnh trong cửa sổ đo. Heap WASM cấp phát khoảng 346 MiB, dùng khoảng 293 MiB ở cuối mẫu giao tranh. P95 gần 35 ms cho thấy còn khung dưới nhịp 30 FPS. Chưa có phép đo WebGL lúc đông quân cuối trận hoặc trên điện thoại thật.

Console báo `Hidden/CoreSRP/CoreCopy` và `Hidden/Universal/HDRDebugView` không được GPU hỗ trợ, tương tự lượt WebGL trước. Có cảnh báo đọc thời lượng clip chưa tải, AudioContext chờ thao tác và lỗi DNS của telemetry Unity trong môi trường test. Không thấy WebGL context bị mất, WASM abort hoặc checkpoint lỗi trong luồng đã chạy. Log và ảnh nằm trong `Outputs/ItchWeb/QA-374a541e`.

### Đối chứng balance cùng workspace

Dùng `Tools/PlaytestConquest.cs` trong Unity Editor ở 21×, Standard, Stand firm và không xây Tower. Trận đủ ngày chạy trong Editor. Bản WebGL được kiểm đến giao tranh đêm đầu ở tốc độ thường.

| Seed | Kết quả | Ngày hạ Wildfang, Ironmaw, Reedhaven | Máu đồn Ashen Crown khi thua | Cảnh báo dân đứng im / giao lại việc |
|---|---|---|---:|---:|
| 7 | Thua đêm 11 | 4, 5, 7 | 462 / 8800 | 0 / 1 |
| 13 | Thua chạng vạng ngày 15 | 4, 5, 15 | 8800 / 8800 | 0 / 5 |

Chiến thuật dồn quân đi đánh không thắng ở hai lượt mới. Ở lượt seed 13 trước với cùng commit gameplay, bot từng thắng ngày 11 với 409 HP nhà chính. Kết quả không cố định giữa các lượt tăng tốc và workspace có thay đổi chưa commit. Lượt mới seed 13 gặp bốn lần dân ở trạng thái Idle hơn 10 giây khi còn lệnh tới cùng một nút thịt (Entity 868, gần vị trí −13,52 / −11,44). Đây là đầu mối để tái hiện lỗi tiếp cận tài nguyên ở 1×. Các lần giao lại còn lại gồm một nút gỗ trên seed 13 và một nút thịt trên seed 7.

## Bản Thronebound phát hành ở 1280 × 720

Đổi canvas ban đầu trong `Tools/ItchWeb.html` từ 960 × 540 lên 1280 × 720 và đổi tiêu đề cùng nhãn trợ năng thành Thronebound. Đặt Embed options trên itch.io ở 1280 × 720. Giữ các giới hạn thích ứng trong bảng trên và định danh lưu game. Khung cố định có thể gây cuộn ngang trên cửa sổ hẹp. Nên dùng toàn màn hình khi đó.

Build Release từ workspace tại HEAD 4eb35309, bao gồm thay đổi gameplay cục bộ chưa commit khi build. Mã HEAD không xác định đầy đủ nội dung ZIP. Tệp `Thronebound-WebGL-4eb35309.zip` có 39.976.555 byte, SHA-256 `C5D0CA0AE195C4BB2FD82FF322DB985EC533AB55EBD25427B079E64ECD4F464F`. Đã kiểm tra sáu tệp, giải nén ba tài nguyên Brotli, chạy New Game tới HUD ở 720p từ ZIP và mở được menu Thronebound bằng Run game trên [trang phát hành](https://tranbin848.itch.io/rtsgame). Chưa đo FPS bản này. Bản WebGL cũ ngày 20261230 được giữ ẩn để có thể chọn lại khi cần. Xem [hướng dẫn trình bày](../../../Marketing/Thronebound/README.md) cho ảnh, font và GIF.

## Bản Main Menu mới ngày 02/01/2027

Scene `MainMenu` tại commit `4a8b0ebd` bổ sung lính canh và quái dùng màu của đơn vị trong gameplay. Build WebGL Release dùng Unity 6000.3.11f1, Brotli và hai scene `MainMenu`, `ProceduralGame`. Build thành công sau 11 phút 37 giây với 0 lỗi và 0 cảnh báo. Build lấy từ workspace tại commit trên và bao gồm các thay đổi cục bộ. Danh sách thay đổi được ghi tại `Outputs/ItchWeb/Thronebound-4a8b0ebd-menu/workspace.txt`.

Gói `Thronebound-WebGL-4a8b0ebd.zip` có sáu tệp và dung lượng 39.996.428 byte. SHA-256 là `944693114835C7CDE0FEDF7510E949D1084A155DB42C53988FC3962ED184A448`. Đã giải nén cả ba tài nguyên Brotli, mở menu và tạo trận mới đến HUD trong bản local. Đã kiểm tra nút Run game tải đúng menu mới trên [itch.io](https://tranbin848.itch.io/rtsgame). ZIP `Thronebound-WebGL-4eb35309.zip` được giữ ở trạng thái ẩn để có thể chọn lại.
