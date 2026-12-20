# Lưu và tải trận

## Ba slot trong MainMenu

Chọn **New Game → Enter Game**, chọn một trong ba slot và xác nhận nếu đã có dữ liệu. **Continue** hiển thị ngày, seed và loại bản lưu mới nhất của từng slot theo CapturedUtc. Slot trống hoặc không đọc được bị khóa khi tải. Trong trận, nhấn Esc để dùng **Save Game**, **Load Manual** hoặc **Load Autosave** của slot hiện tại. Tải xong chọn Resume. Game tự lưu lúc bình minh nếu trận còn tiếp tục.

GameFlowMenu.SaveLoad dùng SaveSlotStorage với manual.json, dawn.json và backup riêng. Slot 1 đọc trực tiếp Saves để giữ dữ liệu cũ, slot 2 và 3 dùng Saves/Slot2 và Saves/Slot3. Khi thay trận trong slot có dữ liệu, game tạo thư mục Run- theo thời điểm UTC. Menu chọn thư mục mới nhất có file đã ghi, bỏ qua thư mục chỉ có file tạm. Trận cũ vẫn chiếm dung lượng đĩa. Nếu thoát trước lần lưu đầu, Continue vẫn mở trận cũ. SaveCodec đọc thống kê cũ bằng cách đặt hai bộ đếm mới về 0 khi thiếu cả hai. Không thể tách các tổn thất xảy ra trước bản cập nhật.

Kiểm tra bằng cách chơi hai seed khác nhau ở hai slot, lưu tay trước khi qua đêm rồi tải lại từng bản ở Pause. Dùng Unity Profiler để đo thời gian quét slot, bộ nhớ khi giữ các snapshot và chi phí ghi file. Chưa đo trên Player cho phiên bản này. [Luồng SL7 ban đầu](SL7-Report.md)

**25/11 — SL6.** `LoadFromMenu` nhận snapshot Day/Dusk/Night của trận tactical còn chạy. Tại ProceduralGame, gọi `root.SaveCapture.RequestLoad(encodedBytes)` để preflight rồi xếp hàng tạo checkpoint ở cuối frame. Nếu request trả false, đọc `SaveCapture.LastError`. Nếu tạo checkpoint lỗi, scene hiện tại vẫn giữ và lỗi cũng nằm ở service này. Sau khi đổi scene, đọc `MatchLoadBootstrap.IsLoading`, `LastLoadSucceeded`, `LastRollbackSucceeded` và `LastError`. Tải thành công mở pause như SL4. Rollback khôi phục trạng thái pause cũ. [Cách chạy fixture SL6](SL6-Report.md)

**25/11 — SL5.** `MatchLoadBootstrap.LoadFromMenu` nhận cả snapshot Day 1 có công việc, hàng đợi, nghiên cứu, trú Hall và giao tranh đang hoạt động. Fixture `Tools/ValidateSaveLoadSL5.cs` kiểm checkpoint và các completion sau hydrate. [Hướng dẫn chạy SL5](SL5-Report.md).

Ngày **24/11/2026 — SL4**. Có capture service và API restore giới hạn; chưa có nút Save/Load/Continue hoặc autosave. Mở MainMenu/ProceduralGame bình thường vẫn chạy NewGame như trước. Không dùng file fixture để tiếp tục trận thật.

**SL4:** đã có API kỹ thuật `MatchLoadBootstrap.LoadFromMenu(encodedBytes, contentCatalog)` ở MainMenu, preflight trước chuyển scene. Chỉ hỗ trợ first Day/day1, workers idle/cargo0, không queue/research/projectile/active construction; state ngoài lát cắt bị từ chối rõ. Sau load hiển thị pause, Resume nhả native pause và camera. Chưa có Continue/Save/Load UI hoặc autosave; không dùng API này lên trận cần giữ vì rollback live-match chưa có. [Report SL4](SL4-Report.md).

