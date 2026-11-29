# SL5 — Khôi phục tiến trình gameplay

Ngày **25/11/2026**. Mục tiêu của SL5 là tải trận đang khai thác, xây, huấn luyện, nghiên cứu, trú nhà hoặc giao tranh rồi chạy tiếp từ đúng tiến độ. [Build plan](BuildPlan.md) và [tiến độ](Progress.md).

Importer dùng bảng SaveId của SL4 để nối worker với node, kho, công trình và Hall. Claims được đối chiếu với worker.Node trước chuyển scene, rồi đồng bộ collider resource trước khi dựng lại navigation. Worker adapter nhận lại công việc tạm dừng và Hall để dùng luồng ra khỏi nơi trú hiện có. Xác cừu giữ cùng Entity với resource thịt.

Construction được khôi phục trực tiếp từ ECS và dựng lại BuildingProcess cho phần sprite, thanh tiến độ và completion. FIFO khôi phục thứ tự, request ID, thời lượng đã chốt, con trỏ và elapsed. Bridge tái tạo liên kết producer/action/prefab từ catalog và ID của UI mới. TownHall prefab tham chiếu Worker prefab để cả TownHall dựng từ save cũng huấn luyện được. Research khôi phục ID công nghệ, Hall, mask và elapsed. Mọi giao dịch tiếp theo đi qua writer hiện có. Ví và ledger đã lưu được nạp trực tiếp.

Combat nhập lại cooldown/windup, hướng, mục tiêu và toàn bộ quỹ đạo đạn từ snapshot. Projectile được tạo từ component đã lưu, gồm tuổi, vị trí trước đó và sát thương. Renderer dựng lại dữ liệu khi vẫn pause. Các tham chiếu đã mất trước capture dùng giá trị null theo chính sách SL3.

Preflight nhận các trạng thái của SL5 trong **Day 1** qua API tải từ MainMenu. Kiểm thêm claims, profile cargo, prerequisite nghiên cứu, Hall đang nghiên cứu và tiến độ, mapping action/producer/prefab và visual đạn. Snapshot bị từ chối trước đổi scene nếu vi phạm các hợp đồng này. Clock/wave qua hoàng hôn, ban đêm và các ngày tiếp theo, cùng rollback của trận hiện hành, thuộc SL6.

## Kiểm chứng trong Unity

Unity MCP xác nhận đúng editor của workspace. Chạy `Tools/ValidateSaveLoadSL5.cs` trên scene có thể bỏ trong Play Mode theo thứ tự `Prepare`, `SaveAndExit`, `Load`, `Recapture`, `VerifyAndAdvance`. Chừa một frame giữa các yêu cầu capture và bước đọc. Harness tạo state bằng command hiện có và đặt một số timer ở sát completion để điều khiển ca kiểm. Snapshot fixture nằm ở `Outputs/SaveLoad/SL5/Active.json`.

- Thay prefab của request trong snapshot bằng một loại khác nhưng vẫn hợp lệ trong catalog. Preflight từ chối và MainMenu vẫn mở.
- Tải checkpoint thật sang scene mới khi pause. Capture lại khớp toàn bộ field canonical sau khi loại metadata UUID, thời điểm và thế hệ snapshot.
- Chạy năm tick kiểm soát. Nộp đúng 7 gỗ, construction và research hoàn tất một lần, worker và warrior được sinh đúng loại, FIFO Hall còn đúng request thứ hai. Ledger chi phí khớp trước và sau.
- Worker đã trú ẩn sprite/collider, ra khỏi Hall và nối lại node. Worker đang đi về giữ nguyên vị trí khi gọi xử lý bình minh và nhận lại việc. Ca gọi API daybreak riêng để giới hạn kiểm chứng ở SL5.
- Xác cừu còn resource. Đạn hiển thị khi pause và gây đúng 9 sát thương. Đòn đã windup gây đúng 4 sát thương. Hai hit được ghi đúng một lần và đạn bị dọn sau va chạm.

[Kết quả fixture seed 1 trên map v4](Evidence/SL5-2026-11-25/ActiveRestore.json). Hồi quy Unity EditMode **165/165 PASS** với 0 lỗi và 0 bài bỏ qua. Editor cuối ở ProceduralGame, scene sạch, ngoài Play và pause. [EditMode](Evidence/SL5-2026-11-25/EditMode.json).

## Giới hạn và tích hợp tiếp

SL5 kiểm trong Unity Editor với fixture điều khiển. Đo thời gian tải, thử Windows process mới với state đang hoạt động, kiểm toàn ma trận theo seed và vòng đời nhiều lần tải là việc của SL8–SL9. SL6 tiếp tục phase/wave/report, cache và rollback. Giao diện Continue và autosave thuộc SL7.

Nguồn nội bộ gồm [kiến trúc Save/Load](Architecture.md), [inventory](Inventory.md) và [hướng dẫn DOTS](../DOTS/DevelopmentGuide.md).
