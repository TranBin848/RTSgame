# Đo tìm đường cho đội hình trong Unity DOTS

## Kết luận dùng khi viết báo cáo

Trong thí nghiệm trên lưới 128 × 128 ở Unity Editor, khi 16 quân nhận lệnh cùng lúc và phải vòng một bức tường, trung vị thời gian của lần cập nhật GameplaySimulationSystem xử lý lệnh giảm từ 64,03835 ms xuống 1,15895 ms (98,19%). Chỉ áp dụng Generation Stamp cho cùng tình huống cho trung vị 64,75670 ms, cao hơn nhẹ so với 64,03835 ms. Mức giảm lớn trong tình huống này chủ yếu đến từ việc dùng chung trường khoảng cách. Với 16 lệnh ngắn, hệ thống không dựng trường và trung vị giảm từ 2,42685 xuống 0,36930 ms. Kết quả phụ thuộc độ dài tuyến, hình dạng bản đồ và số quân cùng nhận lệnh.

![So sánh ba cấu hình cho 16 quân](Evidence/GroupPaths/median.svg)

Các con số chỉ áp dụng cho lần cập nhật mô phỏng có yêu cầu tìm đường. Không thể suy ra trực tiếp FPS WebGL, mức sử dụng CPU toàn máy hoặc tốc độ cả trận. Đơn vị phân tích là một lần cập nhật gồm cả lô lệnh, không phải một đơn vị quân.

## Cơ chế và phạm vi

Trước thay đổi, mỗi yêu cầu A* xóa ba mảng int dài V ô (Costs, Parents, HeapPositions). Với 16 yêu cầu trên 16.384 ô, riêng phần này gán 786.432 phần tử, tương ứng 3 MiB dữ liệu ghi theo kích thước kiểu. Đây là phép tính số phần tử, chưa đo lưu lượng bộ nhớ vật lý. Mỗi lính đã có ô đích riêng từ GameManager.MoveSelectedUnits. FlowFieldJob cho quái và cơ chế tránh nhau vẫn giữ nguyên.

1. **Generation Stamp.** GameplayPathJob.BeginSearch tăng thế hệ cho từng lần tìm. Khi mở ô lần đầu ở thế hệ hiện tại, khởi tạo trạng thái heap, chi phí và cha của ô đó. Dữ liệu cũ không được dùng nếu dấu khác. Khi chạm int.MaxValue, xóa dấu trước khi quay lại 1. Chi phí khởi tạo thông thường phụ thuộc số ô đã chạm. A* vẫn tìm bốn hướng, trọng số 1, Manhattan và heap nhị phân. Tình huống xấu nhất vẫn O(V log V) trên lưới bốn hướng.
2. **Flow Field cho quân.** Trong một tick, xét yêu cầu đang di chuyển, còn sống, cần tính đường. Chỉ Soldier, Archer và Monk đang nhận lệnh người chơi, không có nhiệm vụ hay mục tiêu tấn công, cách đích từ 16 bước Manhattan, mới được xét. Từ ứng viên đầu, tìm ít nhất 4 ứng viên tính cả chính nó, đích cách ô neo tối đa 8 ô theo Chebyshev. Xét trong PathBudget mặc định 16. Tiêu chí dựa vào đích gần nhau trong lô, không có ID nhóm bắt buộc. Không ghép dân, cừu hoặc AI địch. Một nhóm đến sau có thể phải dùng A* nếu ứng viên đầu không tạo được nhóm.
3. **BFS ngược.** Từ đích neo đã giải quyết ô bị chặn, duyệt các ô đi được, ghi số bước tối thiểu D. Tái dùng Heap làm hàng đợi. Nếu đích gần về tọa độ nhưng cách trên 16 bước theo D hoặc bị ngăn cách, có thể dựng trường thứ hai khi phía đó còn ít nhất 4 yêu cầu phù hợp. Tối đa hai trường mỗi tick. Không giữ đường cũ qua lần cập nhật lưới. Mỗi trường tốn O(V) thời gian. Mảng dấu và hai vùng chi phí dùng thêm 3 × V × 4 byte, tức 192 KiB cho bản đồ này, cộng bộ đếm và quản lý container. Không tạo trường riêng cho từng lính.
4. **Giữ vị trí đội hình.** Với trường hợp hợp lệ, chọn ô kề giảm D một đơn vị, ưu tiên gần đích riêng theo Manhattan và kiểm tra bán kính bằng Fits. Trong 12 ô cuối nếu D hiện tại không lớn hơn khoảng cách Manhattan còn lại cộng D đích, thử bước giảm Manhattan. Không cắt chéo. Chỉ nhận tuyến đi trọn tới ô riêng với độ dài không quá L + floor(L/20), L = max(Manhattan, D đầu − D đích). L là cận dưới của số bước trên lưới. Khi đích thực nằm lệch tâm ô vẫn phải qua CanFinishDirectly. Giới hạn 5% nói về số bước tới ô, không áp dụng cho quãng đường thực sau steering hoặc điểm click bị chặn.
5. **Dự phòng.** Nếu không đạt, xóa phần đường thử rồi chạy A*. Khi có trường hợp lệ, h = max(Manhattan, |D hiện tại − D đích|) theo bất đẳng thức tam giác, ưu tiên g lớn hơn khi f bằng nhau. Lưới cho BFS bỏ qua bán kính nên chi phí của nó không vượt chi phí trên lưới có thêm ràng buộc bán kính. Worker vẫn giữ TryChopContact và logic thử lại. Đích không tới được vẫn có thể tạo đường một phần như trước.
6. **Tích hợp.** [GameplayActorJobs.cs](../../../Assets/Game/DOTS/Runtime/GameplayActorJobs.cs) chứa thuật toán. [GameplaySimulationSystem.cs](../../../Assets/Game/DOTS/Runtime/GameplaySimulationSystem.cs) cấp phát và thu hồi NativeArray theo vòng đời ConfigureGrid, báo LastPathStats sau Dependency.Complete. Không lưu bộ nhớ tạm vào checkpoint. [SaveCodec.cs](../../../Assets/Game/SaveLoad/Core/SaveCodec.cs) nhận dấu nội dung v13 ngay trước thay đổi. Không thêm dữ liệu bắt buộc vào bản lưu. Chưa kiểm tra tải mọi phiên bản cũ.

