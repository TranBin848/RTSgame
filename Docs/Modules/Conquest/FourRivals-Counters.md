# Khắc chế đơn vị và đội tiên phong Ashen Crown

## Phạm vi

Four Rivals bổ sung hệ số theo cặp đơn vị để người chơi có lý do đổi quân theo mục tiêu. Trước đây sát thương lên quân mỗi phe chủ yếu phụ thuộc chỉ số, nghiên cứu công thành và cơ chế riêng như mai của Turtle. Đội tiên phong từng có tối đa 8 lính. Lượt bot seed 1 vẫn thắng với Town Hall nguyên máu.

## Hệ số và dữ liệu

| Lính người chơi | Mục tiêu nhận thêm 30% sát thương |
|---|---|
| Lancer | Bear, Troll, Panda, Minotaur |
| Warrior | Lizard, Thief, Gnome, Gnoll |
| Archer | Spider, Snake, Paddle Fish, Harpoon Fish |
| Monk | Turtle, Skull, Spear Sentinel, Shaman |

Các cặp khác dùng 100% sát thương trước các hệ số hiện có. `RivalCombatBalance` nhận `GameplayKind`, cờ `LancerThrust` và `SwarmAgent.VisualId` từ roster trong `FourRivalsCampaign.prefab`. `SwarmSimulationSystem.ApplyDamage` kiểm tra nguồn thuộc phe người chơi, mục tiêu thuộc roster đối địch và áp bonus sau hệ số công thành. Turtle vẫn giảm sát thương khi thu mai. Kho, thành, Tower và hiệu ứng thiếu nguồn quân người chơi hợp lệ dùng hệ số khắc chế 100%. Đạn và phép dùng cùng `DamageEvent.Source`. Nếu đơn vị nguồn không còn ở lúc đạn trúng, đòn đó dùng hệ số cơ bản. Quy tắc không thêm dữ liệu bắt buộc vào bản lưu.

Tutorial liệt kê các cặp của từng phe. Công thành II và phá Shrine tiếp tục là hai điều kiện mở khiên thành cuối.

## Áp lực lên Town Hall

Tăng `OpeningRaid` từ 8 lên 14 trong prefab. Đội tiên phong giữ đủ quân đồn trú, chọn lính đang giữ đồn và giao lệnh Raid khi tuyên chiến. Lệnh được giao ngay cả khi dữ liệu đường đi đang chờ dựng lại lúc mô phỏng tạm dừng. Lính tiếp tục dùng flow field về Town Hall ở các tick sau. Khi ở lệnh Raid, các lính Ashen Crown này chạy nhanh hơn 35%, chịu ít sát thương hơn 55%, giảm một nửa khoảng bị đẩy và gây thêm 50% sát thương lên Town Hall. Các hệ số áp qua luồng đánh thường và kết thúc khi lính đổi lệnh. Lượt thử ghi cả HP cuối trận lẫn tổng sát thương từ `MatchStatistics.TownHallDamage`.

## Cách kiểm thử

Chạy Unity EditMode với `RivalCombatBalanceTests` để kiểm các vai trò, cặp thường, công trình, chế độ ngoài chiến dịch và hệ số giảm sát thương đội tiên phong. Chạy `Tools/PlaytestConquest.cs` với seed 1 và 7, `limit: 25`, `seconds: 570`, `skipTowerResearch: true`, `siegeTower: false`, `requireRivalCampaign: true` để đối chiếu kết quả của bot. Sau đó xem bốn thẻ tutorial trong ProceduralGame.

Hệ số thêm tra cứu nguồn thực thể cho hit vào địch Four Rivals và phân loại mục tiêu với số nhánh cố định. Có thể đo `ApplyDamage` trong Unity Profiler ở cùng seed và quân số. Chưa đo chi phí bản Player.

## Kết quả Unity Editor

Với cấu hình thử đầu có 30% giảm sát thương đội tiên phong, EditMode đạt 9/9 ca. Cả hai trận bot dùng đường công thành mặc định đều thắng sau 14 đêm.

| Seed | Ngày thắng | Node | Town Hall còn lại | Sát thương Town Hall |
|---|---:|---:|---:|---:|
| 1 | 15 | 29 | 1.200/1.200 | 0 |
| 7 | 15 | 34 | 1.200/1.200 | 0 |

Ca đối chứng seed 1 cho bot tiếp cận thành từ bên sườn với trần 12 node. Bot thắng đêm ngày 15 với 1.200/1.200 HP. Ca này đổi góc tập kết cho đồn thứ tư bằng cách quay hướng tiếp cận 90 độ.

Với cấu hình chốt, EditMode đạt lại 9/9 ca. Lượt bot seed 1 ghi được cả 14 lệnh Raid khi bấm nút trả lời Ashen Crown, rồi thắng ngày 15 sau 14 đêm với 29 node và Town Hall 1.200/1.200 HP. Tổng sát thương Town Hall bằng 0 trong lượt thắng.

