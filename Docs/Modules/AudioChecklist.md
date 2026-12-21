# Crown Wake • Danh sách tìm SFX và nhạc

**21/12/2026** — [Triển khai, giới hạn và checklist nghe thử](Audio/README.md) · [69 file đã nhập, prompt và mã bản thu](Audio/ElevenLabs.csv). Các bảng bên dưới mô tả mục tiêu thiết kế ban đầu. Hai mục ghi “đã có” là chuông tổng hợp bằng code.

**Chất âm** — Fantasy trung cổ, ấm và mộc vào ban ngày, nặng và căng vào ban đêm. Ưu tiên tiếng ngắn, rõ khi nhiều quân cùng đánh. Nhạc không lời để nghe được lệnh và cảnh báo.

**Tìm trước** — Nhạc ngày và đêm, tiếng bấm, nhận lệnh, báo lỗi, khai thác, xây dựng, vũ khí, quái và báo nguy Nhà chính. Sau đó bổ sung nhạc menu, âm nền và biến thể nâng cấp.

Các dòng dưới là đề xuất tìm asset. **Đã có** nghĩa là code đã tạo âm, chưa cần tải thêm. Thêm `SFX` khi tìm hiệu ứng, `seamless loop` cho nhạc lặp, `stinger` cho nhạc hiệu ngắn.

## 1. Nhạc và âm nền

| Lúc phát | Cần nghe như thế nào | Keyword tìm kiếm |
|---|---|---|
| Menu chính, Settings, chọn slot | Đàn dây gảy, sáo gỗ, giai điệu gợi một vương quốc nhỏ. Giữ bài khi đổi bảng | `medieval fantasy lute main menu loop` |
| Tải trận, tranh kể chuyện | Giữ giai điệu menu, hạ nhỏ. Có thể thêm một tiếng lật trang khi đổi tranh | `parchment page turn soft` |
| Ban ngày, phát triển làng | Nhẹ, đều, sáo và đàn mộc. Ít trống để nghe tiếng dân làm việc | `peaceful medieval village instrumental loop` |
| Chạng vạng | Dây trầm kéo dài, trống thưa dồn dần, nhường chỗ cho chuông | `dark fantasy tension build drums` |
| Ban đêm, thủ thành | Trống trận chắc, dây ngắn lặp, kèn đồng trầm | `medieval siege battle percussion loop` |
| Đợt lớn, Minotaur xuất hiện | Tăng lớp trống nặng và kèn thấp trên nền nhạc đêm | `epic boss low brass war drums stem` |
| Qua đêm, bảng tổng kết | Hợp âm sáng, thở phào trong 2–4 giây. Tránh chồng với chuông bình minh | `short relief sunrise stinger` |
| Chiến thắng | Kèn và trống kết câu rõ, 5–8 giây | `medieval victory fanfare short` |
| Thất bại | Kèn trầm đi xuống, dây buồn tan dần, 4–6 giây | `somber defeat orchestral sting` |
| Pause, cây nghiên cứu, lưu trong trận | Hạ nhạc hiện tại, tiếp tục đúng đoạn khi đóng bảng | Dùng lại bài đang phát |
| Rừng và bờ nước ban ngày | Gió qua lá, chim thưa. Gần nước thêm sóng vỗ nhẹ | `forest birds breeze loop`, `gentle shore lap` |
| Đêm, gần đuốc | Dế xa, gió lạnh, lửa tí tách nhỏ ở gần | `night crickets wind loop`, `torch crackle` |

## 2. Menu, HUD và điều quân

