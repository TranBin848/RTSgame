# SL6 — Khôi phục chu kỳ ngày đêm và rollback

Ngày **25/11/2026**. SL6 mở rộng hydrate của ProceduralGame từ Day 1 sang các pha Day, Dusk và Night trong trận còn chạy. Tải đè dùng checkpoint của trận hiện hành để phục hồi nếu apply lỗi. [Build plan](BuildPlan.md)

## Dữ liệu và luồng xử lý

- Giữ schema 2. Preflight kiểm thời lượng theo pha, kế hoạch wave, seed, quota, quan hệ giữa index, ordinal và lượt đã bắt đầu. Trong Day và Dusk, cursor thuộc về đêm trước. `TacticalNightPlan` tính prefab và gateway từ seed, ngày, wave và ordinal. Seed cùng sequence của actor đã nằm trong snapshot native. [Coverage RNG](Inventory.md)
- Root khôi phục clock trước khi nối listener, rồi import actor và tham chiếu. Wave lấy lại timer và cursor, bao gồm khoảng chờ giữa các lượt. Range và wave HUD dựng lại theo trạng thái hiện tại. Baseline bình minh, báo cáo gần nhất và đêm đã chốt được áp trực tiếp. Sự kiện chuyển pha tiếp theo mới phát chuông, cập nhật wave hoặc tính delta báo cáo.
- Fog chép mask đã khám phá và tính lại vùng nhìn từ actor phục hồi. Worker đang trú không cấp tầm nhìn. Import dựng lại collider, lưới điều hướng, claims, target và UI theo SaveId. Path và flow field tiếp tục dùng cache tái tạo theo runtime.
- `MatchCaptureService.RequestLoad(byte[])` decode và preflight trước, rồi xin capture rollback cuối frame. Chỉ khi checkpoint cũng hợp lệ mới đổi scene. Bootstrap giữ DTO và trạng thái pause trong bộ nhớ. Nếu apply lỗi, root giữ chặn mô phỏng và nạp lại ProceduralGame một lần với checkpoint, rồi trả time scale, cờ pause native, khóa camera và panel pause/options về giá trị cũ. Hai lần apply đều lỗi thì hiển thị lỗi và cho về MainMenu. API không ghi slot.

## Kiểm thử

Dùng scene ProceduralGame mới và có thể bỏ trong Unity Editor Play Mode. Qua Unity MCP `script-execute`, truyền toàn văn `Tools/ValidateSaveLoadSL6.cs`, lớp `ValidateSaveLoadSL6`, method `Run`, timeout 120 giây. Fixture chạy các pha bằng tick có kiểm soát, đặt một worker đã tới Hall vào trạng thái trú, đánh dấu một gateway đã khám phá và inject lỗi ở sự kiện map ready sau apply terrain. Fixture chỉ ghi vào `Outputs/SaveLoad/SL6`.

Unity **6000.3.11f1**, FourFrontiers v4 seed 1. Sáu lần recapture khớp DTO sau khi bỏ metadata mới của lần capture. Lần spawn tiếp theo khớp wave, ordinal, prefab, gateway và vị trí. Gateway đã khám phá vẫn ở trạng thái Explored, gateway còn lại vẫn Unexplored. Dân trong Hall giữ sprite và collider ẩn rồi ra khi chuyển sang Day. Báo cáo đêm 2 chỉ tính phần ledger thêm của chu kỳ thứ hai.

Fixture gây lỗi apply sau teardown. Rollback phục hồi canonical của trận đang pause và khôi phục time scale **0,5**, pause native và khóa camera của trận đang chạy. Khi lỗi xảy ra cả ở bước rollback, mô phỏng giữ pause và về được MainMenu. Tải lại từ menu dùng đúng byte của fixture. [Kết quả integration](Evidence/SL6-2026-11-25/Integration.json)

Unity EditMode **165/165 PASS**, 0 lỗi và 0 bài bỏ qua. Editor trở về ProceduralGame sạch, ngoài Play Mode. [Kết quả EditMode](Evidence/SL6-2026-11-25/EditMode.json)

SL6 kiểm chức năng trong Editor với tick có kiểm soát. Số đo capture/hydrate, thử lâu qua nhiều lượt load, ma trận nhiều seed và Windows Release thuộc SL8–SL9. UI Save/Continue và autosave thuộc SL7. [Kế hoạch kiểm chứng](Validation.md)
