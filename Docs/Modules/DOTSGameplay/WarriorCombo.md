# Warrior: combo hai nhát chém diện rộng

## Mục tiêu và phạm vi

Warrior trong gameplay DOTS phát `WarriorAttack1` rồi `WarriorAttack2` trong một chu kỳ. Mỗi nhát gây một lần damage hiện tại lên từng quái trong vùng quét. Bridge chỉ bật `GameplayActor.WarriorCombo` cho đúng type `WarriorUnit`; Lancer, Archer và Monk giữ hành vi riêng dù cùng cây kế thừa.

## Dữ liệu và luồng xử lý

`WarriorMelee` giữ mốc hai clip bốn frame ở 10 fps: mỗi clip dài 0,4 giây, frame vệt chém lớn nhất là frame 2. Hai hit tại 0,2 và 0,6 giây. `Windup` là thời gian còn lại của toàn combo, âm khi không có combo. `AttackSequence` tăng một lần/combo. Cooldown tính từ lúc bắt đầu, giữ interval prefab 1,5 giây và không nhỏ hơn độ dài combo.

Mỗi hit dùng damage hiện hành, không chia đôi: prefab 10 damage cho tổng 20 nếu quái trúng cả hai nhát. Đây là tăng sức mạnh thực tế, chưa được cân bằng qua playtest.

## Vùng đánh và thuật toán

Vùng là xấp xỉ oval bao vệt chém, không va chạm theo pixel alpha: tâm lệch 0,1 đơn vị về hướng sprite và -0,12 theo Y so với `CombatBody`; bán trục X/Y là 0,95/0,8 ở scale gameplay hiện tại bằng 1. Hướng trái lật dấu độ lệch X. Hai animation chỉ lật trái/phải nên vùng không xoay theo góc mục tiêu trên/dưới. Hai nhát dùng cùng oval; collider quái được xấp xỉ bằng `CombatBody.Radius` khi tính tiếp xúc biên.

Trước khi bắt đầu combo, mục tiêu phải vừa trong range cấu hình vừa giao vùng quét; nếu chưa thì Warrior tiến lại gần. `GameplayActorJob` giữ vị trí/hướng khi combo đã bắt đầu. Khi đồng hồ vượt mốc hit, job truy vấn các ô spatial hash giao vùng. Chỉ faction 1 còn sống/targetable nhận `DamageEvent`. Body chiếm nhiều ô chỉ được xử lý ở ô giao đầu tiên nên mỗi nhát enqueue đúng một hit/body. Không quét toàn bộ danh sách quái hoặc giới hạn số nạn nhân tùy ý.

Mỗi nhát dùng vị trí snapshot hiện tại: quái ra khỏi vùng tránh được nhát sau, quái mới vào có thể ăn nhát sau. Mục tiêu gốc chết/mất hiệu lực không hủy nhát thứ hai. Lệnh move người chơi, đánh mục tiêu mới, stance defensive và chết hủy combo; pause dừng đồng hồ. Animator không phát thêm damage.

## Tích hợp và lưu trận

`WarriorUnit.ApplyDotsComboTiming` sample Attack1/Attack2 theo `Windup`, trở về Idle/Run khi hết hoặc hủy. `Unit.ApplyDotsSnapshot` bỏ trigger attack chung cho Warrior combo. Transition Attack2 về Idle dùng exit time 1, duration 0 để giữ frame chém lớn.

Capture/restore lưu cờ và `Windup`. Restore đối chiếu cờ với prefab đã đăng ký để Lancer không thành Warrior. Save cũ thiếu cờ bật combo theo prefab Warrior và hủy windup đơn cũ; save mới tiếp tục đồng hồ để không lặp hit đã qua. Trường bổ sung có default nên giữ schema 2; content fingerprint vẫn được kiểm như trước.

## Cách chạy và kiểm thử

