# Đề bài bổ sung khóa luận Unity RTS — dành cho trợ lý viết báo cáo

## Yêu cầu của tác giả

Hãy đọc bản Word **Khoa-luan-Chuong-1-7.docx** và viết các đoạn bổ sung có thể chèn trực tiếp vào khóa luận. Trọng tâm là giải thích sự đánh đổi giữa chi phí tính đường, chất lượng tuyến và thời điểm cả đội tới đích. Giữ giọng văn học thuật tiếng Việt, thuật ngữ, ký hiệu, quy cách trích dẫn và cách đánh số hiện có. Viết thành đoạn văn hoàn chỉnh, có bảng hoặc công thức khi cần, tránh lặp nội dung bản gốc.

Nếu có quyền truy cập dự án, đọc các nguồn bên dưới trước khi viết. Nếu chỉ nhận được tệp Markdown này, hãy viết bản nháp độc lập dựa trên số liệu được tóm tắt, ghi rõ phần nào chưa đối chiếu với bản gốc. Nếu nhận cả HTML báo cáo, so sánh tiêu đề, bảng, hình, công thức và trích dẫn giữa hai bản. Hiện chưa xác định được HTML báo cáo trong dự án. Các trang giới thiệu game và trang chạy WebGL có mục đích khác.

**Đầu ra mong muốn**

1. Bảng ngắn ghi vị trí chèn, lý do bổ sung và nguồn dùng để kiểm tra.
2. Nội dung hoàn chỉnh cho các mục có đủ bằng chứng, ưu tiên phần phân tích dưới đây. Giữ số mục cũ khi có thể.
3. Một phần riêng về thiết kế thí nghiệm tiếp theo. Chỉ đưa vào hướng phát triển nếu chưa có kết quả. Không tạo số liệu, biểu đồ kết quả, mã commit hay tài liệu tham khảo giả.
4. Nếu được yêu cầu xuất Word, tạo bản sao, giữ bản gốc, cập nhật mục lục và tham chiếu chéo, kiểm tra bảng, hình, công thức và ngắt trang. Nếu chỉ được yêu cầu viết, trả nội dung để tác giả duyệt. Không tự sửa Unity hay chạy lại thí nghiệm khi nhiệm vụ chỉ là biên soạn.

## 1. Bối cảnh và nguồn đối chiếu

Dự án RTSgame2026 dùng Unity, ECS/DOTS và Job System. Ba câu hỏi ở mục 1.3 lần lượt liên quan đến tính nhất quán khi đơn vị đổi nhiệm vụ, chi phí lập đường cho nhiều đơn vị và khả năng tới đúng đích với độ dài gần tối ưu. Giữ ba câu hỏi này làm trục lập luận.

Các đường dẫn sau tính từ thư mục gốc dự án. Bản Word nằm tại `Outputs/Thesis/Khoa-luan-Chuong-1-7.docx`. Gọi thư mục `Outputs/Thesis/Evidence-06/` là thư mục bằng chứng.

| Nguồn | Phạm vi dùng |
|---|---|
| README.md, environment.txt, local-files.txt, summarize.py | Cấu hình máy, phạm vi đo, cách tổng hợp và giới hạn tái lập |
| tests.csv, maps.csv, timings.csv | Kiểm thử chức năng, sinh bản đồ, chi phí cập nhật khi có lệnh |
| routes.csv, CheckNav.cs | 3.200 yêu cầu trên lưới thử, đối chiếu BFS ở mục 6.5 |
| march.csv, ThesisMarch.cs | Hành quân 16 lính ở mục 6.6, 20 cặp mỗi bố cục. Loại các tệp pilot khỏi tập chính |
| Extension/scale.csv, Extension/ThesisScale.cs, Extension/analyze.py | 576 lượt, 34.560 yêu cầu, 2.544 bản ghi cập nhật ở mục 6.7 |
| Extension/atlas.csv, Extension/routes.csv, Extension/AtlasRoutes.cs | Lớp địa hình FourFrontiers, 256 cặp đầu–đích chạy hai cấu hình, tổng 512 tuyến ở mục 6.8 |

Đối chiếu thêm `Assets/Game/DOTS/Runtime/GameplayActorJobs.cs`, `GameplaySimulationSystem.cs` cùng thư mục, `Tools/NavBench.cs` và `Docs/Modules/GameExperience/ItchWeb.md`. Công cụ `Assets/Game/DOTS/Editor/FormationComparison.cs` dùng để minh họa phát lại. Không trộn bộ đo thử năm lần của công cụ này với 20 cặp trong mỗi bố cục của báo cáo. Theo bản Word, bảng WebGL là Bảng 6.14. README đợt đầu còn gọi là Bảng 6.10, cần đối chiếu theo nội dung bảng.

