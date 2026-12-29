# Màn ra mắt và chiến thuật của Four Rivals

## Ngoại giao khi một phe xuất hiện

Trước đây, các phe chuyển sang thù địch theo ngày và hiện thông báo ngắn. Ironmaw có lựa chọn trả 50 vàng để đình chiến tới bình minh. Màn ra mắt trong chiến dịch Four Rivals nay diễn ra vào ngày 1, 5, 10 và 15. Mỗi phe trung lập được bảo vệ đến khi người chơi trả lời trong màn ra mắt. Xem [lịch, điều kiện công thành và kết quả cân bằng](FourRivals-Day15-Balance.md).

Camera lia tới đồn thật trong bản đồ sinh theo seed. Cổng, lều, sân tập và điểm tiếp tế hiện lần lượt trong lúc zoom. Thủ lĩnh hiện chân dung, chào theo lời thoại của phe rồi hỏi người chơi có muốn hòa hoãn. **Offer peace** và **Stand firm** đều chuyển sang chiến tranh. Offer peace giữ trinh sát trong đồn thêm 25 giây mô phỏng để sứ giả đi về. Stand firm cho phe bắt đầu trinh sát ngay theo nhịp AI. Sau lời đáp, camera trả về vị trí và zoom ban đầu rồi trận tiếp tục.

Màn ra mắt chờ tutorial đầu trận, báo cáo bình minh, màn tạm dừng và cây công nghệ nhường quyền điều khiển. Khi đang chiếu, bộ điều khiển khóa camera, giữ thời gian/mô phỏng và chặn tương tác thế giới. Người chơi có thể làm quen với vị trí đồn qua cảnh, còn khám phá bản đồ và khả năng chọn mục tiêu sau cảnh vẫn phụ thuộc vào tầm nhìn của quân.

## Cách các phe giữ quân và xuất kích

| Phe | Ngưỡng cơ hội đánh úp | Tỷ lệ quân tối thiểu giữ đồn | Cách đọc thế trận |
|---|---:|---:|---|
| Wildfang | 0,55 | 40% | Dễ xuất quân hơn khi Spider thấy nhà chính bỏ trống. |
| Ironmaw | 0,60 | 50% | Thief dò căn cứ, một nửa quân ở lại giữ mỏ. |
| Reedhaven | 0,65 | 55% | Ưu tiên giữ vùng quân sự và chỉ đánh khi có lợi thế rõ. |
| Ashen Crown | 0,60 | 40% | Giữ nhóm phòng thủ từ quân số lớn của thành trì và dựa vào khiên từ Shrine. |

Trước đây cả bốn phe dùng ngưỡng 0,60 và giữ 40% quân. Sau thay đổi, khi điểm tiếp tế của một phe bị phá, phe đó dừng nhận dự trữ và giữ lại ít nhất 65% quân còn sống khi tính **đợt xuất kích mới**. Người chơi có thể phá tiếp tế trước để giảm áp lực về nhà chính, hoặc đợi quân địch rời đi rồi tấn công cổng. Quy tắc rút quân đang hành quân vẫn dựa vào sức khỏe lõi, tổn thất, thời hạn và đường đi.

## Tích hợp và lưu trận

