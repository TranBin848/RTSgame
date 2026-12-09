# Hồi máu và đạn phép tím của Monk

## Cách chơi và cấu hình

Nghiên cứu `military_archery`, xây Archery Range và huấn luyện Monk bằng nút `G`. Monk có hai động tác `MonkCastSpell` và `MonkCastHeal`. Sau khi phóng phép, lượt kế tiếp ưu tiên hồi máu. Nếu tất cả đồng minh trong tầm đầy máu, Monk tiếp tục tung phép. Khi chỉ có đồng minh bị thương quanh mình, Monk có thể hồi máu ngoài giao tranh. Phép và hồi máu cùng dùng tầm 4,5, lấy đà 0,5 giây và chu kỳ 1,8 giây từ prefab.

## Dữ liệu hình ảnh

`MonkCastHeal` dùng nguyên các sprite nguồn của `MonkCast`. `MonkCastSpell` dùng sheet `MonkCastPurple`, chỉ đổi các pixel xanh chanh của hạt phép sang tím. Khi hồi máu thành công, đối tượng nhận máu phát các sprite của `MonkHealEffect` ở vị trí của mình. Quả cầu `MonkBoltPurple` tăng kích thước 30%. `MonkImpactPurple` có 18 frame ở 20 fps và được vẽ theo đường kính vụ nổ.

## Tích hợp DOTS

`GameplayActorJob` tìm quân đồng minh còn sống có tỷ lệ HP thấp nhất. Yêu cầu hồi được áp dụng tuần tự sau job, mỗi lần tối đa 16 HP và chặn ở máu tối đa, sau đó phát event cho hiệu ứng. Mục tiêu phép là quái trong tầm có nhiều quái nhất trong bán kính nổ 1,2, tính cả bán kính thân quái. Nếu bằng nhau, Monk ưu tiên mục tiêu gần hơn. Va chạm swept với mục tiêu kích hoạt một vụ nổ tại tâm quái và một `DamageEvent` 12 HP cho mỗi quái trong vùng. Vật cản vẫn có thể chặn đạn. Save lưu lượt ưu tiên, loại động tác và mục tiêu đang lấy đà.

`SwarmSimulationSystem` giữ tối đa 128 hiệu ứng đang phát trong khoảng 0,9 giây. Đạn và vụ nổ đi qua `SwarmInstancedRenderer` nên cùng chịu fog. Vụ nổ là dữ liệu hiển thị tạm thời, được dọn khi reset hoặc nhập snapshot. Đạn đang bay lưu bằng định danh `monk_bolt` trong save catalog. `MonkBolt` dùng lại đường projectile MonoBehaviour đến mục tiêu ở scene legacy.

## Kiểm tra và giới hạn

Trong CombatTest, đặt một quái lẻ gần Monk, một cụm trong tầm và hai quân đồng minh có mức HP khác nhau. Kiểm Monk ưu tiên cụm, mỗi quái trong vùng trừ máu một lần, quân thấp máu được hồi ở lượt kế và hiệu ứng bám theo quân đó. Để đo, dùng `RTS.DOTS.Tick` và số batch của `SwarmInstancedRenderer`, giữ seed, camera và số Monk cố định khi so sánh. Chi phí chọn mục tiêu tăng theo số quái trong các ô mà Monk truy vấn.

Fixture Play Mode trong CombatTest ghi nhận `MonkCastPurple` ở lượt phép, hai quái trong cụm cùng giảm từ 100 xuống 88 HP và quái lẻ giữ 100 HP tại thời điểm nổ. Lượt hồi dùng sheet `Heal`, Warrior tăng từ 35 lên 51 HP và hiệu ứng xuất hiện trên Warrior ở tick hồi máu.

Nguồn đối chiếu trong dự án gồm `Monk.prefab`, `SwarmVisualLibrary`, `GameplayActorJobs.cs`, `SwarmJobs.cs`, `SwarmSimulationSystem.cs`, `MonkBolt.cs` và các sheet nguồn.