Đợt ngày 02/01/2027 dùng Unity Editor 6000.3.11f1. Mốc ban đầu là `6e4ca771`, phần mở rộng là `edb87f1f`. Cả hai có thay đổi cục bộ chưa commit. Danh sách đường dẫn thay đổi không đủ khôi phục chính xác phiên bản đo. Hồ sơ WebGL ở mốc `374a541e` là phiên bản khác, chỉ dùng làm bằng chứng tích hợp.

## 2. Những phần có thể viết ngay

### Chương 1 và 7 — Đóng góp và giới hạn

Viết một đoạn ở cuối mục tiêu nghiên cứu và một đoạn tổng hợp ở mục 7.3. Nêu rõ tác giả đã tổ chức việc dùng chung trường khoảng cách cho nhóm có đích riêng, kiểm tra đường ứng viên bằng cận dưới và chuyển sang A* khi cần. Phân biệt thuật toán nền đã có trong tài liệu với quyết định thiết kế, tích hợp và thực nghiệm của tác giả. Không tuyên bố phát minh A*, BFS hoặc Flow Field.

Với câu hỏi thứ nhất, mục 6.2 đã đối chiếu số dư, hàng mang theo, thống kê và sự kiện giao hàng. Mục 7.2.1 thừa nhận chưa đo phản hồi hiển thị trên HUD. Giữ giới hạn đó trong kết luận.

### Chương 2, 4 và 5 — Liên hệ lý thuyết với mã nguồn

- Bổ sung bảng nghiên cứu liên quan theo các cột công trình, vấn đề, phương pháp, giả định và khác biệt với đề tài. Bản thảo có 9 tài liệu tham khảo. Chỉ bổ sung nguồn đã đọc và xác minh thông tin xuất bản. Ưu tiên điều hướng đám đông, tránh va chạm, đánh giá bản đồ và phương pháp thực nghiệm.
- Giải thích vòng đời vùng nhớ dùng lại, thời điểm cập nhật lưới, đánh dấu yêu cầu tìm lại đường và giới hạn số yêu cầu mỗi bước. Phân biệt giới hạn số yêu cầu với giới hạn số ô được duyệt.
- Phân tích chi phí theo số đỉnh V, số cạnh E, số yêu cầu k, số trường được dựng và số yêu cầu phải quay về A*. Tách chi phí dựng trường BFS, lần theo trường, tìm kiếm dự phòng, lưu tuyến và bộ nhớ tạm. Nêu các giả định về lưới, heap và tái sử dụng bộ nhớ. Không đồng nhất độ phức tạp lý thuyết với số mili giây đã đo.
- Duy trì ký hiệu A là A* khởi tạo lại vùng nhớ, B là A* dùng Generation Stamp và C là trường chung kết hợp A* dùng Generation Stamp. So A với B để xem ảnh hưởng cách khởi tạo, so B với C để xem ảnh hưởng cơ chế dùng chung. Tránh nhầm cấu hình B với giới hạn B trong công thức (2.7).

### Mục 6.5.2 — Vì sao năm tuyến dài thêm đúng hai bước?

Đây là điểm có thể bổ sung bằng dữ liệu hiện có. Trong 3.200 yêu cầu, BFS xác định 496 trường hợp vô nghiệm và 2.704 trường hợp có đường. Phân bố dưới đây lấy từ cột reference_steps của routes.csv ở thư mục bằng chứng gốc.

| Số bước tối ưu | Số yêu cầu có đường |
|---:|---:|
| 43 | 2.370 |
| 45 | 242 |
| 47 | 66 |
| 49 | 26 |
| Tổng | 2.704 |

Có 2.699/2.704 tuyến tối ưu. Năm ngoại lệ đều đi 45 bước thay vì 43, tăng 2/43 ≈ 4,65%. Các cặp (map, unit) đánh số từ 0 là (6, 13), (7, 13), (7, 15), (49, 12), (146, 15).

Phát triển lập luận sau thành một đoạn sau phần liệt kê ngoại lệ. Trên lưới bốn hướng, mỗi bước sang ô kề làm đổi tính chẵn lẻ của tổng tọa độ x + y. Hai đường có cùng điểm đầu và cuối vì thế có độ dài cùng tính chẵn lẻ. Sau khi loại các điểm trùng ô, chênh lệch dương nhỏ nhất là hai bước. Với cận dưới L = 43, công thức (2.7) cho phép tối đa 43 + floor(43/20) = 45 bước. Điều này giải thích vì sao mức tăng hai bước phù hợp với quy tắc chấp nhận. Muốn biết nguyên nhân lựa chọn từng tuyến cần thêm dấu vết thực thi.

