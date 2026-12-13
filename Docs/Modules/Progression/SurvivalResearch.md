# Cây công nghệ trong trận sinh tồn

**13/12 — [Cây công nghệ 50 node](EvolutionTree.md)** bổ sung 30 nâng cấp thường, 5 lựa chọn kết hợp, nền Liquid và checkpoint phiên bản 3.

## Mục tiêu và phạm vi

Trong ProceduralGame, người chơi phân bổ gỗ, vàng, thịt và thời gian của TownHall giữa khai thác, xây dựng, huấn luyện và một trong ba hướng kết hợp. Mỗi trận có ba gốc, chín công nghệ chuyên sâu và ba kết hợp. Sáu ID cũ giữ vị trí đầu catalog. Mục tiêu cân bằng để thử là 5–7 lượt mua trong năm đêm.

## Dữ liệu và điều kiện

Giá dưới đây theo thứ tự gỗ / vàng / thịt. Nguồn cấu hình của scene là `Assets/Game/DOTS/EconomyTools.asset`. Sáu công nghệ nền và giao diện gốc có trong [ResearchTreeUI](ResearchTreeUI.md).

| Công nghệ | ID | Điều kiện | Giá | Giây |
|---|---|---|---|---|
| Công cụ khai thác | `economy_tools` | — | 35/10/0 | 20 |
| Tăng tải | `economy_cargo` | economy_tools | 70/30/0 | 30 |
| Đường vận tải | `economy_road` | economy_tools | 55/25/0 | 22 |
| Ca cuối ngày | `economy_dusk` | economy_tools | 65/30/0 | 25 |
| Cung thuật | `military_archery` | — | 45/25/0 | 25 |
| Huấn luyện | `military_training` | military_archery | 75/55/20 | 35 |
| Giữ trận | `military_hold` | military_archery | 60/35/15 | 25 |
| Loạt tên mở màn | `military_volley` | military_archery | 75/50/15 | 30 |
| Tiền đồn | `expansion_tower` | — | 50/20/0 | 25 |
| Gia cố | `expansion_fortify` | expansion_tower | 95/65/0 | 40 |
| Đài hiệu | `expansion_beacon` | expansion_tower | 65/35/0 | 25 |
| Kho tiếp tế | `expansion_supply` | expansion_tower | 70/40/0 | 28 |
| Kho tên tiền tuyến | `combo_ammo` | economy_cargo + expansion_supply | 95/70/0 | 35 |
| Hỏa lực chỉ điểm | `combo_focus` | military_volley + expansion_beacon | 100/80/0 | 35 |
| Quân nhu hành quân | `combo_rations` | economy_road + military_hold | 90/65/0 | 35 |

## Giá quân và công trình

| Hạng mục | Gỗ | Vàng | Thịt |
|---|---:|---:|---:|
| WorkerAction | 0 | 0 | 12 |
| WarriorAction | 0 | 20 | 25 |
| LancerAction | 0 | 30 | 35 |
| ArcherAction | 10 | 25 | 25 |
| MonkAction | 0 | 45 | 35 |
| BarrackAction | 85 | 35 | 0 |
| Archery RangeAction | 105 | 45 | 0 |
| Storage PitAction | 50 | 15 | 0 |
| GranaryAction | 55 | 10 | 0 |
| TowerAction | 145 | 100 | 0 |

Ví đầu trận có 100 gỗ, 100 vàng và 100 thịt. Barrack + Warrior + Lancer cần 85/85/60. Công cụ khai thác + Storage Pit + hai Worker cần 85/25/24. Từ chưa mở tech, Cung thuật + Archery Range + Archer cần 160/95/25, còn Tiền đồn + một Tower cần 195/120/0. Hai gói đầu có thể trả từ ví xuất phát. Hai gói sau cần khai thác thêm.

## Cách chơi

Chi phí nghiên cứu tối thiểu từ đầu trận cho Kho tên tiền tuyến là 320 gỗ, 170 vàng và 138 giây TownHall. Hỏa lực chỉ điểm cần 335 gỗ, 210 vàng, 15 thịt và 140 giây. Quân nhu hành quân cần 285 gỗ, 160 vàng, 15 thịt và 127 giây. Các tổng tính từ catalog, chưa gồm kho, tháp, quân, di chuyển hay thời gian đợi đủ tiền.

Mở **Công nghệ** bằng T trong trận. Chọn nút để xem tác dụng, chi phí và điều kiện. Hai đường nối của nút vàng dẫn tới hai công nghệ bắt buộc. Mỗi trận chỉ mua được một nút vàng.