Ca cô lập khác đẩy đồng hồ đến ngày 15, đánh dấu flow field chờ dựng lại ngay trước lúc Ashen Crown tuyên chiến và tạm ngừng các toán đánh úp khác. Đồn giao 12 lệnh Raid với quân số có sẵn. Khi Town Hall bị bỏ hở, raider tự đánh bằng luồng chiến đấu và hạ HP từ 1.200 xuống 1.179 ở đòn đầu. Phép thử xác nhận cả việc nhận lệnh khi dữ liệu đường đi đang chờ và sát thương thực tế. Áp lực lên Town Hall khi người chơi đánh giống bot vẫn thấp.

## Sức phản công khi công đồn

Lượt Four Rivals Standard seed 1 dùng trong kiểm thử Web cũ hạ bốn đồn vào ngày 15, mất 2 đơn vị và mất 490 HP Town Hall. Bot tập kết và điều khiển đội hình thường xuyên, nên thương vong thấp từ một lượt chưa đủ kết luận quân người chơi quá mạnh trong mọi cách chơi. `Units lost` tính dân và quân người chơi chết trong luồng damage. `Enemies defeated` tính thực thể SwarmAgent phía địch, gồm cả mục tiêu dạng công trình của đồn.

| Cơ chế | Trước | Sau |
|---|---|---|
| Giảm sát thương cho Soldier, Archer và Monk theo bậc Công thành trong Four Rivals | 10% mỗi bậc, tối đa 30% | 5% mỗi bậc, tối đa 15% |
| Đòn của quân đồn trú đang ở lệnh Guard đánh Soldier, Archer hoặc Monk | Hệ số cơ bản | Ironmaw +25%, Reedhaven +40%, Ashen Crown +50% |
| Bonus Công thành khi đánh quân Guard của ba phe trên | +25% mỗi bậc, tối đa +75% | +10% mỗi bậc, tối đa +30% |
| Điều kiện thắng | Phá Relic Shrine và xong 12 node để đánh thành chính, phá bốn đồn để thắng | Giữ điều kiện hiện tại |

`GameplayResearch.cs` tính mức giảm từ số node đã xong và chế độ hiện tại; mỗi bậc vẫn là sáu node, tối đa ba bậc. `RivalCombatBalance.cs` chọn hệ số phản công theo `SwarmAgent.OutpostId` và `Order`. `SwarmSimulationSystem.ApplyDamage` áp hệ số tấn công trước, rồi giảm sát thương theo bậc và tiếp tục xử lý theo batch như cũ. Wildfang giữ hệ số cơ bản. Hệ số đột kích Town Hall, bonus Công thành lên lõi và kho tiếp tế, Conquest cổ điển và dữ liệu checkpoint giữ quy tắc trước đó.

Tái hiện bằng Unity MCP `tests-run`, assembly `RTS.DOTS.Tests`, và `Tools/PlaytestConquest.cs` với `seed: 1`, `limit: 22`, `seconds: 270`, `siegeTower: false`, `requireRivalCampaign: true`, `skipTowerResearch: true`. Probe dùng lệnh gameplay ở 21×, chọn Stand firm và tạm tắt autosave. So `end`, `captureOrder` và `result` với lần trước. Giảm giáp riêng ở bước thử đầu vẫn thắng ngày 15 và chỉ mất 1 lính. Tăng sát thương đồn trú ở bước hai đẩy tổng thương vong lên 5, gồm 4 dân và 1 lính. Bước ba giảm thêm lợi thế sát thương của người chơi trước quân giữ đồn nhằm kéo dài thời gian quân địch có thể phản công.

Phần bổ sung tra cứu nguồn địch cho đòn đánh trúng lính và xét một nhánh theo trạng thái Guard. Chưa đo FPS Player. Để đo riêng chi phí, so Profiler của `ApplyDamage` với cùng seed, số đơn vị và thời điểm giao tranh.

### Đối chứng thương vong seed 1

| Cấu hình | Kết quả | Đơn vị mất | Địch bị hạ | Town Hall cuối | Node |
|---|---|---|---:|---:|---:|
| Bản Web trước cân bằng | Thắng ngày 15 | 2 tổng, báo cáo cũ chưa tách loại | 75 | 710/1.200 | 29 |
| Chỉ giảm giáp Công thành | Thắng ngày 15 | 1 lính, 0 dân | 76 | 749/1.200 | 29 |
| Giảm giáp và tăng sức phản công Guard | Thắng lúc chạng vạng ngày 15 | 1 lính, 4 dân | 81 | 622/1.200 | 28 |
| Cấu hình cuối, thêm giảm bonus đánh Guard | Thắng ngày 15 | 6 lính, 0 dân | 85 | 519/1.200 | 28 |

