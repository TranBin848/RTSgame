# Kiến trúc Game Flow

## Mục tiêu và phạm vi

Một bản build bắt đầu ở `MainMenu`; người chơi bấm **Chơi** để vào `ProceduralGame`, dùng nút góc trên phải hoặc `Escape` để tạm dừng, rồi tiếp tục, chỉnh âm lượng, về menu hoặc thoát. Module này chỉ điều phối scene và UI; các hệ thống RTS, DOTS và bản đồ vẫn thuộc scene gameplay hiện có.

## Dữ liệu và luồng xử lý

`Assets/Game/Scripts/UI/GameFlowMenu.cs` là MonoBehaviour gắn trên `MenuCanvas` và `GameFlowCanvas`. Các bảng UI và `Slider` được nối qua serialized fields. Button dùng `UnityEvent` trong scene. Nút Chơi gọi `ShowNewGame()` trong partial `GameFlowMenu.NewGame.cs`; bảng UGUI được tạo một lần, dùng lại các helper UI của partial SaveLoad. `StartNewGame()` kiểm tra seed rồi gọi `Play()`. `Play()` và `ReturnToMenu()` gọi `SceneManager.LoadScene` theo tên scene. API `Play()` trực tiếp vẫn được giữ cho các công cụ smoke đang có. `Pause()` đặt `Time.timeScale = 0`; `Resume()`, chuyển scene và `Awake()` đặt lại `1`. `Escape` đóng bảng seed hoặc Options trước, sau đó đổi trạng thái Pause. Canvas gameplay có sorting order 100 để nút và bảng hiện phía trên HUD.

Seed nhập được parse bằng `int.TryParse` với `InvariantCulture`; số không hợp lệ hoặc vượt miền Int32 giữ người chơi tại bảng và hiển thị lỗi. Ô trống chọn `Guid.NewGuid().GetHashCode() & int.MaxValue`, không thay đổi global `UnityEngine.Random`. Seed ngẫu nhiên có thể trùng, không có cam kết duy nhất. Nút Ngẫu nhiên điền seed để người chơi xem/sao chép trước khi bắt đầu. Cùng seed và cấu hình/version generator cho cùng MapData; thao tác gameplay về sau không được cam kết giống hệt.

Seed được chuyển bằng `ProceduralMapAuthoring.NextMatchSeed`, nhận vào instance và xóa ngay trong `Awake`, trước bước generation. Khi không có seed từ menu, instance dùng cấu hình asset; benchmark override vẫn ưu tiên cao nhất. Asset không bị sửa. `SubsystemRegistration` xóa pending seed giữa các lượt Play kể cả khi tắt domain reload. Nhánh Save/Load vẫn apply snapshot, không regenerate theo seed. Cơ chế validator/retry/fallback FourFrontiers giữ nguyên: fallback có thể dùng seed thực tế khác seed yêu cầu.

Options hiện có một điều khiển âm lượng chung. `AudioListener.volume` nhận giá trị từ slider; `PlayerPrefs` lưu khóa `MasterVolume` để dùng ở scene sau hoặc lần chạy sau. Không có cấu hình đồ họa hoặc remap phím.

UI dùng UGUI như HUD hiện có. Nút dùng sprite `TinySquareBlueButton` và `TinySquareRedButton`, bảng dùng `WoodTable`, chữ dùng `PatrickHand-Regular`. Hai sprite nút được import dạng Sprite (Single) với border 9-slice để kéo dài mà không méo viền.

## Tích hợp và giới hạn

`ProjectSettings/EditorBuildSettings.asset` đặt `MainMenu` ở index 0 và `ProceduralGame` ở index 1; `SampleScene` và `SwarmSimulation` vẫn được giữ để phát triển. Editor-only `GameFlowStartScene` đặt `EditorSceneManager.playModeStartScene` về MainMenu khi khởi tạo; menu **RTS/Game Flow/Bắt đầu Play từ MainMenu** cho phép chạy scene hiện tại khi kiểm thử. Tùy chọn lưu trong EditorPrefs theo đường dẫn project, mặc định bật; không thay đổi chuyển scene runtime. `Time.timeScale = 0` dừng thời gian mô phỏng theo Unity; phạm vi kiểm chứng xem Validation. Save/Load hiện có được mô tả tại [module SaveLoad](../SaveLoad/Usage.md); Chơi bắt đầu trận mới, Tiếp tục tải snapshot.

## Thuật toán và nguồn tham khảo

Luồng chỉ có chuyển scene đồng bộ và bật/tắt bảng UI, không có thuật toán gameplay mới. Nguồn kiểm chứng chính: `GameFlowMenu.cs`, `MainMenu.unity`, `ProceduralGame.unity`, `EditorBuildSettings.asset`; tham chiếu API Unity: `SceneManager.LoadScene`, `Time.timeScale`, `PlayerPrefs` và `AudioListener.volume`.
