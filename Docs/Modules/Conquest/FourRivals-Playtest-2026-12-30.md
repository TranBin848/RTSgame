# Four Rivals Standard — đo lại trong Unity Editor ngày 30/12/2026

## Phạm vi

Kiểm tra sau thay đổi săn cừu, trú đêm, bụi và biển ở `ea8b6a01`. Working tree còn có thay đổi riêng về móng, lưu trận và cấu hình dự án. Kết quả phản ánh bản đang mở trong Editor. Cấu hình và luật chơi mặc định giữ nguyên.

## Độ khó khi chơi chủ động

Chạy `Tools/PlaytestConquest.cs` qua Unity MCP trong Play Mode. Ví ban đầu 100 mỗi loại, chọn Stand firm, `requireRivalCampaign: true`, `skipTowerResearch: true`, `siegeTower: false`. Bot điều dân, xây nhà, huấn luyện, nghiên cứu và đánh bằng lệnh gameplay ở tốc độ đặt 21×. Tạm tắt autosave. Không dùng sát thương thử hoặc tua qua ngày trong các trận này.

| Seed | Ngày chiếm bốn đồn theo thứ tự | Máu nhà chính cuối | Mất đơn vị | Công nghệ | Gỗ / vàng / thịt cuối | Thời gian mô phỏng |
|---|---|---:|---:|---:|---:|---|
| 1 | 4, 5, 10, 15 | 1.166/1.200 | 6 | 32 | 6 / 543 / 94 | 50 phút 31 giây |
| 7 | 3, 5, 10, 15 | 1.200/1.200 | 1 | 34 | 565 / 784 / 41 | 50 phút 03 giây |

Cả hai trận đều thắng mà không đặt Tower. Khi Ironmaw thất thủ, hai lượt có 7 và 8 công nghệ. Khi Reedhaven xuất hiện, số này đạt 18 và 22. Cả hai đã vượt mốc 12 công nghệ phá khiên sau khi hạ Shrine. Reedhaven chỉ tồn tại thêm 29,2 và 26,6 giây mô phỏng kể từ đầu ngày 10. Sang ngày 15, Shrine bị hạ sau khoảng 20 giây ở cả hai lượt. Các đội hình đã đạt giới hạn bot tự đặt gồm 8 lính cận chiến, 6 cung, 5 tu sĩ. Đây không phải giới hạn quân của trò chơi.

`EnemyWaveManager.RivalDiplomacy.PendingRivalArrival` chờ ngày ra mắt của từng phe trong `Assets/Game/Resources/FourRivalsCampaign.prefab`. Sau khi đồn hiện tại mất, phe kế tiếp vẫn trung lập. Vì vậy ngày 6–9 và 11–14 ở hai lượt đều không còn đồn thù địch hoạt động. Điều này không loại trừ lính còn trên đường. Trong khi đó bot có thể tích lũy tài nguyên, nghiên cứu và tập kết trước mục tiêu. Tăng đồng loạt giá xây hoặc sức đánh địch có thể gây khó cho người chơi chậm ngay từ đầu mà vẫn để nguyên khoảng trống này.

Seed 7 có 12 cảnh báo dân có lệnh di chuyển nhưng không tiến đủ xa trong 12 giây theo tiêu chí của bot. Đây là số lần cảnh báo, chưa xác định số dân mắc kẹt thực sự. Cần tách vấn đề di chuyển khi đối chiếu nhiều trận.

## Thử rút ngắn lịch ra mắt

Trong Play Mode, sau khi khởi tạo camp, tạo bản sao từng Camp.Rival bằng MemberwiseClone và đặt EntryDay lần lượt 1, 5, 8, 12 thay cho 1, 5, 10, 15. Dùng cùng bot và seed 7. Không ghi cấu hình thử vào prefab. Bot thắng ngày 12 sau 39 phút 59 giây mô phỏng, mất 3 đơn vị, có 31 công nghệ và nhà chính nguyên 1.200 HP. Reedhaven bị hạ sau 31,2 giây của ngày 8. Shrine mất sau 19,5 giây ngày 12. Lịch sớm rút ngắn thời gian chơi nhưng chưa tạo đủ sức ép lên căn cứ. Các lượt tăng tốc không tái lập hoàn toàn, kể cả cùng seed.

Đề xuất thử để phe kế tiếp đưa toán tiền trạm đi trước khi người chơi hạ đồn sớm và rời nhà với phần lớn quân. Cho cảnh báo rõ và thời gian quay về. Giữ lịch mở thành, giữ nguyên ngày đầu và tách đội đi đánh khỏi quân giữ thành theo ngân sách có hạn. Đối chứng thêm lối thủ nhà, chơi tay 1× và nhiều seed trước khi đổi mặc định. Đo thời gian phải phòng thủ, thương vong và số lần người chơi phải ngừng công thành, ngoài máu Town Hall.

## Thời gian khung hình

Đo riêng ở tốc độ 1×, Unity Editor 1920×1080, seed 1. Dùng `Tools/FourRivalsPerformanceProbe.cs` lấy Time.unscaledDeltaTime một lần mỗi frame quan sát được và Unity ProfilerRecorder cho RTS.DOTS.Tick. p95 là mốc 95% mẫu không vượt quá. Mẫu Tick có số lượng khác frame vì bộ nhớ đệm và lọc theo Count > 0.

| Tình huống | Agent cuối | Mẫu frame | Frame p50 / p95 (ms) | DOTS p50 / p95 (ms) |
|---|---:|---:|---:|---:|
| Đêm đầu, 8 giây | 102 | 770 | 10,53 / 14,22 | 1,97 / 2,38 |
| Ngày 15, zoom 15, 16 giây | 113 | 1.448 | 11,27 / 14,35 | 1,92 / 2,29 |
| Tiếp 20 giây có 47 lượt trúng đòn | 119 | 1.634 | 12,14 / 15,86 | 1,96 / 2,33 |

Để đo tải, từ trận mới chuyển pha bằng AdvanceToNextPhase và gọi ResolveRivalArrival khi tới ngày 1, 5, 10, 15, giữ cả bốn đồn, đưa camera về zoom 15 rồi cho mô phỏng chạy. Đây là tình huống dựng riêng, khác hai trận đo độ khó. Cả hai khoảng ngày 15 đều có 13 lính mang lệnh Raid ở đầu và cuối khoảng đo. Trong 16 giây đầu có 9/1.448 frame vượt 16,67 ms, p99 là 16,21 ms. Khi có giao tranh thì 46/1.634 frame vượt 16,67 ms (2,8%), p99 là 18,59 ms. Agent là số thực thể Swarm, không phải số lính cùng hiển thị. Chưa đo GPU riêng, đám đông lớn hơn hoặc bản WebGL. Không dùng số đo ở tốc độ 21× để suy ra FPS.

Nguồn đối chiếu gồm [thử cân bằng trước](FourRivals-Counters.md), [lịch ngày 15](FourRivals-Day15-Balance.md) và các probe trong Tools. Edit Mode qua Unity MCP đạt 115/115 ca lọc theo SwarmSimulationTests, Research và RivalCombatBalance.
