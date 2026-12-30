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
| Research | Bắt buộc nhấn T để nhận ba công nghệ gốc, đóng bằng T hoặc Esc. |
| Night | Nhắc gọi dân về và bảo vệ căn cứ. Finish khôi phục camera và thời gian. |

TutorialHold độc lập với SnapshotFenced, chặn Tick của chu kỳ và đợt quái. Các thẻ đọc giữ Simulation.Paused, chặn input thế giới và phím tắt chính. Bước thực hành cho phép ECS chạy. Camera dùng SmoothStep với thời gian thực, clamp zoom theo CameraController. TutorialPanel chiếu điểm thế giới ra màn hình hoặc lấy tâm nút HUD rồi ghép bốn vùng tối quanh khung sáng. Khi mở cây công nghệ hoặc pause, thẻ chính được ẩn.

## Kiểm chứng trong Editor ngày 22/12/2026

- Unity MCP EditMode, RTS.SaveLoad.Tests đạt 62/62, gồm round trip Gather, thiếu TutorialStep và sai kiểu số. Kiểm thử này dùng catalog fixture.
- Play Mode, seed 1543, thư mục save tạm, hai lượt. Kiểm tra popup sau chọn slot, ảnh Game View 1920×1080 ở Town, chọn dân, di chuyển trong sương mù, khai thác thật, mở Field guide, mở và đóng Research, Finish. Khi hoàn thành, zoom về 10 và đồng hồ tiếp tục chạy.
- Lượt kiểm tra sau khi bổ sung thăm dò xác nhận scouting đổi từ true sang false, Gather chuyển Supplies. Manual save và load ở Supplies khôi phục zoom gốc 10 khi pause, zoom 6 khi tiếp tục. Xây Barrack còn 15 gỗ và 65 vàng, huấn luyện Warrior còn 45 vàng. Ở bản cũ, sang Research, Skip tutorial trả zoom 10 và đồng hồ chạy lại. Các phép thử gọi nút, API và handler qua MCP, chưa kiểm toàn bộ bằng chuột hoặc cảm ứng.
- Cần kiểm tra thêm nhiều seed, thay thế slot, lưu ở từng bước, tải từ MainMenu, tất cả gợi ý, tỷ lệ màn hình khác và Player build. Kiểm tra riêng các trường hợp thiếu tài nguyên, mất mục tiêu và hủy thao tác.

## Hiệu năng và giới hạn

Tìm node khi vào bước bằng duyệt tuyến tính, ưu tiên vùng đã mở rồi so bình phương khoảng cách. Điểm thăm dò chưa kiểm đường đi hoặc vật cản. Người chơi có thể chọn cây khác hoặc bỏ qua bước. Sự kiện lấy gỗ của dân khác cũng có thể hoàn thành bước. Đồng hồ dừng nhưng công nhân vẫn có thể tích lũy tài nguyên ở bước thực hành, nên cần playtest cân bằng. Gợi ý ban đêm dựa vào pha, chưa theo thời điểm quái đầu tiên xuất hiện.

Để đo, ghi Unity Profiler CPU Timeline, GC.Alloc và UI Canvas.BuildBatch ở cùng seed, độ phân giải và số dân. So sánh bỏ qua, lúc camera chuyển, khi chữ chạy và sau khi hoàn thành. Tách chi phí khởi tạo khỏi các frame ổn định. Chưa có số liệu hiệu năng.

## Tham khảo

- [Mã nguồn tutorial](../../../Assets/Game/Tutorial/) và [GameSceneCompositionRoot](../../../Assets/Game/DOTS/Integration/GameSceneCompositionRoot.cs)
- [Kiến trúc DOTS gameplay](../DOTSGameplay/Architecture.md), [quy tắc tích hợp](../DOTS/DevelopmentGuide.md), [luồng trận](../MatchFlow/Architecture.md)
- [SaveCodec](../../../Assets/Game/SaveLoad/Core/SaveCodec.cs) và [SaveLoadTests](../../../Assets/Game/SaveLoad/Tests/Editor/SaveLoadTests.cs)

## Tutorial chiến dịch Four Rivals

Trước đây, tutorial dùng chung nội dung Conquest cho mọi trận có đồn địch và mô tả đợt tập kết vào hoàng hôn. Four Rivals giờ có thẻ mở đầu nêu điều kiện thắng, thẻ trinh sát giải thích đánh úp và bốn thẻ giới thiệu từng phe cuối phần thực hành.

| Thẻ | Mốc mặc định | Nội dung |
|---|---:|---|
| Wildfang | Ngày 1 | Chặn Spider, tản quân khi Bear quét và phá Heartwood Cache. |
| Ironmaw | Ngày 4 | Đề nghị hòa hoãn để làm chậm trinh sát, chặn Thief và né cú quét chùy của Troll. |
| Reedhaven | Ngày 7 | Chặn Paddle Fish, đợi Turtle mở mai và cắt nguồn tiếp tế. |
| Ashen Crown | Ngày 10 | Chặn Skull, tản quân trước đòn búa và phá Relic Shrine trước khi đánh cổng. |

