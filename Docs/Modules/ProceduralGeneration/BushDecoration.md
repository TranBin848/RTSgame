# Trang trí bụi cỏ bằng prefab sau sinh map

**Cập nhật sân Town Hall**. Tối đa bốn bụi trong ngân sách chung dùng vị trí riêng bên trong vòng đá. Ngoại lệ cho ô Start và hành lang được mô tả ở [Sân Town Hall](TownHallPaving.md). Các quy tắc rải ngẫu nhiên bên dưới áp dụng cho phần còn lại.

**Dọn chi tiết cũ30/11:** theo yêu cầu người dùng, đã bỏ bước tạo các motif E4 trên đất (hoa, cỏ vẽ thủ công, dry earth/pebbles và bướm đi kèm). Giữ bụi prefab Bush1–Bush4, decor landmark và12gợn nước. Sau thay đổi đã kiểm seed1 Gameplay Ready:0chi tiết E4 trên đất,160bush prefab,12water ripples. Màu Tilemap và gameplay giữ nguyên. Khi bỏ motif cũ, các ô trước đó bị chúng chiếm được giải phóng, nên vị trí/variant bụi có thể đổi so với log3seed trước đó; các kết quả phân bố bên dưới là baseline trước bước dọn. Chưa kiểm Player cho thay đổi dọn hình ảnh này.

## Mục tiêu và phạm vi

Rải bốn prefab Bush1–Bush4 có animation vào map ProceduralGame sau khi cây, vàng, cừu và công trình đã được dựng/bind. Toàn bộ vùng sprite phải nằm trên cỏ, tránh nước, tài nguyên, công trình và ô được bảo vệ. Chỉ thêm presentation: không thêm collider/Unit/resource, không đổi MapData, navigation hoặc dữ liệu ECS.

## Dữ liệu và cấu hình

Component `ProceduralMapPresentation` trên `ProceduralMapAuthoring` có nhóm **Animated bush decoration**: Bush Prefabs gán bốn asset trong `Assets/Game/Prefabs/Decorations`, Bush Count mặc định160, miền0–512. Giá trị là mục tiêu tối đa: nếu không đủ vị trí hợp lệ thì sinh ít hơn, không ép đặt lên nước. Count0 tắt phần trang trí mới. Các chi tiết E4 và decor landmark cũ giữ riêng budget.

Prefab có SpriteRenderer/Animator, dùng frame và controller sẵn có. Scale ngẫu nhiên1,4–1,9 và pha animation lệch nhau. Bốn prefab hiện có sprite128×128, PPU100, pivot giữa; vùng kiểm là toàn bộ frame và margin0,15 world, bao cả khoảng trong suốt. Nếu đổi kích thước/pivot frame animation sau này cần cập nhật kiểm vùng cho khớp prefab.

## Luồng, thuật toán và tích hợp

1. `GameSceneCompositionRoot.Start` gọi `InitializeBushDecor(m_Game)` sau BindScene và BeginGameplay; khi tải save, gọi sau RestoreSnapshot để biết các công trình đã khôi phục. Dependency GameManager được root truyền vào, không tìm global trong runtime consumer.
2. Dùng DeterministicRandom với map seed XOR PresentationSeed, phase0x42555348. Không gọi UnityEngine.Random hoặc dùng luồng random của gameplay. Thử tối đa4096 tâm cụm, mỗi cụm3–6 ứng viên trong bán kính3cell.
3. Với mỗi ứng viên, chọn một prefab/scale, tính rect toàn frame. Từng cell rect phải là grass trong MapData và có tile cỏ thật; CanDecorate đồng thời loại Reserved/Routes và khoảng cách dưới3cell tới resource spawn. Loại cell đã có detail khác hoặc footprint bụi đã nhận. Rect phải tránh bounds SpriteRenderer của mọi công trình người chơi cộng margin0,3world.
4. Instantiate chính prefab, sortingOrder12, thấp hơn quân/cây/vàng/công trình25. Thêm renderer vào registry Decorations hiện có để teardown cùng owner. Hàm init lặp cùng owner không nhân bụi; owner khác bị từ chối. Scene generator Editor tự gán bốn prefab để Create/Refresh scene không bỏ mất refs.
5. Fog kiểm toàn footprint: chưa khám phá bất kỳ cell nào thì ẩn; vùng explored ngoài vision có alpha0,5. Không lộ decor ngoài phần đã biết. Dùng callback fog hiện có và kiểm lại tối đa mỗi0,25giây unscaled để bụi tự ẩn khi người chơi xây thêm hoặc đất không còn hợp lệ. Khi công trình được dọn, bụi có thể hiện lại nếu nền/fog vẫn hợp lệ. Animator vẫn dùng thời gian game, nên pause dừng animation.

