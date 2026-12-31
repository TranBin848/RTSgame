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

## Đối chứng seed 7 và 13 sau chỉnh hành vi dân và quân

### Thay đổi và phạm vi

- Trước đây dân có thể nhận lại ngay cây vừa tìm đường thất bại. Trong `Assets/Game/DOTS/Runtime/GameplayEconomyJob.cs` và `GameplaySimulationSystem.cs`, thời gian chờ giữa hai lần tìm đường giảm từ 0,35 xuống 0,20 giây mô phỏng để vẫn đợi lưới cập nhật. Ngay lúc nhận cây chưa có người chặt, `AssignResource` đánh dấu chờ trong game có collider. `Integration/SwarmGameBridge.cs` báo NavigationPending nếu phiên bản lưới mô phỏng cũ hơn bản đồ. Không trừ thời gian chờ khi lưới còn cũ. Sau hai lần không tìm được điểm chặt, dân không mang gỗ trả chỗ và ghi tối đa 31 cây vừa thất bại trong 20 giây theo đồng hồ World. Vẫn cho phép nhận cây lần đầu vì chính thao tác nhận việc có thể mở collider của cây. Giữ luồng giao hàng nếu đang mang gỗ. Trong `Integration/GameplayGameBridge.cs`, tìm gỗ thay thế trong bán kính 16 thay cho 8, vẫn kiểm tra vùng đã khám phá, vùng an toàn và đường đi tối đa 32. Nếu không tìm được, dân đã gần thành không nhận thêm lệnh đi tới cửa. Dân ở xa về các vị trí lệch ngang theo chỉ số Entity.
- `Runtime/GameplayActorJobs.cs` trước đây bỏ qua hai dân trùng tâm khi tính hướng tránh. Nay chọn hai hướng ngược nhau theo thứ tự Entity. Khi đang chặt hay đào, thử dịch theo tiếp tuyến trong cùng ô không gian nếu còn đủ tầm đánh và đứng được. Đây là cách giảm chồng hình, chưa đảm bảo mỗi dân có riêng một vị trí ở chỗ hẹp.
- Lính tự phát hiện địch ghi lại điểm bắt đầu đuổi. Khi mất mục tiêu, đi quá 8 đơn vị hoặc địch vượt tầm theo dõi tính từ điểm này (lấy giá trị lớn hơn giữa 8 và Detection), lính kết thúc đòn đang thực hiện và trở về, tạm ngừng tự chọn mục tiêu trên đường về. Lệnh Attack trực tiếp bỏ giới hạn này. Điểm truy đuổi và cây vừa thất bại trong `GameplayComponents.cs` là dữ liệu tạm, không lưu qua checkpoint.
- `Runtime/RivalCombatBalance.ArrivalDay` và `Integration/EnemyWaveManager.RivalDiplomacy.cs` đọc ngày hạ đồn liền trước từ nhật ký chiến dịch. Chọn ngày sớm hơn giữa lịch cũ và ngày hạ cộng hai, với ngày sớm nhất cho phe 2/3/4 lần lượt là 4/8/12. Không có sự kiện thì giữ lịch 5/10/15. Cùng cách tính cho thông tin đồn trung lập và bảng giới thiệu trong `RivalDiplomacyView.cs`. Trong `Assets/Game/Resources/FourRivalsCampaign.prefab`, Reedhaven tăng 12 lên 16 quân giữ đồn và 2350 lên 3200 HP. Ashen Crown tăng 25 lên 28 quân và 6700 lên 7700 HP. Giữ nguyên số quân cơ bản đi tập kích.

### Kiểm thử và giới hạn

Unity Edit Mode đạt 261/261 ca trong GameplaySimulationTests, RivalCombatBalanceTests và SwarmSimulationTests, gồm đợi lưới cập nhật sau khi nhận cây, cây bị ngăn bởi tường, hai dân trùng vị trí, giới hạn truy đuổi và lịch xuất hiện. Đối chiếu Play Mode bằng Tools/PlaytestConquest.cs, seed 7 và 13, Standard, Stand firm, không tháp, cùng cấu hình 21× ở trên. Tốc độ tăng làm thời gian Time.time khác tổng bước mô phỏng ECS bị giới hạn 0,05 giây mỗi khung. Cảnh báo bot là số lần phát hiện, không phải số dân kẹt vĩnh viễn. Để đo chi phí, so sánh RTS.DOTS.Tick và ResourceReassignment ở 1× với cùng số dân, mật độ rừng và camera. Chưa đo lại FPS hay WebGL.