## Thiết kế thí nghiệm

- Nền mã trước thay đổi là e8759d59 trên main. Workspace có thay đổi xây dựng và lưu trận chưa commit từ trước. Không tạo công trình và không lưu trận trong thí nghiệm. Unity MCP chạy bên ngoài Play Mode trong World riêng. [Cấu hình máy](Evidence/GroupPaths/final/environment.txt) ghi Unity 6000.3.11f1, Editor Windows 11, i5-11300H, 8 luồng logic, 7 job worker, RAM 16179 MB, GTX 1650, BurstEnabled=True, đích build WebGL. Manifest dùng Burst 1.8.29, Entities 1.4.8, Mathematics 1.3.3. Job tìm đường là IJob tuần tự. Cờ Burst của Editor chưa xác minh từng lần gọi đã chạy mã máy Burst.
- **A / reset** tái tạo thao tác xóa cả ba mảng và A* cổ điển trong cùng mã đo. **B / stamp** chỉ bật Generation Stamp. **C / shared** dùng chính sách đầy đủ và được quyền bỏ qua trường. Hai công tắc chỉ có trong UNITY_EDITOR. A dùng chung phần đếm và nhánh kiểm tra mới nên không phải binary cũ. Đây là so sánh có kiểm soát, không dùng lần đo thăm dò ban đầu làm mẫu A.
- Mỗi tổ hợp địa hình và số quân có một World riêng. Ô kích thước 1, gốc (0,0), tốc độ 4, bán kính 0,2, máu 100. Với lính i đánh số từ 0, c = i mod 4 và r = floor(i/4). Xuất phát tại tâm ô (14+c,14+r). Mỗi lần gọi Stop và SetDestination trước đồng hồ, đặt bước thời gian 1/60 s. Chỉ gọi sim.Update một lần, không chạy swarm, render hoặc đi qua các waypoint giữa hai lần cấp lệnh. Thời gian đo bao gồm các job gameplay khác và chờ hoàn tất, không tách riêng chi phí của GameplayPathJob.
- **short** tới (22+c,19+r), 13 bước. **open** tới (109+c,19+r), 100 bước. **wall** cùng đích với open, chặn x=64 và y từ 0 đến 93, đường tối ưu 250−2r bước. **split** chặn x=111 và y từ 0 đến 31, hai cột đích bên phải dịch thêm một ô. Chỉ chạy split cho 16 lính.
- 10 tổ hợp × 3 cấu hình × 30 lượt = 900 mẫu chính thức mỗi đợt. Bỏ 6 lần làm nóng mỗi cấu hình mỗi tổ hợp. Đổi thứ tự theo cả 6 hoán vị, lặp 5 chu kỳ. Stopwatch 10.000.000 tick/s. Lưu cả tick và ms. GC.GetAllocatedBytesForCurrentThread chỉ đo cấp phát managed trên luồng gọi, không bao gồm bộ nhớ native hay luồng khác. Cả 900 mẫu cuối có chênh lệch bộ đếm này bằng 0.
- Trung vị là trung bình hạng 15 và 16 khi sắp tăng. P95 là hạng ceil(0,95 × 30) = 29. Độ lệch chuẩn mẫu chia cho 29. Phần trăm giảm = 100 × (1 − trung vị C / trung vị A). Các số trong bảng làm tròn, dùng CSV khi tính lại. 30 lần trong một phiên phụ thuộc môi trường máy và không phải 30 phiên độc lập.

