# Cân bằng Four Rivals đến ngày 15

[Bản thử khắc chế đơn vị và đội tiên phong 14 lính](FourRivals-Counters.md) tiếp tục từ kết quả trang này.

## Mục tiêu

Tạo khoảng chuẩn bị giữa các đối thủ và đưa tiến độ cây công nghệ vào điều kiện thắng. Ở bản trước, phe ra mắt vào ngày 1, 4, 7 và 10, có thể bị kéo vào chiến tranh sớm bằng sát thương. Khiên Ashen Crown chỉ phụ thuộc Relic Shrine, nên một lượt seed 42 đã thắng với 0 node. [Kết quả bản trước](FourRivals-R7-Playtest.md)

## Lịch và quân số

Đồng hồ bắt đầu ở ngày 1, tương ứng 0 đêm đã hoàn tất. Tham số nằm trong `Assets/Game/Resources/FourRivalsCampaign.prefab`.

| Phe | Ngày ra mắt | Đêm đã qua | BaseRaid cũ → mới |
|---|---:|---:|---:|
| Wildfang | 1 | 0 | 3 → 4 |
| Ironmaw | 5 | 4 | 6 → 8 |
| Reedhaven | 10 | 9 | 6 → 8 |
| Ashen Crown | 15 | 14 | 10 → 12 |

`Camp.Quota` tiếp tục nhân BaseRaid theo ngày và chặn ở 2,5 lần. Cơ hội đánh úp thực tế còn phụ thuộc trinh sát, quân sẵn sàng, đường đi và tỷ lệ giữ đồn. `RivalDiplomacyView` chuyển phe sang thù địch sau khi người chơi trả lời. `SwarmSimulationSystem.ApplyDamage` xét `PassiveOutpostMask` để đòn đánh không gây sát thương lên phe còn trung lập trong Four Rivals. `GameManager` hiện ngày vào trận khi người chơi bấm mục tiêu trung lập.

Sau hai lượt thử đầu, Ashen Crown được tăng thành từ 3.000 lên 5.400 HP, Shrine từ 550 lên 1.200 HP và lính giữ đồn từ 15 lên 20. `OpeningRaid: 8` cho Ashen Crown phái tối đa tám lính có đường về Town Hall ngay sau tuyên chiến, ưu tiên giữ quân theo số đồn trú cấu hình và giữ thủ lĩnh ở lại. `SendOpeningRaid` dùng lệnh Raid hiện có và quân sống trong đồn. Hộp thoại cảnh báo đội tiên phong. Offer peace tiếp tục trì hoãn riêng trinh sát. Trận tải lại giữ lệnh của từng lính thông qua checkpoint và tiếp tục từ mốc thù địch đã lưu.

Khi đội tiên phong dùng bộ chọn mục tiêu chung, quân ở gần có thể khiến raider dừng lại để đánh. Trong Four Rivals, `SwarmAgentJob` ưu tiên Town Hall cho lính Ashen Crown đang có lệnh Raid nếu mục tiêu chính còn trong snapshot. Tham số chế độ được truyền vào job từ `SwarmSimulationSystem`. Quân phòng thủ vẫn có thể gây sát thương và chặn đợt tiến công. Bước này tái sử dụng đường dẫn flow field và damage hiện có, thêm một tra cứu mục tiêu cho nhóm raider đủ điều kiện thay cho lượt quét tìm quân gần.

## Điều kiện thắng và hiển thị

Sau khi Ashen Crown tuyên chiến, người chơi có thể phá Shrine. Thành chính chỉ chịu sát thương khi Shrine đã bị phá **và** cây đã hoàn tất ít nhất **12 node**, đạt Công thành II. Bậc này áp hệ số +50% sát thương lên mục tiêu thuộc đồn và giảm 20% sát thương quân chiến đấu nhận từ đối phương. Người chơi chọn các node theo đội hình và kinh tế. Tech Tree, tooltip lệnh tấn công và tutorial đều cung cấp điều kiện.

`GameplayResearch.cs` tính tiến độ từ `PlayerResearch.UnlockMask` và kết hợp với trạng thái Shrine. `ApplyDamage` đọc tiến độ một lần mỗi lần xử lý hàng đợi sát thương. Conquest cổ điển vẫn dùng điều kiện 24 node và một synergy. Dữ liệu mask nghiên cứu, phe thù địch và thực thể Shrine tiếp tục lấy từ checkpoint. Phép thử nạp checkpoint dùng catalog hiện tại.

## Cách chạy và kiểm chứng

