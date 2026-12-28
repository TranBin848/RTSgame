# Four Rivals R0 — đối chứng hành vi Conquest

R0 bổ sung công cụ tái hiện trận hiện tại trong Editor. Công cụ đo quân đồn trú và quân xuất kích qua các pha, chụp checkpoint khi bắt đầu đêm rồi tải lại để kiểm trạng thái trận. Mã đối chiếu `94d2135b`, Unity 6000.3.11f1, scene `ProceduralGame` ở chế độ Conquest.

## Luồng và dữ liệu đối chiếu

`GameSceneCompositionRoot` khởi tạo đồng hồ Conquest với ngày 120 giây, hoàng hôn 30 giây và đêm 60 giây. `EnemyWaveManager.Outposts` tạo bốn lõi tại bốn vùng ngoài, đọc prefab quân từ `TacticalNightPlan` và cập nhật lệnh trên `SwarmAgent`. Hạn mức xuất kích cơ sở theo vùng là 3, 6, 6 và 10. `GameplayMatch` xử thua nếu mất Hall cuối, xử thắng khi mọi lõi đã bị hạ.

[FourRivalsBaseline.cs](../../../Tools/FourRivalsBaseline.cs) mở trận mới với seed chỉ định và tắt tự lưu trong lần thử. Công cụ chuyển pha bằng `AdvanceToNextPhase`, đọc roster ECS, lấy snapshot qua `MatchCaptureService.RequestCapture`, mã hóa bằng `SaveCodec` và nạp byte qua `RequestLoad`. Sau khi scene mới sẵn sàng, công cụ kiểm số lõi, tổng theo lệnh, ngày và pha, HP Town Hall và trạng thái Running. Checkpoint hiện dùng schema 5.

## Kết quả chạy trong Unity Editor

| Seed | Đầu ngày 1 | Hoàng hôn ngày 1 | Đêm ngày 1 | Checkpoint | Tải lại |
|---|---|---|---|---:|---|
| 0 | 4 lõi, 60 Guard | 35 Guard, 25 Rally | 35 Guard, 25 Raid | 315.982 byte | Đạt |
| 1 | 4 lõi, 60 Guard | 35 Guard, 25 Rally | 35 Guard, 25 Raid | 318.538 byte | Đạt |
| 1543 | 4 lõi, 60 Guard | 35 Guard, 25 Rally | 35 Guard, 25 Raid | 318.487 byte | Đạt |

Cả ba lượt giữ 1.200 HP Town Hall và trạng thái Running. EditMode `RTS.DOTS.Tests` đạt 190/190, gồm điều kiện thắng khi hết đồn và ưu tiên thua khi mất Hall cuối. Chuyển pha chủ động để khóa thời điểm lấy mẫu là phép thử lifecycle và lưu trận. Chưa đo thiệt hại qua trọn đêm, kết quả tái chơi cả trận hay chi phí CPU. Các lượt thắng và phòng thủ trước đây được ghi ở [báo cáo Conquest Tower](../Progression/ConquestTowerEscort-2026-12-25.md).

## Cách chạy lại và đo hiệu năng

1. Mở `ProceduralGame` trong Unity và vào Play Mode. Đây là phiên thử, công cụ mở lại scene và thay trận đang chạy.
2. Dùng Unity MCP `csharp-exec` chế độ class với nội dung `Tools/FourRivalsBaseline.cs`, class `FourRivalsBaseline`, method `Run`, tham số `{seed: 0}` và timeout 75 giây. Lặp lại cho 1 và 1543. Thoát Play khi hoàn tất.
3. Kiểm tiếp `RTS.DOTS.Tests`, `RTS.SaveLoad.Tests` và `RTS.ProceduralGeneration.Tests` trong EditMode.
4. Để đo CPU, chạy ở tốc độ 1× và thu cùng khoảng thời gian đêm trên cùng seed, độ phân giải và số quân. Ghi p50/p95 frame time, `RTS.DOTS.Tick`, `SwarmAgentJob` và chi phí tạo flow field. Phân biệt Editor với bản Player và lưu capture gốc khi so sánh với R2.

[Kiến trúc Conquest](Architecture.md) · [Kế hoạch Four Rivals](FourRivals-BuildPlan.md) · [Kiến trúc Save/Load](../SaveLoad/Architecture.md)