Bản thử giữa chừng cho phe 3/4 tới sớm nhất ngày 7/10 và đồn cuối có 30 lính giữ, 8000 HP. Bot dồn quân đi đánh mất nhà chính ngày 10. Lượt giữ nhà tới hết ngày 10 còn nguyên nhà nhưng mất toàn bộ quân khi phản công và không hạ được đồn cuối trước ngày 20. Cả 62 lần bot phát hiện dân chờ quá 10 giây ở lượt dài đều có RepathTimer xấp xỉ −0,05. Đây là chờ thử lại đường đi, không phải đứng kẹt liên tục. Vì vậy bản cuối giảm thời gian chờ và cho người chơi thêm thời gian chuẩn bị.

Khi chỉ rút ngắn thời gian thử lại mà chưa kiểm tra phiên bản lưới, một lượt mất nhà chính ngày 15, gỗ đứng ở 11 từ ngày 2. Dân liên tục quay lại các cây 737 và 738. Ở 21×, bridge có thể chờ 0,25 giây thực trong khi job đã chạy đủ 0,2 giây mô phỏng. Bổ sung kiểm tra phiên bản lưới và danh sách cây thất bại ở trên, giữ nguyên tần suất cập nhật bản đồ.

Một lượt tiếp theo đã đợi lưới nhưng chỉ ghi nhớ 3 cây. Gỗ vẫn đứng ở 11, nhà chính mất ngày 10. Khi ghi từng lệnh của dân đầu tiên ở ngày 2, bốn Entity 836, 845, 750, 819 lặp lại liên tục, cây bị loại khỏi danh sách lập tức được chọn lại. Bản sau sử dụng FixedList512Bytes chứa tối đa 31 cặp Entity và thời hạn trên từng GameplayWorker. Kiểm thử BlockedGroveDoesNotCycleThroughTheSameFourTrees kiểm tra 12 cây, cho phép chọn cây khác và kiểm tra thời hạn riêng từng cây. Dung lượng trên mỗi dân tăng 512 byte. Nếu hơn 31 cây liên tiếp thất bại trong cửa sổ 20 giây, bản ghi cũ nhất vẫn có thể bị thay thế sớm.

Danh sách dài hơn vẫn chưa đủ khi thử riêng. Ở 21×, seed 7 giữ nguyên 11 gỗ tới ngày 20. GameplaySimulationSystem chạy trong FixedStepSimulationSystemGroup, có thể chạy nhiều bước trước Update của bridge trong một frame (Maximum Allowed Timestep 0,333 giây). Vì vậy cần đánh dấu chờ ngay từ lúc nhận cây trước khi phiên bản bản đồ thay đổi. Ca PendingNavigationKeepsTreeClaimUntilGridRefresh giữ lưới bị chặn 60 bước, sau đó mở lối và kiểm tra dân thực sự thu được gỗ.

### Kết quả bản cuối ngày 31/12/2026

| Seed | Ngày hạ bốn đồn | Kết quả | HP nhà chính | Mất quân / hạ địch | Kỹ năng | Giao lại việc / cảnh báo di chuyển |
|---|---|---|---:|---:|---:|---:|
| 7 trước sửa truy đuổi và thu gỗ | 3, 5, 10, 15 | Thắng 50:23 | 1200 | 3 / 88 | 34 | 64 / 12 |
| 7 sau sửa | 3, 5, 8, 12 | Thắng 40:00 | 1146 | 1 / 86 | 32 | 3 / 0 |
| 13 sau sửa | 3, 5, 8, 12 | Thắng 39:45 | 1185 | 1 / 86 | 31 | 1 / 0 |

