# Phát hành Unity Web trên itch.io

Gói HTML5 dùng Unity 6000.3.11f1, WebGL 2 và URP 2D. Gói mở vào `MainMenu` rồi tải `ProceduralGame` bằng luồng hiện có. Simulation, dữ liệu checkpoint và định nghĩa gameplay dùng chung với bản Windows.

## Hiển thị, điều khiển và HUD

| Hạng mục | Trước | Bản Web |
|---|---|---|
| Canvas | Template mặc định | Canvas 16:9 vừa viewport, giới hạn 1280 × 720 và DPR 1,25 với con trỏ cảm ứng, 1920 × 1080 và DPR 1,5 với chuột. Màn hình dọc có gợi ý xoay máy. |
| Thao tác chạm | Chạm và kéo đi chung đường chọn quân bằng chuột | `WorldTap` chỉ phát lệnh với một ngón bắt đầu và kết thúc ngoài UI, dịch chuyển dưới 1,5% chiều cao canvas, tối thiểu 8 pixel. Kéo nền lia camera, chụm hai ngón thu phóng. `GameManager` dùng lại lệnh chọn, điều quân, khai thác và đặt nhà. |
| Minimap | Gọi `SetPixel` cho từng ô địa hình | Ghi liên tục theo hàng vào buffer RGBA32, vẽ tiếp landmark và dấu địch theo fog rồi tải texture một lần. |
| Thẻ thông tin quân | Tạo và hủy thẻ khi đổi lựa chọn, định dạng sát thương mỗi frame | Tái sử dụng thẻ đã cấp phát, chỉ định dạng lại số sát thương khi giá trị đổi. |
| Cài đặt hiển thị | Tab Video điều khiển màn hình và độ phân giải Windows | Web ẩn tab Video. Trên mobile, bóng chiếu và hậu kỳ mặc định tắt, có thể bật trong Graphics. |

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

### Kết quả local ngày 29/12/2026

- Unity tạo bản Release Brotli. ZIP cuối có 6 tệp, 39.893.064 byte. Loader, framework, data và WebAssembly sau giải nén trùng byte với gói dùng để kiểm tra desktop. Bản giả lập cảm ứng dùng trực tiếp ZIP cuối.
- Chrome headless trên Windows, GPU Intel Iris Xe, HTTP loopback. Desktop render 1280 × 720. Seed 1379161423 vào được trận, hiển thị HUD và minimap, chọn dân, đặt công trình, lưu rồi tải lại trang và dùng Continue để khôi phục trận. Trung bình 10 giây khoảng 57 FPS ban ngày sau khi lưu và 32–44 FPS ở hai mốc đêm đầu khi cửa sổ giả lập chạy cùng máy. Có khung hình chậm trong các lần đo.
- Khung giả lập Chrome Android ngang 844 × 390 CSS pixel, DPR 2, render 864 × 486. Seed 217230160 vào được trận, đọc HUD, chạm chọn dân, đặt công trình, kéo camera và chụm hai ngón để zoom. Cửa sổ ban ngày trong làng đạt khoảng 75 FPS trung bình 10 giây trên GPU của máy kiểm thử.
- Phạm vi chưa xác nhận gồm Android và iPhone thật, iframe itch.io, đợt địch đông cuối chiến dịch và thời gian tải qua mạng của người chơi.

Nguồn. [Tương thích trình duyệt Unity 6.3](https://docs.unity.com/en-us/engine/6000.3/manual/platform-specific/webgl/intro/browsercompatibility), [cấu hình Web template](https://docs.unity.com/en-us/engine/6000.3/manual/platform-specific/webgl/building-distribution/templates/web-templates-build-configuration), [itch.io HTML5](https://itch.io/docs/creators/html5).
