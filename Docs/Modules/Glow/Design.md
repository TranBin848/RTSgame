# Glow cho HUD và sprite thế giới

Mục tiêu là nhìn ra tín hiệu đợt quái trên HUD và nhận ra mỏ vàng giữa nền cỏ, trong khi nét pixel và số đếm vẫn rõ. Glow thuộc presentation. Có thể áp dụng cùng nhịp cho nhiều prefab bằng một asset.

## Thiết kế và dữ liệu

| Tín hiệu | Cấu hình đã gắn | Vai trò thị giác |
|---|---|---|
| Biểu tượng đợt quái trong WaveProgressPanel | Wave Threat và Threat Pulse, chu kỳ 1,2 giây, alpha quầng từ khoảng 0,17 đến 0,48 trước CanvasGroup | Thu hút mắt vào biểu tượng trong lúc bảng đang hiện. Số đếm giữ kiểu riêng. |
| GoldStone1–6 | Gold Emission màu hổ phách, radius 2 pixel sprite và Gold Shimmer, chu kỳ 3,2 giây, cường độ quầng bằng 55–100% mức material | Tạo nhịp chậm trên quầng quanh quặng. Màu emission trên thân ổn định. |
| Nút hành động | Đề xuất dùng preset tĩnh khi nghỉ, Focus Preset sáng hơn khi hover hoặc được chọn bằng bàn phím | Giữ tín hiệu thao tác khác với tín hiệu đợt quái. |

## Cách dùng

1. Trong Project, chọn **Create → RTS → Glow → Rhythm** hoặc nhân bản một asset trong `Assets/Game/Glow`. **Minimum** là tỷ lệ cường độ tại đáy nhịp. **Period** là thời gian một chu kỳ, tính theo giây game. Để Rhythm trống nếu muốn sáng đều.
2. Với HUD Image hoặc Button, gắn **UI Glow Image** trên Image đích. Tạo **Create → UI → Glow Preset**, bật **Use Source Shape** khi muốn quầng lấy hình từ Image, rồi chỉnh Color, Intensity, Image Padding và Rhythm. **Glow Sprite** dùng cho preset có hình quầng được thiết kế riêng. Focus Preset dành cho hover và EventSystem selection. Với chữ, gắn **UI Glow Text** lên TextMeshProUGUI dùng shader SDF hỗ trợ glow/underlay.
3. Với GameObject, gắn **Sprite Glow** cùng SpriteRenderer, chọn Emission Material và Rhythm. Radius trong material tính bằng pixel của sprite. Khi dùng trường fallback trên component, Radius tính bằng đơn vị local. Nhân bản material hoặc preset trước khi muốn tạo biến thể riêng cho một loại đối tượng.
4. Mở ProceduralGame, chạy trận, tìm mỏ trong vùng nhìn thấy và quan sát biểu tượng khi HUD đợt quái hiện. Khi pause bằng timeScale, nhịp dừng. Edit Mode hiển thị mức đỉnh để chỉnh màu và độ lan.

## Luồng vẽ và chi phí

`WaveProgressUI` hiển thị thời gian đến đợt quái kế tiếp dạng `21.86`, hoặc `--.--` khi hết đợt sắp tới. Bộ đếm chỉ dùng `mspace` cho số `1` để ký tự này chiếm cùng độ rộng với các số còn lại trong font MultiTypePixel-RegularSC. HUD đọc wave manager và đồng hồ trong `LateUpdate`. Trong ProceduralGame, shader `WavePhaseTrack` tô nền pha xám và phần đã trôi qua theo cùng một dải vàng, cam, tím. Hai vùng chuyển màu dùng smoothstep quanh mốc tính từ thời lượng pha. Fill sáng dần theo chiều dài thanh khi đồng hồ tiến lên. Đã kiểm Game View 1920×1080 trong Play Mode và đối chiếu vị trí, kích thước countdown và icon quái.

Trong `ProceduralGame`, thanh fill hiển thị `DayNightCycleManager.CycleNormalizedProgress`. Hai vạch chia theo `DayDuration / TotalDuration` và `(DayDuration + DuskDuration) / TotalDuration`. Với cấu hình 60/30/45 giây, vạch nằm ở khoảng 44,4% và 66,7%. Khi sang ngày mới, fill quay lại đầu thanh. Pause và tải checkpoint dùng tiến độ của đồng hồ gameplay. Đồng hồ tròn ẩn khi panel tích hợp hoạt động, còn cảnh báo hoàng hôn vẫn gắn vào Canvas. HUD ở `SampleScene` dùng đường hiển thị legacy.

Chỉnh màu vàng, cam và tím trong `EnvironmentPresentation.asset → HUD Clock Fill`. HUD dùng cùng `TransitionFraction` với palette môi trường, chuyển màu vào cuối Day và Dusk rồi giữ tím suốt Night. `Img_Fill → UI Glow Image → Follow Image Color` cho quầng dùng màu của phần fill. Hai vạch có màu và độ dày chỉnh được trên prefab, trong `Fill Bounds`.

Sprite 9-slice của `Img_Frame` có bán kính 12 px và `Img_Fill` có bán kính 10 px. `Fill Bounds` giữ kích thước toàn thanh. `WaveProgressUI` thay đổi chiều rộng của `Img_Fill` trong vùng này để giữ đầu bo khi thanh chạy.

