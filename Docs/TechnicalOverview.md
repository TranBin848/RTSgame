# Tech docs — tổng quan và bàn giao RTSgame2026

[Chinh phạt đồn địch](Modules/Conquest/Architecture.md) — trận mới, quân đồn trú, xuất kích ban đêm, tài nguyên quý và checkpoint v4.

**13/12 — [Cây công nghệ 50 node](Modules/Progression/EvolutionTree.md)** bổ sung 30 nâng cấp thường, 5 lựa chọn kết hợp, nền Liquid và checkpoint phiên bản 3.

**04/12 — [Cây công nghệ 15 nút](Modules/Progression/SurvivalResearch.md)** tích hợp lựa chọn kết hợp, kiện hàng, tiếp đạn, sửa chữa, quân nhu và chỉ điểm vào ECS, UI và dữ liệu lưu trận. Cân bằng năm đêm đang chờ playtest.

**30/11 — bóng silhouette đã vào gameplay:** nắng theo clock, bóng theo đèn công trình, batch cả sprite và enemy ECS; tắt ellipse cũ, mask đất/fog từng pixel, giữ flash/nghiêng/outline. Kiểm0/1/1543 và83/83DOTS đạt; CPU chỉ đo riêng8+1caster trong Editor, chưa Player/full-save-load/crowd GPU. [Cấu hình và bằng chứng](Modules/Lighting/GameplayIntegration.md).

**30/11 — bụi cỏ trong map procedural:** rải4prefab animation thành cụm, mục tiêu160; toàn footprint trên cỏ, tránh nước/resource/đường/pad/công trình và ẩn nếu xây chồng. Unity MCP kiểm0/1/1543 đạt, seed1lặp khớp, Core/nav giữ nguyên. Chưa Player/full regression/đo hiệu năng. [Cấu hình và bằng chứng](Modules/ProceduralGeneration/BushDecoration.md).

**30/11 — prefab decoration và Emission dùng chung:** thêm Bush1–Bush4 có Animator; MainMenu dùng prefab cây/vàng gameplay và material Emission theo loại. Đã kiểm animation/flash menu, 132 resource gameplay, chỉnh intensity/radius và shader trong Editor. Chưa Player/full regression/đo hiệu năng. [Thiết kế và cách dùng](Modules/GameExperience/ResourceDecorationPrefabs.md).

**29/11 — Outline Width trên Material:** `FootDepth.mat` cho chỉnh độ dày0–4texel (mặc định1), áp dụng cả khi chỉnh asset trong Play. Đã kiểm live runtime copy và GPU width0/1/2/fog. [Cách chỉnh và kiểm chứng](Modules/GameExperience/E5-DepthOcclusion.md). Chưa Player/full regression.

**29/11 — Viền chọn và tinh gọn hiệu ứng:** khôi phục outline trắng ngay trong FootDepth, bỏ vòng chọn dưới chân và bụi khai thác cam; giữ flash trắng cây/vàng. Đã kiểm Editor chọn/bỏ chọn/chọn nhóm trên7đơn vị/công trình, GPU outline/fog, Gather không tạo pulse, Deposit và flash vẫn chạy. [E5 outline](Modules/GameExperience/E5-DepthOcclusion.md) · [E6 bỏ bụi](Modules/GameExperience/E6-ActionFeedback.md). Chưa Player/full regression/đo GPU mới.

**29/11 — Khôi phục flash cây/vàng:** sửa xung đột SpriteHitFlash đổi material trong khi E5 ghi đè FootDepth mỗi frame. Flash dùng property block trên shader chiều sâu, giữ fog/alpha. Đã kiểm Unity gather-hit route cây/vàng, fade, GPU fog và legacy material fallback. [Nguyên nhân và bằng chứng](Modules/GameExperience/E6-ActionFeedback.md). Chưa Player/full regression cho bản sửa.

**29/11 — Cho dân đi làm ban ngày:** thêm nút HUD để hủy đường về hoặc cho dân ra khỏi TownHall trong Day, nối lại việc cũ nếu còn hợp lệ. Dùng lại command ECS bình minh; đã kiểm Editor cargo/resource/construction, không teleport dân đang về, duplicate, Dusk/Night/pause/dead guards. [Implementation và bằng chứng](Modules/GameExperience/E8-ExpansionCommands.md). Chưa build Player/hồi quy SaveLoad cho thay đổi này.

**29/11 — Game Flow chọn seed:** MainMenu là scene đầu bản build và mặc định khi Play trong Editor; Chơi mở bảng nhập seed hoặc tự chọn ngẫu nhiên. Đã kiểm Editor seed 0 lặp lại cùng terrain/resources, seed tự động, biên Int32 âm, input lỗi và pending seed không rò sang direct scene load. [Cách chạy](Modules/GameFlow/Usage.md) · [Phạm vi kiểm chứng](Modules/GameFlow/Validation.md). Chưa build Player/hồi quy SaveLoad cho thay đổi này.

**25/11 — Save/Load SL7–SL9 đã qua kiểm tự động trên Windows.** Continue khôi phục checkpoint sau khi mở process mới, thông báo khi dùng backup và giữ pause. SL8 đo capture, I/O và hydrate, gồm 10 vòng tải liên tiếp. Nghiệm thu người chơi vẫn mở. [Kết quả và build](Modules/SaveLoad/SL9-Report.md) · [Số đo](Modules/SaveLoad/SL8-Report.md)

**25/11 — Save/Load SL6 đã kiểm trong Editor.** Tải checkpoint qua Day, Dusk và Night, giữ tiến độ wave, fog và báo cáo. Rollback của trận hiện hành khôi phục cả trạng thái pause khi apply lỗi. [Báo cáo SL6](Modules/SaveLoad/SL6-Report.md) · [Gameplay đang chạy ở SL5](Modules/SaveLoad/SL5-Report.md)