Mở `Assets/Scenes/CombatTest.unity`, Play, tạo Warrior và cụm Skull/Gnoll rồi ra lệnh đánh. Quan sát hai vệt chém và HP từng quái. Kiểm thêm hướng trái, mục tiêu đầu chết, ra lệnh đi giữa hai nhát, quái ngoài vùng. ProceduralGame huấn luyện Warrior từ Barrack như trước.

Test mới trong `GameplaySimulationTests` kiểm hai hit/nhiều mục tiêu, trùng ô spatial hash, lật trái/phải, ally/cừu/ngoài vùng, mục tiêu chết, vào/ra vùng, move/stance, pause/death và Soldier không bật combo. `SaveLoadTests` kiểm codec giữ cờ/thời gian trước hit đầu, giữa hai hit và sau hit thứ hai.

Lượt cuối Unity MCP EditMode ngày 08/12/2026 đạt **165/165**, 0 failed/skipped, thời gian runner 125,6628299 giây; chọn assembly `RTS.DOTS.Tests` và namespace `RTS.SaveLoad.Tests` trong cùng run. Bao gồm test Warrior tiếp cận khi mục tiêu trong range cũ nhưng chưa giao vùng chém. `git diff --check` trên các file code/docs của thay đổi này không báo lỗi whitespace; các thay đổi tồn tại từ trước trong file khác được giữ nguyên.

Kiểm Play Mode trong `CombatTest` ngày 08/12/2026: spawn prefab Warrior qua bridge, tạo hai enemy native 100 HP, speed/damage 0; tạm đặt interval Warrior 10 giây để cô lập một combo. Pause Editor rồi bước trực tiếp hai system ở 1/60 giây và apply snapshot vào view cho từng bước. Kết quả:

| Tick từ lúc ra lệnh | Windup còn lại | HP quái A/B | Sprite sau snapshot |
|---|---|---|---|
| 1 | 0,8 | 100/100 | Warrior_Attack1_0 |
| 12 | 0,616667 | 100/100 | Warrior_Attack1_1 |
| 14 | 0,583334 | 90/90 | Warrior_Attack1_2 |
| 26 | 0,383334 | 90/90 | Warrior_Attack2_0 |
| 38 | 0,183333 | 80/80 | Warrior_Attack2_2 |
| 50 | -1 | 80/80 | Kết thúc combo |

`AttackSequence` bằng 1 xuyên suốt. Đọc lại các unit scene xác nhận Warrior bật cờ 1; Lancer, RangerUnit và MonkUnit có cờ 0. Hai [ảnh Attack1](Evidence/WarriorCombo-Attack1.png) / [Attack2](Evidence/WarriorCombo-Attack2.png) là kiểm hiển thị frame được sample riêng khi Editor pause, không phải bằng chứng renderer quái hay trận chơi realtime. Đã thoát Play, fixture runtime không lưu vào scene.

Chưa đo Player, tải lớn hoặc vòng lưu/tải toàn trận cho thay đổi này.

## Hiệu năng và giới hạn

So sánh cùng seed, số Warrior/quái, camera và chất lượng bằng Unity Profiler (`RTS.DOTS.Tick`, Gameplay job). Truy vấn vùng chỉ phát sinh hai lần/combo; chưa có số đo mới để tuyên bố hiệu năng. Vùng dùng số đo cố định cho sprite/prefab scale 1; thay sprite/scale cần chỉnh `WarriorMelee`. Combat MonoBehaviour legacy chưa chuyển sang combo damage diện rộng.

## Nguồn đối chiếu

- Hai clip `Assets/Game/Animations/Warrior/WarriorAttack1.anim`, `WarriorAttack2.anim`, controller và sprite sheet tương ứng.
- `GameplayActorJobs.cs`, `GameplayComponents.cs`, `GameplaySimulationSystem.cs`, `GameplayGameBridge.cs`, `WarrirorUnit.cs`, `Unit.cs`.
- [Kiến trúc gameplay](Architecture.md), [hướng dẫn DOTS](../DOTS/DevelopmentGuide.md).
