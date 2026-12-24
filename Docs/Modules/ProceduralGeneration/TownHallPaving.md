# Sân đá Town Hall và đường Four Frontiers

## Mục tiêu

Thay vòng vàng ban đêm bằng họa tiết lát nền cố định quanh nhà chính. Đường liên vùng có bề mặt đất nện và rìa chuyển dần sang cỏ. Các lối đi và sân đá dùng họa tiết pixel được vẽ từ mã của dự án.

## Mặt đất liền giữa đường

Ở phiên bản trước, cỏ xuyên qua giữa hai vệt bánh xe. Sỏi tương phản cao, hạt sáng và năm mức alpha khiến đường trông rời rạc. `ProceduralMapPresentation.Paving.cs` hiện dùng khoảng cách tới trục gần nhất để giới hạn cỏ ở hai mép. Trong `PaintTrails`, hai lớp Perlin theo seed điều chỉnh màu đất và nửa bề rộng từ 0,39 đến 0,72 ô. Lớp nhiễu mịn thứ ba chỉ thay đổi màu. SmoothStep chuyển alpha từ 205 xuống 0 trên dải rộng 0,30 ô. Trong phạm vi 0,25 ô tính từ trục, đất luôn giữ alpha 205 trên nền hợp lệ. Vẫn dùng FilterMode.Point ở 16 pixel mỗi ô. Giữ nguyên đường đi, vòng đá và schema save.

Đối chứng trong ProceduralGame bằng AsyncGPUReadback. Trên mỗi nhánh, lấy mẫu mỗi pixel từ 2 đến 40 ô cách tâm nhà. Với mỗi mặt cắt ngang rộng ±5 ô quanh trục gốc, đánh dấu đất khi alpha ≥ 128. Đếm riêng mặt cắt trống và mặt cắt có khoảng hở giữa pixel đất đầu và cuối. Phép đếm cũ chỉ phát hiện mặt cắt trống và chỉ đo trong sân.

Ở seed 1, số mặt cắt có khe giảm từ 1.202/2.436 xuống 0/2.436. Trên bản cuối, cả 7.308 mặt cắt ở seed 0, 1 và 1543 đều có một dải đất liên tục, rộng 11–22 pixel. [Ảnh seed 1 ban ngày, tạm tắt fog](Evidence/PackedEarthDay1.png).

Phép đo giới hạn ở bốn nhánh gần nhà, chưa bao gồm các góc xa và gateway. Chưa đo hiệu năng. Có thể so sánh CPU của PaintTrails trong Unity Profiler khi tải cùng seed.

## Đường đất nện và vệt xe ở bản trước

Trong `ProceduralMapPresentation.Paving.cs`, `PaintTrails` thay viền liền màu và mảng vàng phẳng bằng đường đất nâu ấm. Mỗi pixel lưu khoảng cách tới nhánh gần nhất trong phạm vi một ô. Hai lớp Perlin theo seed tạo các mảng đất rộng và mép cỏ lấn vào, với năm mức alpha và sỏi nhỏ. Hai vệt bánh xe cách tim đường khoảng 0,24 ô. Dải cỏ ở giữa xuất hiện ngắt quãng từ khoảng 1,6 đến 4 ô trở ra. Trục đường vẫn đi qua tâm nhà và bắt đầu uốn sau 2 ô. Tâm phần đất nhìn thấy có thể lệch nhẹ do mép cỏ hai bên khác nhau.

Chỉ thay phần vẽ khi tạo map. Giữ mask tuyến ngoài vùng xuất phát, đường đi của dân, vòng đá và schema save. Giữ tương thích với catalog của bản trước. Để đo chi phí, dùng Unity Profiler so sánh thời gian PaintTrails và bộ nhớ texture khi vào cùng seed. Chưa đo hiệu năng bản mới.

Kiểm tra trong Unity Editor bằng AsyncGPUReadback ở 16 pixel mỗi ô. Trên mỗi nhánh, lấy 49 mặt cắt từ 2 đến 5 ô tính từ nhà, đếm pixel có alpha từ 96 trong khoảng ±32 pixel quanh trục. Số pixel mỗi mặt cắt là 9–25 ở seed 0, 9–24 ở seed 1 và 13–25 ở seed 1543. Cả 588 mặt cắt đều có đất. Phép đo giới hạn quanh sân, không kiểm tra toàn tuyến. Xem [ngày seed 1, tạm tắt fog](Evidence/CountryTrailsDay1.png) và [đêm seed 1543, bật fog](Evidence/CountryTrailsNight1543.png).