**24/11 — FourFrontiers FR0–FR7 đã triển khai/kiểm và người dùng nghiệm thu:** [bàn giao](Modules/ProceduralGeneration/FourFrontiers-Implementation.md). Unity và .NET đạt 1.000 seed; 165/165 EditMode, 14/14 lượt Player, 18/18 legacy PASS; Windows không lỗi/cảnh báo. SL4 v4 cold-process seed 0/1/1543 khớp canonical. V4 có năm vùng, bốn tuyến và hai gateway; asset scene riêng; schema 2 lưu provenance fallback. Xem báo cáo cho số đo, giới hạn và build cuối. Editor sạch, seed 1, ngoài Play/pause/compile.

**24/11 — FourFrontiers v4:** [Triển khai FR0–FR7](Modules/ProceduralGeneration/FourFrontiers-Implementation.md). ProceduralGame dùng asset năm vùng riêng sau khi người dùng đồng ý preview; giữ hai gateway/quota/timing và preset v3. Save schema2 lưu provenance dự phòng; SL4 vẫn chỉ first-day/idle-work. Trạng thái kiểm chứng xem báo cáo, không suy thành Save/Load toàn trận.

**24/11/2026 — Save/Load SL4 DONE lát cắt kỹ thuật:** [SL4 report](Modules/SaveLoad/SL4-Report.md), [tiến độ](Modules/SaveLoad/Progress.md). MainMenu→LoadGame trướcAwake, finalmap/entity hydrate/remap2lượt, không startinggrant/resource duplication; pause/camera giữ tớiResume.148/148tests,WindowsMono build0errors/0warnings,cold-process0/1/1543 canonicalPASS; preflight10ca/applyfailhold/ResumePASS. SL4 chỉfirstDay/idle-work, từ chối activecargo/build/train/research/projectile/deadactors; tiếp SL5,SL6–SL9 chưađạt, chưaContinueUI/rollback/fullsave-load hoặcRelease latency. [SL3 capture](Modules/SaveLoad/SL3-Report.md) giữ lịch sử riêng.

**24/11/2026 — E10 Release và budget baseline đã kiểm:** [bàn giao/config/raw evidence](Modules/GameExperience/E10-ReleaseHandoff.md). Windows x64 Mono/Ultra/1080p/vSync1, build0lỗi/0cảnh báo;89/89 EditMode,18/18 SampleScene smoke,15/15 procedural lifecycle PASS. G5 ba seed1 và military1543 đều p95≈13,888ms; tải đêm8đèn/32pulse/94quái p95=13,8952ms. Mọi capture foreground hợp lệ; GC Release unavailable. Đóng budget G5 cho candidate/batch này, không sửa kết quả lịch sử3/4. E10 nghiệm thu cuối PARTIAL: G3manual người dùng giữ mở, E9holdoutEconomythua và thẩm mỹ/audio/máy thứ hai chưa nghiệm thu.

**24/11/2026 — E9 candidate76-v1 triển khai/kiểm Editor; cân bằng PARTIAL:** [lịch chiến thuật và evidence](Modules/GameExperience/E9-TacticalNights.md). Plan Resources riêng,root inject; Skull/Gnoll stats giữ nguyên,5role/tổhợp/hướng/nhịp,WaveSeed8001hash độc lậpglobalRNG,Dusk cùngdata,dawnstop/retreat.89/89EditMode9.1491996s,76spawns/edge/retry/legacyPASS;16matrixledger/prefixPASS. Training0/1/1543:control3thua/active9thắng; holdout137/901:controlvàEconomyđềuthua,khôngtunehoặcgiấu kếtquả. RealtimeEditorseed1timeScale1/675sVictory5đêm/Hall1200,45mẫu/76spawnAuditPASS,PNGbriefing/Night5/result. Chưa manualbalance/Player,G3/G5vẫnmở. Seed1/scene sạch ngoàiPlay khôi phục; E10 là mốc kế tiếp khi được yêu cầu.

**24/11/2026 — E8 implementation/kiểm Editor đã xong, G3manual OPEN theo người dùng:** [preview và command nhóm](Modules/GameExperience/E8-ExpansionCommands.md). Root inject Expansion service/HUD; BFS read-only cùng nativegrid, cost/đường tài nguyên–kho/gateway chỉ vùng biết; recall/rally accepted/already/rejected, giữ cargo/suspendedwork qua dawn, returning chưa tới Hall không teleport.89/89EditMode11.3236323s, scene movement/resume/pause/dead/unknown/lifecyclePASS. A/Bseed0wave8001 trong535s: Hall80vàng/19.9s,kho240vàng/.7s,giá100W100G→+60Gnet đổi100W; emptydepot0income/range14.13,cả3thuađêm4. Chưa Player/performance/naturalE8; Archer spawnclearance limitation trong report. Seed1/scene sạch ngoàiPlay khôi phục. Người dùng chưa thửG3; không đóng gateđầyđủE8/G3/G5; tiếpE9 khi được yêu cầu.

**24/11/2026 — E7 DONE implementation/kiểm kỹ thuật Editor:** [Bình minh và tổng kết](Modules/GameExperience/E7-DawnReports.md). MatchStatistics trên WalletEntity tách grant/deposit/spend/loss/TownHall damage/research; fog counter khám phá, service chốt Night→Day và result freeze cùng formatter qua DI.86/86EditMode5.1817389s, controlled ledger/reopen/pause/lifecycle/legacy PASS; lượt camera cố định clock thật675s thắng5đêm,Hall986/1200,45mẫu ví/5snapshot khớp. PNG3pha/dawn/result và UIABBA Editor đã lưu; export terminal recovered từ frozen state sau lỗi Vector3 serialization, log gốc giữ nguyên. Chưa PlayerAB/video/manual đợt A, G3/G5 vẫn mở. Tiếp E8 khi được yêu cầu; checkpoint dưới là lịch sử.