Hai preset **Wave Ember** và **Wave Track** dùng **Use Source Shape**. `UIGlowImage` phát sinh các lớp quầng từ mesh và UV của Image trước khi vẽ lớp nguồn. Góc 9-slice và alpha của sprite giữ đúng theo chiều rộng hiện tại. Màu quầng nhân với màu texture nguồn, nên các sprite gốc trắng nhận màu preset trực tiếp. Mỗi ảnh dùng tối đa 24 bản sao mesh với opacity giảm dần để làm mềm rìa. Biến động chiều rộng hoặc nhịp glow có thể làm Canvas dựng lại mesh.

GlowRhythm lấy thời gian game và nội suy từ Minimum đến 1 theo cosine. Asset lưu mẫu của frame hiện tại để các đối tượng dùng chung nhịp chỉ tính một lần. World nhân kết quả vào cường độ của MaterialPropertyBlock trên quad. Quầng world dùng material chung và kế thừa kiểm tra fog tại chân cùng fog mask từng pixel. Không cần bật Bloom toàn camera.

SpriteGlow chỉ tạo quad, mesh và property block khi lần đầu có nguồn hợp lệ, đang hiện và có cường độ cùng bán kính dương. Sau đó component giữ mesh để dùng lại đến OnDisable. Mỗi quầng world đang vẽ vẫn cần quad với 17 mẫu sprite mỗi pixel. Radius lớn và nhiều quầng chồng nhau tăng chi phí. Native-instanced enemy, Tilemap, mesh 3D và atlas xoay nằm ngoài phạm vi này.

## Kiểm chứng và đo hiệu năng

Unity Editor xác nhận prefab trong `ProceduralGame` nhận hai vạch chia, fill và glow đúng màu tại sáu mốc ngày, hoàng hôn và đêm, số đếm vẫn lấy thời gian từ wave manager. Fixture kiểm tra khôi phục thời gian từ dữ liệu checkpoint, tiến độ đứng yên khi clock bị fence và fill về 0 khi sang ngày mới. Chưa chạy cả trận hoặc đo frame time cho đồng hồ tích hợp.

Đã kiểm lại luồng MainMenu → trận mới với seed 1 sau khi nối lại hai nhãn Gỗ và Thịt trên HUD tài nguyên. `ProceduralGame` đạt trạng thái Ready, cả ba nhãn hiện 100 và Wave Progress Panel dùng đồng hồ tích hợp.

Unity Editor xác nhận quầng của thanh giữ tọa độ UV của Image nguồn ở 5%, 28% và 100%, đồng thời preset dùng Glow Sprite trên icon vẫn tạo được quầng. Chưa đo GPU hoặc quan sát quầng mới trong cả trận.

`ProceduralGame` dùng cỡ chữ 52 và vùng chữ rộng 224. Unity Editor xác nhận ở cỡ 32 và 52 rằng `22.86` dùng đúng vị trí ký tự mặc định của font, và những ký tự còn lại giữ vị trí khi đổi thành `21.86` hoặc `22.81`. Đã kiểm tra chiều rộng và trạng thái hiển thị của fill tại 0%, 1%, 28%, 56% và 100%.

Kiểm tra Wave Progress Panel trong Unity Editor với `21.86`, `22.86`, `22.81`, `01.02`, `100.00` và `--.--`. Dấu chấm và các chữ số lân cận giữ vị trí khi số `1` xuất hiện. Sáu mẫu thời gian ban ngày, gồm một mẫu lặp khi đồng hồ đứng yên, cho thấy chữ và thanh fill cùng lấy thời gian từ wave manager. Chưa chạy cả trận hoặc đo frame time cho thay đổi này.

Ngày 02/12, Unity Editor đã tải đúng preset của HUD và cả sáu prefab vàng. Trong preview scene, Image quầng dùng đúng sprite, alpha 0,48 và raycast tắt. GoldStone1 tạo quad với intensity 0,53 ở Edit Mode và tắt renderer khi depth context báo bị fog che. SpriteRenderer trống không tạo child glow. Đây là kiểm tra cấu hình và presentation trong Editor. Chưa đo GPU trong Player hoặc nghiệm thu hình ảnh trong trận.

Để đo, dùng cùng build, seed, camera, độ phân giải và số mỏ nhìn thấy. So sánh ba lượt với radius bằng 0, radius 2 và radius 2 có nhịp. Trong Unity Profiler ghi CPU main thread, GPU frame time và GC Alloc; dùng Frame Debugger đếm lượt vẽ glow. Với HUD, so sánh khi panel hiện với Rhythm trống và với Threat Pulse, kiểm tra thêm Canvas rebuild. Ghi cấu hình máy, thời gian capture và kết quả trước khi chọn ngân sách cho cảnh đông.

Nguồn đối chiếu gồm [đường vẽ sprite và fog](../GameExperience/WorldSpriteGlow.md), [prefab tài nguyên](../GameExperience/ResourceDecorationPrefabs.md), [mã preset nhịp](../../../Assets/Game/Glow/GlowRhythm.cs) và [component UI](../../../Assets/UI-Glow/Scripts/UIGlowImage.cs).