Decor không chiếm ô xây dựng; kiểm vùng công trình là presentation, không sửa placement/command. Bụi không cản đường dân/cừu. Không lưu Entity hoặc ID riêng cho decor; tái dựng từ seed và trạng thái công trình khi load. Vì công trình hiện hữu tham gia lọc vị trí, phân bố bụi sau load có thể khác trận mới cùng seed đã xây thêm; chưa có yêu cầu lưu chính xác từng bụi.

## Cách chạy và kiểm thử

New Game với seed0/1/1543. Chọn ProceduralMapAuthoring để chỉnh Bush Count ngoài Play. Quan sát bờ hồ, cạnh nhà và các cụm cây; bụi phải nằm hoàn toàn trên đất. Xây thêm ở chỗ có bụi: sau tối đa0,25giây bụi giao vùng công trình phải ẩn. Fog không được tự mở vì bụi.

[Harness Unity MCP](../../../Tools/ValidateMapBushes.cs), class ValidateMapBushes.Run: chạy ở Play khi composition Ready. Harness kiểm footprint, type component, baseline Core, repeat init/nav, giả lập bounds công trình chồng lên bụi và đổi tạm một cell thành water rồi phục hồi trong cùng call; đây là kiểm ẩn bằng presentation, không phải đã chơi hết chuỗi xây nhà bằng input. Fog debug state được trả lại sau kiểm. Chạy lại cùng seed so signature vị trí/loại/scale lưu trong Editor SessionState. Không chỉnh seed asset.

## Kết quả ngày30/11/2026

- Seed1:160 bụi; Bush1=39, Bush2=39, Bush3=52, Bush4=30.
- Seed0:160 bụi; Bush1=38, Bush2=40, Bush3=45, Bush4=37.
- Seed1543:160 bụi; Bush1=41, Bush2=37, Bush3=40, Bush4=42.
- Cả3seed: toàn footprint grass/tile thật, không nước/Reserved/Routes/resource clearance/building; Animator có, collider/Unit/resource không có; Core terrain/reserved/resources khớp generate baseline. Repeat init không nhân object hoặc đổi NavigationVersion. Công trình chồng vùng làm bụi ẩn, bỏ overlap hiện lại; cell water làm bụi ẩn.
- Seed1 sinh lại: signature vị trí/loại/scale MATCH. Cả4variant đổi frame trong gameplay.

[Log assertion](Evidence/BushDecoration/validation.txt). [Ảnh Unity MCP seed1](../../../Screenshots/GeneratedMap-BushDecor-Seed1.png): tắt fog tạm và đổi camera chỉ để xem bố cục; không lưu debug state vào scene, các map kiểm sau đó tải lại fog mặc định.

## Hiệu năng, giới hạn và nguồn đối chiếu

Chưa đo CPU/GPU/FPS hoặc chạy Player/full regression SaveLoad. Thêm tối đa160 Animator/renderer theo preset hiện tại; visibility duyệt footprint/công trình mỗi0,25giây và khi fog cập nhật, không raycast/physics mỗi frame. Nếu tăng Count cần đo bằng Profiler, không coi việc qua3seed là chứng nhận hiệu năng. Chỉ xét công trình trong GameManager.GetPlayerStructures hiện có; nếu thêm loại công trình trung lập/địch phải cấp registry tương ứng. Giới hạn cũ của SpriteRenderer/atlas và prefab vẫn áp dụng.

Nguồn trong repository: ProceduralMapPresentation.Bushes.cs, ProceduralMapPresentation.cs/Daytime.cs, GameSceneCompositionRoot.cs, ProceduralMapEditorTools.cs, DeterministicRandom.cs và prefab Bush1–Bush4. Không nhập asset ngoài hoặc đổi render pipeline.