## Kết quả cuối

Mỗi cột thời gian ghi trung vị / P95 theo ms. Cột cuối ghi số trường / số quân dùng trực tiếp / số lần A* trung bình ở cấu hình C.

| Bản đồ | Quân | A | B | C | Giảm C so với A | Trường / trực tiếp / A* |
|---|---:|---:|---:|---:|---:|---:|
| Đường ngắn | 1 | 0.2584 / 0.6374 | 0.1303 / 0.3242 | 0.1318 / 0.2945 | 48.97% | 0 / 0 / 1 |
| Đường ngắn | 4 | 0.7657 / 1.4874 | 0.1974 / 0.3887 | 0.1953 / 0.3227 | 74.49% | 0 / 0 / 4 |
| Đường ngắn | 16 | 2.4268 / 3.2731 | 0.3595 / 0.5984 | 0.3693 / 0.5921 | 84.78% | 0 / 0 / 16 |
| Đường dài, trống | 1 | 0.4612 / 1.0312 | 0.3221 / 0.6425 | 0.3260 / 0.6619 | 29.33% | 0 / 0 / 1 |
| Đường dài, trống | 4 | 1.7918 / 3.1492 | 1.2979 / 2.5357 | 0.6859 / 1.3542 | 61.72% | 1 / 4 / 0 |
| Đường dài, trống | 16 | 6.5096 / 10.6929 | 3.9317 / 5.9210 | 0.9811 / 1.7173 | 84.93% | 1 / 16 / 0 |
| Vòng tường | 1 | 3.5501 / 7.0130 | 3.5654 / 6.6558 | 3.4922 / 5.9325 | 1.63% | 0 / 0 / 1 |
| Vòng tường | 4 | 18.9202 / 26.2143 | 18.4743 / 24.9165 | 1.0364 / 1.5717 | 94.52% | 1 / 4 / 0 |
| Vòng tường | 16 | 64.0383 / 82.9528 | 64.7567 / 83.8918 | 1.1589 / 1.9372 | 98.19% | 1 / 16 / 0 |
| Đích bị chia đôi | 16 | 19.4060 / 29.6050 | 16.0927 / 25.4595 | 2.3763 / 4.9566 | 87.76% | 2 / 15 / 1 |

Trên bản đồ vòng tường 16 quân, 30/30 mẫu A và 0/30 mẫu C vượt 16,67 ms. Với đích bị chia đôi, lần lượt là 19/30 và 0/30. Đây là mốc tham chiếu chi phí của tick có lệnh, không phải số khung hình bị mất. Trên tuyến một quân vòng tường, chênh A và C chỉ khoảng 1,63%. B cũng có trường hợp chậm hơn A. Khi C không dựng trường, chênh giữa B và C có thể do nhiễu đo.

**Thử nghiệm trước khi tách trường.** Phiên pilot chỉ dùng tối đa một trường và cho đích ở xa theo chi phí BFS tiếp tục dùng trường đó. Ở split, 8/16 quân phải quay lại A*. Trung vị B là 17,1585 ms, C là 22,4842 ms. Sau khi tách trường, trong phiên cuối B là 16,0927 ms, C là 2,37625 ms với 15/16 quân dùng trực tiếp. Nên so sánh các cấu hình trong cùng phiên vì thời gian nền khác nhau. Pilot chỉ là số liệu phát triển, không gộp vào 900 mẫu cuối.

## Kiểm tra tính đúng và giới hạn

