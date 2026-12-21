## Settings dùng chung cho MainMenu và Pause

Trong [Resources/UI](../../../Assets/Game/Resources/UI), mở SettingsPanel.prefab để sửa bốn tab và các tham chiếu của SettingsView. Trong MainMenu.unity, MenuCanvas chứa sẵn SettingsPanel, SlotPicker, ReplaceSlot và MenuBloom. Ba bảng mặc định tắt, có thể bật riêng từng bảng để xem trong Editor. GameFlowMenu dùng lại tham chiếu đã lưu, gỡ listener tạm khi đóng hộp thoại. Pause vẫn tạo SettingsPanel khi chạy. Giữ thứ tự các nhóm Game, Video, Graphics, Audio. SlotPicker, ReplaceSlot và NightReport dùng MatchDialogView. RecallButton chứa cả nhãn trạng thái gọi dân.

MenuButton chứa MenuFace dùng chung. Bốn nút chính và hai nút trong SeedPanel là instance MenuButton trong scene. Pause và kết quả trận nhận MenuFace qua MenuPlate.Style. Ba sprite 9-slice nằm ở [Art/Menu](../../../Assets/Game/Art/Menu). Sửa MenuFace để đổi hình và viền, sửa ColorBlock trên từng nút để đổi màu theo trạng thái. MainMenuButtonMotion dùng thời gian thực khi tạm dừng.

MenuBloom dùng ResearchTreeBloom với camera HDR riêng và Volume URP cục bộ. Mỗi Canvas gốc có nút dùng chung một lớp cộng sáng. Sprite MenuRim đi theo vị trí, góc và kích thước nút. Mức phát sáng tăng khi rê chuột hoặc chọn nút. Khi tắt Post processing hoặc không còn nút tương tác, camera và ảnh ghép dừng hiển thị. Máy thiếu HDR hoặc ARGBHalf vẫn hiển thị sprite gốc. Kiểm tra bằng Frame Debugger khi đổi tab, mở hộp thoại, tắt và bật lại hiệu ứng. Chưa đo chi phí GPU trên Player.

Game lưu lựa chọn trong PlayerPrefs. Game bật hoặc tắt phần truyện khi tải, hiệu ứng trúng đòn, số khai thác và số sát thương. Các tùy chọn chỉ chi phối phần trình bày. Graphics điều khiển bóng chiếu và post processing trên camera chính sau bước kiểm tra cấu hình scene. Audio giữ khóa MasterVolume, bổ sung hệ số riêng cho tiếng chuông bình minh, hoàng hôn và tắt âm khi mất focus. Video dùng Screen.GetDisplayLayout và Screen.resolutions để lập danh sách. Apply áp dụng VSync và trên Player chuyển cửa sổ, chọn chế độ, độ phân giải. Automatic lấy kích thước màn hình, chế độ cửa sổ dùng 80% mỗi chiều. Quay lại khi chưa Apply sẽ bỏ thay đổi Video.

Để kiểm tra, mở Settings từ MainMenu và Pause, chuyển bốn tab, thử hai đầu thanh âm lượng, chuyển tab rồi Back hoặc Esc. Trong bản desktop kiểm thêm máy nhiều màn hình. Có thể dùng Unity Profiler theo dõi Canvas.BuildBatch và GC khi rê chuột, kéo âm lượng và chuyển tab. Chưa đo chi phí trên Player. Xem GameFlowMenu.Settings.cs, GameFlowMenu.Video.cs và MenuPlate.cs trong Assets/Game/Scripts/UI.

## Chọn trận và tổng kết bình minh

GameFlowMenu.Dialogs tạo bảng chọn [ba slot](../SaveLoad/Usage.md) và bảng tổng kết bằng UGUI, dùng font Ticketing từ menu. Khi tạo bản đồ hoặc khôi phục thất bại, game đợi xử lý rollback và loading kết thúc rồi trở về MainMenu nếu scene vẫn lỗi. Bản đồ dự phòng hợp lệ tiếp tục chạy. Ba hộp OnGUI cũ đã được bỏ.