Editor test: đọc `Tools/ValidateSaveLoadSL4.cs`, gọi full-source class `ValidateSaveLoadSL4` các stage `Prepare`, `SaveAndMenu`, `Load`, `RequestRecapture`, `Verify`, có một player frame giữa request và check. Chỉ dùng disposable Play. Windows functional test: build bằng `Tools/BuildSaveLoadSL4.cs`, chạy `Tools/RunSaveLoadSL4.ps1`; flag `--sl4-smoke capture|load <output-dir> <seed>` chỉ dùng test, không tự bật khi chơi. Test ghi vào Outputs, không chạm player slots.

## Kiểm thử

Trong Unity Test Runner, chạy EditMode:

1. `RTS.SaveLoad.Tests`: DTO, schema/catalog/ID/numeric/reference validation, JSON lỗi, hai slot file thật, backup, generation, size limit và commit faults.
2. `RTS.DOTS.Tests`: regression simulation, identity chung ở factories và cừu dùng saved seed sau remap Entity.
3. `RTS.ProceduralGeneration.Tests`: regression generator/topology.

Tests storage tự tạo directory tên `RTS-SaveLoadTests-<UUID>` trong OS temp và chỉ dọn directory của test đó. Không sửa slot người chơi. `SaveCommitStage` probe chỉ inject lỗi trong tests; production không cấp probe.

## API Core đã có

`SaveCatalog(definitions, actionIds, technologyIds, configurationJson)` nhận whitelist/config từ composition. `SaveCodec.Encode` validate rồi trả byte[]; `Decode` kiểm envelope/checksum/shape/semantics. `SaveSlotStorage(directory, codec)` chỉ nhận directory tin cậy do ứng dụng chọn; gọi `Write(SaveSlot.Manual|Dawn, snapshot)` và `Read(slot)`. Caller phải cấp generation tăng, timestamp capture UTC và snapshot detached. `Read` trả snapshot cùng `UsedBackup`/`PrimaryError`; sau backup recovery UI tương lai phải nói rõ giờ checkpoint cũ.

Đường dẫn production dự kiến: `Path.Combine(Application.persistentDataPath, "Saves")`. Chưa có caller ghi vào directory này. File test/sample chỉ chứng minh codec/storage. Không tự chuyển chúng thành save thật bằng cách sửa checksum/content fingerprint.

Storage đồng bộ, chỉ lock thao tác file. Root có `SaveCapture.RequestCapture(generation)`. Chờ `IsPending/IsCapturing` false ở frame sau, kiểm `LastError`, rồi đọc `LastSnapshot` detached. API từ chối trận đã kết thúc, scene chưa Ready, scene ngoài ProceduralGame hoặc request trùng. Capture trả DTO cho caller ghi qua storage. Chi tiết thiết kế tại [Architecture](Architecture.md).

## Catalog và integration checks

`RTS/SaveLoad/Rebuild content catalog` tạo/cập nhật `Assets/Game/SaveLoad/Resources/ProceduralSaveCatalog.asset`, dùng prefab tags và action assets đã cho phép. Editor hook cập nhật fingerprint trước Play/build. Không sửa ID bằng tên object runtime; unknown definition bị từ chối.

Script kiểm soát nằm ở `Tools/ValidateSaveCapture.cs`. Trong disposable Play ProceduralGame, dùng script-execute full-source với class `ValidateSaveCapture`, lần lượt method `Setup`, `CheckFixture`, `CheckRepeatAndInjectFailure`, `CheckFailureAndRequestCompletion`, `CheckCompletions`, `CheckFinalRepeat`. Mỗi Request cần một player-loop frame thật trước Check, Editor không được Pause. Fixture dùng timeScale0 và runInBackground tạm để frame UI vẫn chạy; native tick completion được cấp dt.02 riêng, không giả là chơi tự nhiên. Thoát Play sẽ bỏ mọi fixture; trả runInBackground/timeScale/Editor pause về cũ. Không chạy Setup trên trận người dùng muốn giữ.

Output đầy đủ của fixture ở `Outputs/SaveLoad/SL3/` (không phải slot player). Evidence nhỏ ở Docs không chứa sample trận thật. Matrix seed0/1543 dùng BenchmarkSeedOverride chỉ trong disposable Play và reload scene, rồi reset override/null; asset seed1 không đổi.
