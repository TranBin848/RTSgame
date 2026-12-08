# Đạn phép tím của Monk

## Cách chơi và cấu hình

Nghiên cứu `military_archery`, xây Archery Range và huấn luyện Monk bằng nút `G`. Monk tự tìm quái trong tầm hoặc nhận lệnh đánh mục tiêu. Monk phát `MonkCast` rồi phóng đạn. Prefab đặt tầm đánh 4,5, tốc độ đạn 12, windup 0,5 giây, chu kỳ 1,8 giây và sát thương 12. Vụ nổ là hiệu ứng tại điểm trúng, sát thương áp dụng lên mục tiêu va chạm.

## Dữ liệu hình ảnh

Các sheet tím `MonkBoltPurple` và `MonkImpactPurple` lưu cùng hai PNG nguồn trong `Assets/Game/Images/VFXFilter`. Bản tím giữ alpha và kích thước frame gốc, đổi màu theo độ sáng kết hợp kênh sáng nhất qua bốn mốc `#241138`, `#7134C9`, `#BF81FF`, `#FAEDFF`. Đạn gồm 6 frame 72 × 32, phát 16 fps, pivot lệch về đầu viên đạn. Vụ nổ gồm 18 frame 64 × 64, phát 20 fps. Cả hai dùng Point và 64 PPU. Có thể xem từng clip ở nhóm **Đạn** trong `PostProcessingPreview` và xem `MonkCast` ở mục Monk.

## Tích hợp DOTS

`GameplayActorJob` quyết định mục tiêu và thời điểm phóng, rồi tạo `ProjectileRequest`. `SwarmProjectileJob` dùng swept collider để chọn điểm va chạm sớm nhất và gửi đúng một `DamageEvent`. Khi viên đạn Monk trúng quái faction 1, job gửi thêm vị trí tiếp xúc cho hiệu ứng. Đạn hết hạn, mất mục tiêu hoặc chạm vật cản không tạo vụ nổ. Vụ nổ không áp dụng thêm sát thương.

`SwarmSimulationSystem` giữ tối đa 128 hiệu ứng đang phát trong khoảng 0,9 giây. Đạn và vụ nổ đi qua `SwarmInstancedRenderer` nên cùng chịu fog. Vụ nổ là dữ liệu hiển thị tạm thời, được dọn khi reset hoặc nhập snapshot. Đạn đang bay lưu bằng định danh `monk_bolt` trong save catalog. `MonkBolt` dùng lại đường projectile MonoBehaviour đến mục tiêu ở scene legacy.

## Kiểm tra và giới hạn

Unity EditMode đạt 91/91 test, gồm va chạm swept, đúng một lần sát thương/vụ nổ, hết thời lượng và vật cản chặn cả sát thương lẫn vụ nổ trên quái. Kiểm trong `ProceduralGame` thấy `MonkCast` và đạn bay khi quái còn 100 máu; quái còn 88 máu sau một vụ nổ tại điểm tiếp xúc, quái cạnh bên giữ 100 máu, hiệu ứng tự hết. Đã kiểm ánh xạ lưu đạn đang bay trong catalog. Để đo, dùng `RTS.DOTS.Tick` và số batch của `SwarmInstancedRenderer`, giữ seed, camera và số Monk cố định khi so sánh. Chưa thử tải nhiều Monk, vòng lưu/tải, bản Player hoặc combat legacy.

Nguồn đối chiếu trong dự án gồm `Monk.prefab`, `SwarmVisualLibrary`, `GameplayActorJobs.cs`, `SwarmJobs.cs`, `SwarmSimulationSystem.cs`, `MonkBolt.cs` và hai sheet nguồn do người dùng cung cấp.