**24/11/2026 — E6 DONE phạm vi implementation/Editor:** [Phản hồi hành động và research](Modules/GameExperience/E6-ActionFeedback.md). Root inject consumer; gather/deposit/completion từ queue authoritative, impact từ ApplyDamage, Cargo/Fortify từ snapshot. Pool32, badges128, impact buffer256; GPU màu/alpha/fog, sáu completion khi cây mở/đóng, giữ queue/đạn/base profile, pause/death/pool/destroy/reload/legacy PASS;84/84 EditMode6.6024524s. Không đổi công thức damage/economy/research hoặc prefab gameplay; ProceduralGame sạch seed1 ngoài Play/pause/compile. Chưa Player/performance/manual thẩm mỹ E6; tiếp E7, G3/G5 vẫn mở. Các checkpoint bên dưới là lịch sử.

**24/11/2026 — E5 DONE phạm vi implementation/Editor:** [Depth/occlusion report và ảnh](Modules/GameExperience/E5-DepthOcclusion.md). Root inject WorldDepthPresentation cùng generated resource root/decor; SpriteRenderer và native dùng foot depth, contact/ring là mesh batch có sorting order, upper-only stipple40%, point/pixel snap và fog mask từng pixel. Collider/pivot/transform gameplay giữ nguyên; native chỉ thêm render metadata FootOffset và material/contact mode, không tham chiếu gameplay MonoBehaviour. GPU +12ảnh route Move native trong3pha,96enemy fixture, pool/pause/destroy/unload/reload/legacy và S7/E4 PASS;81/81 EditMode10.2861536s. E2 glow mask/tint và pixel facade đã kiểm; core map hash/quota/clock giữ nguyên. Editor cuối ProceduralGame sạch, seed1 ngoài Play/pause/compile. Chưa Player/performance/manual thẩm mỹ E5; tiếp E6, G3/G5 vẫn mở.

**23/11/2026 — E4 DONE phạm vi implementation/Editor:** [Daytime regions và ảnh/evidence](Modules/GameExperience/E4-DaytimeRegions.md). Mở rộng presentation S7 bằng partial Daytime, root cấp clock; seed riêng314159, trần220chi tiết mới/12ambient, sửa crop bụi8frame. Ba seed0/1/1543 hash gameplay khớp Core v3, visual deterministic, fog/clearance/RNG/lifecycle/legacy và native khai thác/nộp/xây PASS;81/81 EditMode6.4467015s. Seed gốc1 đã khôi phục, Editor sạch ngoài Play/pause/compile,0Exception. Người dùng đã nghe chuông E3. Chưa đo Player E4 hoặc nghiệm thu thẩm mỹ E4; tiếp E5, G3/G5 vẫn mở. Các checkpoint dưới là lịch sử.

**23/11/2026 — E3 DONE phạm vi implementation/Editor:** [Dusk warning và evidence](Modules/GameExperience/E3-DuskWarning.md). Root inject cảnh báo trên HUD, một signal/Dusk, countdown theo clock, dấu hướng chỉ gateway đã khám phá và ghi rõ possible approach. Natural Day→Dusk→Night với pause menu2s, cleanup/reload/RNG/fog và81/81 regression PASS; giữ60/30/45. Đã chỉnh banner tránh thanh wave qua ảnh. Chưa đo Player E3 hoặc nghiệm thu nghe thiết bị thật. Tiếp E4, G3/G5 vẫn mở; checkpoint bên dưới là lịch sử.

**23/11/2026 — E2 DONE phạm vi đã kiểm:** [Night lighting/ảnh/Player A/B](Modules/GameExperience/E2-NightLighting.md). Root inject đèn TownHall/Tower/depot, glow có visibility mask từng pixel, trần8Light2D trong camera.81/81 tests, fixtures/GPU/lifecycle/legacy PASS; Windows Release0lỗi/0cảnh báo,2cặp seed1 p95≈13.89ms đạt gate tăng≤10% với1đèn. Chưa Player8đèn hoặc đóng G5/G3. E0 đã nghiệm thu; tiếp E3. Các checkpoint “tiếp E2” bên dưới là lịch sử.

**23/11/2026 — E0 đã được người dùng nghiệm thu:** [xác nhận và giới hạn bằng chứng](Modules/GameExperience/Evidence/E0/Acceptance.md). E1 đã kiểm Editor; tiếp E2 ánh sáng đêm. Các trạng thái chờ E0 bên dưới là lịch sử.

**23/11/2026 — E1 DONE phạm vi Editor:** [Game Experience palette/ownership và ảnh A/B](Modules/GameExperience/E1-ArtDirection.md). Root inject EnvironmentPresentationDefinition cho clock; grading đồng nhất terrain/sprite/instanced, config riêng ProceduralGame. Timing60/30/45, gameplay và SampleScene giữ nguyên. Integration/legacy/reload +81/81 EditMode PASS; chưa Player/perf E1. E0/manual drag vẫn PARTIAL theo người dùng; tiếp E2. Đoạn lập kế hoạch bên dưới là lịch sử trước implementation.

**23/11/2026 — lộ trình hình ảnh và gameplay tiếp theo:** [Game Experience E0–E10](Modules/GameExperience/BuildPlan.md) bắt đầu bằng nghiệm thu cây công nghệ còn dở, tiếp palette/đêm/hoàng hôn/ngày/chiều sâu/phản hồi, rồi mở rộng/wave/Release. Chỉ lập kế hoạch, giữ sáu tech; không tự đóng G3 hoặc budget G5.

**21/11/2026 — G5 đã đo candidate Windows Release.** Bản build Mono giữ Unity và URP của dự án. P95 ở 1080p/Ultra đạt ngưỡng 16,67 ms ở 3/4 lượt. Build plan giữ G5 mở do độ lặp chưa đạt budget. [Báo cáo G5](Modules/Progression/G5-ReleaseOnscreen.md)