Cấu hình cuối thắng sau 14 đêm và 50 phút 46 giây mô phỏng. Hạ bốn đồn ngày 4, 6, 10 và 15. Cuối trận còn 19 lính và 11 dân. Town Hall nhận tổng 681 sát thương. Unity EditMode đạt 227/227 ca, gồm các trường hợp giảm giáp, Guard, đột kích nhà chính và hệ số công thành khi đánh kho tiếp tế.

Đây là bốn lượt bot tăng tốc cùng seed, mỗi cấu hình một lượt. Nhịp thao tác và kết quả từng lượt có thể khác nhau. Cần thêm seed và lượt chơi tay ở 1× để đánh giá độ khó chung. Gói Web đã xuất trước đó chưa chứa thay đổi này.

## Áp lực lên dân trong đợt xuất kích

Mục tiêu là tăng chi phí để dân làm việc sát đường địch khi đang công đồn. Áp dụng trong chiến dịch Four Rivals. Trước đây các toán Ironmaw và Reedhaven dùng lệnh Raid ưu tiên Town Hall ngay cả khi đi sát dân. Nay mỗi nhịp chọn mục tiêu, toán đang Raid của hai phe này dò Worker có thể bị tấn công trong bán kính tối đa 3,5 đơn vị, đồng thời giới hạn theo tầm phát hiện của từng lính. Chúng đánh Worker gần nhất và quay về mục tiêu Town Hall khi dân đi khỏi tầm hoặc vào trú. Đội tiên phong Ashen Crown tiếp tục ưu tiên nhà chính.

| Tham số | Trước | Sau |
|---|---:|---:|
| Guard Ironmaw đánh quân chiến đấu | +25% | +35% |
| Guard Reedhaven đánh quân chiến đấu | +40% | +55% |
| Guard Ashen Crown đánh quân chiến đấu | +50% | +75% |
| Đòn Raid hoặc Ambush của phe địch trúng Worker còn targetable | +0% | +30% |
| Đòn Raid hoặc Ambush của Ironmaw, Reedhaven hoặc Ashen Crown trúng quân chiến đấu | +0% | +20% |

`SwarmJobs.cs` dùng lại spatial hash và chu kỳ quét mục tiêu. Job đọc `GameplayWorker` qua `ComponentLookup` chỉ đọc. Dân đã vào trú có `CombatBody.Targetable = 0` nên bị loại khỏi spatial hash. Khi đổi mục tiêu, nhịp chuẩn bị đòn được đặt lại. `RivalCombatBalance.cs` và `SwarmSimulationSystem.ApplyDamage` áp hệ số theo lệnh và loại mục tiêu. Hệ số trực tiếp lên Town Hall và điều kiện thắng giữ theo cấu hình cũ. Bản lưu tiếp tục dùng lệnh, thực thể mục tiêu và trạng thái hiện có.

Tái hiện bằng bộ EditMode `RTS.DOTS.Tests`, rồi chạy probe seed 1 với tham số ở phần trước. So riêng `WorkersLost` và `UnitsLost - WorkersLost`, cùng HP nhà chính và ngày kết thúc. Để đo chi phí, đối chiếu `RTS.DOTS.Tick` ở cùng seed và quân số. Lượt quét dùng cùng giới hạn số ứng viên hiện có. Chưa đo FPS Player.

### Đối chứng mức áp lực mới

| Four Rivals Standard, seed 1 | Lính mất | Dân mất | Town Hall cuối | Node | Kết quả |
|---|---:|---:|---:|---:|---|
| Bản cân bằng trước | 6 | 0 | 519/1.200 | 28 | Thắng ban ngày ngày 15 |
| Thử toán săn dân và Guard +30% / +45% / +60% | 2 | 4 | 908/1.200 | 27 | Thắng ban ngày ngày 15 |
| Cấu hình trên bảng, tăng thêm áp lực lên quân chiến đấu | 5 | 5 | 668/1.200 | 27 | Thắng lúc chạng vạng ngày 15 |

Cấu hình cuối hạ 83 mục tiêu địch, trải qua 14 đêm và 51 phút 3 giây mô phỏng. Tổng thương vong tăng từ 6 lên 10 nhờ dân gặp rủi ro cao hơn. Lượt này mất ít lính hơn bản cân bằng trước một đơn vị và giữ được nhiều máu Town Hall hơn. Chưa đủ căn cứ để kết luận mức mới sẽ làm tăng riêng thương vong lính trên mọi seed. EditMode đạt 236/236 ca, gồm quy tắc ưu tiên dân đang lộ diện, dân ngoài tầm hoặc đã trú, hành vi Ashen Crown và bonus sát thương theo loại mục tiêu. Các lượt trên chạy bằng bot 21×, chưa đo trận chơi tay 1× hay build lại Web.
