# Khoảng cách di chuyển và SFX chiến đấu

## Khoảng cách khi quái di chuyển

Trước đây SwarmAgentJob cộng lực né mềm vào hướng flow field. Hướng đi vẫn có thể lấn thân bên cạnh khi cả đàn dùng chung đích. Hai quái ở đúng một vị trí cũng có thể nhận hướng tách giống nhau. Đợt này giữ flow field và lưới địa hình, sau đó giới hạn bước tiến theo khoảng trống quanh từng quái.

- Dùng snapshot spatial hash hiện có, duyệt tối đa 48 hàng xóm cùng phe trong các ô quanh vị trí. Không cấp phát mảng trên mỗi quái. Danh sách tiếp xúc dùng FixedList512Bytes trong Burst job.
- Khoảng cách chân dùng tổng bán kính, với sàn 0,32 đơn vị mỗi thân và đệm 0,04. Nếu hai tâm trùng nhau, mã cặp entity cho hai vector tách ngược chiều. Khi có thân ngay phía trước, steering còn ưu tiên lách sang bên.
- Với hàng xóm chưa chạm, mỗi quái chỉ được khép tối đa nửa khoảng trống theo pháp tuyến. Khi đã lấn, cho dịch ra từ từ tối đa 1,8 đơn vị/giây. Nếu các ràng buộc xung đột trong đám đông, thử hướng tiến, hướng đã chiếu, hướng tách và hai hướng ngang. Chỉ lấy bước làm giảm tổng bình phương độ lấn mà vẫn giữ khoảng trống với các cặp chưa chạm.
- Lưới địa hình và biên trại vẫn kiểm bước sau khi chiếu. WalkSpeed và hướng sprite dùng dịch chuyển thực, nên quái đứng chờ không tiếp tục chạy tại chỗ. Cơ chế này áp dụng cho nhánh di chuyển, kể cả rút lui. Animation đánh, đẩy lùi và kéo phép dùng các nhánh hiện có.

Mã ở Assets/Game/DOTS/Runtime/SwarmJobs.cs. Dữ liệu body, vùng đánh, tốc độ prefab và checkpoint dùng cấu hình hiện có. Đây là tránh chồng lấn có giới hạn chi phí. Cụm quá dày, sprite rộng hơn footprint, đòn đẩy hoặc địa hình thiếu chỗ vẫn có thể làm hình chồng lên nhau trong một số frame.

## Rà soát SFX và mốc phát

| Tình huống | Trước | Sau |
| --- | --- | --- |
| Dao lấy thịt | Dùng chung Sack với nộp kho. | Knife vào nhịp thu hoạch đã xác nhận. Sack vẫn dùng cho nộp thịt. |
| Skull chết | Có thể phát cùng tiếng Skull của nhịp đánh. | BoneFall phát khi vào frame chết đầu tiên. |
| Gnoll ném, Shaman phóng cầu, Skull đánh, Sentinel đâm và thủ lĩnh ra đòn | Dùng cửa sổ tuổi trạng thái ảnh render, có thể phát lúc bắt đầu vung hoặc phát lại. | Attack của Swarm phát ở tick contact hoặc release đã dùng cho gameplay và pose. |
| Cầu Shaman và phép Monk chạm | Cầu Shaman thiếu âm riêng; Burst của Monk có thể phát lúc đang bay. | DarkImpact hoặc Burst phát đúng lúc sprite nổ được tạo. |
| Đạn nâng cấp | Lấy mẫu đạn mới trên mỗi tick quan sát. | Zap, Ice và Wind vào tick sinh đạn có hiệu ứng tương ứng. |
| Chặt gỗ, đào vàng, hai nhát Warrior, giáo, tên và hồi máu | Có cue theo giao dịch hoặc nhịp đòn từ đợt trước. | Dùng lại cue và mốc hiện có theo các bài hồi quy. |

SwarmAgentJob đẩy cue vào NativeQueue. SwarmSimulationSystem chuyển sang hàng đợi presentation có trần 256, cũng nhận cue lúc sinh đạn và tạo sprite nổ. ActionFeedbackPresentation tiêu thụ một lần, lọc fog và camera, rồi dùng CrownAudio với thời gian chờ theo clip 0,18 giây cho quái. Không cần quét RenderData để suy mốc SFX. Queue thuộc vòng đời trận và được xóa theo đường reset/cleanup hiện có. Các tiếng bước chân, xây, UI và môi trường vẫn dùng nhịp hoặc sự kiện vốn có. Đợt này kiểm các SFX gameplay trong bảng, chưa nghiệm thu toàn bộ phối âm.

Ba file WAV trong Assets/Game/Resources/CrownAudio dùng ElevenLabs Sound Effects v3. Mỗi mục giữ một take từ bốn take mà connector trả về. Giải mã sang PCM 16-bit bằng Unity, cắt khoảng lặng đầu tới cách onset 8 ms, fade nhẹ hai đầu và bật preload. Bản nguồn giữ trong thư mục tạm của workspace.

| File | Ý định âm thanh | Generation ID | Dài sau cắt |
| --- | --- | --- | --- |
| Knife.wav | Một nhát dao cắt thịt trên thớt, khô và ngắn | pyS7vdVcXfaSuWIk8t2V | 0,562 s |
| BoneFall.wav | Xương khô đổ lộc cộc xuống đất | L5CYcNCpMPS4mo1Fyvik | 0,662 s |
| DarkImpact.wav | Cầu tối chạm, tiếng trầm pha tiếng rạn | R9GkRg2bywE5FqPuAOSo | 0,662 s |

## Kiểm chứng và theo dõi hiệu năng

- EditMode assembly RTS.DOTS.Tests đạt 240/240 trên bản cuối. Lượt chạy toàn bộ repo qua MCP hết thời gian chờ nên kết quả ở đây dùng bộ DOTS đã chạy xong.

- Test SwarmSimulationTests kiểm hai quái cùng seed sinh trùng tâm, sáu quái đi trong hành lang một ô, cue Skull cùng frame gây damage, cue Skull chết một lần và cue nổ Shaman một lần.
- Unity MCP, lưới trống 64 × 64, 40 quái, tick 60 Hz, tốc độ 2,1. Fixture cố ý đặt sát nhau có 412 cặp dưới 0,62 đơn vị ở đầu lượt. Sau 3 giây còn 0 cặp và 34 quái tiến trên 0,5 đơn vị. Sau 5 giây còn 0 cặp và cả 40 quái tiến trên 0,5 đơn vị. p95 Swarm tick khoảng 0,522 ms trong 120 tick sau giây đầu. Đây là một lượt mô phỏng Editor, không phải so sánh A/B hay FPS Player.
- Đọc waveform cả ba file WAV đã import. Onset ở khoảng 8 ms, peak lần lượt 0,52 / 0,31 / 0,65. Kiểm tra thời điểm bằng test, chưa nghe nghiệm thu trên thiết bị đầu ra.
- Để lặp trên scene, mở ProceduralGame, xem đợt đông quanh cửa hẹp và chân TownHall. Đối chiếu Attack hoặc SpellImpact với frame trúng. Dùng Unity Profiler marker RTS.DOTS.Tick, cùng seed, wave, góc máy và số quái nếu đo A/B hoặc so sánh WebGL.

Nguồn đối chiếu [kiến trúc DOTS](Architecture.md), [thêm quái và animation DOTS](AddingEnemies.md), [checklist âm thanh](../AudioChecklist.md) và [flow ElevenLabs](https://elevenlabs.io/app/flows/lbLN7yjTwjEvgFzt9OxV).