| Lúc phát | Mô tả SFX | Keyword |
|---|---|---|
| Rê nút, đổi tab, chọn slot | Tích gỗ nhẹ khi rê, cạch rõ hơn khi chọn | `wood UI hover click` |
| Back, Esc, đóng bảng, hủy lệnh | Cạch thấp hơn tiếng chọn | `soft menu cancel click` |
| Bật/tắt tùy chọn, chỉnh âm lượng | Công tắc hai cao độ, nấc kéo rất nhỏ | `toggle on off slider tick` |
| Đổi seed, bắt đầu trận | Xúc xắc lăn ngắn, xác nhận bằng tiếng đóng dấu | `dice roll short`, `wax seal stamp` |
| Lưu tay, tải xong, ghi đè | Bút viết rồi đóng sổ. Tự lưu nên im lặng | `quill scribble book close` |
| Lệnh bị từ chối, thiếu tài nguyên, ô xây sai, lưu thất bại | Hai nốt trầm cụt, chỉ phát khi thao tác | `muted UI deny double knock` |
| Chọn dân, chọn lính, quét nhóm | Một tiếng đáp ngắn hoặc giáp khẽ động cho cả nhóm | `RTS unit select acknowledgement` |
| Chọn công trình, dân rảnh, nhảy camera trên minimap | Gõ gỗ rỗng, tiếng đánh dấu vị trí nhỏ | `wood tap map ping` |
| Lệnh di chuyển, điểm đến | Bước chân dứt khoát hoặc tiếng đáp thuận | `RTS move order yes sir` |
| Lệnh tấn công, chuyển công/thủ | Rút kiếm khi đánh, khiên chạm khi thủ | `sword draw shield ready` |
| Gọi dân về, trở lại làm việc | Còi dài gọi về, hai tiếng ngắn khi ra làm | `village recall whistle signal` |
| Mở cây nghiên cứu, chọn nhánh | Giấy bản đồ mở, hạt thủy tinh chạm nhẹ | `scroll unfold skill select` |
| Bắt đầu nghiên cứu, hoàn tất | Bút sột soạt, khi xong phát ba nốt sáng đi lên | `quill writing`, `research complete chime` |
| Mở nâng cấp kết hợp | Hợp âm phép thuật đầy hơn tiếng nghiên cứu thường | `legendary skill unlock shimmer` |

## 3. Dân, kinh tế và công trình

| Lúc phát | Mô tả SFX | Keyword |
|---|---|---|
| Dân đi bộ, quân hành | Bước trên cỏ đất, thêm giáp lách cách cho lính | `grass dirt footsteps armor foley` |
| Chặt cây, cây cạn | Rìu bổ gỗ chắc, thân cây răng rắc rồi lá đổ | `axe chop wood tree fall` |
| Đào vàng, mỏ cạn | Cuốc chạm đá lanh canh, vụn đá rơi | `pickaxe mining rock debris` |
| Cừu, thu thực phẩm | Cừu kêu thưa, tiếng gom đồ vào túi | `sheep bleat short`, `cloth sack rustle` |
| Nộp tài nguyên ở Nhà chính hoặc kho | Gỗ đặt xuống, túi lương chạm đất, vàng leng keng | `wood bundle drop`, `sack thud`, `coin pouch` |
| Đặt móng kho, trại lính, trường cung, tháp | Cọc gỗ cắm đất, bụp gọn | `wood stake ground impact` |
| Đang xây, lên khung, hoàn thành | Búa gõ thưa, dầm gỗ khớp lại, kết bằng tiếng sáng ngắn | `hammer construction`, `building complete RTS` |
| Xếp hàng huấn luyện, hủy hàng | Thẻ gỗ đặt xuống hoặc nhấc lên | `wood token place remove` |
| Dân hoặc quân ra đời | Dân đáp lời, lính chạm giáp, cung bật dây, tu sĩ ngân nhẹ | `RTS unit ready voice pack` |
| Công trình trúng đòn, sụp đổ | Gỗ nứt hoặc đá va, khi vỡ có tiếng đổ rền và vụn rơi | `wood damage stone building collapse` |

## 4. Báo nguy, quân và quái

