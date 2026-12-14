## Menu tạm dừng trong trận

[Ảnh Pause](../../../Screenshots/GameFlow/PauseMenu.png) · [Ảnh Settings](../../../Screenshots/GameFlow/PauseSettings.png)

Trong ProceduralGame, GameFlowCanvas là instance của [PauseMenu.prefab](../../../Assets/Game/Prefabs/UI/PauseMenu.prefab). Mở prefab, bật PausePanel hoặc OptionsPanel riêng để chỉnh khung, hình lâu đài, chữ Ticketing và nút. Tắt cả hai sau khi xem trước. PauseButton trên HUD là nút mở. Nút Resume và phím Esc quay lại trận, Settings mở âm lượng và Back quay lại Pause.

Các nút SaveManual, LoadManual, LoadDawn và SaveStatus đã được lưu trong prefab. GameFlowMenu.SaveLoad gắn sự kiện tại Start và dùng các slot Manual, Dawn của SaveSlotStorage. Nút tải mờ đi và không nhận click khi chưa có slot tương ứng. Khi đang chuyển từ MainMenu, lớp loading che HUD. Continue khôi phục trận ở trạng thái Pause. Main Menu và Quit Game giữ hành vi cũ.

Để kiểm tra, dùng một thư mục lưu thử riêng, bấm Pause, lưu, tải thủ công, thử Settings ở hai đầu và giữa thanh âm lượng, trở về rồi Resume. Kiểm tra thêm Continue từ menu chính. Trong Editor 1920 × 1080, Fill đo được 0, 216 và 432 đơn vị ở mức 0%, 50% và 100% trên thanh rộng 432. Chưa đo thời gian dựng giao diện trên Player. [Chuyển từ MainMenu sang trận](Loading.md).

Lưu ý khi đổi UI, SaveContentCatalogEditor.ComputeFingerprint tính cả file scene, script, prefab phụ thuộc và tài nguyên. Một bản lưu tạo trước khi sửa bị từ chối vì khác cấu hình. Các lượt kiểm tra dùng thư mục riêng trong Temp và không bỏ qua kiểm tra phiên bản.

#MainMenu dùng 12 prefab instance trong root `Menu Resource Prefabs`: 6 cây từ `Tree.prefab`, 2 cụm vàng từ `GoldStone3/GoldStone1.prefab` và 4 bụi cỏ `Bush1–Bush4.prefab`. SpriteRenderer và Animator của prefab chạy trực tiếp; cây/vàng không còn lấy frame qua Image riêng. Instance menu tắt resource behavior, collider và fog behavior bằng override; prefab gameplay vẫn giữ nguyên các chức năng đó. Hai worker vẫn dùng Image, nhưng gửi nhịp hit qua `MenuVignetteActor.m_SpriteHitTarget` đến `SpriteHitFlash` trên prefab.

Material `Assets/World-Glow/Materials/Pine Emission.mat` và `Gold Emission.mat` được dùng chung bởi menu và gameplay. Bụi cỏ là decoration thuần SpriteRenderer + Animator, cũng được rải sau sinh map gameplay bởi ProceduralMapPresentation. Xem [prefab, glow và kiểm chứng](../GameExperience/ResourceDecorationPrefabs.md).

Nền Tilemap của MainMenu được giảm RGB tint còn 73% mức trước đó trên cỏ, nước và bọt bờ sông để tăng tương phản với Emission của vật thể và ánh đuốc Hall. Đã xem kết quả trong Game View ở Edit Mode.

Hall có child `Torch light` tạo vùng sáng vàng cam ở cửa. `MenuTorchFlicker` dùng bộ sinh số ngẫu nhiên riêng, đổi mục tiêu alpha trong khoảng 0,45–0,95 và khoảng chờ 0,045–0,19 giây. Độ sáng chuyển mềm và scale thay đổi nhẹ theo alpha. Hiệu ứng chạy bằng thời gian thực ở menu. Có thể chỉnh component, màu/size của Image và material `Hall Torch.mat` trong Inspector.

### Bán kính Emission theo Material

`Gold Emission`, `Pine Emission`, `Hall Emission` và `Actor Emission` có **Emission Radius (Canvas Pixels)**. Các object dùng chung Material nhận cùng bán kính. `MenuEmissionRadius` cung cấp vùng mesh mở rộng quanh sprite, shader lấy mẫu màu Emission theo ba vòng để tạo độ lan riêng. Giá trị 0 bỏ phần lan và giữ Emission bề mặt. Cường độ Bloom camera được đặt về 0 để độ lan này do từng Material điều khiển. Chỉnh Material trong Inspector cập nhật cả vertex geometry và màu ngay ở Edit Mode. Bản sao material flash trong Play đồng bộ thông số nguồn trước khi cập nhật nhịp chớp.

