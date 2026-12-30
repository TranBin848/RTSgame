[Tinh chỉnh từ playtest Editor](Modules/GameExperience/EditorPlaytestPolish.md) — Settings, bờ nước, fog, Town Hall, minimap và phản hồi chiến đấu.

[Giãn cách quái và đồng bộ SFX](Modules/DOTS/SwarmCrowdAndAudio.md) — khoảng cách khi di chuyển, cue đánh/chạm và ba hiệu ứng ElevenLabs.

[Sửa phản hồi từ playtest Web](Modules/GameExperience/PlaytestFixes.md) — HUD, dân rảnh, trú đêm, SFX và gốc cây.

[Phát hành Unity Web trên itch.io](Modules/GameExperience/ItchWeb.md) — build HTML5, điều khiển cảm ứng, HUD, checkpoint và kiểm tra FPS.

**22/12 — [Sổ tay quái và cân bằng năm đêm](Modules/Bestiary/Architecture.md)** gồm lịch 77 quái, thông báo lần đầu gặp và sổ tay trong menu tạm dừng.

[Build plan phân bố và cạn kiệt tài nguyên](Modules/ProceduralGeneration/ResourceEconomyBuildPlan.md) — đề xuất trước triển khai, gồm ngân sách theo vùng, khai thác hữu hạn, checkpoint và cách đối chứng theo seed.

[Chinh phạt đồn địch](Modules/Conquest/Architecture.md) — trận mới, quân đồn trú, xuất kích ban đêm, tài nguyên quý và checkpoint v4.

[Kế hoạch Four Rivals](Modules/Conquest/FourRivals-BuildPlan.md) — bản đề xuất cho chiến dịch bốn phe, trinh sát, phản công, kinh tế và tiến độ theo ngày.

