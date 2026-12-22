# Minotaur và cân bằng năm đêm đầu

Minotaur là quái cận chiến dẫn đầu đợt cuối đêm 5. Prefab dùng `EnemyUnit`, `AIPawn` và collider như các quái hiện có. Khi được `SwarmGameBridge` đăng ký, DOTS xử lý tìm mục tiêu, di chuyển, nhận đòn, tấn công và rút lui theo vòng ngày đêm.

Minotaur có 420 HP, tốc độ 2,05, tầm bắt đầu đánh 1,45 và chu kỳ 2,5 giây. Cú quét gây 28 sát thương mỗi mục tiêu phe người chơi trong vùng oval trước mặt ở frame thứ 7 (0,6 giây ở 10 fps). `SwarmJobs` dùng chung truy vấn spatial hash với Sentinel và lọc ô đầu tiên để mỗi mục tiêu chỉ nhận sát thương một lần. Boss dùng visual ID 10, save ID `minotaur` và một pose đứng để mờ dần khi chết.

Khi búa chạm, mỗi đơn vị cơ động của người chơi còn sống sau khi nhận sát thương bị đẩy theo hướng từ boss tới đơn vị đó. Trên đất trống, quãng văng là 2,4 đơn vị Unity trong 0,20 giây. Lưới di chuyển giới hạn quãng văng khi gặp vật cản. Kiểm thử EditMode `MinotaurSweepLaunchesUnitsAtContact` qua Unity MCP đã xác nhận mục tiêu đứng yên trong lúc lấy đà, văng đủ 2,4 đơn vị khi boss đánh sang trái hoặc phải, và dừng trước ô bị chặn trong ca có tường.

`SwarmVisualLibrary` lấy Idle, Walk và Attack từ các sheet Minotaur ô 320 px, 80 PPU, Point. Animator Controller dùng thêm Guard cho prefab. PNG và Aseprite nguồn nằm trong thư mục Minotaur do người dùng cung cấp.

| Đêm | Số quái theo đợt | Giãn spawn | Nghỉ giữa đợt | Áp lực chính |
| --- | --- | --- | --- | --- |
| 1 | 4 / 4 / 4 | 2,4 s | 8 s | 12 Skull một hướng |
| 2 | 4 / 5 / 5 | 2,1 s | 8 s | 14 quái, đổi hướng, thêm Sentinel |
| 3 | 5 / 5 / 6 | 1,9 s | 7 s | 16 quái, Gnoll và Shaman hỗ trợ |
| 4 | 6 / 6 / 7 | 1,7 s | 6 s | 19 quái, tập trung về phía mở rộng |
| 5 | 4 / 5 / 7 | 1,65 s | 5 s | 15 quái thường và 1 Minotaur |

Boss thay một slot ở đợt 3, khoảng giây 21,55 của đêm dài 45 giây theo lịch lý tưởng. Spawn lỗi sẽ thử lại cùng slot. Ngày 22/12, tổng số quái dự kiến tăng từ 64 lên 77. Tổng HP danh nghĩa lần lượt là 1.320, 1.720, 2.480, 2.595 và 3.130. Đêm 4 tập trung một hướng nên tổng HP chưa phản ánh áp lực lên một tuyến. Chiến thắng tiếp tục theo luật sống qua năm đêm. Xem [sổ tay và cách kiểm tra lịch](../Bestiary/Architecture.md).

Mở `CombatTest`, chọn **Rải quái [2] → Minotaur** và bấm **Space** để bỏ giữ quái. Đặt quân trước và sau boss để kiểm thời điểm quét, phạm vi và chiều lật. `MinotaurHammerHitsOnceOnContactAndMirrors` bao phủ cú quét trái/phải trong EditMode. Khi thử cân bằng trong `ProceduralGame`, ghi HP Town Hall lúc bình minh, tổn thất, thời gian boss tới tuyến thủ và còn sống hay không trên nhiều seed. Nếu đo hiệu năng, theo dõi `RTS.DOTS.Tick`, batch render và số quái đang chạy. Các số quota và thời điểm tính từ asset, chưa có kết quả playtest hoặc benchmark.

Nguồn đối chiếu gồm `ProceduralNightPlan.asset`, `TacticalNightPlan.PrefabSlot`, `EnemyWaveManager`, `SwarmJobs`, `SwarmVisualLibrary.asset` và `ProceduralSaveCatalog.asset`. Content fingerprint đổi khi Editor vào Play hoặc build, nên checkpoint cũ có thể bị chặn theo cơ chế tương thích hiện tại.