Khi NightClosed phát tín hiệu, GameFlowMenu đóng cây nghiên cứu, giữ trạng thái camera và mô phỏng, khóa camera, dừng thời gian và SwarmSimulationSystem. Next phục hồi các giá trị trước đó. Đêm cuối đi thẳng tới kết quả trận. MatchReportService.LatestNight lấy chênh lệch giữa hai bình minh, gồm cả ban ngày. MatchStatistics đếm SwarmAgent địch nhận sát thương chí mạng một lần, tách dân khỏi tổng số đơn vị mất để tính quân mất. Các số này được lưu trong Player và snapshot báo cáo.

Khi Expansion HUD đầy đủ đang ẩn, Recall villagers gọi ExpansionCommandService.RecallWorkers. ActionFeedbackPresentation đặt thông báo nghiên cứu phía trên cảnh báo pha trong bốn giây. DuskWarningPresentation dùng vùng mặt của frame Skull đầu tiên và ApproachBadge vẽ vòng, mũi tên xoay theo hướng cổng đã khám phá trong Dusk/Night. Nếu thay sprite sheet cần kiểm tra lại vùng cắt. Thử ở Game View bằng cách gọi dân, nghiên cứu, khám phá cổng, đợi bình minh và nhấn Next. Kiểm thời gian và camera trước và sau Next.

## Menu tạm dừng trong trận

[Ảnh Pause](../../../Screenshots/GameFlow/PauseMenu.png) · [Ảnh Settings](../../../Screenshots/GameFlow/PauseSettings.png)

Trong ProceduralGame, GameFlowCanvas là instance của [PauseMenu.prefab](../../../Assets/Game/Prefabs/UI/PauseMenu.prefab). PauseButton dùng MenuButton với hai thanh vàng từ sprite MenuPanel. Nút 58 × 58 nằm bên trái minimap, cùng lề trên 24 và cách bản đồ 16 đơn vị ở độ phân giải chuẩn 1920 × 1080. GameFlowCanvas và HUD cùng co giãn theo chiều cao. Khi chỉnh kích thước minimap cần kiểm tra lại khoảng cách này.

GameFlowMenu ẩn nút khi tải, tạm dừng, mở Settings, mở cây nghiên cứu chặn thao tác, hiện tổng kết hoặc kết thúc trận. Kiểm tra bằng cách bấm Pause rồi Resume, thử Esc và mở Settings rồi Back. Để chỉnh bố cục, mở PausePanel trong prefab và tắt lại sau khi xem trước.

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

Scene `MainMenu` hiển thị Crown Wake bằng font Ticketing. Tiêu đề dùng material gốc của font. Trong MenuCanvas > MenuBloom, trường Menu Title trỏ đến chữ Crown Wake. Shader MenuTitleEmission lấy nét chữ từ atlas SDF và đưa vào camera HDR chung. Chỉnh Title Emission để đổi cường độ và màu Bloom. Tắt Post processing hoặc mở Settings để kiểm tra quầng sáng biến mất. Bốn nút New Game, Continue, Settings và Quit nằm trong `Menu Buttons`; chỉnh `Vertical Layout Group > Spacing` để đổi khoảng cách (hiện là 30). Nhãn trạng thái nằm sau nút Quit trong cùng nhóm để giữ khoảng cách theo layout. Mặt nút màu kem và vàng, viền pixel nhận Bloom khi chạy. `MainMenuButtonMotion` bắt đầu một nhịp phóng nhẹ và sóng theo ký tự ngay khi rê chuột. Sóng chữ cũng chạy cách quãng theo thời gian unscaled. Nút Back ở Settings có cùng hiệu ứng. Grid `Vinland terrain` ghép RuleTile cỏ, tile nước và bọt nước từ gameplay thành ba Tilemap. `MenuDusk.png` phủ sắc tối lên phong cảnh.

Trong trận, PauseButton và RecallButton (184 × 42, dùng cho cả Recall và Release) tắt đối tượng con `MenuFace/Bloom rim` trong prefab. Hai nút vẫn đổi màu và nghiêng khi rê chuột. MainMenuButtonMotion bỏ qua đăng ký Bloom khi viền bị tắt.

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