[Đo nhịp Four Rivals](Modules/Conquest/FourRivals-R7-Playtest.md) · [Tutorial bốn đối thủ](Modules/Tutorial/Architecture.md#tutorial-chiến-dịch-four-rivals)

[Cân bằng Four Rivals đến ngày 15](Modules/Conquest/FourRivals-Day15-Balance.md) — lịch tuyên chiến, Công thành II, Shrine và báo cáo ba seed.

[Khắc chế đơn vị và đội tiên phong Ashen Crown](Modules/Conquest/FourRivals-Counters.md) — hệ số theo cặp lính và số đo sát thương lên Town Hall.

[Tăng quân số Four Rivals](Modules/Conquest/FourRivals-Reinforcements.md) — sức mạnh theo phe, đội mở màn và kết quả thử trận.

[Màn ra mắt và chiến thuật của Four Rivals](Modules/Conquest/FourRivals-Arrivals.md) — lia camera tới đồn, đối thoại và cách các phe chia quân khi mất tiếp tế.

[Công trình và bóng đổ của bốn phe](Modules/Conquest/FourRivals-CampArt.md) — cấu hình sprite, điểm neo và kiểm tra sương mù trong cảnh ra mắt.

[Nhịp nghiên cứu trong Conquest](Modules/Progression/ConquestResearchBalance.md) — giá nghiên cứu, các cấp công thành và điều kiện phá khiên thành trì.

[Thử Tower trong 15 đêm Conquest](Modules/Progression/ConquestTowerTrial-2026-12-25.md) — kết quả theo seed và số lần Tower khai hỏa.

[Hộ tống dân xây Tower và mốc 24 node](Modules/Progression/ConquestTowerEscort-2026-12-25.md) — kết quả thắng, số node và đối chiếu thi công theo ba seed.

[Sân đá Town Hall và đường Four Frontiers](Modules/ProceduralGeneration/TownHallPaving.md) — lớp lát nền, tuyến đất và cách kiểm tra trong fog.

**22/12 — [Hướng dẫn đầu trận](Modules/Tutorial/Architecture.md)** gồm lựa chọn theo trận, tám bước tương tác, lưu tiến độ, gợi ý theo tình huống và kiểm thử seed 1543.

**13/12 — [Cây công nghệ 50 node](Modules/Progression/EvolutionTree.md)** bổ sung 30 nâng cấp thường, 5 lựa chọn kết hợp, nền Liquid và checkpoint phiên bản 3. [Chỉnh giao diện bằng prefab và kiểm thử](Modules/Progression/ResearchTreeUI.md).

**08/12 — Warrior combo:** Attack1 → Attack2, hai hit diện rộng theo thời gian ECS. [Thiết kế, tích hợp và kiểm chứng](Modules/DOTSGameplay/WarriorCombo.md).

**08/12 — Lancer:** chỉnh khoảng đứng theo mũi giáo, slash lớn dần và đẩy quái theo hướng đâm. [Thiết kế và kiểm chứng](Modules/DOTSGameplay/Architecture.md#lancer-đâm-theo-mũi-giáo).

**08/12 — Skull contact:** damage, flash và popup quân ta đồng bộ frame đâm thứ tư. [Nguyên nhân và kiểm chứng](Modules/GameExperience/E6-ActionFeedback.md#skull-gây-damage-đúng-frame-thứ-tư--08122026).

**08/12 — phản hồi trúng đòn:** quái lùi 0,40 đơn vị và hiện số damage trắng viền đen qua popup pool. [Tích hợp và kiểm chứng](Modules/GameExperience/E6-ActionFeedback.md#giật-lùi-và-số-damage-quái--08122026).

#**30/11 — prefab decoration và Emission dùng chung:** thêm Bush1–Bush4 có Animator; MainMenu dùng prefab cây/vàng gameplay và material Emission theo loại. Đã kiểm animation/flash menu, 132 resource gameplay, chỉnh intensity/radius và shader trong Editor. Chưa Player/full regression/đo hiệu năng. [Thiết kế và cách dùng](Modules/GameExperience/ResourceDecorationPrefabs.md).

**30/11 — bóng silhouette đã vào gameplay:** nắng theo clock, bóng theo đèn công trình, batch cả sprite và enemy ECS; tắt ellipse cũ, mask đất/fog từng pixel, giữ flash/nghiêng/outline. Kiểm0/1/1543 và83/83DOTS đạt; CPU chỉ đo riêng8+1caster trong Editor, chưa Player/full-save-load/crowd GPU. [Cấu hình và bằng chứng](Modules/Lighting/GameplayIntegration.md).

**30/11 — bóng in hình sprite L1:** LightingLab đã đổi sang silhouette hữu hạn, bám gốc và theo hướng nắng/vị trí đuốc. Đã kiểm GPU/anchor/frame; chưa tích hợp gameplay, fog hoặc Player/performance. [Cấu hình và giới hạn](Modules/Lighting/ProjectedSilhouette.md).

**30/11 — thử bóng realtime L0:** LightingLab có cả nguồn nắng và đuốc, Sprite-Lit/ShadowCaster2D native. Đã kiểm GPU bật/tắt caster, có ảnh; chưa tích hợp gameplay và chưa đạt bóng mặt đất hữu hạn theo chiều cao. [Cảnh thử và giới hạn](Modules/Lighting/Architecture.md).

**30/11 — bụi cỏ trong map procedural:** rải4prefab animation thành cụm, mục tiêu160; toàn footprint trên cỏ, tránh nước/resource/đường/pad/công trình và ẩn nếu xây chồng. Unity MCP kiểm0/1/1543 đạt, seed1lặp khớp, Core/nav giữ nguyên. Chưa Player/full regression/đo hiệu năng. [Cấu hình và bằng chứng](Modules/ProceduralGeneration/BushDecoration.md).

 Tài liệu kỹ thuật RTSgame2026

**25/11 — Save/Load SL7–SL9.** Có nút Save/Load/Continue, autosave bình minh và bản Windows x64 qua kiểm kỹ thuật cold-process. [Giao diện](Modules/SaveLoad/SL7-Report.md) · [Ma trận và số đo](Modules/SaveLoad/SL8-Report.md) · [Bàn giao Windows](Modules/SaveLoad/SL9-Report.md)

**25/11 — Save/Load SL6.** Khôi phục các pha ngày đêm, wave, fog và báo cáo. Tải đè trận đang chơi dùng checkpoint rollback nếu apply lỗi. [Báo cáo SL6](Modules/SaveLoad/SL6-Report.md)

**25/11 — bản Word minh họa ECS và tech tree:** [Giải thích kiến trúc ECS và cây công nghệ](../Outputs/Midterm/Giai_thich_Kien_truc_ECS_va_Tech_Tree_Minh_hoa.docx), 14 trang, 14 hình và 6 bảng. Giải thích ECS hybrid, bridge, luồng khai thác/nộp, sáu tech, giao dịch nghiên cứu và modifiers; đối chiếu source hiện tại, phân biệt sơ đồ/fixture với evidence đã lưu.

**25/11 — Viết lại giải thích procedural theo FourFrontiers v4:** [Cách hoạt động](Modules/ProceduralGeneration/HowItWorks.md) và [bản có hình](Modules/ProceduralGeneration/IllustratedGuide.md). Giải thích năm vùng, ID/role, quota, BFS/clearance, fallback và New Game/Load Game; dùng evidence v4 đã có. [Word minh họa](../Outputs/Midterm/Giai_thich_Procedural_Generation_Minh_hoa_tile.docx) cũng đã cập nhật v4 và kiểm đủ 12 trang. Chỉ cập nhật tài liệu, không thay gameplay hoặc đo mới.

**24/11 — FourFrontiers FR0–FR7 nghiệm thu:** [implementation, build, số đo và xác nhận người dùng](Modules/ProceduralGeneration/FourFrontiers-Implementation.md). 165/165 tests, 1.000 seed Unity/.NET, 14 lượt Player và 18 check legacy PASS. Cold-process v4 và fallback hữu hạn đã kiểm; giữ giới hạn SL4, không đóng SL5–SL9.

**24/11 — Triển khai FourFrontiers:** [Trạng thái FR0–FR7, hợp đồng và bằng chứng](Modules/ProceduralGeneration/FourFrontiers-Implementation.md). Preset v4 riêng, v1/v3 giữ baseline; xem báo cáo để phân biệt code đã có, kiểm kỹ thuật và nghiệm thu người chơi.

**24/11 — Kế hoạch bố cục năm vùng:** [Start trung tâm và bốn vùng ngoài FR0–FR7](Modules/ProceduralGeneration/FourFrontiersBuildPlan.md). Checkpoint lập kế hoạch trước triển khai; trạng thái mới xem báo cáo FourFrontiers ở trên. Giữ128×128/quota120–12–18/hai gateway.

**24/11 — Giải thích procedural bằng tile của dự án:** [Bản minh họa từng bước](Modules/ProceduralGeneration/IllustratedGuide.md), [Word có hình](../Outputs/Midterm/Giai_thich_Procedural_Generation_Minh_hoa_tile.docx). Có dữ liệu xuất trực tiếp Core strategic v3 cho seed0/1/1543, lớp chú giải và fixture được ghi nhãn; bổ sung đối chiếu nguồn 0 A.D./Factorio. Không cập nhật gameplay hoặc thay số đo hiệu năng.

**24/11 — Tài liệu giải thích dễ đọc:** [Cách sinh bản đồ procedural](Modules/ProceduralGeneration/HowItWorks.md) mô tả strategic v3 từ seed/noise đến vùng, tài nguyên, validation và Integration; phân biệt New Game với tải snapshot ở SL4. [Báo cáo giữa kỳ rút gọn](../Outputs/Midterm/Bao_cao_giua_ky_KLTN_Tran_Ngoc_Bin_23520150_Rut_gon.docx) đối chiếu đề cương, ghi tiến độ ước lượng và phần chưa hoàn thành. Đây là cập nhật tài liệu, không thêm implementation hoặc kết quả kiểm thử mới.

**24/11 — Save/Load SL4 DONE lát cắt kỹ thuật:** [SL4 report](Modules/SaveLoad/SL4-Report.md), [tiến độ](Modules/SaveLoad/Progress.md), [kiến trúc](Modules/SaveLoad/Architecture.md), [coverage](Modules/SaveLoad/Inventory.md), [cách chạy](Modules/SaveLoad/Usage.md), [kiểm chứng](Modules/SaveLoad/Validation.md).148/148tests;Windowsbuild0errors/0warnings và3seed cold-process canonicalPASS,map/entity remap,không grant100/nhânresource. SL4 first-day/idle-work; active state từ chối đếnSL5/SL6. [Build plan](Modules/SaveLoad/BuildPlan.md) tiếp SL5, chưaContinueUI/fullsave-load/rollback hoặcđóngSL9.

**24/11 — E10 Release/budget đã kiểm, nghiệm thu cuối PARTIAL:** [Bản Windows, hướng dẫn chạy, hash và raw evidence](Modules/GameExperience/E10-ReleaseHandoff.md). Build0lỗi/0cảnh báo;89/89 regression,18/18 gameplay smoke,15/15 lifecycle.4/4G5 p95≈13,888ms và stress8đèn/32VFX/94quái p95=13,8952ms đạt trên baseline1080p/Ultra, foreground hợp lệ. G3manual/E9balance và manual thẩm mỹ vẫn mở; không coi đây là nghiệm thu toàn bộ E0–E10.

**24/11 — E9 đã triển khai/kiểm Editor:** [Năm đêm chiến thuật, shortlist/matrix/realtime](Modules/GameExperience/E9-TacticalNights.md).89/89regression,16policyledger/trace,normalPlayerLoop5đêmVictory vàPNG. Holdout137/901Economyđềuthua, nghiệmthu cânbằngPARTIAL; không suy tỷlệthắngharness thànhngườichơi hoặc đóngG3/G5/Player. TiếpE10 nếu được yêu cầu.

**29/11 — Viền chọn thay vòng dưới chân, bỏ bụi khai thác cam:** [E5 outline và kiểm chứng](Modules/GameExperience/E5-DepthOcclusion.md) · [E6 feedback](Modules/GameExperience/E6-ActionFeedback.md). Đã kiểm Editor/GPU viền trắng, chọn nhóm, fog, không có selection ring hoặc Gather pulse; giữ flash cây/vàng. Chưa Player/full regression.

**29/11 — Khôi phục flash cây/vàng:** [Nguyên nhân và kiểm chứng](Modules/GameExperience/E6-ActionFeedback.md). Dùng property block trên FootDepth để giữ flash cùng chiều sâu/fog; đã kiểm Editor route, fade, GPU và legacy fallback. Chưa Player/full regression.

**29/11 — E8 bổ sung CHO DÂN ĐI LÀM:** [Cách dùng, implementation và kiểm chứng](Modules/GameExperience/E8-ExpansionCommands.md). Cho dân rời nhà/hủy đường về trong Day, giữ cargo và nối lại việc cũ còn hợp lệ; đã kiểm Editor nút thực, dân đi vào trú, builder, duplicate và guards. Chưa Player/SaveLoad regression cho thay đổi này.

**24/11 — E8 đã triển khai/kiểm Editor:** [Preview logistics, gọi dân và tập kết quân](Modules/GameExperience/E8-ExpansionCommands.md).89/89regression, movement/resume/lifecycle và A/Bkho gần cùng mỏPASS; khoảng cách lưới/cost, không ước tính giây UI. G3manual vẫn mở theo người dùng; chưa Player/perf/naturalE8, không đóng gateE8đầyđủ/G5. Checkpoint dưới là lịch sử.

**24/11 — E7 DONE implementation/Editor:** [Bình minh, tổng kết đêm/trận, ledger và evidence](Modules/GameExperience/E7-DawnReports.md).86/86EditMode, fixture/lifecycle/reopen/pause và một lượt5đêm clock thậtPASS;45mẫu ví/5bình minh khớp cumulative, ảnh3pha/dawn/result và UIABBA Editor. Chưa Player/video/manual đợt A; không đóng G3/G5. Tiếp E8; checkpoint dưới là lịch sử.

**24/11 — E6 DONE phạm vi implementation/Editor:** [Phản hồi hit/khai thác/nộp kho, Cargo/Fortify và research](Modules/GameExperience/E6-ActionFeedback.md). Event authoritative, pool/buffer có trần, fog từng pixel;84/84 EditMode, GPU, pause/death/pool/destroy/reload/legacy PASS. Chưa Player/performance/nghiệm thu thẩm mỹ E6; tiếp E7, G3/G5 mở. Các checkpoint dưới là lịch sử.

**24/11 — E5 DONE phạm vi implementation/Editor:** [Chiều sâu, contact shadows, mái/tán và evidence](Modules/GameExperience/E5-DepthOcclusion.md). Unified foot depth cho SpriteRenderer/native, mesh batch đúng sortingOrder của Renderer2D, ring ở chân và fade chỉ phần trên. GPU depth/fog/zoom/snap, route ba pha, nhóm96native, pool/pause/component/unload/reload/legacy và S7/E4 compatibility PASS;81/81 regression10.2861536s. Map hash v3/quota/clock giữ nguyên; chưa Player E5 hoặc nghiệm thu thẩm mỹ. Tiếp E6, G3/G5 vẫn mở; các checkpoint dưới là lịch sử.

**23/11 — E4 DONE phạm vi implementation/Editor:** [Ban ngày và bản sắc vùng, ảnh A/B và bằng chứng](Modules/GameExperience/E4-DaytimeRegions.md). Cụm cỏ/hoa/bụi/đất khô/sỏi, gợn nước/bướm; seed presentation riêng, fog footprint guard. Seed0/1/1543 tái tạo/hash gameplay, khai thác/nộp/xây/đi đường và lifecycle/legacy PASS;81/81 regression. E3 đã được xác nhận nghe chuông. Tiếp E5; chưa Player E4, G3/G5 giữ mở. Các checkpoint bên dưới là lịch sử.

**23/11 — E3 đã triển khai và kiểm Editor:** [Hoàng hôn/cảnh báo, dữ liệu, ảnh tự nhiên và giới hạn](Modules/GameExperience/E3-DuskWarning.md). Chuông một lần/Dusk, countdown từ clock, marker chỉ gateway đã biết; pause/reload/RNG/fog PASS,81/81 regression. Timing60/30/45 giữ nguyên. Chưa nghe nghiệm thu hoặc đo Player E3; tiếp E4. Các dòng “tiếp E3” bên dưới là lịch sử.

**23/11 — E2 đã kiểm chức năng và Player A/B:** [Ánh sáng đêm](Modules/GameExperience/E2-NightLighting.md),81/81 regression, GPU mask/tint, pool/death/unload/menu/legacy PASS; Release0lỗi/0cảnh báo. Hai cặp seed1 đạt gate p95+≤10%, candidate khoảng13.89ms với1đèn; không chứng nhận8đèn Player hoặc đóng G5. [E0 đã được nghiệm thu](Modules/GameExperience/Evidence/E0/Acceptance.md); tiếp E3. Các dòng E0/manual chờ bên dưới là lịch sử.

**23/11 — E1 đã triển khai:** [palette Day/Dusk/Night, ownership và ảnh A/B](Modules/GameExperience/E1-ArtDirection.md). Candidate riêng ProceduralGame, clock giữ60/30/45; không double-tint quái/đạn. Integration, SampleScene legacy, reload và **81/81 EditMode PASS**. E0/manual drag vẫn mở; tiếp E2, chưa đo Player E1. Dòng kế hoạch dưới là checkpoint trước triển khai.

**23/11 — kế hoạch trải nghiệm ngày/hoàng hôn/đêm:** [Game Experience Build Plan E0–E10](Modules/GameExperience/BuildPlan.md). Đợt A hoàn thiện UI/ánh sáng/môi trường/phản hồi; đợt B làm sâu mở rộng/wave và nghiệm thu Release. Đây là kế hoạch, chưa phải chức năng đã triển khai; giữ sáu tech hiện tại.

**23/11 — giao diện cây công nghệ:** panel toàn màn hình, node gốc và ba nhánh, kéo/zoom, đọc state và gửi command qua service ECS hiện có. Giữ sáu tech. Xem [thiết kế, cách chạy và kiểm chứng](Modules/Progression/ResearchTreeUI.md).

**21/11 — G5 đã đo Windows Release ở 1080p.** Smoke đạt 18/18. Ba trong bốn lượt đạt ngưỡng p95 16,67 ms. Kết quả frame, năm mẫu startup, chẩn đoán và giới hạn nằm trong [báo cáo G5](Modules/Progression/G5-ReleaseOnscreen.md).

**21/11 — G4 đã xử lý đỉnh managed allocation khi làm mới navigation.** Development Player ghi 1.020.416 B trước và 21.648 B sau sửa ở tick bắt đầu đêm 1. Xem phạm vi phép đo, trace, kiểm thử và các spike còn lại trong [báo cáo G4](Modules/Progression/G4-FrameProfiling.md).

**21/11 — G3 chờ người chơi nghiệm thu.** Cấu hình chơi thử dùng Hall 1200 HP trong `ProceduralGame` và khóa bán kính wave theo căn cứ đầu trận trên map procedural có gateway. Xem kết quả mô phỏng, đối chứng vận chuyển và cách chơi thử trong [báo cáo G3](Modules/Progression/G3-EconomyExpansion.md).

**Chốt G2 ngày19/11:** [báo cáo pilot và realtime](Modules/Progression/G2-PressurePilot.md):9native+1realtime đạt gate, chọn **Hall1600HP riêngProceduralGame** làm shortlistG3. Byte-diff scene đúng1giá trị; prefab/SampleScene/tech/wave/clock giữnguyên, runner tạm đãgỡ. Chưa nghiệm thu cân mọiseed; G3 cần kiểm controlseed0 và lợiích/exploit mởrộng.

**Checkpoint G0–G1 trước G2:** [báo cáo baseline/policy12run](Modules/Progression/G01-Validation.md), [hợp đồng đo/chạy lại](Modules/Progression/G01-MeasurementContract.md), [NextPhasePlan](Modules/Progression/NextPhasePlan.md). Quân chủ động tham chiến3seed, ledgerPASS; control10000HP vẫn thắng3/3. Có fix trigger worker+self-check. S0–S9/D0–D4 giữ DONE theo phạm vi cũ.

**Bàn giao17/11:** build plan S0–S9 và D0–D4 DONE trong phạm vi đã chốt. Bắt đầu ở [Progress](Modules/Progression/Progress.md), [S9 nghiệm thu/artifacts/giới hạn](Modules/Progression/S9-Acceptance.md) và [D4 DI](Modules/DependencyInjection/D4-Validation.md); các trạng thái trước đó dưới đây là lịch sử.

Các tài liệu này phục vụ phát triển tiếp dự án, bàn giao và giải thích kiến trúc trong khóa luận tốt nghiệp. **Logic thực thể đã có DOTS; các lớp Unit MonoBehaviour hiện có cả vai trò adapter/presentation.** Đọc trạng thái tích hợp trước khi thêm logic vào script cũ.

## Bắt đầu từ đâu?

| Nhu cầu | Tài liệu nên đọc |
|---|---|
| Quay lại dự án hoặc bàn giao cho người khác | [Tech Overview](TechnicalOverview.md) — bản đồ code, nguồn dữ liệu, luồng chạy, giới hạn |
| Tiếp tục tech tree và procedural mở rộng | [Tiến độ/bàn giao](Modules/Progression/Progress.md) — đọc trước; [Build plan S0–S9](Modules/Progression/BuildPlan.md) — phạm vi, hợp đồng, nghiệm thu từng lát cắt |
| Thêm quân, sửa AI/spawner hoặc làm module nối với DOTS | [DOTS Development Guide](Modules/DOTS/DevelopmentGuide.md) — API, điểm mở rộng, lifecycle và chẩn đoán |
| Chạy game/demo, kiểm tra Entity hoặc build | Usage của module tương ứng trong bảng bên dưới |
| Trích kết quả cho khóa luận | Validation và artifact Evidence, kèm ngày và điều kiện thực thi |

**S8:** [Luồng trận, DI và báo cáo kiểm thử](Modules/MatchFlow/Architecture.md) — mục tiêu5đêm, game-over/restart, số liệu scripted/manual tách riêng.

## Tài liệu module

- [Danh sách SFX và nhạc theo tính năng, kèm từ khóa tìm kiếm](Modules/AudioChecklist.md)
- [Âm thanh ElevenLabs trong Unity, bản thu và checklist nghe thử](Modules/Audio/README.md)

- [Glow cho HUD và sprite](Modules/Glow/Design.md) — cách tạo preset, phân cấp thị giác và kiểm thử.

[D4 Validation và ngoại lệ DI17/11](Modules/DependencyInjection/D4-Validation.md) là trạng thái mới nhất; S8 đã được người dùng xác nhận checklist, S9 đang build/đo. Giữ các ghi chú draft bên dưới như lịch sử.

[D4 còn lại và chuẩn bị S9 ngày17/11](Modules/DependencyInjection/D4-RemainingWork.md): audit/draft, chưa áp dụng trong lúc người dùng testS8.

**Progression + Procedural mở rộng:** [Build plan](Modules/Progression/BuildPlan.md) và [sổ tiến độ](Modules/Progression/Progress.md). Đã hoàn tất S0–S9/D0–D4 ngày17/11/2026; [S9 nghiệm thu](Modules/Progression/S9-Acceptance.md) liên kết dữ liệu và giới hạn.

S0 có [hợp đồng kiến trúc](Modules/Progression/Architecture.md), [cách chạy](Modules/Progression/Usage.md) và [kiểm chứng](Modules/Progression/Validation.md); baseline đã chốt, D0 đang triển khai.

| Module | Tài liệu | Nội dung |
|---|---|---|
| Dependency Injection | [Thiết kế và lộ trình](Modules/DependencyInjection/Architecture.md) | Manual DI, composition root, lifecycle Unity/ECS; D0–D4 hoàn tất, bằng chứng/ngoại lệ ở D4-Validation |
| Dependency Injection | [Inventory D0](Modules/DependencyInjection/Inventory.md) | Baseline 149 vị trí ứng viên/31 file, owner/lifetime, ngoại lệ và lộ trình D1–D4; D0 hoàn tất |
| Dependency Injection | [ADR-001](Modules/DependencyInjection/ADR-001-ManualDI.md) · [Lookup scan](Modules/DependencyInjection/LookupScan-2026-11-09.txt) | Quyết định manual DI và snapshot D0 ngày 09/11/2026 |
| Dependency Injection | [Usage](Modules/DependencyInjection/Usage.md) · [Kiểm chứng](Modules/DependencyInjection/Validation.md) · [D1 Evidence](Modules/DependencyInjection/D1-Evidence-2026-11-10.md) | D1 root/lifecycle và D2 research service đã có; D3–D4 còn lại |
| Progression / DI D2 | [S1-D2 Evidence](Modules/Progression/S1-D2-Evidence-2026-11-11.md) · [Usage](Modules/Progression/Usage.md) | economy_tools ECS, research service/panel qua DI; S2 đã được người dùng nghiệm thu |
| Progression S3 | [S3 Evidence](Modules/Progression/S3-Evidence-2026-11-11.md) · [Catalog S3a lịch sử](Modules/Progression/S3a-Catalog.md) | Sáu tech, modifiers, gates và UI ba nhánh; 58/58 tests và kiểm tích hợp/ảnh |
| DOTS / Tìm đường | [Generation Stamp và Flow Field đội hình](Modules/DOTS/GroupPaths.md) | Thí nghiệm ba cấu hình, số liệu từng lượt, đối chiếu BFS và cách tái lập |
| DOTS / Swarm | [Kiến trúc](Modules/DOTS/Architecture.md) | ECS, Jobs, Burst, flow field, spatial hash, collision, rendering và cầu nối gameplay |
| Thêm quái DOTS | [Quy trình thêm quái](Modules/DOTS/AddingEnemies.md) | Sprite sheet, frame gây sát thương, prefab, wave và save |
| Minotaur | [Boss và cân bằng năm đêm](Modules/DOTS/Minotaur.md) | Cú quét, lịch spawn và cách kiểm thử |
| DOTS / Swarm | [Hướng dẫn chạy](Modules/DOTS/Usage.md) | Scene mô phỏng, điều khiển, test và build |
| DOTS / Swarm | [Kiểm thử và đo hiệu năng](Modules/DOTS/Validation.md) | Tiêu chí, bằng chứng thực thi và phương pháp benchmark |
| DOTS / Swarm | [Dữ liệu kiểm chứng](Modules/DOTS/Evidence/README.md) | CSV, JSON, ảnh Player và NUnit XML |
| DOTS / Gameplay | [Kiến trúc](Modules/DOTSGameplay/Architecture.md) | ECS authoritative cho dân, quân, cừu, công trình, tài nguyên, xây và huấn luyện |
| DOTS / Gameplay | [Hướng dẫn chạy](Modules/DOTSGameplay/Usage.md) | Tích hợp command/spawner, kiểm tra Entity/view và Player smoke |
| DOTS / Gameplay | [Kiểm chứng](Modules/DOTSGameplay/Validation.md) | Test gameplay, tích hợp SampleScene, giới hạn bằng chứng và checklist |
| DOTS / Monk | [Đạn phép tím](Modules/DOTSGameplay/MonkSpell.md) | Animation, huấn luyện, va chạm đạn và hiệu ứng nổ |
| DOTS / Combat Test | [Sân thử combat](Modules/DOTSGameplay/CombatTest.md) | Chọn quân, rải quái bằng chuột và bật tấn công theo yêu cầu |
| DOTS / Gameplay | [Bằng chứng](Modules/DOTSGameplay/Evidence/README.md) | Đợt 16/10/2026: 32 test EditMode và 18 check tích hợp Player |
| Procedural Generation | [Nghiên cứu và đề xuất](Modules/ProceduralGeneration/Research.md) | Lựa chọn thuật toán sinh cỏ/nước, phân bố cây/vàng/cừu và ràng buộc đường đi |
| Procedural Generation | [Kế hoạch triển khai](Modules/ProceduralGeneration/ImplementationPlan.md) | Sáu mốc và trạng thái lát cắt đầu tiên |
| Procedural Generation | [Kiến trúc](Modules/ProceduralGeneration/Architecture.md) · [Cách chạy](Modules/ProceduralGeneration/Usage.md) · [Kiểm chứng](Modules/ProceduralGeneration/Validation.md) | Core xác định theo seed, scene integration, quét 1.000 seed và phần còn phải kiểm chứng trong Unity |
| Procedural Generation / S4 | [Regions + preview](Modules/ProceduralGeneration/S4-Regions.md) | StrategicRegions v2, graph ba vùng/hai cửa/landmark, preview không sửa scene; 10/10 tests, 128 seed mỗi preset |
| Procedural Generation / S5 | [Resources/topology](Modules/ProceduralGeneration/S5-ResourcesTopology.md) · [Log seedcheck](Modules/ProceduralGeneration/S5-SeedCheck-2026-11-12.txt) | Strategic v3, budget vùng/3 vàng landmark/clearance; 17/17 tests,1000 seed mỗi preset không lỗi; gameplay chờ S6 |
| Game Flow | [Màn hình tải trận](Modules/GameFlow/Loading.md) · [Kiến trúc](Modules/GameFlow/Architecture.md) · [Cách chạy](Modules/GameFlow/Usage.md) · [Kiểm chứng](Modules/GameFlow/Validation.md) | Khởi đầu MainMenu, nhập/random seed trước trận, vào ProceduralGame, tạm dừng, tùy chọn âm lượng và thoát |
| UI Glow | [Cách gắn component và chỉnh preset](../Assets/UI-Glow/README.md) | Glow dùng lại cho UGUI Image và TextMeshPro SDF |
| Placement Preview | [Lưới đặt công trình và cách kiểm chứng](Modules/GameExperience/PlacementPreview.md) | Lưới dấu cộng, footprint và chuyển động của bản xem trước |
| World Sprite Glow | [Cách gắn, tích hợp và giới hạn](Modules/GameExperience/WorldSpriteGlow.md) | Glow URP theo màu sprite hoặc màu tùy chỉnh, có fog mask trong ProceduralGame |
| Scene thử post-processing | [Cách dùng và phạm vi](Modules/Lighting/PostProcessingPreview.md) | Gallery vật thể, chỉnh giờ và animation, so sánh grading URP, SpriteGlow và Bloom |
| Procedural Generation / S6a + D3a | [Scene, gateway và wave DI](Modules/ProceduralGeneration/S6-Integration.md) | Strategic scene, ba seed spawn/path/radius checks và legacy bootstrap PASS; S6/D3 tổng thể PARTIAL |
| Procedural Generation / S6b + D3b | [Kinh tế vùng và resource binding](Modules/ProceduralGeneration/S6b-EconomyResourceDI.md) |3seed worker/nộp/StoragePit/fog-minimap-camera API; cây/mỏ qua DI và lifecycle checks PASS; còn wave/DI để hoàn tất S6/D3 |
| Procedural Generation / S6c | [Wave và lifecycle](Modules/ProceduralGeneration/S6c-WavesLifecycle.md) · [Raw checks](Modules/ProceduralGeneration/S6c-WaveChecks-2026-11-13.txt) | Sửa trễ wave, approach radius so legacy3seed, retreat và menu reload PASS; S6/D3 vẫn PARTIAL |
| Dependency Injection / D3c1 | [Construction process](Modules/DependencyInjection/D3c1-Construction.md) | BuildingProcess constructor DI, caller/placement guards và construction/UI checks PASS; D3 tổng thể PARTIAL |
| Dependency Injection / D3c2 | [Procedural/spawners](Modules/DependencyInjection/D3c2-ProceduralSpawners.md) | Explicit refs/Initialize, suppression và legacy regeneration/cleanup/deposit/menu checks PASS; manual P/click được người dùng xác nhận15/11 |
| Dependency Injection / D3c3 | [Production/lifecycle](Modules/DependencyInjection/D3c3-Production.md) | Producer DI, debit sau accepted, training/FIFO/pool lifecycle API PASS;59/59 DOTS+17/17 procedural, manual được người dùng xác nhận15/11 |
| Dependency Injection / D3c4a | [Projectile factory/startup](Modules/DependencyInjection/D3c4a-ProjectileFactory.md) | Đạn dùng factory được cấp bridge, native/legacy damage/pool/caller checks PASS; root khởi động gameplay idempotent sau bind; tiếp D3c4b Unit graph |
| Dependency Injection / D3c4b | [Unit DI/lifecycle](Modules/DependencyInjection/D3c4b-UnitLifecycle.md) | D3 DONE: binding/global-null/pool/nav/SampleScene/direct unregister và worker pool qua menu→game mới PASS; D4 toàn project còn lại |
| Procedural Generation / S6 final | [Nghiệm thu16/11](Modules/ProceduralGeneration/S6-FinalValidation.md) · [Raw log](Modules/ProceduralGeneration/S6-FinalChecks-2026-11-16.txt) | S6 DONE: matrix0/1/1543 +manual +pool reload +17procedural PASS;59DOTS sau code cuối giữ nguyên; tiếp S7 |
| Procedural Generation / S7 | [Presentation/khám phá/ảnh](Modules/ProceduralGeneration/S7-Presentation.md) | DONE: vùng/đường/landmark, decor không collider, glyph sau explored, night readability;3seed/API/ảnh/user acceptance,59+17 PASS; tiếp S8 |

`DOTS` và `DOTSGameplay` là hai phần tài liệu của cùng nền runtime tại `Assets/Game/DOTS`: phần đầu tập trung Swarm/quái/đạn, phần sau giải thích gameplay RTS. Không coi chúng là hai implementation tách rời cần tự lắp lại.

## Quy ước cho các module tiếp theo

Mỗi module lớn có thư mục riêng dưới `Docs/Modules`, ví dụ `ProceduralGeneration`. Giai đoạn nghiên cứu có thể bắt đầu bằng `Research.md`; khi triển khai, cấu trúc tối thiểu gồm `Architecture.md`, `Usage.md` và `Validation.md`.

Tài liệu cần trả lời: vấn đề gì được giải quyết; dữ liệu nào được lưu; thuật toán nào được dùng và tại sao; module giao tiếp với phần còn lại thế nào; cách tái lập bài chạy; bằng chứng kiểm thử; giới hạn và hướng phát triển.

Không ghi tính năng dự kiến thành tính năng đã có. Mỗi kết quả hiệu năng phải đi kèm số lượng thực thể, kịch bản, cấu hình máy, loại build, độ phân giải và điều kiện bật/tắt hiển thị.

Khi thêm module hoặc đổi ranh giới kiến trúc, cập nhật trang tổng quan và đường dẫn trong danh mục này cùng tài liệu module. Giữ artifact lịch sử rõ ngày; chỉ ghi test/benchmark mới khi đã thực thi và có bằng chứng.


- [Thanh lệnh chung và phím tắt](Modules/SharedActionBar/README.md)
**[Cân bằng kinh tế và cây công nghệ](Modules/Progression/SurvivalResearch.md)** gồm bảng giá quân, công trình, 15 công nghệ và cách chơi thử.