- `EnemyWaveManager.RivalDiplomacy.cs` lấy phe đến lượt từ ngày, trạng thái thù địch và cổng còn sống. Cờ thù địch và nhật ký hiện có ghi lần tuyên chiến. Thời gian giữ trinh sát dùng `RivalScouting.NextSampleAt`, nên nạp checkpoint tiếp tục cùng thời hạn.
- `RivalDiplomacyView` dùng thẻ tutorial và các sprite đồn đã đăng ký, giữ nguyên Entity, cổng và collider. Tham số trình diễn là 1,25 giây lia và hiện công trình, 2,4 giây đọc lời đáp và 0,65 giây trở về, dùng thời gian thực.
- `SoftFog.shader` mở một vùng bán kính 8,5 đơn vị để nhìn cảnh. Bốn sprite của đồn nhận cờ trình diễn riêng trong `FootDepth.shader`. Texture và dữ liệu ô đã khám phá vẫn do hệ thống fog sinh như trước. Trạng thái hình ảnh và camera được khôi phục ở cuối cảnh.
- Lưu/tải được giữ đến khi kết thúc đoạn chiếu để checkpoint luôn bắt đầu từ góc camera chơi. Các bản ghi hiện có chứa đủ thời hạn và cờ thù địch. Preview hai phe vẫn dùng cống nạp, kể cả ca đình chiến tương thích đã có trong bản lưu.
- `EnemyWaveManager.RivalAmbush.cs` áp tỷ lệ giữ đồn vào phép đếm quân sẵn sàng vốn có. Điểm số vẫn xét trinh sát, phòng thủ, khoảng cách, đường đi và tin còn mới.

## Cách chạy và đo

1. Bắt đầu trận Four Rivals mới. Với **Start tutorial**, kiểm tra đợi tới Finish rồi mới xem Wildfang. Với **Skip tutorial**, Wildfang ra mắt vào ngày 1. Kiểm tra việc lia camera, hiển thị lều và hai câu trả lời.
2. Đi tới ngày 5, 10 và 15, đóng báo cáo bình minh trước khi xem từng phe. Thử lưu sau Offer peace và nạp lại, đối chiếu mốc trinh sát và xác nhận cảnh đã xem không phát lại. Thử đánh sớm một đồn để kiểm tra phe đó giữ trung lập và công trình vẫn nguyên máu.
3. Chạy `FourRivalsCampaignProbe` và `FourRivalsScoutCampaignProbe` bằng Unity MCP. Khi đo nhịp thắng bằng `ConquestTrial`, script giải quyết màn ra mắt theo Stand firm. Giữ seed, lối đánh và lựa chọn ngoại giao như nhau khi so sánh các lượt.
4. Khi đo hiệu năng, so sánh ngoài màn ra mắt trên cùng seed, độ phân giải và quân số bằng `RTS.RivalScouting`, `RTS.RivalAmbush` và thời gian khung hình. Ghi riêng cửa sổ lia camera. Chưa có số đo Player hoặc cân bằng nhiều seed sau thay đổi này.

## Kiểm chứng trong Editor

Unity MCP Play Mode seed 1543 đã đi qua tutorial đầu trận rồi kích hoạt đủ bốn màn bằng callback nút. Kiểm tra cả hai nhánh tuyên chiến, độ trễ trinh sát 25 giây qua checkpoint trong bộ nhớ và việc không phát lại cảnh đã xem. Sau cảnh Wildfang, camera và zoom trả về điểm ban đầu. Trong lúc đọc, đồng hồ và tick chiến đấu đứng yên, mặt nạ khám phá giữ nguyên. Ảnh Game View 1920 × 1080 xác nhận cổng, lều, sân tập, điểm tiếp tế và hai lựa chọn hiện cùng nhau tại đồn Wildfang.

Probe kiểm luật với sát thương có kiểm soát trên seed 1543 vẫn thắng theo thứ tự Ashen Crown → Reedhaven → Wildfang → Ironmaw. Lượt thử kiểm cắt tiếp tế, khiên Shrine và nạp lại checkpoint giữa trận.

Probe trinh sát seed 1543 xác nhận cả bốn trinh sát tự đến quan sát Town Hall. Bốn toán xuất quân lần lượt có 5, 8, 7 và 17 lính. Checkpoint giữ đủ bốn toán đang hoạt động sau khi nạp. Mẫu này tra luồng trinh sát và hành quân của cấu hình mới, không đo độ khó toàn trận.

[Chiến dịch](FourRivals-R3-Campaign.md) · [Tính điểm đánh úp](FourRivals-R2-Ambush.md) · [Tiếp tế](FourRivals-R4-Supply.md) · [Tutorial](../Tutorial/Architecture.md)
