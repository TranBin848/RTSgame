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

## Build và upload

1. Chọn Build Profile Web trong Unity. Build Release bằng template Default, Brotli, tắt Native C/C++ Multithreading. Build `Assets/Scenes/MainMenu.unity` và `Assets/Scenes/ProceduralGame.unity` theo thứ tự đó vào `Outputs/ItchWeb/Player`.
2. Chạy PowerShell 7 từ thư mục gốc repo.

   ```powershell
   ./Tools/PackItchWeb.ps1 -BuildDirectory Outputs/ItchWeb/Player -ZipPath Outputs/ItchWeb/RTSgame2026-itch.zip
   ```

3. Chọn **HTML** khi tạo project itch.io. Upload ZIP và đánh dấu **This file will be played in the browser**. Gói chứa `index.html` ở gốc. Nếu tự phục vụ bản Brotli qua HTTP, gửi đúng MIME và `Content-Encoding: br` cho các tệp `.br`.

## Kiểm thử và đo FPS

Thử Chrome hoặc Edge PC, Chrome Android và Safari iPhone ở màn hình ngang. Kiểm tra menu → trận, lia/zoom, chọn dân, khai thác, đặt nhà, minimap, đồng hồ đêm và lưu → đóng tab → mở lại → Continue. Chạy thử trong iframe của itch.io trước khi bật **Mobile Friendly**.

Thêm `?metrics=1` vào URL game rồi gọi `getGameMetrics()` từ console của frame game. Ghi thiết bị, trình duyệt, độ phân giải render, seed, tùy chọn Graphics và FPS Unity trong cửa sổ 10 giây ban ngày và ở đợt địch đông. Mốc đề xuất cho thiết bị mobile mục tiêu là 30 FPS trong đợt tấn công. Ghi riêng thời gian tải lạnh và WASM heap. Kết quả từ trình duyệt giả lập không thay cho thiết bị thật.

### Kết quả local ngày 29/12/2026

- Unity tạo bản Release Brotli. ZIP cuối có 6 tệp, 39.893.064 byte. Loader, framework, data và WebAssembly sau giải nén trùng byte với gói dùng để kiểm tra desktop. Bản giả lập cảm ứng dùng trực tiếp ZIP cuối.
- Chrome headless trên Windows, GPU Intel Iris Xe, HTTP loopback. Desktop render 1280 × 720. Seed 1379161423 vào được trận, hiển thị HUD và minimap, chọn dân, đặt công trình, lưu rồi tải lại trang và dùng Continue để khôi phục trận. Trung bình 10 giây khoảng 57 FPS ban ngày sau khi lưu và 32–44 FPS ở hai mốc đêm đầu khi cửa sổ giả lập chạy cùng máy. Có khung hình chậm trong các lần đo.
- Khung giả lập Chrome Android ngang 844 × 390 CSS pixel, DPR 2, render 864 × 486. Seed 217230160 vào được trận, đọc HUD, chạm chọn dân, đặt công trình, kéo camera và chụm hai ngón để zoom. Cửa sổ ban ngày trong làng đạt khoảng 75 FPS trung bình 10 giây trên GPU của máy kiểm thử.
- Phạm vi chưa xác nhận gồm Android và iPhone thật, iframe itch.io, đợt địch đông cuối chiến dịch và thời gian tải qua mạng của người chơi.

Nguồn. [Tương thích trình duyệt Unity 6.3](https://docs.unity.com/en-us/engine/6000.3/manual/platform-specific/webgl/intro/browsercompatibility), [cấu hình Web template](https://docs.unity.com/en-us/engine/6000.3/manual/platform-specific/webgl/building-distribution/templates/web-templates-build-configuration), [itch.io HTML5](https://itch.io/docs/creators/html5).