- `Tools/FourRivalsCampaignProbe.cs` chuyển pha có kiểm soát và gửi damage thử để kiểm tra các mốc ra mắt. Shrine trung lập phải miễn sát thương. Sau khi tuyên chiến, kiểm tra đội tiên phong, phá Shrine rồi thử đánh thành với 11 node. Thành phải còn nguyên HP. Chuyển lên 12 node để kiểm tra có thể hạ thành. Probe tự gán mặt nạ nghiên cứu và dùng sát thương kiểm thử.
- `Tools/PlaytestConquest.cs` dùng lệnh khai thác, xây, nghiên cứu, huấn luyện và tấn công của gameplay với ví khởi đầu mặc định. Chạy seed 1, 1543 và 7 với `requireRivalCampaign: true`, `skipTowerResearch: true`, `siegeTower: false`, Stand firm, `limit: 25`, `seconds: 570`. Bot tự bấm nút ra mắt và đóng báo cáo bình minh. So `end`, `captureOrder`, `shrine` và `unlocked`. Số đêm hoàn tất bằng ngày hiện tại trừ 1.
- Phép đo dùng Unity Editor đặt tốc độ 21×. Để đo hiệu năng, so thời gian `ApplyDamage`, `RTS.RivalScouting` và `RTS.RivalAmbush` theo cùng seed, góc máy và quân số trong Profiler. Thời gian thực của lượt bot phụ thuộc tốc độ Editor. Thời lượng chơi tay và chi phí Player chưa được đo.

## Kết quả

Ở cấu hình trung gian, seed 1 và 1543 thắng ban ngày ngày 15 lần lượt với 30 và 33 node, đều còn 1.200/1.200 HP. Cả hai kết thúc chưa đầy một phút mô phỏng sau khi Ashen Crown ra mắt. Lượt cân bằng sau đó bổ sung đội tiên phong và củng cố thành để tạo áp lực trong giai đoạn cuối.

Probe ở cấu hình cuối đạt trên seed 7 với hai thứ tự chiếm đồn 1–2–3–4 và 4–3–1–2, giữ đúng dữ liệu khi nạp checkpoint giữa trận. Probe trinh sát seed 1543 xác nhận cả bốn trinh sát báo về, các toán đi với 5, 8, 7 và 20 quân và tiếp tục sau khi nạp. Unity EditMode đạt 7/7 ca chọn lọc về bậc công thành, tốc độ nghiên cứu và hoạt ảnh báo đòn của thủ lĩnh.

| Seed | Ngày hạ Wildfang / Ironmaw / Reedhaven / Ashen Crown | Phá Shrine | Đêm đã qua | Node hoàn tất trên cây 50 node | Town Hall cuối | Sát thương nhà chính |
|---|---|---|---:|---:|---:|---:|
| 1 | 4 / 5 / 10 / 15 | Ngày 15, giây 18,6 ban ngày | 14 | 30 | 1.200/1.200 | 0 |
| 1543 | 4 / 5 / 10 / 15 | Ngày 15, giây 15,7 ban ngày | 14 | 33 | 1.200/1.200 | 0 |
| 7 | 4 / 5 / 10 / 15 | Ngày 15, giây 16,6 ban ngày | 14 | 34 | 1.200/1.200 | 0 |

Cả ba lượt thắng ban ngày của ngày 15. Lượt seed 1 kết thúc ở giây 77,8 của pha ngày, seed 1543 ở giây 83,1 và seed 7 ở giây 58,7. Các trận dùng working tree Unity có phần hủy móng đang phát triển riêng. Cấu hình cuối buộc nghiên cứu và đưa lượt bot vào phần sau của cây. Đội tiên phong xuất phát trong probe. Tổng sát thương Town Hall vẫn bằng 0 trong các trận từ đầu, nên phép đo chưa xác nhận áp lực phòng thủ đủ cao trước đội hình bot. Sức ép khi người chơi điều quân ở tốc độ 1× vẫn cần đo riêng.

Sau khi ưu tiên Town Hall cho đội tiên phong, seed 1 chạy từ đầu thắng sau 14 đêm với 27 node và 1.200/1.200 HP. Để xác minh riêng khả năng đánh nhà chính, phép thử trong Editor đợi flow field có dữ liệu, dịch tới ngày 15, tuyên chiến với Ashen Crown và tạm ngừng các đợt xuất kích mới. Không điều quân bảo vệ nhà và không chèn sát thương. Tám raider khởi hành, Town Hall xuống 1.186/1.200 HP ở đòn đầu và nhật ký ghi 14 sát thương. Đây là phép thử có kiểm soát, không phải số HP của lượt thắng.