## Căn sân theo hình nhà và vùng sáng đầu trận ở bản trước

Trước đây, tâm đường lấy theo ô Start, tâm vòng đá lấy theo collider và hai nhánh dọc có thể lệch tới hai ô do `StrategicLayout.Route` đi theo X trước. Hiện tại `GameSceneCompositionRoot` chờ đăng ký nhà xong, chuyển tâm `SpriteRenderer.bounds` sang `ProceduralMapPresentation.Paving.cs` để vẽ cả đường và đá. Thiếu nhà thì đường dùng Start, bỏ vòng đá.

- Bốn đường thẳng tại sân, nửa rộng 0,59 ô. Từ 3,5 tới 8 ô, SmoothStep nối lại độ lệch của tuyến. Nhánh dọc nội suy X về trục của vùng đích. Trong vùng trống đầu trận cho phép đường đi trên cỏ ngoài mask Routes, bên ngoài phải khớp mask. Đường dùng mảng đất vàng với viền cỏ và hạt sáng thưa thay cho nhiễu từng pixel.
- `FogOfWarManager.StructureVisionMidpoint` lấy giữa dải chuyển sáng của công trình, hiện là 5 − 1,5/2 = 4,25 ô. Một vòng đá có mặt sáng, cạnh xanh xám và đá nhỏ xen kẽ thay cho hai vòng trước. `UpdatePavingLight` tăng sáng và làm ấm màu đá theo `StructureNightLighting.EvaluateStrength` lúc chạng vạng, giảm trong 8% cuối đêm. Đá vẫn chịu màu môi trường và bị fog che. Vùng nhìn theo ô và tầm nhìn của dân khiến biên sáng thực tế có thể khác vòng đá. Giữ nguyên bán kính wave 8 và tầm bắn cơ bản 1,8 đo từ tâm chiến đấu tới mép địch trong `GameplayActorJobs.cs`.
- `ProceduralMapPresentation.Bushes.cs` dành tối đa bốn trong số 160 bụi cho bốn góc sân. Seed riêng, tỉ lệ 1,02–1,19. Các vị trí này được phép nằm trên ô dự trữ và hành lang rộng, vẫn kiểm tra cỏ, khoảng cách tài nguyên, chi tiết khác, biên sân và công trình. Dùng lại cơ chế ẩn theo fog và khi xây chồng.
- Trước đây nhà chỉ đổi màu và hiện số sát thương khi bị đánh. `Unit.OnDamageReceived` nhận chênh lệch HP trên snapshot DOTS hoặc sát thương dương trong luồng cũ. `TownHall` cộng hai chu kỳ nghiêng giảm dần trong 0,24 giây, hệ số 2,6 độ, vào `_ProductionTilt` của FootDepth. Đòn mới khởi động lại hiệu ứng kể cả khi tắt số sát thương. Không dịch Transform hoặc collider. Khi tắt nhà, đặt lại nghiêng và tỉ lệ. Không đổi schema lưu trận, giữ nhận dạng catalog trước trong `SaveContentCatalog`.

### Cách đối chứng

Chạy ProceduralGame seed 0, 1, 1543 với fog. Đọc texture đường bằng AsyncGPUReadback, lấy trung bình tâm các pixel có alpha khác 0 trên mỗi mặt cắt cách nhà 2,5 ô và so với trục sprite. Đổi Day sang Night và kiểm tra màu renderer, giao lộ dưới cửa và bụi. Gửi `Simulation.QueueDamage(hall.DotsEntity, 7)`, lấy mẫu `_ProductionTilt` và Transform qua nhiều frame cho tới khi hết rung. Trên seed 1 trong Editor, HP từ 1200 xuống 1193, độ nghiêng lớn nhất quan sát được 2,27°, kết thúc 0°, độ dịch chuyển 0. Chưa đo hiệu năng Player. Có thể dùng Profiler kiểm tra tải texture lúc vào trận và LateUpdate khi đổi pha.

