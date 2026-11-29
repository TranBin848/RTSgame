# Kiểm chứng Save/Load

**25/11 — SL7–SL9.** Unity EditMode **165/165 PASS**. Windows x64 Release 0 lỗi và 0 cảnh báo. Seed 0/1/1543 có 14 lần đối chiếu canonical. Lượt riêng đi qua Continue bằng UI, báo backup, Resume và autosave. [EditMode](Evidence/SL8-2026-11-25/EditMode.json) · [Tổng hợp Windows](Evidence/SL9-2026-11-25/Summary.json) · [Số đo](SL8-Report.md)

**25/11 — SL6.** Sáu snapshot khớp khi capture lại trên FourFrontiers v4 seed 1. Fixture so cả fog mask, actor, timer, ledger, camera và selection. Wave tiếp theo khớp ordinal, prefab và gateway. Hai lần bình minh chốt đúng delta từng chu kỳ. Hai lỗi apply liên tiếp giữ chặn mô phỏng và vẫn về được menu. Bốn snapshot sai timeline bị từ chối trước teardown. [Kết quả SL6](Evidence/SL6-2026-11-25/Integration.json) · [Cách chạy](SL6-Report.md)

**25/11 — SL5.** Canonical recapture và completion của cargo, construction, FIFO, research, shelter/resume, windup và projectile đã kiểm trên ProceduralGame FourFrontiers v4 trong Editor. [Kết quả và phạm vi](SL5-Report.md).

Ngày **24/11/2026**, Unity Editor **6000.3.11f1**, Windows. [Progress](Progress.md) phân biệt chức năng có sẵn và gate chưa đạt. SL4 có hydrate và cold-process smoke first-day/idle-work; chưa có restore toàn trận hoặc Continue UI.

Kết quả SL4: **148/148 PASS** (47SaveLoad+83DOTS+18procedural), Windows build0errors/0warnings và cold-process capture→load0/1/1543 canonicalPASS. Preflight10ca, apply-failure hold và Resume PASS. Raw và giới hạn tại [SL4 report](SL4-Report.md). [145/145SL3](SL3-Report.md), [139/139SL0–SL2](SL0-SL2-Report.md) là lịch sử.

## Coverage tự động

- DTO encode→decode→so toàn bộ serialized fields; ID và ledger lớn hơn 2^53 giữ long chính xác; queue/cargo/research/đạn giữa quỹ đạo trong fixture.
- Duplicate/unknown/dangling/wrong-capability ID, overflow, NaN/Infinity, dimensions/masks/count/queue bounds, request ID, technology, negative cargo, shelter và construction sai bị từ chối.
- JSON thiếu/thừa field (kể cả field0), duplicate property, metadata type, numeric string, fractional integer, UTF-8 lỗi, truncated/checksum sai và oversized file bị từ chối.
- Ghi lần đầu rồi replace nhiều thế hệ; hai slot riêng, backup báo đúng generation; read không sửa primary hỏng/backup; write sau recovery không xoay corruption đè backup tốt.
- Inject IOException sau tạo temp/write/flush/verify, trước commit và sau commit; đọc lại thế hệ tốt, ghi lại sau lỗi. Double request một instance và instance thứ hai bị chặn; generation không lùi; validation lỗi không đổi primary.
- Factory actor/resource/enemy/projectile/proxy dùng cùng allocator; cừu Actor+Resource giữ một ID; reset không tái dùng ID. Cừu hai Entity khác nhau nhận cùng saved seed/counter có cùng graze timer.
- SL3 native tests: nested fence/command bị từ chối, cả hai tick dừng, dispose sau lỗi nhả fence, pending gameplay events không bị Clear, pending damage apply một lần, detached buffers và geometry collider native không lệ thuộc view.
- SL3 integration: catalog/resolver/hash thực, capture ở frame thật lúc pause/chạy, cargo/build/FIFO/research/shelter/đạn/native quái, double request, identity/claims/mapping150placements, repeat/error release và flush completion1lần. SampleScene legacy vẫn bind/25actors, không bị inject capture service.

## Gate còn mở

| Nhóm | Bằng chứng trực tiếp | Phạm vi còn thiếu |
|---|---|---|
| Map và kinh tế | Ba seed khớp mask, origin, resource và object ID sau load. Kiểm nộp cargo và cừu còn thịt. | Chưa lặp toàn bộ loại cargo và trường hợp depot mất trên cả ba seed. |
| Xây, train và research | Fixture Windows giữ công trình đang xây, FIFO worker và warrior, nghiên cứu Tools đang chạy. Completion và debit được đối chiếu. | Technology chain, builder chết và Hall mất có hồi quy native, chưa có ca cold-process riêng cho từng trạng thái. |
| Combat, clock, fog và report | Windup, projectile, Dusk, wave, interval/delay, shelter, fog và report. Timeline kiểm rollback cả paused/running và giữ chặn khi hai lần apply đều lỗi. | Chưa đo trận giao tranh đông qua cả năm đêm trên Windows. |
| File và lifecycle | Thiếu slot, lỗi schema/ID/checksum và fault matrix trong EditMode. Windows kiểm corrupt primary/both, ngắt process sau flush, quit có kiểm soát, double-click và vòng lặp load. | Chưa ép hết dung lượng, mất điện hay thu trace GC/native allocations theo frame. |
| Nghiệm thu | Bản Windows có hash, ảnh thật và luồng Continue qua EventSystem. | Còn lượt tự chơi của người dùng và video. |

[Báo cáo SL7](SL7-Report.md) · [Báo cáo SL8](SL8-Report.md) · [Báo cáo SL9](SL9-Report.md)