**21/11/2026 — G4 đã kiểm chứng bản sửa navigation.** `TilemapManager` giữ layer mask và tái sử dụng danh sách collider khi kiểm ô đi được. Trace Development Player xác định nguồn của spike 1 MB ở lúc bắt đầu đêm 1. Kết quả trước/sau và giới hạn đo nằm trong [báo cáo G4](Modules/Progression/G4-FrameProfiling.md).

**21/11/2026 — G3 chờ người chơi nghiệm thu.** `ProceduralGame` dùng TownHall 1200 HP. Trên map procedural có gateway, `GameSceneCompositionRoot` chốt bán kính wave sau khi làm cầu nối cho các công trình đầu trận vào ECS. Thử nghiệm theo ba seed và bộ 81 bài EditMode đã xong. [Báo cáo G3](Modules/Progression/G3-EconomyExpansion.md)

**19/11/2026 — G2 DONE phạm vi shortlist:** [G2 report](Modules/Progression/G2-PressurePilot.md), [Progress](Modules/Progression/Progress.md).9native/2candidateHP và1trậnrealtime đạt gate; lưu **Hall1600HP riêngProceduralGame**. Cseed1 thuađêm4, E/M thắng; realtimeE thắng/Hall1338. Diff so đầuđợt đúng1giá trị scene, prefabTownHall100/SampleScene10000/tech/wave/clock giữ nguyên. RunnerEditor tạm đãgỡ. G3 kếtiếp: kiểm sớm controlseed0, logistics và côngtrình bỏtrống; chưa nghiệm thu mọiseed hoặc đoPlayer/perf mới. Các checkpoint dưới là lịch sử trướcG2.

**19/11/2026 — G0–G1 DONE phạm vi baseline/policy:** [G01 validation](Modules/Progression/G01-Validation.md), [hợp đồng đo](Modules/Progression/G01-MeasurementContract.md), [NextPhasePlan](Modules/Progression/NextPhasePlan.md).12run/3seed×4policy đạtledger/HPresolve; quân chủ động tham chiến, control vẫn thắng3/3. Sửa worker snapshot gửi triggerAttack sai (controller dùng isAttacking), Unity self-check trước/sau đạt; không đổi native simulation/HP/wave/giá. G2–G7 chưa làm, chưa Player/perf/manual mới. MCP19/11 chọn đúng instance nhưng chưa đọc lại live scene; Editor cuối xác nhận18/11 sạch/seed1/ngoàiPlay-pause-compile, có log kết nối/plugin và warnings được lưu. Bản bàn giao17/11 dưới đây là lịch sử, không thay cho kết quả mới.

**17/11/2026 — hoàn tất build plan S0–S9 và D0–D4 trong phạm vi đã chốt.** [S9 nghiệm thu](Modules/Progression/S9-Acceptance.md), [D4 DI/audit](Modules/DependencyInjection/D4-Validation.md), [Progress bàn giao](Modules/Progression/Progress.md) là trạng thái hiện tại; các checkpoint cũ dưới đây là lịch sử.81/81EditMode+18/18Player smoke PASS, Windows Development build succeeded; có startup phases,CSV19191frames/89.998s vàPNG world thật trênseed1/v3. Medianframe3.7341ms/p958.5298ms vàload→Ready836.3275ms chỉ áp workload/máy/offscreen được ghi, không là FPSuniversal. GC/frame còn144Bmedian vàspike~1MB; survival control không thao tác vẫn thắng là giới hạn balance. Editor cuối ProceduralGame sạch/seed1/ngoàiPlay-pause-compile,0Exception. Không nâng Editor/pipeline/package hoặc claim đã sửa nguyên nhân crash cũ.

**S8 PARTIAL16/11:** S8a luồng kỹ thuật đã xong: native outcome/goal5đêm/terminal guards, resultUI/replay/menu/clock quaDI. Final64/64DOTS+17/17procedural PASS;6policy0/1/1543 đều thắng, HP hall81–94%, chưa đặt kho landmark. User yêu cầu để manual test chờ, cân bằng chưa nghiệm thu; không coi toànS8DONE. Đọc [MatchFlow/report](Modules/MatchFlow/Architecture.md) và [checkpoint](Modules/Progression/Progress.md); tiếp manual/S8b, rồiD4/S9.

**Đóng S7 ngày16/11/2026 — DONE:** presentation nhận map/fog qua root, tạo tint vùng/đường/pad, cụm decor và watchpost không collider; minimap chỉ hiện glyph sau khám phá, đêm dễ đọc hơn. Checks0/1/1543, selection/gather/build, ảnh cùng seed/camera ngày–đêm và người dùng xác nhận “Ổn, dễ nhận ra”.59/59DOTS+17/17procedural PASS. Editor ProceduralGame sạch/seed1/ngoài Play-pause-compile,0Exception mới. Đọc [S7 evidence/ảnh](Modules/ProceduralGeneration/S7-Presentation.md), [Progress](Modules/Progression/Progress.md); tiếp S8 trận/cân bằng, D4 và S9 còn lại. Không đổi Core/quota/timing/pipeline hoặc tuyên bố Player/FPS đã đo.

**Đóng S6/D3 ngày16/11/2026 — DONE theo build plan:** matrix0/1/1543 economy/build/fog-camera/input/3chu kỳ đêm và manual đã đạt; worker pool qua menu→game mới nhận đúng scene services, làm việc/return sạch;17/17procedural PASS8,1212562s.59/59DOTS sau code cuối giữ nguyên, không sửa gameplay trong lượt chốt. Editor ProceduralGame sạch/seed1/ngoài Play-pause-compile,0Exception mới. Tiếp **S7 nhận diện vùng/landmark và khám phá**; D4/UI/fog/input/camera/renderer toàn project vẫn TODO, chưa Player/perf/balance mới. Đọc [S6 nghiệm thu](Modules/ProceduralGeneration/S6-FinalValidation.md), [D3c4b](Modules/DependencyInjection/D3c4b-UnitLifecycle.md), [Progress](Modules/Progression/Progress.md); các checkpoint bên dưới là lịch sử.

