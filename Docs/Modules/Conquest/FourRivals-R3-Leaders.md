# Four Rivals R3 — đòn thủ lĩnh

Các thủ lĩnh dùng dấu hiệu lấy đà có sẵn trong sprite và gây sát thương một lần khi tới khung tiếp xúc. Đồn không tuyển lại thủ lĩnh đã mất.

| Thủ lĩnh | Tiếp xúc | Vùng tác động | Cách đối phó |
|---|---:|---|---|
| Bear | 0,70 s | Quét vuốt gần, đẩy nhẹ | Tản ra khi Bear dựng người |
| Troll | 0,95 s | Quét chùy dài phía trước, đẩy mạnh | Né sang bên lúc lấy đà, đánh lúc phục hồi |
| Turtle | 1,40 s | Thu mai, mở mai rồi quét đẩy | Chờ lộ thân trước khi gây sát thương |
| Minotaur | 0,60 s | Búa diện rộng, đẩy lùi | Tránh đứng thành cụm trước búa |

Bear, Troll và Turtle đổi từ đánh đơn mục tiêu sang `SwarmAgentJob.SweepMelee` theo hướng đang quay. Turtle giảm 50% sát thương tới trong khoảng 0,35–0,78 giây khi đóng mai. `AuthorFourRivalsRoster.UpdateTurtleAttack` ghép Guard In → Guard Out → Attack thành 19 frame, lưu cùng dữ liệu vào clip prefab và SwarmVisualLibrary. Checkpoint dùng state, windup và đồng hồ animation hiện có.

Chạy các case `RivalLeaderSweepUsesTheVisibleWindup`, `TurtleShellReducesDamageOnlyDuringItsTuck` và `MinotaurHammerHitsOnceOnContactAndMirrors`. Kiểm bằng Play Mode với quân đứng cụm và đứng tản, ghi số mục tiêu trúng, frame bắt đầu lấy đà và frame tiếp xúc. Đo CPU `SwarmAgentJob` khi có cùng quân số và số đòn. Chưa có số đo hoặc nghiệm thu thủ công. [Đội hình](FourRivals-R3-Roster.md) · [Chiến dịch](FourRivals-R3-Campaign.md)

Unity EditMode đạt 6/6 case, gồm kiểm không gây sát thương trước thời điểm tiếp xúc, trúng mục tiêu cạnh bên, giảm sát thương khi Turtle đóng mai và hai hướng búa Minotaur.