| Lúc phát | Mô tả SFX | Keyword |
|---|---|---|
| Sắp tối **đã có** | Chuông cảnh báo trầm vang xa | `medieval warning bell toll` |
| Bình minh **đã có** | Âm ngân sáng, nhẹ hơn chuông tối | `dawn bright chime` |
| Hiện hướng quái, đợt mới | Kèn tù và ngắn nghiêng trái/phải theo hướng, một lần mỗi đợt | `distant war horn short` |
| Nhà chính bị đánh | Ba hồi chuông dồn, nổi rõ trên nhạc trận | `urgent castle alarm bell` |
| Quái rút lui, bấm Next | Tiếng đoàn chân xa dần, Next dùng lại tiếng xác nhận | `retreating crowd footsteps` |
| Warrior chém đôi | Nhát đầu vút nhanh, nhát sau nặng và thấp hơn | `sword swing combo double slash` |
| Lancer đâm | Cán giáo lướt gió, mũi thép chạm gọn | `spear thrust stab impact` |
| Archer, tháp canh | Dây cung bật, tên rít, cắm phập. Tháp dùng bản trầm hơn | `bow release arrow flyby hit` |
| Monk tung phép, trúng vùng | Năng lượng phóng vút, nổ tròn trầm và đẩy lùi | `arcane bolt cast magic burst` |
| Monk hồi máu | Chuỗi âm trong đi lên, đuôi ngắn | `holy heal sparkle short` |
| Dân, quân trúng đòn hoặc chết | Va đục, rên ngắn. Khi ngã thêm giáp rơi | `human hurt grunt armor fall` |
| Skull | Xương khua lộc cộc, chết vỡ rời | `skeleton attack bone crumble` |
| Gnoll | Gừ khàn, xương ném xoáy trong gió | `hyena snarl bone throw whoosh` |
| Spear Sentinel | Giáo nặng đâm tới, va kim loại khô | `heavy spear thrust metal clang` |
| Shaman | Niệm khàn, quả cầu tối nổ ù thấp, khác phép sáng của Monk | `dark shaman chant orb impact` |
| Minotaur | Bò rống trầm lúc xuất hiện, bước nặng, đập đất rền | `minotaur roar heavy stomp ground slam` |

## 5. Hiệu ứng nâng cấp cần âm riêng hoặc biến thể

| Nhánh | Cách tạo khác biệt | Keyword |
|---|---|---|
| Cung đa tia, xuyên, nảy, nổ, mưa tên | Chồng tiếng dây cung, thêm rít xuyên, ping bật, bụp nổ hoặc loạt tên rơi | `arrow volley ricochet explosive arrow rain` |
| Phép tách, truyền, hút, Nova | Tách thành tia nhỏ, điện chạy nối, hút ngược rồi bung tròn | `chain zap gravity pull magic nova` |
| Kiếm khí, chấn động, cuồng chiến | Gió lưỡi kiếm dài, đất nứt, tiếng gầm khi kích hoạt | `blade wave earth crack rage shout` |
| Giáo ảo, xung phong, sóng đẩy | Đâm có vọng, lao vút, kết bằng tiếng ép khí | `spectral spear dash shockwave` |
| Tháp đôi, nỏ lớn, băng, sét, tăng tốc | Dây nỏ căng, băng nứt, sét giật, cơ cấu lên cót | `ballista fire`, `ice crack`, `chain lightning`, `gear wind up` |
| Rìu lớn, thưởng vàng, kho báu, dân phản công | Hạ tông tiếng rìu, thêm xu rơi khi có thưởng, va mạnh khi phản đòn | `heavy axe`, `treasure coins jingle` |
| Nature’s Wrath | Cây vệ binh thức dậy bằng tiếng rễ vặn, bắn phép kèm lá xào xạc | `treant awaken nature magic projectile` |
| Tăng kích thước, tốc độ, chỉ số và các tổ hợp khác | Dùng lại tiếng gốc. Hạ tông cho quân khổng lồ, gộp đòn nhanh thành một loạt | `giant weapon swing`, `rapid volley` |

## Lưu ý khi chọn file

- Tìm **2–4 biến thể** cho tiếng lặp nhiều như chặt cây, bước chân, đòn đánh. Với đám đông, phát theo cụm gần camera để tránh ồn.
- Ưu tiên WAV cho SFX, nhạc có điểm lặp sạch. Ghi lại nguồn, giấy phép và yêu cầu ghi công.
- Hai âm có sẵn nằm trong [DuskWarningPresentation](../../Assets/Game/ProceduralGeneration/Integration/DuskWarningPresentation.cs) và [DawnReportPresentation](../../Assets/Game/ProceduralGeneration/Integration/DawnReportPresentation.cs). Đối chiếu thêm [luồng menu](GameFlow/Architecture.md) và [cây nâng cấp](Progression/EvolutionTree.md).
