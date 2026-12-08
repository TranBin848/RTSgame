# Scene thử post-processing

Mở `Assets/Scenes/PostProcessingPreview.unity`, bấm **Play**, rồi thao tác trong **Game View**. Play mở trực tiếp scene này khi nó là scene đang chọn trong Editor.

## Cách thử

1. Chọn **Sáng**, **Trưa**, **Chiều** hoặc **Đêm**, hoặc kéo thanh giờ. Sáng và trưa cùng dùng palette Day của gameplay. Thanh giờ nội suy theo ba pha Day, Dusk, Night, với các mốc xem thử là 06:00, 16:00 và 19:00.
2. Tắt/bật **Post-processing (URP)** để so sánh trên cùng khung hình. **Quầng sáng sprite** điều khiển trực tiếp `SpriteGlow`. Thanh **Bloom URP** chỉnh độ lan toàn ảnh và mặc định là 1,4 lúc 22:00. Kéo về 0 để xem riêng quầng của từng sprite. Khi đổi giờ, thanh trở về giá trị theo palette gameplay.
3. Bấm tên dưới sprite hoặc chọn ở danh sách **Vật thể** để xem gần. Dùng mũi tên cạnh tên nhóm để lọc, thanh thu phóng để đổi độ gần và **Toàn cảnh** để quay lại.
4. Chọn clip ở mục **Animation**. Có thể tạm dừng, tua theo thời gian clip, về đầu hoặc đổi tốc độ. Kéo thanh tua sẽ tạm dừng để giữ cùng một frame khi so sánh hiệu ứng. Các sprite tĩnh được đánh dấu trong UI.

## Dữ liệu và tích hợp

Gallery có 32 mẫu thuộc năm nhóm gồm quân và sinh vật, công trình, tài nguyên, trang trí và đạn. Lancer và Monk ở cuối hàng **Quân và sinh vật**, dùng sprite và Animator Controller từ prefab tương ứng. `MonkHeal` hiển thị động tác cùng hiệu ứng, còn `MonkHealEffect` cho phép xem hiệu ứng riêng. Nhóm **Đạn** có **Monk Bolt** và **Monk Impact** để xem từng [hiệu ứng phép tím](../DOTSGameplay/MonkSpell.md). Mẫu cây lấy từ `Tree.prefab` dùng trong gameplay. Các mẫu khác lấy từ prefab trong `Assets/Game/Prefabs`, kèm ba mẫu trang trí từ texture mà `ProceduralMapPresentation` dùng và dải tile cỏ/nước. Scene giữ hierarchy của phần nhìn, tham chiếu sprite, material và Animator Controller gốc. Khi đổi cấu trúc prefab hoặc component hiển thị, cập nhật bản sao tương ứng trong gallery. Clip và material vẫn đọc từ asset dùng chung.

`PostProcessingPreview` điều khiển camera URP 2D, sao chép hai override `ColorAdjustments` và `Vignette` từ Volume profile gameplay, rồi dùng palette `EnvironmentPresentation`. Công thức exposure dùng `log2(Intensity)` như `DayNightCycleManager`. Cả hai dùng cùng thiết lập Bloom cho profile runtime. Animation lấy clip từ controller và dùng `AnimationClip.SampleAnimation` trên hierarchy tương ứng để giữ hoặc chọn một frame mà không phải phát lệnh gameplay.

Lancer có 13 clip để xem riêng, gồm Idle, Run, năm cặp Defence và Attack theo hướng, cùng clip chết dùng chung. Khi đánh trong trận, `LancerUnit` chuyển hướng ngắm thành một trong năm hướng Animator và dùng `flipX` có sẵn cho bên trái. Controller phát Defence trước, rồi bắt đầu Attack sau khoảng 0,5 giây, cùng mốc windup hiện tại của `WarriorUnit`. Sát thương do luồng gameplay xử lý.

Các mẫu dân, lính, cừu, quái và công trình dùng shader `FootDepth` trong gallery. Quầng riêng của các mẫu này lấy màu từng pixel của sprite ở frame hiện tại, dùng bán kính 4 pixel của sprite. Chỉnh **Night → Sprite Brightness Boost** và **Bloom Intensity** trên asset `EnvironmentPresentation` để đổi độ sáng và Bloom mặc định ở ban đêm. [Phạm vi trong gameplay](../GameExperience/E5-DepthOcclusion.md#độ-sáng-đơn-vị-ban-đêm).

Scene là gallery hiển thị trong Editor. Spawn, AI, fog, bóng theo vị trí mặt trời, đèn theo gameplay và VFX sinh theo sự kiện nằm trong scene trận. Skull, Gnoll và đạn trong gallery dùng sprite từ prefab và clip gốc. Chi phí renderer instancing của các đối tượng này cần đo trong trận.

## Kiểm tra và đo

Ở 22:00, tắt Bloom và giữ nguyên camera cùng frame ở 1024 × 576. Bật riêng quầng của 12 mẫu dân, lính, cừu, quái và công trình làm sáng 123 pixel nền theo ngưỡng tổng chênh RGB lớn hơn 5/765. Trong đó có 56 pixel tăng kênh đỏ hơn xanh lam ít nhất 3 mức và 23 pixel tăng theo hướng ngược lại. Sau phép thử, trả Bloom về 1,4.

Trước khi thêm quầng theo từng sprite, phép so ảnh 768 × 432 ở 22:00 đổi riêng Bloom từ 0 lên 0,28. Có 7.412 pixel sáng hơn ở nửa trên ảnh theo ngưỡng tổng chênh RGB lớn hơn 3/765, gồm 386 pixel nền xanh. Kết quả áp dụng cho cấu hình thử đó.

Đã kiểm trong Unity Editor Play Mode với UI Canvas. Bốn mốc giờ, thanh Bloom, công tắc `SpriteGlow`, chuyển clip `WarriorAttack1`, tua frame, tốc độ và nút Toàn cảnh đều chạy. Trong lần kiểm đầu, khi giữ cùng camera và frame ở 22:00, tắt/bật post-processing đổi màu 82.944/82.944 pixel trên ảnh 384 × 216 theo ngưỡng tổng chênh RGB lớn hơn 12/765. Phép thử xác nhận grading tác động lên ảnh, còn độ đẹp và khả năng đọc sprite cần xem trực tiếp trong Game View.

Để so hình, tạm dừng animation và giữ camera, giờ cùng một frame trước khi đổi riêng từng công tắc. Có thể mở Frame Debugger để xem pass URP. Khi đo CPU/GPU, dùng cùng kích thước Game View và cùng số vật thể, sau đó kiểm lại trong scene trận với workload tương đương. Scene thử chưa có số đo hiệu năng hay đánh giá Player build.

Đối chiếu mã nguồn tại [PostProcessingPreview.cs](../../../Assets/Game/Lighting/Preview/PostProcessingPreview.cs), [DayNightCycleManager.cs](../../../Assets/Game/Scripts/Managers/DayNightCycleManager.cs) và [tài liệu SpriteGlow](../GameExperience/WorldSpriteGlow.md).