Khoảng 87,65% số cặp có lời giải có độ dài tối ưu 43. Toàn bộ độ dài tối ưu trong mẫu nằm từ 43 đến 49. Vì vậy, chưa thể kết luận ngưỡng 5% phù hợp cho mọi khoảng cách. Không áp dụng lập luận chẵn lẻ cho chuyển động liên tục hoặc lưới có bước chéo.

### Mục 6.6 — Vì sao tính đường nhanh hơn nhưng đến muộn hơn?

Dùng march.csv của đợt chính. Mỗi bố cục có 20 cặp B và C. Mỗi đội có 16 lính, mô phỏng 30 bước mỗi giây.

| Bố cục | B hoàn thành (tick) | C hoàn thành (tick) |
|---|---:|---:|
| Đồng trống | 258 | 258 |
| Cầu hẹp | 269 | 269 |
| Chặn đường tại tick 90 | 386 | 393 |

Trong cả 20 cặp chặn đường, C hoàn thành muộn hơn đúng 7 tick, tương đương khoảng 0,23 giây mô phỏng. Tại tick 90, trung vị thời gian cập nhật giảm 78,15% khi chuyển từ B sang C. Trung vị hiệu theo cặp là 2,4484 ms, còn hiệu hai trung vị là 2,59705 ms. Giữ đúng tên của từng phép tính. Không diễn giải 78,15% thành mức tăng FPS hoặc mức giảm thời gian hoàn thành hành quân.

B chạy tổng cộng 32 lượt A*. C dựng hai trường, chấp nhận trực tiếp 24 yêu cầu và chạy 8 lượt A*. Độ dài quỹ đạo, thời gian chờ và tương tác giữa các lính là các giả thuyết cần kiểm tra. Chưa đủ dữ liệu để xác định nguyên nhân chậm 7 tick. Hai mươi lần lặp cùng tình huống cho thấy tính lặp lại trong phép thử, không đại diện cho 20 địa hình độc lập.

### Mục 6.7–6.9 và phụ lục — Phạm vi kết luận

Phân biệt thời điểm toàn đội có đường ở phép thử đến 128 quân với thời điểm toàn đội dừng đúng đích ở phép thử 16 quân. Giữ cách tính bootstrap theo cặp trong mục 6.7. Không gộp tỷ lệ tối ưu của 512 tuyến FourFrontiers với 3.200 yêu cầu trên lưới ngẫu nhiên. Bốn seed 0, 1, 7 và 1543 chỉ kiểm tra lớp địa hình tĩnh, chưa bao gồm toàn bộ cây, công trình và đơn vị di động.

Bổ sung phụ lục ánh xạ câu hỏi nghiên cứu → phép thử → tệp dữ liệu → bảng/hình → giới hạn. Ghi rõ phiên bản, seed, bước thời gian, thứ tự chạy, số lượt làm nóng và quy tắc loại dữ liệu. Các đợt mới nên dùng mốc mã nguồn sạch hoặc lưu đầy đủ phần thay đổi cùng cấu hình.

## 3. Đề xuất thí nghiệm Unity tiếp theo — chưa có kết quả

Nếu chưa chạy, trình bày ngắn gọn ở mục 7.4. Khi có dữ liệu mới, chuyển phần tương ứng sang Chương 5 và 6, cập nhật kết luận, đánh số lại bảng và hình. Ưu tiên ba thí nghiệm đầu.

### 3.1. Truy vết hành quân và ùn tắc

Trước tiên lặp lại đúng bố cục chặn đường ở mục 6.6. Ghi theo từng lính và tick các trường mã đơn vị, vị trí, thời điểm nhận lệnh, có đường, đến đích, độ dài tuyến, quãng đường thực, thời gian gần như đứng yên khi còn lệnh, số lần đổi tuyến và khoảng cách tới đích. So sánh lính về cuối giữa B và C. Tách dữ liệu truy vết khỏi lượt đo thời gian để tránh chi phí ghi log làm sai kết quả.

