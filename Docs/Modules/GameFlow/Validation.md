# Kiểm chứng Game Flow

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