Khi cân bằng lại mốc tham chiến trong `FourRivalsCampaign.prefab`, đối chiếu nội dung các thẻ trong `TutorialSequence`. [Màn ra mắt của từng phe](../Conquest/FourRivals-Arrivals.md) chạy trong trận sau tutorial đầu ngày.

`TutorialDirector` lấy chế độ trận từ `EnemyWaveManager.Campaign`. Khi vào thẻ phe, nó dùng cơ chế đọc hiện có để giữ đồng hồ và mô phỏng, không lấy tọa độ đồn làm điểm chiếu. Tên `Lesson` là ID tiến độ, gồm bốn ID mới cho thẻ phe. Các checkpoint đang học một trong tám bước cũ giữ ID tương ứng. Bấm Finish ở thẻ Ashen Crown khôi phục camera và cho trận bắt đầu.

Pause → Field guide cho phép đọc lại 12 thẻ kể cả khi đã chọn Skip tutorial. Menu dùng cờ chế độ do match runtime cấp và tái sử dụng nội dung trong `TutorialSequence`. Các gợi ý sau tutorial dùng sự kiện phát hiện đồn, phát hiện tài nguyên quý và chiếm vùng. Chúng dùng lại các bit 64, 128 và 32 của tiến độ. Survival và Conquest cũ vẫn chọn đúng bộ thẻ theo chế độ.

Kiểm bằng New Game → Start tutorial. Đi hết tám bước, xác nhận thứ tự bốn thẻ và mốc ngày, lưu tại một thẻ phe rồi tải lại và Finish. Sau đó mở Pause → Field guide, đi tới thẻ cuối và kiểm tra tiến độ trận qua Resume. Chạy thêm một lượt Skip tutorial và đọc Field guide ngay trong ngày 1. Đối chiếu CPU UI và GC ở cùng độ phân giải với Field guide cũ khi cần đo. Lượt này chưa đo riêng hiệu năng giao diện.

Unity MCP Play Mode seed 1543 đã kiểm bằng callback nút. Tám bước đầu dẫn tới Wildfang, lưu trong bộ nhớ tại Ironmaw và tải lại đúng thẻ 10/12. Hai thẻ sau hiện đúng thứ tự và Finish gỡ trạng thái giữ đồng hồ, mở lại mô phỏng. Trận mới bỏ qua tutorial vẫn đọc được thẻ Ashen Crown tại cuối Field guide. Đối chiếu thêm trang đầu Survival và trang hướng dẫn đánh đồn của Conquest cũ.

[Mã nguồn tutorial](../../../Assets/Game/Tutorial/) · [Luật chiến dịch và mốc tham chiến](../Conquest/FourRivals-R3-Campaign.md) · [Điểm tiếp tế](../Conquest/FourRivals-R4-Supply.md)

## Conquest và âm thanh ngày 23/12/2026

TutorialSequence.Page giữ 8 bước tương tác của FirstDay. Khi OutpostCount lớn hơn 0, trang đầu nêu mục tiêu, trang cuối nhắc trinh sát và phòng thủ. Trong Pause → Field guide có thêm bốn trang về đánh tháp, tài nguyên quý, xuất quân và kiểm soát vùng đã chiếm. Survival giữ nội dung gốc. Chọn bỏ qua tutorial vẫn mở được sổ tay.

TutorialDirector.ShowHints dùng lại TutorialStep dạng Done kèm mặt nạ bit. Các cờ mới là 32 khi phá đồn, 64 khi phát hiện đồn, 128 khi thấy tài nguyên quý và 256 khi phản công sau đêm đầu. Mẹo kéo dài 8 giây, có thể đóng sớm. Chỉ lưu các cờ mẹo. Khi tải, dùng vùng đã khám phá để tránh phát lại âm phát hiện. Checkpoint v4 của bản Conquest ngay trước thay đổi được nhận theo fingerprint cụ thể và vẫn phải qua kiểm tra dữ liệu.

### Hiệu ứng

Tạo bằng ElevenLabs Sound Effects v3 (eleven_text_to_sound_v3), một lượt mỗi clip, không lặp. Các tệp nằm trong Resources/CrownAudio. Cột cuối là mã generation của ElevenLabs.