Điểm tiếp mới nhất **15/11/2026 — D3c4a:** Projectile bỏ bridge global; ba ranged callers dùng factory GameManager với bridge đã cấp, native tạo Entity trực tiếp/legacy dùng pool. Native/legacy damage và scene ownership checks PASS; root gọi BeginGameplay sau bind để sửa reload wallet0/listener0, repeat-start và menu→game→menu→game PASS. Regression59/59 DOTS+17/17 procedural. [D3c4a Evidence](Modules/DependencyInjection/D3c4a-ProjectileFactory.md), [Progress](Modules/Progression/Progress.md): tiếp D3c4b Unit/Worker/Structure/Sheep/AIPawn dependencies và pool lifecycle. Manual D3c3 đã được người dùng xác nhận; D3c4a còn manual mới, D3/S6 PARTIAL, chưa Player/performance/fullcombat.

Trạng thái mới nhất **15/11/2026 — D3c3:** ProductionBuilding nhận game/bridge tại bind; action chỉ debit khi enqueue được chấp nhận, teardown dọn producer/UI. Training/FIFO/tech/pool return-reuse/destroy và menu reload API PASS; pool nhận owner Scene, fog defer khi thiếu runtime data. Regression59/59 DOTS +17/17 procedural. [D3c3 Evidence](Modules/DependencyInjection/D3c3-Production.md) và [Progress](Modules/Progression/Progress.md) là điểm tiếp: D3c4 Unit/Structure/Worker/Projectile adapters và factory/pool dependencies còn lại. Manual D3c2 đã được người dùng xác nhận; D3c3 còn checklist mới, D3/S6 vẫn PARTIAL. Chưa Player/performance/cross-scene pooled reuse.

Điểm tiếp mới nhất **13/11/2026 — D3c1:** BuildingProcess nhận GameManager/bridge qua constructor; callers và guard đặt nhà đã cập nhật. Unity dependency/construction/queue/removed-view checks tại ProceduralGame và SampleScene PASS; regression58/58 DOTS +17/17 procedural. [D3c1 Evidence](Modules/DependencyInjection/D3c1-Construction.md) và [Progress](Modules/Progression/Progress.md) ghi phần chưa làm: D3c2 procedural/spawner, tiếp production/train/factory/pool. D3/S6 vẫn PARTIAL.

Tiếp nối **13/11/2026 — S6c:** đã kiểm wave45giây/3wave/12quái, retreat và so arrival với legacy trên3seed; sửa timer trễ so UI, sinh quái tại hành lang gateway cùng radius legacy thay vì sát biên. Menu→game→menu→game đã kiểm, cleanup xóa cờ map cũ. Regression58/58 DOTS +17/17 procedural PASS sau sửa. [S6c Evidence](Modules/ProceduralGeneration/S6c-WavesLifecycle.md) và [Progress](Modules/Progression/Progress.md) ghi giới hạn; tiếp D3c, S6/D3 vẫn PARTIAL.

Trạng thái mới nhất **13/11/2026 — S6b/D3b:** worker khai thác Economy/GoldFrontier rồi nộp, xây StoragePit tại landmark và kiểm fog/minimap/camera bằng API trên3seed; resource nodes được inject bridge/map, lifecycle/claims/nav PASS. Regression58/58 DOTS và17/17 procedural. [S6b Evidence](Modules/ProceduralGeneration/S6b-EconomyResourceDI.md) và [Progress](Modules/Progression/Progress.md) là điểm tiếp: S6c wave đêm/áp lực và D3c DI còn lại. S6/D3 vẫn PARTIAL.

Cập nhật mới nhất **12/11/2026 — S6a/D3a:** ProceduralGame dùng strategic v3, wave nhận dependency từ root và spawn qua gateway. Ba seed spawn/path/radius checks + SampleScene legacy PASS; regression58/58 DOTS và17/17 procedural. Đọc [S6 Integration](Modules/ProceduralGeneration/S6-Integration.md) và [Progress](Modules/Progression/Progress.md) trước các checkpoint lịch sử bên dưới. S6/D3 vẫn PARTIAL: kinh tế hai vùng, xây tuyến, fog/camera và wave thật còn phải kiểm.

Đối chiếu nền DOTS ngày **26/10/2026**; cập nhật luồng menu/gameplay ngày **05/11/2026**. Đây là trang bắt đầu đọc khi quay lại phát triển dự án. Các chi tiết thuật toán và bằng chứng thực thi nằm trong tài liệu module được liên kết bên dưới.

## 1. Trạng thái kiến trúc hiện tại

**Dự án đã triển khai DOTS cho logic thực thể gameplay.** Trong `SampleScene` có bridge và navigation grid được cấu hình, ECS quản lý quái, đạn, dân, lính, cung thủ, cừu, công trình và trạng thái khai thác tài nguyên. Các chức năng kinh tế gồm khai thác, mang/nộp hàng, ví tài nguyên, xây dựng, huấn luyện và trú nhà.

Kiến trúc là **ECS simulation kết hợp GameObject presentation**. Việc còn thấy `WorkerUnit`, `WarriorUnit`, `StructureUnit`, `SheepUnit`, Animator hoặc SpriteRenderer trong Hierarchy là chủ đích của thiết kế. Khi một Unit đã bind Entity, AI và di chuyển cũ của nó được bỏ qua; view đọc kết quả từ ECS. Quái và đạn dùng renderer instancing riêng.

