# SL8 — Hồi quy, file lỗi và số đo Save/Load

Ngày **25/11/2026**. SL8 đối chiếu dữ liệu gameplay sau hydrate và đo chi phí từng đoạn. Trình kiểm giữ save thử trong `Outputs/SaveLoad/SL89` theo từng lượt. [Build plan](BuildPlan.md)

## Cách chạy

1. Trong EditMode, lưu scene rồi dùng Unity MCP `script-execute` truyền toàn văn `Tools/BuildSaveLoadSL89.cs` với lớp `BuildSaveLoadSL89`. Gọi `Prepare`, đợi Unity biên dịch và gọi `Run`.
2. Từ workspace chạy `pwsh -File Tools/RunSaveLoadSL89.ps1`. Script khởi động Player Windows Release với giao diện render, tạo tiến trình ghi và tiến trình đọc riêng theo seed. Để cửa sổ Player giữ focus trong lượt đo. Tham số `-Seeds 1` chạy riêng seed baseline.
3. Gọi `BuildSaveLoadSL89.Cleanup` sau khi build xong. Mã harness chỉ có trong Player được build với define `SL89_VALIDATION`. Chạy lại Unity EditMode với workspace bình thường.

## Ranh giới đo

- Capture lấy số đo từ `MatchCaptureService` trong LateUpdate. Encode đo độc lập. Storage write bao gồm encode, kiểm thế hệ, ghi và đọc xác minh temp, flush và replace. Flush và commit được lấy từ các mốc của cùng write nên là các phần nằm trong tổng write.
- Read tính cả I/O, checksum và decode phía storage. Load API đo decode và preflight trước khi yêu cầu đổi scene, sau đó chờ root Ready. Map, remap entity và rebuild cache có đồng hồ riêng trong owner. Các số ở root Bind chứa một phần các số ở bridge. Lượt UI đo riêng từ lúc bấm Continue đến root Ready.
- So sánh canonical bỏ đúng ba trường do lần capture mới sinh ra là `SaveId`, `CapturedUtc` và `Generation`. Lượt 5 + 5 seed 1 lấy số lượng entity, material, Unity allocated và Mono used sau từng hydrate. Các mẫu bộ nhớ phản ánh ảnh chụp ở thời điểm đó, gồm cả bộ nhớ còn chờ GC.
- Fixture đang hoạt động dùng cùng các lệnh và kiểm chứng completion của SL5. Timeline dùng cùng fixture SL6 để kiểm pha, fog, báo cáo và rollback. Các bước tua được điều khiển để tái hiện lỗi và đo thao tác save/load trên cửa sổ Player.

## Kết quả đo

Máy đo Windows 11, i5-11300H, GTX 1650, RAM 16.179 MB. Windows x64 Mono non-Development, D3D11 Ultra, cửa sổ 1280 × 720, vSync 1. Seed 1 có 5 mẫu ghi và 5 mẫu tải ở mỗi trạng thái. Player báo có focus tại hai đầu của cả 20 phép đo.

| Hạng mục | Match nhỏ median / p95 | Match active median / p95 |
|---|---:|---:|
| Capture main thread | 6,033 / 57,446 ms | 5,299 / 10,619 ms |
| Encode riêng | 29,883 / 97,647 ms | 36,465 / 47,212 ms |
| Storage write toàn phần | 124,498 / 143,879 ms | 147,879 / 156,663 ms |
| Flush | 0,693 / 0,819 ms | 0,581 / 0,842 ms |
| Commit | 1,674 / 2,037 ms | 1,268 / 1,351 ms |
| Storage read và decode | 47,627 / 52,951 ms | 49,589 / 54,780 ms |
| Load API đến Ready | 376,655 / 1.710,077 ms | 367,768 / 441,624 ms |
| Apply map | 66,299 / 105,161 ms | 65,541 / 77,427 ms |
| Entity remap | 9,208 / 38,601 ms | 12,289 / 17,234 ms |
| Rebuild cache ở bridge | 17,119 / 31,910 ms | 17,811 / 24,740 ms |
| Dung lượng checkpoint | 215.448 byte | 223.488 byte |

P95 dùng nearest rank, bằng max với 5 mẫu. Lượt UI riêng từ bấm Continue dùng backup tới Ready là **894,443 ms**. Match nhỏ có 159 đối tượng, 25 actor, 2 quái, 150 resource và 0 projectile/queue. Match active có 165 đối tượng, 29 actor, 3 quái, 150 resource, 1 projectile và 3 request huấn luyện. [Số đo](Evidence/SL8-2026-11-25/Measurements.json) · [Ghi thô](Evidence/SL8-2026-11-25/Seed1-Write.json) · [Tải thô](Evidence/SL8-2026-11-25/Seed1-Read.json)

Qua 10 lượt load, số entity/material ổn định theo cùng fixture, lần lượt 811/116 và 816/120. Unity allocated quan sát khoảng 180,3–181,5 MB. Mono used khoảng 18,3–22,0 MB. Các counter này không phân tách native allocations hoặc GC theo frame. Không suy từ 10 lượt thành kết luận về leak dài hạn. [Dữ liệu từng vòng](Evidence/SL8-2026-11-25/Measurements.json)

Ba seed cùng vượt so sánh canonical và kiểm completion. File cắt nửa lấy backup, cả hai bản hỏng bị từ chối. Tiến trình ghi bị launcher dừng ở `TempFlushed` của generation 6. Lần đọc tiếp theo giữ generation 5 và bỏ qua temp. [Ma trận Release](Evidence/SL9-2026-11-25/Summary.json) · [Interruption](Evidence/SL8-2026-11-25/Interrupt.json)

## Giới hạn

Win32 mất điện hay hết dung lượng thật và chạy lâu qua nhiều phiên yêu cầu đo riêng. Ca logical fault trên temp/commit dùng fault injection trong EditMode. Kết quả cuối **165/165 PASS**. [EditMode](Evidence/SL8-2026-11-25/EditMode.json) · [Ma trận và khoảng trống](Validation.md)
