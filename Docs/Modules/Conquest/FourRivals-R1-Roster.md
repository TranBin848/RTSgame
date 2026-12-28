# Four Rivals R1 — đội hình Rừng và Mỏ

Đợt đầu R1 dùng Skull và Gnoll thử vòng đời. Đợt đội hình bổ sung ba prefab variant từ `Skull.prefab`, dùng bộ sprite riêng của từng loài. `FourRivalsPreview.prefab` đặt Bear làm thủ lĩnh Wildfang, Troll làm thủ lĩnh Ironmaw, và ghép Thief với Gnoll trong đội hình Ironmaw. Wildfang vẫn dùng Skull làm quân thường cho tới mốc bổ sung đội hình đầy đủ.

| Prefab | VisualId | Máu | Sát thương | Tốc độ | Sát thương tính từ lúc bắt đầu đòn |
|---|---:|---:|---:|---:|---:|
| Bear | 11 | 380 | 24 | 2,25 | 0,70 s |
| Troll | 12 | 520 | 34 | 1,60 | 0,95 s |
| Thief | 13 | 75 | 9 | 2,85 | 0,30 s |

Các chỉ số là tham số thử nghiệm. Thief hiện đánh cận chiến. Bear và Troll dùng bộ đòn cận chiến chung của DOTS. Kỹ năng riêng của thủ lĩnh nằm trong R3.

## Tích hợp prefab, hình ảnh và lưu trận

- `Assets/Game/Prefabs/Units` chứa các variant chỉnh được trong Inspector. Mỗi variant tham chiếu avatar, sprite mặc định, Animator Override Controller và các clip cắt từ sheet của loài tương ứng.
- `SwarmVisualLibrary.asset` nối VisualId với Idle, Move, Attack và Dead ở 10 FPS. Troll ghép Windup → Attack → Recovery. Bear và Thief dùng một khung Idle ở trạng thái chết, sau đó renderer làm mờ theo vòng đời hiện có. Kích thước khung Bear, Troll, Thief lần lượt là 256, 384, 192 px ở 64 PPU.
- `EnemyWaveManager.Outposts` sinh thủ lĩnh trước, trong hạn mức quân đầu trận. Tuyển quân và nạp lại đi theo roster thường hoặc dữ liệu checkpoint. Mỗi thủ lĩnh chỉ có một lần sinh, nên mất thủ lĩnh sẽ không được bù ở các lượt tuyển tiếp theo.
- `ProceduralSaveCatalog` ánh xạ ID `bear`, `troll`, `thief` đến ba prefab và visual tương ứng. Checkpoint giữ schema 5. Khi đối chiếu fingerprint của bản trước R1, catalog dựng manifest cũ bằng cách bỏ đúng ba định nghĩa bổ sung. Manifest của bản hiện tại vẫn bao gồm đầy đủ ba định nghĩa.
- [Công cụ authoring](../../../Tools/AuthorFourRivalsRoster.cs) ghi sprite import, clip, controller, prefab và catalog qua Unity Editor. Khi cân bằng đội hình, sửa trực tiếp prefab và asset trong Inspector.

## Kiểm thử và giới hạn

1. Bật chế độ thử theo [hướng dẫn R1](FourRivals-R1-Preview.md). Kiểm tra vùng Rừng có đúng một Bear và vùng Mỏ có đúng một Troll. Kiểm Thief và Gnoll xuất hiện trong quân Mỏ.
2. Qua Dusk và Night, chụp checkpoint và nạp lại. Đối chiếu ID, lệnh, quân số và HP Town Hall. Hạ Bear, sang Day và chờ một nhịp tuyển để đối chứng số Bear vẫn bằng 0.
3. Chạy `AdditiveEnemyDefinitionsKeepPublishedConquestSavesReadable` trong SaveLoad EditMode. Phép thử xác nhận catalog mở checkpoint hợp lệ của bản trước, nhận diện định nghĩa mới và từ chối fingerprint ngoài danh sách.
4. Để đo CPU, dùng cùng seed, thời điểm đêm và quân số theo [R0](FourRivals-R0.md). Chưa có số đo hiệu năng hoặc cân bằng cho đội hình mới.

Unity MCP đã kiểm tra tham chiếu prefab, khung hình, đội hình thử và catalog trong Edit Mode. Kiểm thử EditMode tương thích catalog đạt 1/1. MCP mất kết nối khi yêu cầu vào Play Mode, nên còn mở các phép thử xuất quân, mất thủ lĩnh và lưu/tải đội hình mới. Bảng tuyên chiến, đình chiến và cống nạp thuộc đợt sự kiện R1.

## Sửa sprite mặc định trong Prefab Mode

Ba variant đã lưu nhầm sprite mặc định của Skull trong `SpriteRenderer`, dù controller và thư viện DOTS đã trỏ đến animation riêng. Đã lưu lại override `m_Sprite` của mỗi variant từ khung Idle đầu tiên trong thư viện. Công cụ authoring giờ cũng đối chiếu sprite trên prefab đã lưu với khung Idle trong thư viện. Unity đã đọc lại đúng `Bear_Idle_00`, `Troll_Idle_00` và `Thief_Idle_00` từ ba asset. Mở lại Troll trong Prefab Mode trả về `Troll_Idle_00`.