Đã kiểm camera URP 960×540 trong Edit Mode. Thay radius vàng 0→32 thay đổi 2.900 pixel trong ảnh, trong khi Material cây giữ radius 10. Scene đã gắn component cho 15 sprite nền. Shader lấy thêm 36 mẫu texture ở vùng lan. Chưa đo GPU frame time hoặc kiểm Player. Radius tính theo đơn vị Canvas và thay đổi theo scale của object, phù hợp các Image dạng Simple của cảnh làng.

Cảnh làng `Vinland Landscape` nằm dưới `Vignette Canvas`, render qua camera HDR bằng Screen Space Camera với sorting order cao hơn Tilemap. Material trong `Assets/Game/MainMenu/Emission` phát màu HDR trực tiếp từ sprite. **Enable Emission** bật hiệu ứng. **Use Sprite Color** lấy màu từ sprite. Bỏ chọn để dùng **Emission Color**. **Emission Intensity** chỉnh cường độ, **Emission Radius** chỉnh độ lan theo Material. MenuCanvas của title và nút vẽ ở Screen Space Overlay sau camera. Flash khai thác dùng bản sao của material Emission đang gắn trên tài nguyên. Nhóm Fireflies có 26 đom đóm với chu kỳ và thời điểm bắt đầu khác nhau.

Title, New Game và Enter Game dùng [UI Glow](../../../Assets/UI-Glow/README.md). Bộ component độc lập với logic menu. Chỉnh preset chữ trong Inspector để xem ngay ở Edit Mode hoặc Play Mode. Glow trên Image hiển thị khi chạy Play Mode.

`SeedPanel` được lưu trong scene MainMenu, ngay sau `PlayButton` trong `Menu Buttons`. Bảng mở sẵn ở Edit Mode để chỉnh các phần tử con trong Inspector. Khi vào Play Mode, `GameFlowMenu.NewGame` đọc chiều cao từ RectTransform, thu gọn bảng và nối các nút theo tham chiếu trong Inspector. Chiều cao và độ trong suốt chuyển trong 0,23 giây theo thời gian thực. Các mục sau dịch theo layout. Seed dùng Int32 và được truyền vào `ProceduralMapAuthoring.NextMatchSeed` khi người chơi xác nhận.

Material `Main Menu Title Glow.mat` dùng Underlay của TMP SDF với offset bằng 0 để tạo ánh sáng trắng ấm, mờ dần quanh từng nét title. Mặt chữ vẫn dùng màu trắng và không tăng độ dày. Đã xem kết quả trên Game View 1920×1080 với title Crown Wake.

## MainMenu Crown Wake

Scene `MainMenu` hiển thị Crown Wake bằng font Ticketing. Material riêng `Main Menu Title Glow.mat` dùng atlas SDF tạo từ font Ticketing, với viền đen và quầng sáng trắng bám nét chữ. Bốn nút New Game, Continue, Settings và Quit nằm trong `Menu Buttons`; chỉnh `Vertical Layout Group > Spacing` để đổi khoảng cách (hiện là 30). Nhãn trạng thái nằm sau nút Quit trong cùng nhóm để giữ khoảng cách theo layout. Mặt nút bo góc, quầng sáng trắng và các trạng thái màu dùng thang xám. `MainMenuButtonMotion` bắt đầu một nhịp phóng nhẹ và sóng theo ký tự ngay khi rê chuột. Sóng chữ cũng chạy cách quãng theo thời gian unscaled. Nút Back ở Settings có cùng hiệu ứng. Grid `Vinland terrain` ghép RuleTile cỏ, tile nước và bọt nước từ gameplay thành ba Tilemap. `MenuDusk.png` phủ sắc tối lên phong cảnh.

Cảnh làng dùng các sprite có sẵn của dự án. `MenuVignetteActor` phát sprite frame từ các clip Pawn, Warrior, Archer và Sheep theo thời gian thực. Các nhân vật di chuyển qua lại hoặc lặp hoạt ảnh tại chỗ. Khi chặt cây hoặc đào vàng, thời điểm `TriggerGatherHit` đã lấy từ clip điều khiển shader `VignetteFlash` trên sprite tài nguyên. Flash giảm dần trong 0,15 giây. Bảy `MenuFirefly` bay và thay đổi alpha theo các chu kỳ lệch nhau. Các hiệu ứng dùng UGUI và chỉ chạy ở menu. Nút Continue và nhãn tình trạng bản lưu được nối trong scene, còn nội dung và thao tác tải vẫn do `GameFlowMenu.SaveLoad` xử lý.

## Mục tiêu và phạm vi

