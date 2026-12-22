# Hướng dẫn đầu trận

## Mục tiêu và phạm vi

Giúp người chơi mới thực hành ngay trên bản đồ của trận thật. Lệnh, chi phí, tài nguyên và công trình đều có hiệu lực trong trận. Giao diện dùng tiếng Anh, font Ticketing và avatar sẵn có để thống nhất với Main Menu. Không thay đổi jobs trong RTS.DOTS.

## Cách chạy và chỉnh nội dung

1. Mở MainMenu, chọn New Game, nhập seed hoặc để trống, chọn slot. Với slot đã có dữ liệu, xác nhận thay thế trước khi chọn hướng dẫn.
2. Chọn Start tutorial, Skip tutorial hoặc Skip and don't ask again. Bật lại câu hỏi ở Settings → Game → Ask about tutorial. Continue dùng dữ liệu của trận.
3. Đọc thẻ, click vào phần nội dung để hiện hết chữ. Dùng Next, Skip step hoặc Skip tutorial. Esc mở Pause, Field guide cho phép đọc lại các thẻ mà không đổi bước hay phát lệnh.
4. Chỉnh [FirstDay.asset](../../../Assets/Game/Resources/FirstDay.asset) trong Inspector để thay chân dung, font, thời gian chuyển camera, tiêu đề, nội dung và zoom. Giữ các Id duy nhất, Town đầu tiên, Night cuối cùng. Thêm loại nhiệm vụ mới cần bổ sung Lesson và điều kiện trong TutorialDirector.

## Dữ liệu và tích hợp

- GameFlowMenu.Dialogs dùng lại ba hàng chọn slot. GuideRequested truyền lựa chọn một lần sang GameSceneCompositionRoot sau BindScene và restore. PlayerPrefs Game.AskTutorial chỉ lưu việc có hỏi lại hay không.
- MatchSaveData.TutorialStep lưu tên Lesson đang chạy, chuỗi rỗng khi bỏ qua hoặc Done kèm số nguyên biểu diễn các gợi ý đã xem. Các bit 1, 2, 4, 8, 16 ứng với hoàng hôn, ban đêm, cây công nghệ, thịt dưới 10 và công trình mất máu. Sau khi hoàn thành, gợi ý hiện trong 8 giây và có thể tắt. Save trong tutorial giữ vị trí và zoom gốc.
- SaveCodec bổ sung giá trị rỗng nếu thiếu riêng trường TutorialStep sau khi kiểm checksum. Các kiểm tra schema và ContentFingerprint hiện có vẫn áp dụng. Thay code hoặc Resources có thể làm fingerprint đổi khi Unity tạo lại catalog. Không cam kết đọc được file khác build hoặc schema.
- Root cấp GameManager, camera, clock, waves, bridge, fog, HUD và GeneratedResourceRoot. TutorialDirector nhận bản sao PresentationEvent và hai thông báo khi ECS chấp nhận lệnh xây, huấn luyện. Không tiêu thụ lại hàng đợi sự kiện.

## Luồng và thuật toán

| Bước | Mục tiêu và điều kiện |
|---|---|
| Town | Tập trung Town Hall, đọc và nhấn Next. |
| Select | Chọn đúng một WorkerUnit. |
| Gather | Ưu tiên cây đã khám phá gần dân. Khi chưa có cây hiện, đánh dấu điểm cách cây 1,5 đơn vị về phía dân. Click trái hoặc chạm để đi tới, sau đó chọn cây. Chờ Gather với Wood và Amount dương. |
| Supplies | Giới thiệu gỗ, vàng, thịt. Dùng nhà chính nếu chưa thấy mỏ vàng. |
| Build | Chọn một dân, bấm Barrack, đặt vào ô trống. Chuyển khi bắt đầu xây hoặc đã có Barrack. |
| Train | Chờ xây xong, bấm Warrior. Chuyển khi Barrack nhận lệnh huấn luyện. |
| Research | Mở bằng T, đóng bằng T hoặc Esc. |
| Night | Nhắc gọi dân về và bảo vệ căn cứ. Finish khôi phục camera và thời gian. |

