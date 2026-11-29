# UI Glow

Bộ glow cho Canvas/UGUI. Có thể mang thư mục này sang project Unity đã có UGUI và TextMeshPro.

`Scripts` chứa các component, `Presets` chứa config Soft White, Focus và Title Bloom, còn `Sprites` chứa ảnh glow dùng cho Image.

| Component | Gắn vào | Tùy chỉnh |
|---|---|---|
| `UI Glow Image` | Đối tượng có `Image` | Chọn preset và chỉnh Intensity Multiplier. Focus Preset là tùy chọn cho hover hoặc chọn bằng bàn phím. |
| `UI Glow Text` | Đối tượng có `TextMeshProUGUI` dùng material Distance Field hỗ trợ Glow và Underlay | Chọn preset và chỉnh Intensity Multiplier. |

Tạo preset từ **Assets → Create → UI → Glow Preset**. Chỉnh Color và Intensity để đổi màu và độ sáng. Image Padding điều khiển độ lan theo đơn vị Canvas. Glow Sprite là ảnh alpha đã làm mềm, ví dụ sprite viền chữ nhật đi kèm. Với icon có hình riêng, có thể cấp sprite glow tương ứng. Text Spread và Text Softness điều khiển độ lan và độ mềm quanh ký tự.

Image hiển thị trong **Play Mode** và tạo một lớp vẽ cùng Canvas theo kích thước, vị trí, scale của đối tượng. Lớp này bỏ qua layout và raycast. Text cập nhật theo preset trong **Edit Mode** và **Play Mode**, qua material hiển thị riêng của từng chữ. Material nguồn được giữ nguyên. Nếu chữ khác bị cắt phần glow, bật **Extra Padding** trên TMP và kiểm tra khoảng đệm của font atlas. Image Padding chỉ chỉnh độ lan của Image.

Ví dụ trong MainMenu: title dùng **Title Bloom**. New Game và Enter Game dùng **Soft White**, chuyển sang **Focus** khi hover hoặc được chọn.