| Clip | Điều kiện | Generation |
|---|---|---|
| [CampSight](../../../Assets/Game/Resources/CrownAudio/CampSight.mp3) | Thấy đồn thường | 4JhMhcaRSht0pF8hXtDS |
| [KeepSight](../../../Assets/Game/Resources/CrownAudio/KeepSight.mp3) | Thấy thành trì | EnCt7LKGPPyirl9bi0Rr |
| [Muster](../../../Assets/Game/Resources/CrownAudio/Muster.mp3) | Có quân tập kết | Rzt4lBUH2lo5vy62OaOY |
| [RaidHorn](../../../Assets/Game/Resources/CrownAudio/RaidHorn.mp3) | Có quân xuất kích | ieBEqfZBTIxmuiAA9xkB |
| [CampFall](../../../Assets/Game/Resources/CrownAudio/CampFall.mp3) | Đồn trong tầm nhìn bị phá | fthG1WPLWPzXkJV7yh6q |
| [RichGrove](../../../Assets/Game/Resources/CrownAudio/RichGrove.mp3) | Thấy cây quý | lV0k15gPqjquJNjVQB2y |
| [RichVein](../../../Assets/Game/Resources/CrownAudio/RichVein.mp3) | Thấy vàng quý | A6dfWqIrXjzKnv0CBAmR |
| [LessonDone](../../../Assets/Game/Resources/CrownAudio/LessonDone.mp3) | Hoàn thành bước hướng dẫn | PCmLGuYNs92BxxoRvWQ0 |
| [LastKeep](../../../Assets/Game/Resources/CrownAudio/LastKeep.mp3) | Hạ đồn cuối và thắng | rBztDooanzqyLcz91Aab |

EnemyWaveManager kiểm tra khám phá mỗi 0,2 giây, yêu cầu mục tiêu đang nhìn thấy và nằm trong khung camera. Mỗi đồn báo một lần, tài nguyên báo một lần mỗi loại. Trống và kèn phát chung theo lệnh thực tế, dùng AlertVolume. LastKeep phát trước Victory 0,75 giây. CrownAudio dùng lại các AudioSource có sẵn. Khi hết kênh, âm phụ có thể bị bỏ qua.

### Kiểm thử

Unity MCP EditMode đạt 5/5 gồm tiến độ hướng dẫn, chuyển checkpoint, kết quả trận. Trong Play Mode seed 1543, chọn hướng dẫn, gọi Next để đi qua 8 bước, đưa camera tới đồn rừng rồi bật hiển thị qua chức năng debug của FogOfWarManager. Không có âm khám phá khi còn sương. Sau khi mở sương, kiểm tra đồn rừng và thành trì, dùng QueueDamage phá tháp, AdvanceToNextPhase chuyển pha. Ghi nhận đủ 9 tên clip trong bộ đếm thời gian phát của CrownAudio, Done227 và Victory. Unity đọc được PCM khác 0 của từng clip. Chưa nghe kiểm âm trên loa, chưa chạy Player hoặc đo chi phí CPU. Khi đo, so sánh Audio Profiler và GC Alloc ở cùng seed trước và sau khi mở sương.

## Bài Research bắt buộc dùng T

Trước đây chỉ cần mở cây hoặc bỏ qua bước. Nay TutorialDirector.BeginStep ẩn hai nút bỏ qua, chặn Next và Skip, gắn TutorialUnlock cho riêng bài này. ResearchTreePanel.Update nhận KeyCode.T và gọi OpenTree(true). Sau khi kiểm tra trạng thái, panel gọi thưởng một lần, ẩn hướng dẫn khi xem cây và tiếp tục sang Night khi đóng. Mở bằng chuột ngoài bài vẫn hoạt động. GameFlowMenu.Guide dùng lời riêng khi đọc lại. FirstDay.asset và TutorialSequence dùng cùng câu hướng dẫn tiếng Anh.

GameplayResearch.cs trong Assets/Game/DOTS/Runtime cấp Gathering Tools, Archery và Outposts qua GrantTutorialRoots. Chỉ bật bit còn thiếu trong UnlockMask và tăng ResearchCompleted tương ứng. Đây là tiến độ thật, có tính vào mốc công thành. Nếu đang học một nút gốc thì hoàn tất luôn, không hoàn lại chi phí đã trả. Không can thiệp nghiên cứu khác. Bỏ qua hướng dẫn trước bài này không nhận thưởng.

Kiểm thử bằng Unity MCP và Edit Mode với GameplaySimulationTests.TutorialRootsAreFreeAndIdempotent. Trong Play Mode vào bài Research, kiểm tra Next và Open() không chuyển bước. Gọi nhánh xử lý T cho kết quả UnlockMask 21, 3/50, 42 đường sáng, mở lại 3 đường và không cộng thêm. Kiểm tra thủ công thêm bằng bàn phím thật, lưu rồi tải lại và so sánh trận bỏ qua hướng dẫn. Chưa đo riêng chi phí cấp thưởng. Xem [bố cục và phép đo UI](../Progression/ResearchTreeUI.md).
