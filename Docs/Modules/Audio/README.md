# Âm thanh Crown Wake

**29/12/2026.** Cue quái, đạn nâng cấp và phép chạm đã chuyển sang sự kiện mô phỏng. Tiếng dao, xương vỡ và cầu tối dùng clip ElevenLabs riêng. [Đối chiếu và kết quả kiểm tra](../DOTS/SwarmCrowdAndAudio.md).

[Danh sách yêu cầu](../AudioChecklist.md) · [Bản thu và prompt](ElevenLabs.csv) · [Flow ElevenLabs](https://elevenlabs.io/app/flows/TW2bb1kBn0F6vHv6mBTX)

## Tiếng thủ lĩnh trong cảnh ra mắt Four Rivals

Trước đây cảnh chỉ phát Paper và Muster. Nay mỗi thủ lĩnh có một câu chào dạng âm tiết hư cấu và một câu tuyên chiến dùng chung cho cả hai lựa chọn. Thông báo chiến thuật và tutorial thường không có giọng. [Flow ElevenLabs](https://elevenlabs.io/app/flows/f3HJ0i8dQlswfdnQlHJq) dùng eleven_v4. Chọn một bản mỗi phe, cắt ở khoảng nghỉ, bỏ im lặng thừa, vuốt âm 10 ms hai đầu và lưu WAV mono 44.1 kHz trong `Assets/Game/Audio/RivalVoices`. Không gọi mạng trong game.

| Phe | Giọng | Bản thu | Điểm cắt (s) | ChatterPitch |
|---|---|---|---:|---:|
| Wildfang | Callum | xf9qeaGPOJJC4UnDHgNa | 2.28 | 1.52 |
| Ironmaw | Harry | h2bqsoUow2sbwF1hC44F | 2.51 | 1.58 |
| Reedhaven | George | X4QzwBqzHYN8QBWdhAMX | 2.04 | 1.35 |
| Ashen Crown | Adam | VTGtfhZheLgSh1LmBNQy | 1.82 | 1.18 |

`Assets/Game/Resources/FourRivalsCampaign.prefab` gán GreetingVoice, WarVoice và ChatterPitch cho từng FourRivalsPreview.Rival. Trong `Assets/Game/DOTS/Integration/RivalDiplomacyView.cs`, Speak dùng lại một AudioSource 2D, âm lượng 0.42 × AlertVolume và chịu âm lượng tổng. Dừng nguồn trước khi đổi câu và khi kết thúc hoặc tắt view. `Assets/Game/Tutorial/TutorialPanel.cs` dùng thời gian thực để chạy dòng đầu trong clip.length / pitch, sau đó hiện ghi chú trinh sát. Nếu thiếu clip, giữ 75 ký tự/giây. Đây là đồng bộ theo câu, chưa căn theo từng âm tiết. Khi thay file, giữ câu chào gần 1.25 giây sau chỉnh pitch và câu đáp dưới 2.4 giây.

Kiểm tra trong ProceduralGame các ngày 1, 5, 10, 15 khi mô phỏng tạm dừng. Thử trả lời ngay, chờ đọc lâu, đổi lựa chọn giữa các phe, tắt âm cảnh báo và thoát cảnh. Đối chiếu tên clip, trạng thái phát và số AudioSource trong Unity Profiler mục Audio. Chưa đo chi phí CPU hoặc bộ nhớ trên Player. Xem [luồng ra mắt](../Conquest/FourRivals-Arrivals.md).

Đã kiểm tra Play Mode qua Unity MCP, đặt CurrentDay lên 10 sau lời chào đầu và luân phiên hai lựa chọn. Cả bốn giọng chào phát khi timeScale bằng 0, dừng khi chờ trả lời, rồi phát đúng bốn clip War. Sau cảnh cuối, nguồn giọng dừng và timeScale về 1. Phép thử kiểm trạng thái phát, chưa đánh giá cảm nhận âm thanh bằng tai.

## Cây kỹ năng và sổ quái

### Tách âm thanh khi mở Technology tree

Trước đây cây chỉ giảm nhạc nền và môi trường, nên tiếng chặt gỗ, bước chân và chuông chuyển pha vẫn phát. Trong `Assets/Game/DOTS/Integration/ResearchTreePanel.cs`, Open và Close báo cho `Scripts/UI/CrownAudio.cs` biết bảng nào đang mở. OpenTree dừng các hiệu ứng dở dang, còi báo, nhạc Boss và chuông, đặt âm lượng nhạc pha cùng môi trường về 0 ngay. Trong thời gian này Play, World và Actor bỏ qua âm bên ngoài. DawnReportPresentation và DuskWarningPresentation trong `ProceduralGeneration/Integration` gửi chuông qua PlayPhaseSignal. Mô phỏng và thông báo hình ảnh vẫn chạy.

Phản hồi nút dùng TreeButton và kiểm tra Selectable thuộc bảng. SkillTree đạt 0,78 sau khoảng 0,5 giây. Khi đóng, nhạc và môi trường hiện tại trở lại, không phát bù âm đã bỏ. EndMatch xóa trạng thái này trước khi phát kết quả. Không đổi âm lượng tổng.

**Kiểm tra Unity MCP, ProceduralGame seed 0.** Cho worker chặt cây, phát thêm Alarm và chuông hoàng hôn, mở cây rồi gửi Step, Coins và chuông 25 lần cách nhau 80 ms. Theo dõi AudioSource với isPlaying, mute và volume. Khi mở chỉ còn Scroll, sau chuyển nhạc cả 25 mẫu chỉ có SkillTree. Worker mang 6 gỗ. Chọn economy_tools có Splash, nghiên cứu thành công có Quill. Mở lại ba lần khi đang nghiên cứu có Deny, không nghe lại Alarm theo trạng thái nguồn. Sau mỗi lần đóng thấy Day, Forest và tiếng chặt gỗ. Chưa đo CPU hoặc kiểm tra đầu ra thiết bị trên bản Player.

### Tài sản âm thanh

[Flow bổ sung](https://elevenlabs.io/app/flows/w3wzbgZpEQF9N4irfLFd) có SkillTree.mp3 (Music v2.5, yêu cầu 48 giây không lời) và Discovery.mp3 (Sound Effects v3). Hai bản MP3 nhập trực tiếp vào Resources/CrownAudio. CrownAudio dùng nguồn lặp riêng cho SkillTree, chuyển âm lượng trong khoảng 0,5 giây theo unscaledDeltaTime. Trong lúc xem cây, nhạc theo pha và môi trường vẫn chạy ở âm lượng 0. Đóng cây sẽ trở về đúng pha hiện tại. Khi kết thúc trận, dừng cả hai nguồn nhạc. Trong cây chỉ phát nhạc SkillTree và phản hồi thao tác của bảng. Sổ quái dùng Paper khi mở, Scroll khi đổi mục, Discovery khi hiện thông báo loài mới. Cây dùng Scroll sau khi mở thành công và Cancel khi đóng.

Kiểm tra bằng cách mở và đóng liên tiếp cây, qua mốc đổi pha rồi kết thúc trận. Theo dõi Audio Profiler để kiểm tra số nguồn phát và nghe thử chỗ nối vòng. Kiểm tra thông báo khám phá lần đầu và khi mở lại sổ. Chưa đo tải âm thanh trên Player.

## Quy ước chữ và kiểm tra giao diện

MainMenu và ProceduralGame dùng Ticketing cho menu, chữ UI.Text và tiêu đề hiện có. MultiType dùng cho HUD và TMP mặc định. MultiType UI.asset tạo từ MultiTypePixel-Regular.otf, SDF 48, padding 5, atlas tĩnh 1024 × 1024 có 286 ký tự. Chọn MultiType cho câu tiếng Việt vì Ticketing thiếu một số chữ có dấu. Chưa có đủ mọi ký hiệu toán học và mũi tên. Khi mở rộng ngôn ngữ cần kiểm tra HasCharacters trên chính chuỗi hiển thị. Lighting/Preview dùng font riêng cho công cụ thử nghiệm.

Kết quả đo trước khi cân âm và tách tiếng gameplay. Unity MCP trên ProceduralGame seed 1543 ghi nhận tất cả UI.Text kể cả đối tượng ẩn dùng Ticketing. TMP dùng Ticketing hoặc một trong ba biến thể MultiType. Kiểm tra HasCharacters đạt với “TỔNG KẾT ĐÊM VỪA QUA Chiến thuật thời gian thực”. Khi mở cây, SkillTree phát với volume 0,16 và Day cùng Forest ở 0. Sau khi đóng, SkillTree dừng, Day và Forest trở về 0,16 và 0,09. Kiểm tra tham chiếu trực tiếp trong mã không thấy tên clip thiếu. Chưa đánh giá bằng tai toàn bộ phối âm.

## Phạm vi và dữ liệu

Âm thanh offline cho MainMenu và ProceduralGame. Trong [CrownAudio](../../../Assets/Game/Resources/CrownAudio) có 80 clip, gồm 16 MP3 và 64 WAV. Sáu bản nhạc MP3 là Menu, Day, Dusk, Night, Boss và SkillTree. Các clip còn lại dùng cho môi trường, nhạc hiệu và hiệu ứng. Tên file bỏ đuôi là khóa phát. Hai âm báo pha do DuskWarningPresentation và DawnReportPresentation tổng hợp riêng.

Nguồn là ElevenLabs Music v2.5 và Sound Effects v3, tạo ngày 21/12/2026. CSV lưu generation_id và prompt của từng file đã chọn. WAV được giải mã từ MP3 đã tạo, PCM 16 bit, chuẩn hóa đỉnh 0,32 cho môi trường và 0,72 cho hiệu ứng và nhạc hiệu trước import. Dự toán 3.797 credit cho Flow, chưa đối soát phí thực tế. Đợt đầu có một số biến thể bị từ chối vì giới hạn hàng đợi. Tất cả 63 mục có bản thu. Khi phát hành cần đối chiếu quyền sử dụng và ghi công theo gói tại thời điểm tạo, xem [điều khoản ElevenLabs](https://elevenlabs.io/terms-of-use).

## Luồng xử lý

[GameFlowMenu](../../../Assets/Game/Scripts/UI/GameFlowMenu.cs) và [GameManager](../../../Assets/Game/Scripts/Managers/GameManager.cs) gắn [CrownAudio.cs](../../../Assets/Game/Scripts/UI/CrownAudio.cs) khi mở menu hoặc bắt đầu trận. Mỗi scene nạp clip trong Resources một lần. AudioListener dùng MasterVolume hiện có. Nhạc giảm dần trước khi đổi bài và hạ còn 28% khi pause hoặc tải. Nhạc Boss phủ lên nhạc đêm khi Minotaur trong tầm nhìn tấn công hoặc chết. MatchSession dừng nền và phát kết quả.

[ActionFeedbackPresentation](../../../Assets/Game/ProceduralGeneration/Integration/ActionFeedbackPresentation.cs) nhận PresentationEvent cho thu hoạch, nộp kho, nghiên cứu, xây và huấn luyện. Unit so sánh HP và AttackSequence khi áp snapshot. Mỗi 0,1 giây đọc RenderData để tìm trạng thái mới của quái và đạn trong tầm nhìn. Lọc theo fog cho quái, theo camera cho âm thế giới. Giới hạn theo từng tên tiếng và dùng chung 12 nguồn, thêm nguồn ưu tiên cho Nhà chính và kết quả. Clip B phát xen kẽ, thay đổi cao độ theo bộ đếm cục bộ. Gameplay và file save không cần lưu bộ đếm này.

## Đối chiếu checklist với file đã gắn

| Tình huống | Clip và cách phát |
| --- | --- |
| Menu, tải truyện, chọn seed | Menu, Paper khi chuyển trang, Dice theo tên nút. Nhạc thuộc từng scene nên có thể ngắt giữa lúc tải. |
| Chu kỳ, kết quả | Day, Dusk, Night, Boss, Relief, Retreat, Victory, Defeat. Relief và Retreat phát khi Night chuyển về Day. |
| Môi trường | Forest và Dark lặp theo pha. Shore và Torch phát theo gợn nước và đèn lọt vào màn hình. |
| UI, điều quân | Click, Cancel, Deny, Select, Move, Attack, Recall, Resume, Splash. Phản hồi theo nhóm dùng thời gian chờ chung. |
| Lưu, tải, nghiên cứu | Quill, Paper, Scroll, Splash, Research, Unlock, Root. Lưu tay báo hoàn thành hoặc Deny nếu lỗi. Tự lưu không gọi âm xác nhận. |
| Dân và tài nguyên | Step, Chop, Mine, Sack, Coins, Sheep. Fall theo ExtraTree. Stake dùng lại cho gỗ, xếp hàng và móng. |
| Công trình | Build, Complete, Ready, Alarm, Damage, Collapse và Rubble. Báo Nhà chính có thời gian chờ 6 giây. |
| Quân | Sword, Spear, Bow, Hit, Magic, Burst, Heal, Hurt, Death. Biến thể cao độ cho tháp, dùng chung Hit cho va chạm địch. |
| Quái | Horn theo wave. Skull, Gnoll, Sentinel, Shaman và Minotaur theo animation state. |
| Nâng cấp | Zap, Ice, Fire, Burst, Wind theo cờ ShotEffect. Ưu tiên một âm khi đạn mang nhiều cờ. |

## Kiểm tra ngày 21/12/2026

- Unity Test Runner EditMode qua 247/247 test trong cả hai lần chạy. Lần cuối sau khi gắn phản hồi lưu và minimap mất 100,54 giây, 0 lỗi và 0 bỏ qua. Đây là bộ hồi quy có sẵn của dự án.

- Unity đọc được 69/69 clip bằng AudioClip.GetData, tổng 262,57 giây, đỉnh tuyệt đối từng clip từ 0,319 đến 0,990. Đã đối chiếu 69 mã riêng biệt và đủ file .meta. Chuông tạo bằng code nằm ngoài số này.
- Trong Play Mode, MainMenu phát Menu. Đi qua luồng bắt đầu trận seed 1, bỏ qua thao tác ghi đè slot. ProceduralGame phát Day và Forest. Gọi SetPhase để rút ngắn thời gian chờ. Đã quan sát Dusk, Night, Dark, Torch, Skull, Horn, Hit, Hurt và Step. Pause giảm nhạc từ 0,16 xuống 0,0448 và Resume trả về 0,16. Kiểm tra chuyển pha này diễn ra trước bước cân âm.
- Sau cân âm đã mở lại menu và trận seed 1, gọi OnPointerDown của minimap và thấy Splash phát. Gọi trực tiếp 58 khóa clip ngắn, cả 58 đều có AudioSource đang phát. Đã quan sát hai bản Chop xen kẽ. Gọi EndMatch(true) dừng nhạc và chọn Victory. Chưa chơi tự nhiên tới thắng hoặc thua, chưa ghi đè save để thử âm lưu tay.
- Mức âm đo bằng dữ liệu mẫu và trạng thái AudioSource. Chưa nghiệm thu bằng tai, kiểm đủ từng trigger trong một trận hoặc đo trên Player.

## Chạy và nghe lại

Mở MainMenu, Play, chọn seed 1 và vào trận ở slot trống. Dùng checklist sau cho lần nghe trên máy người chơi.

- [ ] Menu, đổi tab, chuyển seed, tải truyện, kéo âm lượng, mất focus. Kiểm tra cả khi thao tác bằng bàn phím.
- [ ] Chọn một dân rồi một nhóm, ra lệnh, gọi về và thả ra. Thử đặt móng sai và thiếu tài nguyên.
- [ ] Chặt, đào, xây, nộp kho, huấn luyện, hoàn tất nghiên cứu. So sánh hai biến thể khi nghe lặp.
- [ ] Dusk, Night, tù và, chuông, Nhà chính bị đánh, bình minh. Kiểm tra nhạc có che cảnh báo và điểm nối vòng lặp.
- [ ] Nghe lúc đông quân, từng loại quái, phép và nâng cấp. Kiểm tra ngoài camera và sau fog.
- [ ] Pause, Resume, tải lại checkpoint, thắng, thua và trở về menu. Kiểm tra trùng nhạc, âm lịch sử và mất âm.

## Giới hạn và đo hiệu năng

Âm UI chung dùng Selectable dưới chuột và tên nút. Một số hành động dùng chung âm, gồm xác nhận, vị trí và hàng đợi. Phản hồi chọn quân dùng giáp và bước chân. Chưa có thoại thu riêng, định hướng tù và theo gateway, bản phối riêng cho từng tổ hợp nâng cấp, hoặc sự kiện riêng cho mọi thao tác lưu, hủy, minimap và cạn tài nguyên. Đạn cây và Monk dùng chung visual. Âm rễ phát khi mở Nature’s Wrath. Kiểm tra lại độ trễ và cân bằng bằng tai vì chuẩn hóa đỉnh chưa bảo đảm độ lớn cảm nhận. Các đoạn lặp dùng AudioSource.loop, chưa căn lại phách nhạc từng bài.

Trong Profiler, so cùng seed, camera và đợt quái, ghi Audio Voices, DSP CPU, Total Audio Memory, GC Alloc và thời gian LateUpdate trong bản Player. Chú ý chi phí nạp toàn bộ clip khi vào scene và duyệt RenderData. Chưa đo hiệu năng Player.

