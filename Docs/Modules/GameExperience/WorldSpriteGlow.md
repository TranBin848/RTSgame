# Glow cho sprite trong thế giới game

**30/11 — chế độ material:** cây/vàng dùng `Emission Material` làm nguồn màu, intensity, threshold và radius. Inspector ẩn các trường fallback khi có material để tránh chỉnh nhầm. `SpriteGlow` cập nhật cả Edit Mode. Shader `SpriteEmission` tăng màu HDR trên thân sprite; quad mở rộng tạo phần lan bên ngoài. Radius trên material tính bằng sprite pixel, đổi sang local world bằng `radius / pixelsPerUnit`. Thông số và renderer của menu/gameplay dùng chung prefab. [Cách dùng và kiểm chứng](ResourceDecorationPrefabs.md). Cách chỉnh trực tiếp trên component bên dưới chỉ áp dụng khi không gán Emission Material.

`SpriteGlow` tạo vùng sáng tỏa quanh vật thể 2D. Chọn **Sprite Color** để lấy màu từng pixel từ ảnh và tint của SpriteRenderer, hoặc **Custom Color** để đặt màu HDR trong Inspector. **Intensity** chỉnh độ mạnh. **Radius** chỉnh độ lan theo đơn vị local của sprite.

## Cách gắn

1. Chọn GameObject chứa **SpriteRenderer**, kể cả nếu renderer nằm ở child của prefab.
2. Dùng **Add Component → Sprite Glow**. Chọn chế độ màu và chỉnh Radius, Intensity.
3. Bấm Play để xem. Có thể chỉnh live trên instance. Muốn lưu cho các vật thể sinh về sau, chỉnh prefab tương ứng ngoài Play Mode.

## Dữ liệu và cách vẽ

Component đọc sprite, flip, tint và thông tin sắp lớp của SpriteRenderer. Nó tạo một quad mở rộng theo bán kính, dùng một material runtime chung và property block riêng cho mỗi vật thể. Shader dùng 17 mẫu alpha và màu ở hai khoảng cách để làm mềm vùng sáng rồi cộng màu lên hình đã vẽ. Quad cập nhật khi frame sprite, flip hoặc bán kính đổi. Renderer gốc giữ material của nó. Khi tắt component, quad được dọn. Material chung được giải phóng khi vật thể cuối cùng ngừng dùng.

Trong ProceduralGame, `WorldDepthPresentation` cấp độ sâu tại chân sprite và fog mask cho renderer đã đăng ký. Glow chỉ bật khi ô tại chân sprite đang thấy, sau đó shader cắt phần nằm ngoài vùng thấy theo từng pixel. Đây là hiệu ứng hình ảnh, không mở fog, thay collider hay dữ liệu ECS. Người dùng chủ động gắn lên prefab hoặc instance cần làm nổi bật.

## Chi phí và giới hạn

Đã kiểm trong Unity Editor Play Mode bằng phép đọc pixel từ camera URP 128×128. Điểm ngoài silhouette phát đỏ khi lấy màu sprite, phát cyan khi đổi sang màu tùy chỉnh và về đen khi fog mask che. Tắt SpriteRenderer cũng tắt glow. Phép thử dùng sprite và fog texture kiểm thử. Chưa kiểm trận hoàn chỉnh hoặc Player.

Mỗi vật thể dùng thêm một quad và 17 mẫu texture cho mỗi pixel được vẽ, cộng mẫu fog trong ProceduralGame. Có thể dùng Frame Debugger xem draw call và GPU Profiler đo khi tăng số vật thể hoặc Radius. Chưa có benchmark frame time.

Hỗ trợ SpriteRenderer ở Draw Mode **Simple**, texture riêng hoặc atlas chữ nhật không xoay. Sprite atlas tight hoặc xoay, mesh 3D, Tilemap và quân vẽ bằng native instancing cần tích hợp riêng. Glow làm sáng hình bằng phép cộng màu trên GPU. Nếu cần chiếu sáng thật lên đất hoặc vật thể lân cận, dùng Light2D của URP.

Nguồn đối chiếu trong repo gồm `WorldSpriteGlow.shader`, `SpriteGlow.cs`, `WorldDepthPresentation.cs` và shader `NightGlow` hiện có.