- **Kho tên tiền tuyến.** Mở Công cụ → Vận chuyển và Tiền đồn → Kho tiếp tế. Dân nộp đủ 40 hàng tại cùng một kho sẽ tạo một kiện, tối đa ba kiện. Phần thưởng Ca cuối ngày chỉ cộng vào ví. Chọn kho ngoài bản đồ, mở T, chọn Kho tên tiền tuyến và bấm **Cấp đạn cho tháp**. Một kiện nạp ba phát có thêm tên cho tháp hoàn chỉnh, chưa nạp, gần nhất trong bán kính 6 đơn vị. Kiện còn lại tự sửa 10% HP tối đa mỗi kiện cho công trình bị thương gần nhất vào bình minh. Báo cáo ghi số kiện đã cấp và số tên thực sự bắn thêm.
- **Hỏa lực chỉ điểm.** Xây tháp và bố trí cung thủ sao cho tầm bắn giao nhau. Tháp đánh dấu trong 4 giây, hồi 8 giây. Cung thủ tự chọn mục tiêu có dấu trong tầm. Sau 5 giây ngừng bắn, loạt mở màn có hai tên. Mỗi tên của loạt này tăng 25% sát thương khi bắn mục tiêu đã đánh dấu.
- **Quân nhu hành quân.** Đường vận tải tăng 20% tốc độ đi nộp. Giữ trận giảm 20% sát thương sau 2 giây đứng giao chiến. Nộp thịt tại Granary tạo tối đa 3 suất mỗi ngày. Đưa lính cận chiến bị thương đến trong bán kính 6 trước hoàng hôn. Mỗi suất hồi 20% HP tối đa, ưu tiên người gần kho nhất.
- **Ca cuối ngày.** Chuyến nộp đầu tiên trong hoàng hôn của từng dân cộng 25%, làm tròn đến số nguyên gần nhất.

## Luồng xử lý và lưu trận

UI gọi ResearchService. GameplaySimulationSystem kiểm tra TownHall, slot, cả hai điều kiện, lựa chọn kết hợp và ví trước khi trừ tiền. Catalog sử dụng DFS để phát hiện chu trình. PlayerResearch lưu bit theo chỉ số catalog trong ECS. Checkpoint lưu ID và ánh xạ lại khi tải.

GameplayEconomyJob có một nơi ghi ví và kiện khi nộp. GameplayActorJob xử lý di chuyển, đánh dấu, ngắm và bắn. Mỗi fixed tick, hệ thống thu mục tiêu đã đánh dấu từ tháp cho lượt chọn mục tiêu kế tiếp. Mốc sử dụng hậu cần theo ngày nằm trên từng kho. Save/Load ghi các bộ đếm kho, số đạn còn lại và thời gian hiệu ứng của actor. SaveContentCatalog kiểm tra fingerprint theo phiên bản nội dung của project.

## Kiểm thử và đo

Với bảng giá hiện tại, Unity MCP đọc lại 10 action và 15 công nghệ. Mô phỏng DOTS kiểm cả 15 công nghệ với ví thiếu một gỗ và ví vừa đủ, đồng thời kiểm các điều kiện tiên quyết trước khi mua. Bốn gói mở đầu ở trên là tổng từ asset, chưa đo qua đủ năm đêm.

Ngày 04/12/2026, Unity MCP chạy 142 bài EditMode trong hai namespace RTS.DOTS.Tests và RTS.SaveLoad.Tests, đạt 142/142 trong 102,9 giây. Ba kịch bản ECS mới kiểm hai điều kiện và giới hạn một kết hợp, hai chuyến nộp 40 hàng tại hoàng hôn cộng tổng 90 vào ví, một kiện cấp ba tên thực bắn, hồi lính 50→70 HP và sửa kho 50→60 HP. Kịch bản chiến đấu xác nhận hai tên tập trung đưa mục tiêu có dấu từ 100 xuống 74 HP, mục tiêu còn lại giữ 100 HP và lính giữ trận nhận 16 sát thương từ đòn 20.

Trong Play Mode của ProceduralGame, đã chọn lần lượt 15 nút, gửi lệnh mua Kho tên khi thiếu điều kiện và bắt đầu nghiên cứu Công cụ từ UI. Một lượt kiểm tra riêng cấp thêm tài nguyên và rút ngắn thời gian còn lại của Công cụ để tạo checkpoint. Bắt đầu Đường vận tải qua UI, capture bằng MatchCaptureService, encode trong bộ nhớ rồi tải lại qua RequestLoad. Sau reload, trận pause, Công cụ đã mở, Đường vận tải vẫn đang nghiên cứu và ví còn 60 gỗ. Dự án dùng fingerprint nội dung để xét tương thích. Checkpoint của catalog cũ có fingerprint khác.

Khi chơi thử cân bằng, so sánh kho trống, kho có hàng ngoài tầm và kho có tháp trong tầm trên cùng seed. Ghi thời điểm mua kết hợp, số kiện, tên thêm, HP TownHall và số dân/quân hy sinh. Đo CPU p95 trong Player với cùng số tháp, cung thủ và địch, đặc biệt lúc nhiều tháp đánh dấu cùng lúc. Chưa có kết quả cân bằng năm đêm hoặc số đo hiệu năng Player dành cho cây mới.

## Tham khảo

Cơ chế nâng quân và tháp tham khảo [Crown Siege](https://jorbits.itch.io/crown-siege). Việc tách sản xuất và vận chuyển tham khảo [(the) Gnorp Apologue](https://store.steampowered.com/app/1473350/the_Gnorp_Apologue/).