- [249/249 kiểm thử Edit Mode DOTS](Evidence/GroupPaths/tests.csv) qua trong workspace. Bao gồm bốn ca mới trong [GameplaySimulationTests.cs](../../../Assets/Game/DOTS/Tests/Editor/GameplaySimulationTests.cs) cho đổi lưới sau gỡ tường, dùng A* khi tường chia một nhóm nhỏ, hai trường cho hai nhóm và tái dùng dấu qua nhiều tick với ngân sách 2. Bộ kiểm thử gồm cả thay đổi khác đang có trên máy. Không công bố đây là số test của bản Web.
- [Đối chiếu BFS độc lập](Evidence/GroupPaths/routes.csv) dùng Random(789), 60 bản đồ 32 × 32, xác suất chặn mỗi ô 24% trước khi mở các ô xuất phát và đích. 10 bản đồ cuối thêm vách chặn toàn bộ tại x=16. Mỗi bản đồ có 16 lệnh. Kiểm tra mọi waypoint trong biên, không đi qua ô chặn, mỗi bước tối đa 1 ô Manhattan. Không đếm trùng tọa độ click cuối. Trong 800 tuyến có lời giải, cả 800 đến đúng ô, 799 bằng độ dài BFS (99,875%), duy nhất bản đồ 3 quân 8 đi 45 thay vì 43 bước (+4,65%). 265/800 dùng trực tiếp trường. Trong 160 trường hợp bị ngăn cách, không có đường nào xuyên tường tới đích. Chi phí chuẩn -1 nghĩa là không thể đến. Hai cột cuối lặp thông tin của lô, chỉ cộng một lần mỗi map.
- [Kiểm tra di chuyển thực trong ECS](Evidence/GroupPaths/march.csv) cho 16 lính tốc độ 6 đi quanh tường như wall. Cấp lệnh một lần, kiểm tra vị trí từng tick ở 60 Hz mô phỏng, không có địch. Cả 16 dừng đúng ô đích với sai số dưới 0,2 ở tick 2517, tức 41,95 giây mô phỏng. Không đi xuyên ô chặn, 1 trường và 0 lần A* trong toàn lượt. Không mô phỏng va chạm chiến đấu hay trình bày GameObject.
- Không bảo đảm đường ngắn nhất tuyệt đối cho chế độ dùng chung. Lưới lớn nhưng lệnh ngắn gần ngưỡng 16 vẫn có thể tốn chi phí dựng trường. Giới hạn 16 là số yêu cầu, chưa giới hạn số ô duyệt mỗi tick. Chưa đo ở WebGL, CPU 100%, cuối chiến dịch, vật cản thay đổi liên tục hoặc nhiều nhóm không liên quan. Cần đo riêng cả bản phát hành và hành vi nhiều vòng chơi trước khi suy rộng.

## Tái lập

1. Mở đúng Editor, đợi biên dịch, thoát Play Mode. Chạy Edit Mode assembly RTS.DOTS.Tests qua Unity MCP tests-run. Báo cáo XML của Unity có trong thư mục LocalLow/DefaultCompany/RTSgame2026. Dùng các thuộc tính fullname, result, duration của test-case để xuất bảng kiểm thử.
2. Dùng Unity MCP csharp-exec chế độ full class, lần lượt gửi nguyên nội dung [NavBench.cs](../../../Tools/NavBench.cs), [CheckNav.cs](../../../Tools/CheckNav.cs) và [MarchNav.cs](../../../Tools/MarchNav.cs). Tên lớp trùng tên file, phương thức Run, timeout 100 giây. Script trả đường dẫn mới trong Temp. Đo khi máy không chạy build. Không đưa các script này vào Assets.
3. Chạy PowerShell `./Tools/SummarizeNav.ps1 -Folder 'Temp/Nav-YYYYMMDD-HHMMSS'` với thư mục của lần đo. [Mã tổng hợp](../../../Tools/SummarizeNav.ps1) tạo summary.csv. Đối chiếu [900 mẫu cuối](Evidence/GroupPaths/final/timings.csv), [thống kê cuối](Evidence/GroupPaths/final/summary.csv), [900 mẫu pilot](Evidence/GroupPaths/pilot/timings.csv) và [thống kê pilot](Evidence/GroupPaths/pilot/summary.csv). Bảo quản mỗi phiên ở thư mục riêng. Để tái lập số đo chính thức dùng bản mã kèm tài liệu này. Pilot lưu dữ liệu gốc của bước trung gian, không phải chế độ có thể bật trong Player.
4. Cột order là thứ tự chạy trong vòng, elapsed_ticks là số nhịp Stopwatch, steps_sum là tổng bước tới các ô đích, max_extra là độ dài dư lớn nhất so với công thức của bản đồ. Xem full precision ở dữ liệu gốc.

