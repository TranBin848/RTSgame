# Four Rivals R1 — tuyên chiến và cống nạp

Đợt này bổ sung ngoại giao vào kịch bản hai phe thử nghiệm. Trước thay đổi, cả hai đồn tập kết từ đêm đầu. Sau thay đổi, phe trung lập tuần tra tại đồn. Chỉ phe thù địch được phép tập kết và xuất kích. Chế độ Conquest bốn đồn và Survival dùng luật hiện có.

| Phe | Mốc đặt trong prefab | Hành vi |
|---|---|---|
| Wildfang | Ngày 1 | Bear tuyên chiến, đồn được tập kết từ hoàng hôn đầu tiên |
| Ironmaw | Ngày 4 | Troll đòi 50 vàng. Trả trước hoàng hôn để đình chiến tới bình minh ngày 5. Từ chối hoặc bỏ qua đến hoàng hôn thì bắt đầu chiến tranh |

Người chơi có thể ra lệnh đánh đồn trung lập và thấy cảnh báo trước khi lệnh được gửi. Đòn gây sát thương hợp lệ lên quân hoặc lõi sẽ phá trung lập hoặc đình chiến. Phe đã thù địch sẽ bỏ qua đề nghị cống nạp theo lịch. Khi cổng đã bị phá, phe đó không phát sự kiện mới.

## Dữ liệu và luồng

- `FourRivalsPreview.prefab` lưu ngày, giá và lời tuyên bố theo phe. `Assets/Game/Resources/UI/RivalDiplomacy.prefab` cung cấp bảng thoại, avatar, nút trả và từ chối. Chân dung lấy từ prefab thủ lĩnh. Bảng chọn tiếp tục hiển thị nếu tải lại trong ngày khi còn đề nghị.
- `EnemyWaveManager.RivalDiplomacy` cập nhật trạng thái theo ngày và pha. `SwarmSimulationSystem` ghi ID đồn bị tác động khi xử lý sát thương, rồi manager tiêu thụ thông tin trong lượt cập nhật. Luật tuyển và hành quân vẫn dùng Conquest. Phe trở thành thù địch sau mốc tập kết sẽ đợi lượt tập kết tiếp theo.
- Trong DOTS, `PassiveOutpostMask` chặn việc quân phe trung lập chọn mục tiêu. Gameplay cũng bỏ phe trung lập khỏi việc tự bắt mục tiêu thông thường. Đòn có mục tiêu chủ động và sát thương lan vẫn có thể khơi mào chiến tranh. Cống nạp đi qua ví gameplay và từ chối khi thiếu vàng, hết hạn, đang tạm dừng hoặc đã xử lý.
- Checkpoint schema 6 lưu bit thù địch, ngày đề nghị và ngày hết đình chiến. Khi nâng checkpoint preview cũ, giữ cả hai phe thù địch để bảo toàn các lệnh Raid có sẵn. Checkpoint cũ của Survival và Conquest bốn đồn nhận giá trị ngoại giao bằng 0. Tính tương thích fingerprint vẫn qua kiểm tra catalog.

## Kiểm thử

Bật Four Rivals Preview trên `GameSceneCompositionRoot` và Play trực tiếp `ProceduralGame`. Xem Bear tuyên chiến ngày 1, theo dõi quân Mỏ ở đêm đầu và kiểm tra bảng chọn ngày 4. Có thể chạy [FourRivalsDiplomacyProbe.cs](../../../Tools/FourRivalsDiplomacyProbe.cs) qua Unity MCP csharp-exec với class `FourRivalsDiplomacyProbe`, method `Run` và lần lượt truyền `{scenario: "pay"}`, `{scenario: "refuse"}`, `{scenario: "expire"}` và `{scenario: "attack"}`. Công cụ chuyển pha chủ động, tắt tự lưu và mở lại scene cho mỗi lượt.

Chạy EditMode cho SaveLoad và DOTS. Khi đo chi phí, đối chiếu `RTS.DOTS.Tick` và `SwarmAgentJob` với bản R1 trước ngoại giao trên cùng số quân và seed, đồng thời ghi CPU phần truy vấn mục tiêu. Chưa có số đo hiệu năng. Phản công khi căn cứ sơ hở và kịch bản nhánh giữa nhiều rival thuộc các đợt sau.

Play Mode qua Unity MCP trên seed 1 đạt cả bốn kịch bản. Đêm đầu có 3 Raid của Wildfang và 0 Raid của Ironmaw. Trả cống trừ đúng 50 vàng một lần, lưu và nạp lại giữ đình chiến đến ngày 5 và giữ đủ Bear, Troll, Thief. Từ chối giữ nguyên vàng. Hết hạn vào hoàng hôn làm Ironmaw tuyên chiến. Gây sát thương ngày 2 khiến Ironmaw tuyên chiến sớm và bỏ qua đề nghị ngày 4. Các lượt dùng chuyển pha chủ động, gọi đường xử lý lựa chọn từ công cụ kiểm thử và chưa đo cân bằng trận ở tốc độ 1×.

EditMode SaveLoad đạt 70/70, gồm chuyển checkpoint schema 5 sang schema 6.

[Kế hoạch Four Rivals](FourRivals-BuildPlan.md) · [Đội hình R1](FourRivals-R1-Roster.md) · [Kiến trúc DOTS](../DOTS/Architecture.md)