Vẽ biểu đồ thời điểm đến theo đơn vị và bản đồ nhiệt mật độ có cùng thang màu. Xác định ngưỡng đứng chờ trước khi đo. Chỉ gọi là ùn tắc khi có bằng chứng tương tác giữa đơn vị. Nếu cần, chạy lại theo từng lính đơn lẻ để phân biệt đường vòng với tác động đám đông. Mở rộng dần lên 32, 64, 128, 256 lính nếu bố cục đủ chỗ. Thử cầu hẹp, hai nhóm ngược chiều, giao nhau và vật cản xuất hiện giữa đường. Báo cả tỷ lệ đến đích, số lượt hết thời gian và số lần chồng lấn.

### 3.2. Phân tích độ nhạy tham số

So sánh mức cho phép vượt cận dưới 0%, 2%, 5%, 10%, 15%. Chọn độ dài tuyến đa dạng, đặc biệt quanh các mốc thay đổi do làm tròn. Kiểm tra riêng ngưỡng lập nhóm và khoảng cách hành quân tối thiểu. Giữ nguyên các biến khác trong từng phép so sánh. Ghi thời gian cập nhật, tỷ lệ đi trực tiếp theo trường, số lượt A* dự phòng, tỷ lệ tới đích, độ dài dư so với BFS và thời gian cả đội hoàn thành. Dùng đồ thị thể hiện chi phí và chất lượng tuyến. Không chọn ngưỡng tốt nhất từ một bản đồ duy nhất.

### 3.3. Điều hướng thích ứng

Cấu hình C đã có điều kiện chọn trường và A* dự phòng. Các giá trị cần đối chiếu trong GameplayActorJobs.cs gồm GroupThreshold = 4, MinTrip = 16, SlotSpread = 8, SplitDistance = 16 và giới hạn phần dư floor(L/20). Chỉ gọi cấu hình D là cải tiến mới khi quy tắc khác C được mô tả rõ và đã hiện thực.

D có thể ước lượng lợi ích dựng trường từ số yêu cầu đủ điều kiện, khoảng cách và độ phân tán đích. Dùng tập seed hiệu chỉnh riêng, khóa quy tắc rồi đánh giá trên seed chưa dùng. So D với C trên cùng đầu vào, đảo thứ tự chạy theo cặp, tính cả chi phí ra quyết định. Duy trì kiểm tra tính hợp lệ và cơ chế A* dự phòng. Báo cả trường hợp D chậm hơn hoặc làm giảm chất lượng tuyến.

### 3.4. Đối chứng WebGL

Tạo hai bản B và C từ cùng mốc, chỉ khác lựa chọn thuật toán. Cờ BenchmarkNoField hiện nằm trong UNITY_EDITOR, cần cơ chế cấu hình riêng cho bản đo Player và kiểm tra bộ đếm để xác nhận đúng chế độ. Phát lại cùng seed, chuỗi lệnh, camera và độ phân giải qua nhiều phiên. Đo thời gian mô phỏng, frame time P95/P99, tỷ lệ khung vượt ngưỡng và độ trễ từ lệnh đến phản hồi. Ghi bộ nhớ, GC khi công cụ hỗ trợ. Tách số liệu trình duyệt khỏi thời gian hệ thống ECS.

### 3.5. Hai hướng bổ trợ khi còn thời gian

- **Phân bố tài nguyên.** Trên 1.000 seed dự kiến, đo khoảng cách theo đường đi tới vàng, cừu, cây và đối thủ, tài nguyên tiếp cận được, lối vào và điểm thắt. Có thể dùng CV = độ lệch chuẩn / trung bình khi trung bình dương. Biến thiên thấp chưa đủ chứng minh công bằng hoặc cân bằng trải nghiệm.
- **ECS đến HUD.** Theo dấu một giao dịch qua trạng thái hàng mang, ví, sự kiện và khung hình HUD cập nhật. Thử đổi nhiệm vụ, trú ẩn, lưu và tải lại giữa giao dịch. Kiểm tra cả số dư và phản hồi trùng lặp. Phần này giúp khép lại câu hỏi nghiên cứu thứ nhất.

## 4. Kiểm tra trước khi giao bản thảo

- Mỗi số liệu có đúng tệp, mẫu số, đơn vị và phạm vi đo. Phân biệt tick, giây mô phỏng và mili giây thực thi.
- Mỗi nhận định được phân loại rõ là kết quả quan sát, suy luận toán học, giả thuyết hay hướng phát triển.
- Mỗi công thức định nghĩa đủ ký hiệu. Mỗi bảng, hình có nguồn và được dẫn trong thân bài.
- Nếu thiếu nguồn, lập danh sách cần xác minh ở cuối bản nháp. Không tự điền kết quả chưa đo hoặc gắn trích dẫn chưa kiểm tra.