UI, camera, chọn quân, fog, lịch ngày/đêm, lịch wave và thao tác placement vẫn được điều phối bằng MonoBehaviour. Không phải mọi script trong dự án đều đã chuyển thành ECS system. Các nhánh legacy còn trong code hỗ trợ đường chạy khi không có bridge; chỉ đọc các lớp Unit cũ không đủ để xác định hành vi trong scene DOTS.

## 2. Môi trường và điểm chạy

[Runbook phát hành Unity Web trên itch.io](Modules/GameExperience/ItchWeb.md#quy-trình-build-và-kiểm-thử-cho-mỗi-bản) hướng dẫn build Release, đóng ZIP, chạy HTTP local và kiểm thử HUD, checkpoint, FPS trước khi phát hành.

| Mục | Vị trí/giá trị đang khai báo |
|---|---|
| Unity Editor | `6000.3.11f1`, xem `ProjectSettings/ProjectVersion.txt` |
| Render pipeline | URP 2D; dependency Universal RP `17.3.0` |
| Package DOTS | Entities `1.4.8`, Physics `1.4.7`, Burst `1.8.29`, Collections `2.6.8`, Mathematics `1.3.3` |
| Scene khởi động bản build | `Assets/Scenes/MainMenu.unity` |
| Scene gameplay từ menu | `Assets/Scenes/ProceduralGame.unity` |
| Scene gameplay tham chiếu | `Assets/Scenes/SampleScene.unity` |
| Scene mô phỏng tải | `Assets/Scenes/SwarmSimulation.unity` |
| Cấu hình dependency | `Packages/manifest.json`, `Packages/packages-lock.json` |

Các phiên bản trên được đọc từ project, không phải đề xuất nâng cấp. Giữ Editor/render pipeline hiện tại khi phát triển tính năng không đòi hỏi thay đổi chúng.

## 3. Bản đồ mã nguồn

Các đường dẫn trong bảng tính từ thư mục gốc repository.

| Khu vực | Trách nhiệm và file nên đọc trước |
|---|---|
| `Assets/Game/DOTS/Runtime/` | Assembly `RTS.DOTS`: component, simulation system, Burst jobs, renderer, demo và benchmark recorder |
| `.../Runtime/GameplayComponents.cs` | Dữ liệu actor, worker, resource, construction, production queue và wallet |
| `.../Runtime/GameplaySimulationSystem.cs` | Command API, vòng tick gameplay, điều phối job và lifecycle dữ liệu |
| `.../Runtime/GameplayActorJobs.cs` | A*, movement, chiến đấu quân người chơi, ăn cỏ/chạy trốn của cừu |
| `.../Runtime/GameplayEconomyJob.cs` | Khai thác/nộp kho, claims, xây, huấn luyện, trú nhà |
| `.../Runtime/SwarmSimulationSystem.cs` | Vòng tick quái/đạn, spawn, tổng hợp damage, collider cache và cleanup |
| `.../Runtime/SwarmJobs.cs`, `FlowFieldJob.cs`, `SwarmMath.cs` | AI quái, spatial hash, flow field, di chuyển và collision queries |
| `Assets/Game/DOTS/Integration/` | Assembly-CSharp: cầu nối với prefab, Unit, GameManager và UI |
| `.../Integration/SwarmGameBridge.cs` | Bootstrap scene, navigation capture, quái/đạn, fog và mục tiêu chính |
| `.../Integration/GameplayGameBridge.cs` | **Phần partial của cùng class `SwarmGameBridge`**: bind view, resource registry, command adapter và event UI |
| `Assets/Game/DOTS/Editor/SwarmEditorTools.cs` | Menu tạo asset/scene, mở demo và build Windows |
| `Assets/Game/DOTS/Tests/Editor/` | `GameplaySimulationTests`, `SwarmSimulationTests`, assembly `RTS.DOTS.Tests` |
| `Assets/Game/Scripts/Units/` | Prefab configuration, API của Unit và presentation; `WarrirorUnit.cs` chứa class `WarriorUnit` |
| `Assets/Game/Scripts/Managers/` | Input, selection, Tilemap, fog, ngày/đêm và wave orchestration |
| `Assets/Game/Scripts/UI/GameFlowMenu.cs` | Menu chính, chuyển scene, tạm dừng và âm lượng |
| `Assets/Game/Scripts/Resources/`, `Utils/BuildingProcess.cs` | Adapter nguồn tài nguyên, placement/xây và tích hợp sản xuất |
| `Docs/Modules/`, `Tools/` | Tài liệu từng module, bằng chứng và script thu thập kết quả |

`RTS.DOTS` không tham chiếu các class gameplay như `Unit` hoặc `GameManager`. Các tham chiếu đó thuộc `Integration`. Thư mục Runtime vẫn có MonoBehaviour cho renderer/demo/benchmark và có `SystemBase` điều phối managed; không suy ra rằng toàn bộ assembly chỉ chứa Burst code.

## 4. Dữ liệu nào là nguồn chính?

| Dữ liệu | Nguồn trong scene DOTS | Phần còn lại đọc/ghi thế nào? |
|---|---|---|
| Vị trí, máu, faction, targetable | `CombatBody` | Bridge phản chiếu về view; command thay đổi dữ liệu mô phỏng |
| AI quân, mục tiêu, cooldown, stance | `GameplayActor` | Unit/UI gửi command; Animator nhận snapshot/sequence |
| AI quái | `SwarmAgent` cùng `CombatBody` | Wave gửi yêu cầu spawn/retreat; renderer đọc snapshot |
| Quỹ đạo, lifetime và va chạm đạn | `SwarmProjectile` | Job cập nhật; renderer vẽ; damage đi qua bộ tổng hợp chung |
| Đường đi riêng | `GameplayWaypoint` | A* tạo đường, movement job sử dụng |
| Công việc, hàng mang, chỗ khai thác | `GameplayWorker`, `GameplayResource`, `GatheringProfileData` | Worker/resource MonoBehaviour làm adapter và hiệu ứng |
| Tiến độ xây, FIFO huấn luyện | `GameplayConstruction`, `GameplayProducer`, `TrainingRequest` | Bridge phát event đổi sprite, spawn view và cập nhật queue UI |
| Gỗ, vàng, thịt của người chơi | `PlayerWallet` | GameManager chuyển lệnh và phản chiếu ra HUD |
| Icon, sprite, clip, tham số authoring | Prefab, ScriptableObject, visual library | Được đọc/sao chép sang dữ liệu runtime tại bước tích hợp |

Không tạo thêm một timer AI/kinh tế độc lập trong `MonoBehaviour.Update` cho Unit đã bind. Không cập nhật `transform.position` hoặc trừ máu trên view như nguồn dữ liệu gameplay; snapshot ECS có thể ghi đè chúng.

## 5. Luồng khởi động và mô phỏng

`SwarmGameBridge` đăng ký callback tải scene và tự gắn vào GameObject có `GameManager`. Bridge lấy hai simulation system từ default World, chụp navigation grid từ Tilemap và đăng ký Unit/resource. Scene gameplay cần Tilemap/grid hợp lệ; một scene trống hoặc prefab mở riêng không tự có đầy đủ điều kiện chạy DOTS.

Unit người chơi/cừu/công trình được gắn Entity qua `RegisterGameplayUnit` rồi `Unit.BindDots`; `AIPawn` được tắt. Quái đặt sẵn hoặc tạo trực tiếp được chuyển qua `TryConvertEnemy`, sau đó view nguồn được tắt và trả pool/hủy. `Unit.Start` và đăng ký runtime nối các đối tượng sinh sau thời điểm bridge khởi động. Khi hủy/trả pool, lifecycle gọi unregister/remove để dọn Entity và công việc liên quan.

```mermaid
flowchart TD
    Input[Input / ActionSO / manager] --> Bridge[SwarmGameBridge và command API]
    Bridge --> Economy[GameplayEconomyJob]
    Economy --> Snapshot[Snapshot spatial của CombatBody]
    Snapshot --> Actors[GameplayActorJob: AI, combat, movement]
    Actors --> Path[GameplayPathJob: yêu cầu A* mới]
    Path --> Swarm[SwarmSimulationSystem: quái, đạn, damage và cleanup]
    Swarm --> Presentation[Bridge đồng bộ view, event, UI và renderer]
```

Hai simulation system thuộc `FixedStepSimulationSystemGroup`; `GameplaySimulationSystem` được đặt trước `SwarmSimulationSystem`. Bridge nhận command và đồng bộ presentation trong vòng frame MonoBehaviour; sơ đồ mô tả luồng dữ liệu, không khẳng định tất cả command có hiệu lực ngay trong cùng frame.

AI/movement/spatial/collision có Burst jobs. Kinh tế dùng một writer để quản lý giao dịch và claims; A* dùng ngân sách request cùng vùng nhớ scratch dùng lại. Có các điểm `Complete()` giữa các stage để chuyển quyền truy cập dữ liệu. Đây không phải pipeline hoàn toàn bất đồng bộ.

## 6. Những quyết định cần giữ khi phát triển tiếp

Cập nhật 10/11/2026: D1 DI đã triển khai cho ProceduralGame. GameSceneCompositionRoot inject bridge, GameManager và resource locators; chỉ mở gameplay sau BindScene. SampleScene giữ adapter legacy. Xem [DI Usage](Modules/DependencyInjection/Usage.md) và [D1 Evidence](Modules/DependencyInjection/D1-Evidence-2026-11-10.md); các Unit/UI/factory còn lại sẽ chuyển ở D2–D4.

Yêu cầu mới ngày 05/11/2026: chuyển mã do dự án sở hữu sang dependency injection theo [thiết kế DI](Modules/DependencyInjection/Architecture.md). Đây là lộ trình chưa triển khai: code hiện còn singleton/lookup. Module mới nhận dependency tường minh; thực hiện D0/D1 trước progression, theo dõi D0–D4 trong [Progress](Modules/Progression/Progress.md). Không truyền managed services vào Burst jobs và không làm mất nguồn dữ liệu authoritative ECS.

| Quyết định đã áp dụng | Ý nghĩa khi sửa code |
|---|---|
| Flow field chung cho quái, A* riêng cho actor người chơi/cừu | Sửa đúng thuật toán của đúng nhóm; không thêm A* mỗi frame cho từng quái |
| Spatial hash giới hạn tìm hàng xóm/ứng viên collision | Không đưa lại vòng quét toàn bộ danh sách cho từng actor trong đường chạy tải lớn |
| Grid movement và Unity Physics collider queries | Không mặc định đang chạy đầy đủ PhysicsWorld/rigidbody solver; Collider2D chủ yếu phục vụ view, chọn/đặt và capture grid |
| Damage được tổng hợp một nơi | `QueueDamage` cập nhật máu ECS; không gọi tiếp damage legacy để trừ lại trên view |
| Prefab được giữ làm authoring/presentation | Thêm loại quân cần ánh xạ dữ liệu và hành vi ECS; thêm prefab đơn thuần chưa tạo AI mới |
| Renderer quái/đạn dùng `Graphics.DrawMeshInstanced` | Đây là renderer riêng; chưa dùng Entities Graphics cho toàn bộ project |
| `Entity`/`GetInstanceID()` là handle runtime | SaveIdentity64 bit đã gắn ở factories; capture/restore và remap còn trong [kế hoạch SaveLoad](Modules/SaveLoad/Progress.md) |

Xem [hướng dẫn phát triển DOTS](Modules/DOTS/DevelopmentGuide.md) để biết API nên gọi, file cần sửa và cách nối procedural generation.

## 7. Chạy và kiểm chứng

Để thử luồng game: mở `MainMenu`, đợi compile rồi Play; nút Chơi mở `ProceduralGame`. Xem [Game Flow Usage](Modules/GameFlow/Usage.md). Để thử gameplay tham chiếu: mở `SampleScene`. Để thử tải quái/đạn: mở `SwarmSimulation` hoặc menu `RTS/DOTS/Open swarm simulation`. Các menu và cờ smoke được mô tả trong [Swarm Usage](Modules/DOTS/Usage.md) và [Gameplay Usage](Modules/DOTSGameplay/Usage.md).

Chạy EditMode trong Test Runner với assembly `RTS.DOTS.Tests` khi thay đổi simulation. Với thay đổi bridge/prefab/command, bổ sung kiểm tra tích hợp Player bằng `--gameplay-smoke` và kiểm tra thủ công phần UI liên quan.

| Bằng chứng đã lưu | Phạm vi được xác nhận |
|---|---|
| [Gameplay, ngày 16/10/2026](Modules/DOTSGameplay/Validation.md) | 32 case EditMode, 18 check tích hợp Player; có artifact XML/JSON |
| [Swarm, ngày 15/10/2026](Modules/DOTS/Validation.md) | Capture quái/đạn 5.000 và 10.000 với điều kiện offscreen được ghi riêng |

Lần cập nhật tài liệu ngày 26/10 chỉ đối chiếu code, link và artifact đã lưu; không chạy lại Unity/test/benchmark. Kết quả lịch sử không chứng nhận mọi thay đổi sau đó hoặc mọi thao tác UI. Counter quái cuối smoke là snapshot, có thể thay đổi theo bài chạy.

Khi đo mới, ghi số lượng từng loại thực thể, phần cứng, build, rendering, độ phân giải, seed và thời gian capture. `SwarmSimulationSystem.LastTickMilliseconds` chỉ đo tick Swarm; không dùng riêng counter này làm tổng thời gian mô phỏng RTS vì còn `GameplaySimulationSystem`, bridge và presentation.

## 8. Phần chưa triển khai và tài liệu liên quan

Cập nhật **12/11/2026 — S5:** StrategicRegions đã version3 với budget tài nguyên theo vùng và validator sau placement; 17/17 Unity tests,1000seed strategic +1000legacy không lỗi. [S5](Modules/ProceduralGeneration/S5-ResourcesTopology.md) ghi bằng chứng và giới hạn; default gameplay vẫn legacy, strategic scene/wave integration chờ S6.

Cập nhật S4 ngày 11/11/2026: [StrategicRegions + preview](Modules/ProceduralGeneration/S4-Regions.md) đã có dữ liệu ba vùng/hai gateway/landmark và generator version2; scene mặc định vẫn LegacyMainland/version1. Budget tài nguyên theo vùng, topology gameplay cuối và wave integration chờ S5/S6.

Cập nhật S3 ngày 11/11/2026: sáu tech đã có modifiers và build/train gates, UI ba nhánh được inject; 58/58 DOTS tests và integration checks PASS. [S3 Evidence](Modules/Progression/S3-Evidence-2026-11-11.md) ghi đúng phạm vi/giới hạn; bước tiếp là S4 procedural regions, không coi đã cân bằng hoặc có save/load.

Cập nhật 11/11/2026: S1/D2 đã có một research economy_tools trong ECS và service/panel được inject từ root. Ví/state do ECS sở hữu, config là EconomyTools.asset. [Usage](Modules/Progression/Usage.md) và [Evidence](Modules/Progression/S1-D2-Evidence-2026-11-11.md) ghi 43/43 tests và giới hạn; S2 còn nghiệm thu click/hình ảnh, catalog nhiều node thuộc S3.

Đợt phát triển tiếp tech tree/incremental và procedural có vai trò chiến thuật đã có [Build plan S0–S9](Modules/Progression/BuildPlan.md). Đọc [Progress](Modules/Progression/Progress.md) để biết checkpoint và lát cắt tiếp theo; đây mới là kế hoạch, không phải chức năng đã triển khai.

Chưa có module procedural generation hoàn chỉnh, save/load Entity, networking, baking/SubScene cho toàn bộ prefab hoặc instanced rendering cho toàn bộ quân người chơi. Ba layout của Swarm demo là kịch bản dựng sẵn. Presentation của dân/quân/cừu/công trình vẫn chịu chi phí GameObject/Animator/Collider2D; benchmark quái không chứng minh hiệu năng hàng nghìn worker.

- [Danh mục tài liệu](README.md): điểm vào từng module.
- [Swarm Architecture](Modules/DOTS/Architecture.md): flow field, spatial hash, collision và renderer.
- [Gameplay Architecture](Modules/DOTSGameplay/Architecture.md): dữ liệu và luồng kinh tế/chiến đấu/xây/huấn luyện.
- [DOTS Development Guide](Modules/DOTS/DevelopmentGuide.md): quy trình mở rộng và chẩn đoán lỗi.
- [Procedural Generation](Modules/ProceduralGeneration/Architecture.md): Core sinh cỏ/nước và phân bố cây/vàng/cừu đã có; xem [Validation](Modules/ProceduralGeneration/Validation.md) cho kết quả quét seed và các bước Unity còn chưa kiểm chứng.
- [Quy ước dự án](../AGENTS.md): mỗi module lớn cần docs, validation và nguồn tham khảo riêng.

Các file code được nêu ở mục 3 và manifest là căn cứ mô tả implementation. Nguồn API/thuật toán bên ngoài nằm tại mục tham khảo của từng tài liệu Architecture; tài liệu tổng quan này không thay thế chúng.