TutorialHold độc lập với SnapshotFenced, chặn Tick của chu kỳ và đợt quái. Các thẻ đọc giữ Simulation.Paused, chặn input thế giới và phím tắt chính. Bước thực hành cho phép ECS chạy. Camera dùng SmoothStep với thời gian thực, clamp zoom theo CameraController. TutorialPanel chiếu điểm thế giới ra màn hình hoặc lấy tâm nút HUD rồi ghép bốn vùng tối quanh khung sáng. Khi mở cây công nghệ hoặc pause, thẻ chính được ẩn.

## Kiểm chứng trong Editor ngày 22/12/2026

- Unity MCP EditMode, RTS.SaveLoad.Tests đạt 62/62, gồm round trip Gather, thiếu TutorialStep và sai kiểu số. Kiểm thử này dùng catalog fixture.
- Play Mode, seed 1543, thư mục save tạm, hai lượt. Kiểm tra popup sau chọn slot, ảnh Game View 1920×1080 ở Town, chọn dân, di chuyển trong sương mù, khai thác thật, mở Field guide, mở và đóng Research, Finish. Khi hoàn thành, zoom về 10 và đồng hồ tiếp tục chạy.
- Lượt kiểm tra sau khi bổ sung thăm dò xác nhận scouting đổi từ true sang false, Gather chuyển Supplies. Manual save và load ở Supplies khôi phục zoom gốc 10 khi pause, zoom 6 khi tiếp tục. Xây Barrack còn 15 gỗ và 65 vàng, huấn luyện Warrior còn 45 vàng. Sang Research, Skip tutorial trả zoom 10 và đồng hồ chạy lại. Các phép thử gọi nút, API và handler qua MCP, chưa kiểm toàn bộ bằng chuột hoặc cảm ứng.
- Cần kiểm tra thêm nhiều seed, thay thế slot, lưu ở từng bước, tải từ MainMenu, tất cả gợi ý, tỷ lệ màn hình khác và Player build. Kiểm tra riêng các trường hợp thiếu tài nguyên, mất mục tiêu và hủy thao tác.

## Hiệu năng và giới hạn

Tìm node khi vào bước bằng duyệt tuyến tính, ưu tiên vùng đã mở rồi so bình phương khoảng cách. Điểm thăm dò chưa kiểm đường đi hoặc vật cản. Người chơi có thể chọn cây khác hoặc bỏ qua bước. Sự kiện lấy gỗ của dân khác cũng có thể hoàn thành bước. Đồng hồ dừng nhưng công nhân vẫn có thể tích lũy tài nguyên ở bước thực hành, nên cần playtest cân bằng. Gợi ý ban đêm dựa vào pha, chưa theo thời điểm quái đầu tiên xuất hiện.

Để đo, ghi Unity Profiler CPU Timeline, GC.Alloc và UI Canvas.BuildBatch ở cùng seed, độ phân giải và số dân. So sánh bỏ qua, lúc camera chuyển, khi chữ chạy và sau khi hoàn thành. Tách chi phí khởi tạo khỏi các frame ổn định. Chưa có số liệu hiệu năng.

## Tham khảo

- [Mã nguồn tutorial](../../../Assets/Game/Tutorial/) và [GameSceneCompositionRoot](../../../Assets/Game/DOTS/Integration/GameSceneCompositionRoot.cs)
- [Kiến trúc DOTS gameplay](../DOTSGameplay/Architecture.md), [quy tắc tích hợp](../DOTS/DevelopmentGuide.md), [luồng trận](../MatchFlow/Architecture.md)
- [SaveCodec](../../../Assets/Game/SaveLoad/Core/SaveCodec.cs) và [SaveLoadTests](../../../Assets/Game/SaveLoad/Tests/Editor/SaveLoadTests.cs)