Nguồn phương pháp gồm [Hart, Nilsson và Raphael, 1968, A*](https://doi.org/10.1109/TSSC.1968.300136), [Red Blob Games, Flow Field Pathfinding](https://www.redblobgames.com/pathfinding/tower-defense/) và [Unity Jobs](https://docs.unity3d.com/6000.0/Documentation/Manual/job-system-overview.html). Các ngưỡng và kết quả số ở đây là của dự án.

## Demo đối chứng hành quân trong Editor

Trước đây NavBench đo tick ra lệnh và MarchNav kiểm tra một đội đi vòng tường. [FormationComparison.cs](../../../Assets/Game/DOTS/Editor/FormationComparison.cs) bổ sung đối chứng đến khi cả đội dừng, phát lại hai quỹ đạo theo cùng đồng hồ và thử đổi lưới giữa đường. Công cụ chỉ nằm trong Editor, giữ nguyên thuật toán trong GameplayActorJobs.cs và cấu hình trận thật.

Thoát Play Mode, mở **RTS → DOTS → Formation comparison** và bấm **Đo cả 3 bản đồ và xuất CSV**. Chọn bản đồ, kéo thanh thời gian hoặc phát lại từ đầu. Ở bản đồ thứ ba, tua qua giây 3 để xem đội đổi hướng. Ô xám bị chặn, xanh lá là vị trí đích. Bên trái chạy A* riêng với BenchmarkNoField bật, bên phải dùng trường chung có A* dự phòng. Cả hai giữ generation stamp. Số dưới hình là kết quả cuối lượt.

Mỗi lượt dùng World riêng trên lưới 64 × 32, 16 Soldier xếp 4 × 4, tốc độ 6, bán kính 0,2, dịch 51 ô theo trục x. Cầu chỉ mở hàng 15 và 16 qua cột 30–33. Kịch bản chặn đường đóng các hàng 0–25 của bốn cột này tại tick 90. ConfigureGrid đánh dấu lại đường của quân đang đi mà không cần phát lệnh mới. Kiểm tra từng tick, dừng nếu tâm quân ra ngoài lưới hoặc vào ô cấm. Đến đích yêu cầu Moving bằng 0 và cách đúng vị trí dưới 0,2. Hết 750 tick sẽ báo số quân thực sự đến. Mỗi giây mô phỏng có 30 tick.

Mỗi lần đo chạy nóng cả hai chế độ trên đồng trống và cập nhật một tick trước khi ra lệnh trong từng World. Stopwatch bao quanh GameplaySimulationSystem.Update, gồm các bước gameplay khác, không gồm ConfigureGrid, đọc vị trí, ghi CSV hay vẽ. P95 lấy hạng làm tròn lên của 95% số tick mỗi lượt. Console chỉ tới Temp/Formation-… chứa ticks.csv và summary.csv. Có thể gọi FormationComparison.Run() qua Unity MCP.

### Đối chứng ngày 31/12/2026

Unity 6000.3.11f1, i5-11300H, Burst bật. [30 lượt từ 5 lần chạy](Evidence/GroupPaths/formation.csv). Mỗi cặp số ghi A* riêng trước và trường chung sau. Thời gian xử lý lấy trung vị 5 lần của từng chỉ số.

| Bản đồ | Tick nhận lệnh (ms) | Tick đổi đường (ms) | P95 cả lượt (ms) | Cả đội đến (giây mô phỏng) |
|---|---:|---:|---:|---:|
| Đồng trống | 0,3523 / 0,2023 | — | 0,0897 / 0,0879 | 8,60 / 8,60 |
| Cầu hẹp | 0,5548 / 0,1902 | — | 0,0833 / 0,0825 | 8,97 / 8,97 |
| Chặn đường | 0,3614 / 0,1916 | 1,9611 / 0,6044 | 0,0924 / 0,0835 | 12,87 / 13,10 |

Cả 30 lượt đạt 16/16, không phát hiện tâm quân ở ô cấm. Khi chặn đường, bản dùng trường chung có tổng 24 lượt đi theo trường và 8 lượt tìm A* qua hai lần lập đường. Chi phí tick đổi đường giảm khoảng 69%, đổi lại đội đến muộn 7 tick. P95 cả lượt ít phản ánh các đỉnh hiếm này. Mẫu nhỏ và thứ tự hai chế độ cố định theo bản đồ. Chưa đo FPS WebGL, giao chiến, va chạm toàn thân hoặc bản đồ seed thực tế. Hướng tiếp theo là đảo thứ tự qua nhiều lần và đo lại trên Player trước khi suy rộng.