Bot ghi nhận giao lại việc khi thấy dân Idle với cùng tài nguyên sau ít nhất 10 giây theo Time.time. Cảnh báo di chuyển đếm trường hợp dân có lệnh đi nhưng tiến không quá 0,3 đơn vị trong 12 giây. Bốn lần giao lại ở hai lượt cuối đều liên quan đến gỗ, với RepathTimer âm. Không có lỗi hoặc cảnh báo từ Application.logMessageReceived trong hai trận. Cả hai lượt vẫn dễ đối với bot chủ động, mỗi lượt chỉ mất một quân. Không dùng thời lượng hai trận khác nhau để suy ra mức giảm theo giờ. Cần kiểm tra thêm ở tốc độ 1× và với lối chơi khác trước khi tăng sức địch tiếp.

## Tăng độ khó Four Rivals ngày 31/12/2026

Mục tiêu là khiến người chơi phải cân nhắc để quân ở nhà khi công đồn. Hai trận trước đều thắng khi không xây tháp và chỉ mất một đơn vị. Thay đổi áp dụng cho chiến dịch dùng `Assets/Game/Resources/FourRivalsCampaign.prefab`. Không thay giá tuyển quân, tài nguyên khởi đầu hay chỉ số của người chơi.

### Cấu hình trước và sau

| Phe | Máu đồn | Quân gác | Quân tập kích cơ bản | Thưởng HP quân | Thưởng sát thương | Quân ra mắt yêu cầu |
|---|---:|---:|---:|---:|---:|---:|
| Wildfang | 1050 → 1250 | 5 → 6 | 5 → 6 | 10 → 25% | 10 → 20% | 0 |
| Ironmaw | 2100 → 2600 | 11 → 13 | 11 → 12 | 20 → 50% | 15 → 35% | 7 → 10 |
| Reedhaven | 3200 → 4100 | 16 → 18 | 12 → 15 | 25 → 65% | 20 → 45% | 12 → 15 |
| Ashen Crown | 7700 → 8800 | 28 | 18 | 30 → 55% | 25 → 40% | 20 |

- Trong `Assets/Game/DOTS/Runtime/RivalCombatBalance.cs`, nếu đã hạ đồn liền trước, lấy ngày hạ cộng 1 thay cho cộng 2, với các mốc sớm nhất 4/7/11 thay cho 4/8/12. Không muộn hơn lịch gốc 5/10/15. Giữ lịch gốc khi chưa hạ đồn trước.
- Wildfang gọi tối đa 4/5/6/6 quân trong bốn đêm đầu thay cho 3/4/5/5. Từ đêm 5, lần lượt Wildfang, Ironmaw, Reedhaven và Ashen Crown có lượt gọi 5/7/9/10 quân, lặp lại mỗi bốn đêm. Chỉ tập kết từ quân gác còn rảnh, không dùng thủ lĩnh. Bỏ lượt nếu đồn đã mất hoặc chưa thù địch. Giữ lại ít nhất một nửa định biên gác làm tròn xuống, tối thiểu 2, nếu quân số cho phép. Xem `Integration/EnemyWaveManager.Outposts.cs`, `EnemyWaveManager.RivalScouting.cs` và `EnemyWaveManager.RivalAmbush.cs`. Số xuất quân thực tế còn phụ thuộc quân có sẵn.
- Trong `Runtime/SwarmJobs.cs`, lính Guard của ba đồn sau có thể đánh chặn mục tiêu trong bán kính 10,5 quanh đồn thay vì 8, vẫn cần phát hiện mục tiêu. Trong `Runtime/SwarmSimulationSystem.cs`, quân Raid của Ironmaw và Reedhaven giảm lần lượt 35% và 45% sát thương nhận khi cách mục tiêu chính hơn 12 đơn vị. Vào trong vùng này, quân thủ nhà gây sát thương bình thường. Không cộng dồn với giáp tiên phong Ashen Crown.

### Đối chứng

Chạy Unity Edit Mode với GameplaySimulationTests, RivalCombatBalanceTests và SwarmSimulationTests. Đạt 273/273 ca gồm kiểm tra lịch luân phiên và ranh giới giáp. Chạy lại `Tools/PlaytestConquest.cs` như mục trước trên cùng hai seed ở 21×, Stand firm, không tháp, dùng lệnh gameplay. Đây là phép thử chiến thuật dồn quân, không đại diện mọi cách chơi. Để đo chi phí, so sánh số agent và p95 RTS.DOTS.Tick ở 1× khi mở màn và lúc có đợt tập kích, dùng cùng camera và seed. Chưa đo lại hiệu năng ở 1× hay WebGL.

