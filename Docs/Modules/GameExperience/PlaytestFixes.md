# Sửa phản hồi từ playtest Web

| Tình huống | Trước | Sau |
| --- | --- | --- |
| Nộp kho | Tạo nhãn bay từ kho lên HUD trong 0,55 giây, rồi nội suy số trong 0,38 giây. | HUD ghi số từ ví khi giá trị thay đổi. Sự kiện nộp vẫn phục vụ âm thanh, vòng phản hồi nhẹ và thống kê. |
| Dân rảnh | Nút xoay vòng qua các dân rảnh và đưa camera tới dân. | Nút dùng luồng chọn một đơn vị của GameManager, sau đó đưa camera tới dân vừa chọn. |
| Huấn luyện ban đêm | Dân mới nhận lệnh trú, rồi lệnh đi ra cửa ghi đè. | Dân do TownHall sinh trong Night vào trạng thái Sheltered ngay khi sinh. Worker giữ tham chiếu TownHall để hệ thống hiện có cho ra vào Day. |
| Âm thanh | Âm đánh phát khi bắt đầu hoạt ảnh. Tiếng khai thác bị lọc theo ô của tài nguyên và dùng chung toàn bộ nguồn phát. | Job phát cue tại nhịp đánh hoặc bắn, gồm hai cue riêng cho Warrior. Bridge phát âm tại vị trí dân với sự kiện Gather đã xác nhận. Bốn nguồn trong pool 12 nguồn dành trước cho tiếng ra đòn và khai thác, với thời gian chờ 0,08 giây mỗi cue. |
| Cây cạn | Sprite gốc dùng pivot giữa ảnh có nhiều vùng trong suốt. Collider vật lý bị tắt. | Pivot riêng nằm giữa theo trục X và ở hàng 24 từ đáy ảnh 256 pixel. Collider gốc chặn lưới cho gốc cây. Collider chọn vẫn tắt. |

## Dữ liệu và tích hợp

Tại Assets/Game/Scripts, ResourcesDataUI cập nhật ba nhãn từ PlayerWallet, IdleWorkerPanelUI gọi GameManager.SelectNewUnit, ProductionBuilding rẽ nhánh theo pha Night, còn ResourceNodeBase đồng bộ collider với stock và cập nhật vùng lưới khi collider đổi trạng thái. Gốc cây giữ nguyên thực thể và vị trí của cây để trạng thái cạn tái tạo được khi tải checkpoint. Mỏ cạn tiếp tục mở lối như trước.

Tại Assets/Game/DOTS, GameplaySimulationSystem.ShelterNewWorker kiểm tra worker và TownHall cùng phe còn sống, dọn lệnh rồi đưa body tới TownHall và đặt Targetable bằng 0. WorkPhase và Shelter dùng dữ liệu checkpoint hiện có. GameplayActorJobs ghi AttackImpact vào queue một lần cho mỗi mốc, SwarmGameBridge phát qua CrownAudio. Damage, thời gian combo, số lượng tài nguyên, ngưỡng cạn và giá huấn luyện dùng cấu hình hiện có. SFX quái và đạn tiếp tục theo luồng quan sát của ActionFeedbackPresentation.

## Chạy và kiểm thử

Mở ProceduralGame, chọn seed 1. Bấm biểu tượng dân rảnh, ra lệnh di chuyển ngay, rồi cho dân chặt cây hoặc lấy thịt. Theo dõi HUD lúc nộp tài nguyên. Xếp hàng dân sao cho hoàn tất trong Night, kiểm tra dân được tính nhưng vẫn ẩn, rồi chờ Day. Cho quân đi từ hai phía qua vị trí gốc cây sau khi khai thác hết. Thử Warrior cận chiến khi mục tiêu trụ qua hai nhát. Bộ EditMode kiểm cue xuất hiện cùng tick gây sát thương và trạng thái dân mới trú đêm, ra khỏi nhà ở Day.

Đo hiệu năng bằng Unity Profiler với cùng seed, camera, số dân và tần suất nộp. Đối chiếu Canvas/TMP và frame time ở các frame nộp. Loại bỏ luồng tạo nhãn và nội suy là thay đổi implementation. Chưa có số đo A/B để định lượng mức giảm khựng.

Nguồn đối chiếu là GameplayActorJobs, GameplayEconomyJob, [Warrior Combo](../DOTSGameplay/WarriorCombo.md), [phản hồi hành động](E6-ActionFeedback.md) và [runbook build Web](ItchWeb.md).


## Kết quả kiểm tra ngày 29/12/2026

- Unity Play Mode qua MCP. Nút dân rảnh chọn một Worker đang rảnh. Huấn luyện qua SpawnVillagerActionSO trong Night sinh một Worker ẩn sprite, tắt collider và có Targetable bằng 0. Chuyển sang Day giải phóng Worker và khôi phục Targetable. Gốc cây ở nguyên transform, dùng pivot (96, 24), có collider và ô tương ứng bị chặn. Khi ví tăng, HUD nhận cùng giá trị ngay trong lần cập nhật.
- WebGL Release từ Unity 6000.3.11f1, Brotli, 0 lỗi và 0 cảnh báo trong Build Report. Gói RTSgame2026-itch-playtest-fixes-20261229.zip có 39.921.493 byte, SHA-256 216ED152F1964A2FE28B76BA8C9C0A06ECD372D27079F141D2C016D76CF41D35. Build đọc workspace đang có cả các thay đổi dở dang trước lượt sửa này.
- Thử đúng gói ZIP qua HTTP local trong Chromium. Menu mở trận seed 1, nút dân rảnh chọn dân, camera chuyển tới dân, dân nhận lệnh đi và khai thác. Sau chuyến đầu HUD tăng gỗ từ 100 lên 120. Console trình duyệt không có lỗi trong lượt thử.
- Tiếng lấy thịt dùng Sack tại thời điểm thu hoạch thành công. Tệp tiếng dao mới không tải được vào workspace. Kiểm thử âm thanh ở mức thời điểm phát cue; chưa nghiệm thu đầu ra loa hoặc toàn bộ phối âm trong trận.
- Toàn bộ EditMode trong Unity MCP đạt 345/345, gồm hồi quy cue Warrior, Monk, khai thác, nộp kho và trạng thái dân mới trú đêm.
