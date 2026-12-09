# Thêm quái vào gameplay DOTS

Quy trình này dùng cho quái được sinh từ wave hoặc qua `SwarmGameBridge.SpawnEnemy`. Prefab giữ chỉ số và tham chiếu asset. ECS xử lý di chuyển, sát thương, đạn và lượt sinh. Renderer lấy sprite qua `SwarmVisualLibrary`.

## Từ sprite sheet đến prefab

1. Xem lần lượt frame đứng, chạy, tấn công và hiệu ứng để xác định kích thước ô, hướng gốc và frame chạm. Nhập PNG thành **Sprite Multiple**, cắt ô đều, đặt Point và giữ thứ tự frame. Spear Sentinel dùng ô 256 px, Shaman dùng ô 192 px và hiệu ứng Shaman dùng ô 128 px. Cả hai nhân vật nhìn sang phải ở sprite gốc.
2. Dùng prefab quái cận chiến hoặc bắn xa phù hợp làm mẫu. Đặt HP, sát thương, tầm đánh, tầm phát hiện và chu kỳ trong `EnemyUnit`; đặt tốc độ đi ở `AIPawn`. Nếu bắn xa, gắn prefab đạn vào `EnemyRangerUnit`.
3. Thêm một mục ở cuối `Assets/Game/DOTS/Resources/DOTS/SwarmVisualLibrary.asset`, điền Idle, Move, Attack và tốc độ frame. Căn pivot và Foot Offset để sprite và tâm collider khớp ở Game View. Gán chỉ số mục đó vào `Dots Visual Id` trên prefab. Với đạn, gán `Dots Projectile Visual Id` của quái. Giữ nguyên ID đã dùng để save và renderer cùng đọc đúng loại.
4. Nếu đòn mới có hitbox hoặc vụ nổ riêng, khai báo thời điểm đòn trong `SwarmComponents.cs` rồi dùng `StateTimer` ở `SwarmJobs.cs` để phát sát thương cùng frame render. Với sát thương vùng, lọc phe và chỉ xử lý mỗi thực thể một lần dù collider nằm trên nhiều ô spatial hash.
5. Đặt ID ổn định cho quái và đạn trong `SaveDefinitionTag`. Đạn có visual riêng cần thêm ánh xạ trong `SaveContentCatalogEditor`. Chạy **RTS → SaveLoad → Rebuild content catalog**, kiểm lại ID, visual và cảnh báo tương thích save.
6. Thêm prefab vào `ProceduralNightPlan` và quy tắc chọn slot. Nếu scene dùng wave ngẫu nhiên, thêm vào `EnemyWaveDefinition`. Khi thêm quái mới vào một night có sẵn, có thể thay một phần slot cũ để giữ nguyên tổng số quái và nhịp spawn.

## Hai quái được thêm

| Quái | ID save | Visual | Đòn |
|---|---|---:|---|
| Spear Sentinel | `enemy_lancer` | 6 | Quơ giáo ở frame 5, 0,4 giây từ lúc ra đòn. Vùng oval lật theo hướng đang nhìn. Mỗi quân ta trong vùng chịu 14 sát thương một lần. |
| Shaman | `shaman` | 7 | Tung cầu phép ở frame 6, 0,5 giây từ lúc cast. Khi chạm quân ta, vùng nổ bán kính 1,6 gây 12 sát thương mỗi mục tiêu. |
| Cầu phép Shaman | `shaman_orb` | 8 | Đạn bay theo mục tiêu. Visual 9 hiển thị vụ nổ trong 0,9 giây. |

Spear Sentinel có 155 HP, tầm bắt đầu quơ 1,4 và chu kỳ 1,9 giây. Shaman có 140 HP, tầm cast 5 và chu kỳ 2,4 giây. Tactical Night Plan đưa Spear Sentinel vào một phần slot cận chiến từ đêm 2 và Shaman vào một phần slot bắn xa từ đêm 3. Hai bộ sprite hiện thiếu sheet chết riêng. Renderer dùng một pose đứng khi mờ dần.

## Kiểm chứng

Trong `CombatTest`, chọn **Rải quái [2]**, chọn **Spear Sentinel** hoặc **Shaman** rồi đặt quái. Bấm **Space** để bật tấn công. Cả hai dùng glow sprite của renderer DOTS theo ánh sáng ngày đêm và fog. Cầu phép và vụ nổ Shaman có glow hồng tím riêng. Để xem dễ hơn, chọn **Đêm** ở phần Ánh sáng và bật **Glow sprite**.

Trong sân thử, đặt hai quân sát cạnh nhau ở phía trước Spear Sentinel và một quân sau lưng. Kiểm máu giữ nguyên trước frame 5 rồi cả hai quân phía trước mất máu ở frame đó. Lặp lại bằng cách đổi bên. Với Shaman, kiểm đạn xuất hiện ở frame 6 và nổ đúng lúc chạm, quân ngoài bán kính giữ nguyên HP. Kiểm slot đêm 2 và đêm 3, kiểm thử EditMode và thử lưu lúc quái đang ra đòn hoặc đạn đang bay.

Để đo chi phí, giữ nguyên seed và số quái, rồi so `RTS.DOTS.Tick` và số batch render trước và sau khi thay slot. Đo riêng tình huống nhiều Shaman nổ cùng lúc. Các nguồn đối chiếu nằm trong `SwarmJobs.cs`, `SwarmGameBridge.cs`, `TacticalNightPlan.cs` và hai thư mục sprite do người dùng cung cấp.