| Seed | Trước | Sau | Ngày hạ đồn sau chỉnh | Kỹ năng cuối | Giao lại việc / đứng im |
|---|---|---|---|---:|---:|
| 7 | Thắng, 1146 HP | Thua ngày 11, 37:21 | 3, 4, 7, chưa hạ Ashen Crown | 22 | 0 / 0 |
| 13 | Thắng, 1185 HP | Thắng ngày 11, 36:45, 409 HP | 3, 4, 7, 11 | 28 | 3 / 0 |

Seed 7 còn 4 dân từ đầu ngày 8 và chỉ 1 gỗ ở đầu ngày 9–11. Đội tấn công hạ Shrine nhưng mất toàn bộ quân trước chạng vạng ngày 11. Seed 13 mất 15 đơn vị thay cho 1 và tiêu diệt 80 địch. Hai trận không ghi nhận lỗi hay cảnh báo gameplay qua Application.logMessageReceived. Mỗi seed chỉ chạy một lượt ở cấu hình này, chưa đủ để suy ra tỷ lệ thắng.

## Giảm nhẹ áp lực của ba phe sau

Hai lượt đối chứng khi build WebGL đều thua dù đã hạ ba đồn. Điều chỉnh `Assets/Game/Resources/FourRivalsCampaign.prefab` để giảm sức ép lúc mỗi phe ra mắt.

| Phe | Hạn mức quân ra mắt cũ → mới | Thưởng sát thương quân cũ → mới |
|---|---:|---:|
| Ironmaw | 10 → 8 | 35% → 30% |
| Reedhaven | 15 → 10 | 45% → 35% |
| Ashen Crown | 20 → 17 | 40% → 34% |

Đồn Ashen Crown giảm từ 8.800 xuống 8.200 HP. Đồn Reedhaven giảm từ 4.100 xuống 3.650 HP và thưởng máu lính Reedhaven giảm từ 65% xuống 50%. Bản thử đầu hạ hạn mức ra mắt Reedhaven xuống 13 và thưởng sát thương xuống 40%, nhưng cả hai trận vẫn dừng trước đồn này. Seed 7 thua ngày 15 với 549 HP còn lại ở đồn Reedhaven. Seed 13 mất nhà chính vào đêm 7.

`EnemyWaveManager.RivalDiplomacy.SendOpeningRaid` lấy hạn mức từ prefab rồi giới hạn theo số quân còn sẵn, định biên gác và trạng thái của quân. Quân mới dùng thưởng sát thương khi được tạo bởi `EnemyWaveManager.Outposts.SpawnCampUnit`. Dữ liệu máu và sát thương của quân đã lưu vẫn lấy từ checkpoint. Đối chứng bằng trận mới để nhận đủ các chỉ số mới.

Lịch Wildfang, lịch luân phiên sau ngày 4 và giáp hành quân vẫn dùng cùng công thức như mục trên. Phép thử dùng `Tools/PlaytestConquest.cs` ở Standard, 21×, chọn Stand firm và không xây tháp. Kết quả dùng để đối chiếu sức ép của chiến thuật dồn quân, còn số đo FPS WebGL ở mục trước thuộc bản build trước khi chỉnh.

| Seed | Kết quả cấu hình cuối | Ngày hạ đồn | HP nhà chính | Giao lại việc / đứng im |
|---|---|---|---:|---:|
| 7 | Còn sống đầu ngày 20 khi phép thử kết thúc | 4, 5, 7 | 324 / 1.200 | 5 / 0 |
| 13 | Thua chạng vạng ngày 7, đồn Reedhaven còn 242 HP | 4, 5 | 0 / 1.200 | 2 / 0 |

Hai lượt thử chưa thắng. Seed 7 sống lâu hơn lượt đối chiếu trước chỉnh (thua đêm 11) và vẫn còn Ashen Crown. Seed 13 thua sớm hơn lượt đối chiếu trước chỉnh (thua chạng vạng ngày 15), cho thấy biến động giữa các lượt bot tăng tốc. Chưa đo tác động của đội hình chủ động giữ nhà. Nhật ký nằm trong `Outputs/QA/Balance-Tuning`.
