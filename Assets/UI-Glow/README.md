# UI Glow

Bộ glow cho Canvas/UGUI. Có thể mang thư mục này sang project Unity đã có UGUI và TextMeshPro.

`Scripts` chứa các component, `Presets` chứa config Soft White, Focus và Title Bloom, còn `Sprites` chứa ảnh glow dùng cho Image.

| Component | Gắn vào | Tùy chỉnh |
|---|---|---|
| `UI Glow Image` | Đối tượng có `Image` | Chọn preset và chỉnh Intensity Multiplier. Focus Preset là tùy chọn cho hover hoặc chọn bằng bàn phím. |
| `UI Glow Text` | Đối tượng có `TextMeshProUGUI` dùng material Distance Field hỗ trợ Glow và Underlay | Chọn preset và chỉnh Intensity Multiplier. |

Tạo preset từ **Assets → Create → UI → Glow Preset**. Chỉnh Color và Intensity để đổi màu và độ sáng. Image Padding điều khiển độ lan theo đơn vị Canvas. Bật **Use Source Shape** để glow lấy hình, alpha và cách cắt 9-slice từ Image hiện tại. Có thể để trống Glow Sprite ở chế độ này. Để dùng ảnh quầng có thiết kế riêng, tắt Use Source Shape rồi gán Glow Sprite. Text Spread và Text Softness điều khiển độ lan và độ mềm quanh ký tự.

Image hiển thị trong **Edit Mode** và **Play Mode**. Use Source Shape thêm quầng vào mesh của Image. Preset dùng Glow Sprite tạo một lớp tự động cùng Canvas, bỏ qua layout và raycast. Text cập nhật qua material hiển thị riêng của từng chữ. Nếu chữ bị cắt phần glow, bật **Extra Padding** trên TMP và kiểm tra khoảng đệm của font atlas.

Ví dụ trong MainMenu: title dùng **Title Bloom**. New Game và Enter Game dùng **Soft White**, chuyển sang **Focus** khi hover hoặc được chọn.
