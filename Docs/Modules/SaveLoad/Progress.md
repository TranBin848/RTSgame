# Tiến độ Save/Load

**24/11 — FR5 v4 đã kiểm:** [evidence](../ProceduralGeneration/FourFrontiers-Implementation.md). Schema 2, topology 5/4/2; cold-process 0/1/1543 khớp canonical, 11 ca sai bị preflight từ chối trước chuyển scene. Fallback qua scene mới giữ requested seed 1543 / actual seed 1. SL5–SL9 giữ nguyên phạm vi TODO.

**24/11 — FR5:** [Theo dõi cold-process v4 và provenance fallback](../ProceduralGeneration/FourFrontiers-Implementation.md). Schema2; không nâng trạng thái SL5–SL9. Báo cáo SL4 cũ bên dưới là kết quả trước đợt FourFrontiers.

Cập nhật **25/11/2026 — SL7–SL9**. Giao diện Save/Load/Continue và autosave đã qua kiểm tra tự động trên Windows Release. Có số đo SL8 và bản build bàn giao cho nghiệm thu người chơi. [Build plan](BuildPlan.md)

| Mốc | Trạng thái | Bằng chứng / phần còn thiếu |
|---|---|---|
| SL0 | DONE về inventory và hợp đồng source | [Coverage owner/field/RNG/fence/rollback](Inventory.md), [Architecture](Architecture.md). Capture thực tế chưa được chứng nhận |
| SL1 | DONE phạm vi implementation/Editor | SaveIdentity/seed, DTO/validator/codec; catalog authoring21prefab/8action/6tech, resolver whitelist, fingerprint file/config thực có Resources dependency. [Báo cáo SL3](SL3-Report.md) |
| SL2 | DONE trong phạm vi Core/storage Editor | Hai slot, generation/temp/backup/checksum, khóa writer, fault injection từng ranh giới commit, file thật. Owner mutation capture/load/newgame xuyên scene còn SL3/SL4/SL7 |
| SL3 | DONE phạm vi implementation/Editor | Request cuối frame, fence simulation/managed/input, flush damage/completion đúng1lần, DTO detached từ ECS+owners+registry. Fixture cargo/shelter/build/FIFO/research/native quái/đạn, repeat/error, seed0/1/1543 và running capture PASS. [Evidence/giới hạn](SL3-Report.md) |
| SL4 | DONE phạm vi lát cắt kỹ thuật | MainMenu→LoadGame trước Awake, terrain snapshot, shells/view và remap2lượt; không grant100/nhân resource; pause/camera giữ tới Resume. Editor canonical PASS, Windows process mới0/1/1543 PASS. [SL4 report](SL4-Report.md) |
| SL5 | DONE phạm vi Editor | Cargo/work/claims, construction/FIFO, research, shelter/resume, corpse, windup và projectile. Canonical recapture và completion sau tải PASS trên map v4. [Báo cáo SL5](SL5-Report.md) |
| SL6 | DONE phạm vi Editor | Dusk, Night giữa wave, Day 2 giữa lượt, Dawn, fog, báo cáo và worker trú. Rollback khi đang chạy hoặc pause, double failure giữ chặn mô phỏng. [Báo cáo SL6](SL6-Report.md) |
| SL7 | DONE phạm vi tự động | Nút Save/Load/Continue, backup có thời điểm, Dawn, chặn double-click và hoãn quit. [Báo cáo SL7](SL7-Report.md) |
| SL8 | PASS phạm vi đã chạy | Hồi quy, canonical ba seed, lỗi file/commit và 10 lượt load có số đo. Chi tiết ca còn mở ghi theo từng nhóm. [Báo cáo SL8](SL8-Report.md) |
| SL9 | PASS kỹ thuật | Windows Release cold-process qua nút Continue, active gameplay, fallback backup, build/hash và ảnh. Nghiệm thu tự chơi và video còn mở. [Báo cáo SL9](SL9-Report.md) |

Gate tiếp theo là **nghiệm thu người chơi trên Windows**. Kết quả tự động và giới hạn được ghi trong [Validation](Validation.md).

Các file đang thay đổi từ E7–E10 trước phiên này được giữ nguyên; không commit hoặc clean workspace. Không nâng Editor/package/render pipeline.