### Kết quả đo trong Unity Editor

| Seed | Pha | Bụi hiển thị trong sân | Sai lệch hai nhánh ngang (pixel texture) | Sai lệch hai nhánh dọc (pixel texture) |
|---|---|---:|---:|---:|
| 0 | [Ngày](Evidence/CourtyardDay0.png) | 3 | 0,30 | 0,26 |
| 1 | [Đêm](Evidence/CourtyardNight1.png) | 4 | 0,30 | 0,26 |
| 1543 | Ngày | 3 | 0,30 | 0,26 |

Các số được làm tròn đến hai chữ số thập phân ở mật độ 16 pixel mỗi ô. Lần thử sát thương thứ hai trên seed 1543 đo được góc tối đa 2,28°, cuối hiệu ứng 0° và vị trí đứng yên. Cả ba lần vào scene đều bật fog. Chưa chạy lại một trận từ đầu đến chiến thắng trong đợt kiểm tra này.

## Phiên bản trước và kết quả kiểm tra cũ

Trong bản trước, `EnemyWaveManager` vẽ vòng theo bán kính điều phối wave, mặc định 8 đơn vị. `ProceduralMapPresentation.PaintGround` phủ màu nâu theo từng ô tuyến. Bản mới ẩn `LineRenderer` ở bản đồ có `StrategicLayout`, vẫn tính bán kính cho wave. Scene legacy dùng hiển thị cũ.

`ProceduralMapPresentation.Paving` vẽ đường từ `Connections` và `Gateways` với mật độ 16 pixel mỗi ô. Hai đoạn thẳng được nối bằng một đoạn Bézier bậc hai tại góc. Bề rộng nửa đường khoảng 0,55–1 ô, mép lệch nhẹ theo nhiễu, hạt sỏi và màu đất thay đổi theo seed. Mặt nạ `Routes` và terrain cỏ giới hạn vùng có thể vẽ. Nền vẫn dùng tint sinh cảnh.

Sau khi đăng ký thực thể, `GameSceneCompositionRoot` đọc tâm và `Range` của Town Hall trong ECS. `PaintTownHallPaving` rải viên đá tối màu, có đứt quãng và độ lệch, quanh sân 8 đơn vị. Các cụm nhỏ hơn gần nhà dùng tầm bắn thực từ ECS. Tầm hiển thị chỉ là chỉ dấu, phép đánh thật đo tới bề mặt mục tiêu và còn phụ thuộc phát hiện địch. Hai lớp SpriteRenderer dùng material nền của map và nằm dưới fog. Không có collider và không tham gia nav grid. MapData, địa hình, tuyến dự trữ và schema bản lưu giữ nguyên. Texture và sprite được thu hồi khi rời trận.

## Kiểm tra

Mở ProceduralGame trên seed 1, quan sát Town Hall trong Day và Night. Phóng ra để kiểm tra các nhánh, phóng gần để xem biên rải đá và mép đất. Bật fog để so sánh phần đã khám phá và phần tối. Khi kiểm hiệu năng, đo riêng thời gian sinh texture ở lúc tải và draw calls của hai overlay. Bản đồ 128 × 128 tạo texture đường 2048 × 2048 RGBA32, xấp xỉ 16 MiB trên GPU. Chưa đo thời gian tải trong Player.

Unity MCP đã mở ProceduralGame ở seed 0, 1 và 1543. Cả ba có bốn tuyến kết nối, hai lớp lát nền và vòng vàng tắt. SortingGroup của hai lớp nằm trên cỏ và dưới fog. Ảnh ngày tắt fog tạm thời để quan sát bốn nhánh gần nhà. Ảnh đêm giữ fog.

Unity MCP chạy 279/279 ca Edit Mode đạt. Kết quả này và các lượt vào scene kiểm tra thay đổi ở đây. Các lượt Conquest từ đầu tới Victory chưa chạy lại sau thay đổi.

[Ban ngày, seed 0](Evidence/TownHallStonePavingDay0.png) · [Ban đêm, seed 1](Evidence/TownHallStonePavingNight1.png)

[Tổ chức bản đồ Four Frontiers](Architecture.md) · [Kiến trúc Conquest](../Conquest/Architecture.md)