Một bản build bắt đầu ở `MainMenu`; người chơi bấm **Chơi** để vào `ProceduralGame`, dùng nút góc trên phải hoặc `Escape` để tạm dừng, rồi tiếp tục, chỉnh âm lượng, về menu hoặc thoát. Module này chỉ điều phối scene và UI; các hệ thống RTS, DOTS và bản đồ vẫn thuộc scene gameplay hiện có.

## Dữ liệu và luồng xử lý

`Assets/Game/Scripts/UI/GameFlowMenu.cs` là MonoBehaviour gắn trên `MenuCanvas` và `GameFlowCanvas`. Các bảng UI và `Slider` được nối qua serialized fields. Button dùng `UnityEvent` trong scene. Nút Chơi gọi `ShowNewGame()` trong partial `GameFlowMenu.NewGame.cs`; bảng UGUI được tạo một lần, dùng lại các helper UI của partial SaveLoad. `StartNewGame()` kiểm tra seed rồi gọi `Play()`. `Play()` từ MainMenu gọi KingdomLoading, còn `ReturnToMenu()` gọi `SceneManager.LoadScene`. API `Play()` trực tiếp vẫn được giữ cho các công cụ smoke đang có. `Pause()` đặt `Time.timeScale = 0`; `Resume()`, chuyển scene và `Awake()` đặt lại `1`. `Escape` đóng bảng seed hoặc Options trước, sau đó đổi trạng thái Pause. Canvas gameplay có sorting order 100 để nút và bảng hiện phía trên HUD.

Seed nhập được parse bằng `int.TryParse` với `InvariantCulture`; số không hợp lệ hoặc vượt miền Int32 giữ người chơi tại bảng và hiển thị lỗi. Ô trống chọn `Guid.NewGuid().GetHashCode() & int.MaxValue`, không thay đổi global `UnityEngine.Random`. Seed ngẫu nhiên có thể trùng, không có cam kết duy nhất. Nút Ngẫu nhiên điền seed để người chơi xem/sao chép trước khi bắt đầu. Cùng seed và cấu hình/version generator cho cùng MapData; thao tác gameplay về sau không được cam kết giống hệt.

Seed được chuyển bằng `ProceduralMapAuthoring.NextMatchSeed`, nhận vào instance và xóa ngay trong `Awake`, trước bước generation. Khi không có seed từ menu, instance dùng cấu hình asset; benchmark override vẫn ưu tiên cao nhất. Asset không bị sửa. `SubsystemRegistration` xóa pending seed giữa các lượt Play kể cả khi tắt domain reload. Nhánh Save/Load vẫn apply snapshot, không regenerate theo seed. Cơ chế validator/retry/fallback FourFrontiers giữ nguyên: fallback có thể dùng seed thực tế khác seed yêu cầu.

Options hiện có một điều khiển âm lượng chung. `AudioListener.volume` nhận giá trị từ slider; `PlayerPrefs` lưu khóa `MasterVolume` để dùng ở scene sau hoặc lần chạy sau. Không có cấu hình đồ họa hoặc remap phím.

UI dùng UGUI như HUD hiện có. Nút dùng sprite `TinySquareBlueButton` và `TinySquareRedButton`, bảng dùng `WoodTable`, chữ dùng `PatrickHand-Regular`. Hai sprite nút được import dạng Sprite (Single) với border 9-slice để kéo dài mà không méo viền.

## Tích hợp và giới hạn

`ProjectSettings/EditorBuildSettings.asset` đặt `MainMenu` ở index 0 và `ProceduralGame` ở index 1; `SampleScene` và `SwarmSimulation` vẫn được giữ để phát triển. Editor-only `GameFlowStartScene` đặt `EditorSceneManager.playModeStartScene` về MainMenu khi khởi tạo; menu **RTS/Game Flow/Bắt đầu Play từ MainMenu** cho phép chạy scene hiện tại khi kiểm thử. Tùy chọn lưu trong EditorPrefs theo đường dẫn project, mặc định bật; không thay đổi chuyển scene runtime. `Time.timeScale = 0` dừng thời gian mô phỏng theo Unity; phạm vi kiểm chứng xem Validation. Save/Load hiện có được mô tả tại [module SaveLoad](../SaveLoad/Usage.md); Chơi bắt đầu trận mới, Tiếp tục tải snapshot.

## Thuật toán và nguồn tham khảo

Luồng chỉ có chuyển scene đồng bộ và bật/tắt bảng UI, không có thuật toán gameplay mới. Nguồn kiểm chứng chính: `GameFlowMenu.cs`, `MainMenu.unity`, `ProceduralGame.unity`, `EditorBuildSettings.asset`; tham chiếu API Unity: `SceneManager.LoadScene`, `Time.timeScale`, `PlayerPrefs` và `AudioListener.volume`.
