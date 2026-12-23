# PROGRESS REPORT — Tuần 4 (bản tiếng Việt để đọc)

> Bản dịch của `Progress Report Week 4 – Project 2615 (EN).md`. Bản nộp là bản tiếng Anh.

| Mục | Nội dung |
| --- | --- |
| Course | Augmented Reality – 20261 |
| Project code | 2615 |
| Project title | 3D Function Grapher on Paper – Vẽ đồ thị hàm số 2D/3D trên phiếu bài tập bằng AR |
| Design thinking page | https://www.figma.com/board/eeyqr3DnJk9avPdyrD8QcS/Design-thinking---AR-app?node-id=44-218 |
| Members | 1. Trương Văn Thái – 20231627 · 2. Âu Mạnh Hùng – 20231593 · 3. Đào Khánh Duy – 20231583 |
| Reported working period | Tuần 4/8 (sprint 4) |

## 1. Tóm tắt tiến độ

Tuần 4 tập trung bù phần chậm của tuần 3: module vẽ đồ thị đi từ chỗ chưa có code đến chỗ chạy được trên điện thoại. Nhóm đã merge 9 pull request (#4–#7, #10, #12–#14).

Đã có:
- **Vẽ đồ thị (Thái):** parser biểu thức kiểu sách giáo khoa dựa trên NCalc; đường cong y = f(x), miền tô và khối tròn xoay quanh Ox; kiểm tra miền xác định; cắt đường cong tại điểm gián đoạn; chồng n đĩa (n = 4…32) và mặt cắt tại x; prefab `Graph` và scene thử `ThaiTest`.
- **Tracking (Duy):** target mới `ws-01`; bộ công cụ hiệu chỉnh gốc O (trong Editor và trên máy); prefab `Graph` gắn vào scene Main; build APK chạy trên Pixel 4 XL.
- **Bài học (Hùng):** bộ bài POE được viết lại thành 3 bài đại diện cho 3 dạng toán và đã ghi vào `DECISIONS.md`.

Lần đầu tiên đồ thị và khối tròn xoay hiện ra trên phiếu qua camera điện thoại (Hình 2).

Chưa xong: Gate 1 chưa được đánh giá chính thức. Chưa ghi số sao của marker, chưa đo lại bảng tracking và độ lệch hệ trục; lần chạy thử trên điện thoại quét phiếu hiển thị trên màn hình laptop chứ chưa phải phiếu in. Phần bài tập và UI trong Unity (dữ liệu bài, màn hình POE, bàn phím toán, chấm điểm) chưa bắt đầu.

Tiến độ cộng dồn: hết tuần 4/8. Module vẽ đồ thị đã bắt kịp kế hoạch. Tracking cần đo cho Gate 1. Module bài tập và UI là chỗ chậm chính trước Gate 2.

## 2. Các hoạt động kỹ thuật

**Activity 1: Khung module và interface vẽ đồ thị (Thái, PR #4).** Thêm assembly `Grapher.Graphing`, `Grapher.Exercises`, `Grapher.UI` theo chiều phụ thuộc Core ← Tracking, Graphing ← Exercises, UI. Chốt interface `IGraphRenderer` trong `Core` với các hàm `Draw`, `UpdateRange`, `SetParameter`, `SetLayerVisible`, `Clear`. Hàm trả về `null` khi thành công, hoặc thông báo lỗi tiếng Việt để hiện cho học sinh. Module bài tập chỉ gọi qua interface nên không phụ thuộc trực tiếp vào code vẽ.

**Activity 2: Parser biểu thức kiểu sách giáo khoa (Thái, PR #5).** Dùng NCalc 1.3.8 (một file DLL, không phụ thuộc thư viện khác, qua Git LFS). Học sinh viết biểu thức như trong SGK, nên thêm một bước tiền xử lý (parser đệ quy xuống) dịch sang cú pháp NCalc có đóng ngoặc đầy đủ. Các dạng hỗ trợ: `2x`, `sin x`, `sin 2x`, `sin²x`, `x²`, `|x|`, `√x`, `0,5x`, π, e, các ký tự `− × ÷`; `-2^2 = -4` và `2^3^2 = 512` đúng thứ tự phép tính toán học (trong NCalc 1.3.8, `^` là XOR). Lỗi cú pháp trả thông báo tiếng Việt.

**Activity 3: Đường cong, miền tô và khối tròn xoay (Thái, PR #5).** Phiếu giấy nằm trên mặt phẳng XZ của `GraphRoot`, điểm (x, y) đặt tại (x, nâng nhẹ, y) theo đơn vị cm. Đường cong lấy 200 mẫu. Miền tô là dải tam giác giữa đường cong và Ox. Khối tròn xoay quay |f(x)| quanh Ox, có hai nắp; góc quét 180° để chỉ nửa khối nổi trên giấy, hoặc 360° để có khối đầy đủ. Mảng đỉnh và mesh cấp phát một lần, nên khi đổi cận hoặc hệ số chỉ ghi đè đỉnh, không tạo mesh mới.

**Activity 4: Kiểm tra miền và điểm gián đoạn (Thái, PR #6).** `DomainValidator` lấy mẫu f trên [a; b] và báo điểm hỏng đầu tiên, ví dụ "Hàm số không xác định tại x = -0,5 thuộc đoạn [-0,5; 4]". Điều kiện f ≥ 0 chỉ bật khi dựng khối, nên diện tích của sin x trên [0; 2π] vẫn hợp lệ. Đường cong được cắt tại NaN/∞ và tại bước nhảy (kiểm tra trung điểm khi |Δy| lớn), mỗi đoạn vẽ bằng một trong 8 LineRenderer tạo sẵn. Scene thử có nút chọn hàm mẫu, thanh trượt hệ số k và cận a, b, kèm thời gian dựng lại để đo trên máy thật.

**Activity 5: Prefab đồ thị và scene thử (Thái, PR #10).** Prefab `Graph` gồm ba lớp Curve / Area / Solid với 3 material URP (đường đỏ; miền và khối trong suốt). Scene `Sandbox/ThaiTest`: chiều rộng ImageTarget đặt 0,297 m, `GraphRoot` thu tỉ lệ 0,01 (1 đơn vị = 1 cm), gốc O lấy từ toạ độ trong script sinh marker.

**Activity 6: Chồng n đĩa và mặt cắt tại x (Thái, PR #12).** Đây là hai biểu diễn giúp học sinh đi từ tổng Riemann đến tích phân V = π∫f(x)²dx:
- **Chồng đĩa:** chia [a; b] thành n đĩa mỏng, đĩa thứ i có bán kính f tại trung điểm (quy tắc trung điểm). Thanh trượt n từ 4 đến 32; mesh cấp sẵn cho 32 đĩa, đĩa chưa dùng được thay bằng tam giác suy biến nên kéo thanh trượt không cấp phát bộ nhớ mới.
- **Mặt cắt:** hình tròn vuông góc Ox tại x, bán kính f(x); thanh trượt di chuyển lát cắt và hiện giá trị bán kính.

![Hình 1 – y = √x trên [0; 4]: chồng 16 đĩa xấp xỉ khối tròn xoay (Unity, scene ThaiTest)](unity-disk-stack-sqrt.png)

Hình 1: y = √x trên [0; 4], 16 đĩa chồng lên khối tròn xoay trong suốt. Có thể thấy các bậc của chồng đĩa bám theo bề mặt khối; khi tăng n, các bậc nhỏ dần.

**Activity 7: Bộ công cụ hiệu chỉnh gốc toạ độ và tích hợp scene Main (Duy, PR #13).**
- `TargetOrigin` nhận thêm offset gốc O và tỉ lệ mặc định, cùng API hiệu chỉnh khi chạy (áp dụng, lưu, khôi phục).
- `CalibrationManifest` đọc `manifest.json` mô tả các phiếu; `CalibrationPersistence` lưu hiệu chỉnh theo từng target vào `PlayerPrefs`, tự xoá khi cấu hình mặc định trong APK đổi.
- `CalibrationTestRig` dựng bộ kiểm cho Gate 1: chữ thập tại O, trục Ox/Oy chia vạch 1 cm, khối lập phương 1×1×1 cm tại (1, 1).
- `RuntimeCalibrationOverlay`: bảng tinh chỉnh ẩn trên máy thật (chạm 3 lần góc trên phải, hoặc F9 trong Editor).
- Trong Editor: cửa sổ đồng bộ gốc O hàng loạt từ manifest; chọn gốc O trực tiếp trên Scene view kèm lưới 1 cm.
- Scene Main: đổi sang target `ws-01` (rộng 0,18 m), gốc O tại (−1,65 cm; −1,8 cm) so với tâm target, gắn prefab `Graph` dưới `GraphRoot`, thêm occlusion object.
- License key Vuforia đã được xoá khỏi `VuforiaConfiguration.asset` trong repo; mỗi máy giữ key riêng ở bản local.

**Activity 8: Chạy thử trên điện thoại (Duy).** APK build từ scene Main chạy trên Pixel 4 XL. Điện thoại nhận phiếu ws-01 và dựng miền tô cùng khối tròn xoay neo tại gốc O của hệ trục in (Hình 2). Như vậy NCalc chạy được trên Android (IL2CPP). Hai lưu ý:
- Phiếu được hiển thị trên màn hình laptop, chưa phải phiếu in.
- App đang vẽ biểu thức mặc định của prefab (y = x, nên khối là hình nón), không phải y = √x của phiếu ws-01. Scene Main chưa đặt biểu thức theo phiếu; việc này sẽ do dữ liệu bài tập đảm nhận.

![Hình 2 – Chạy thử trên Pixel 4 XL: khối tròn xoay neo trên phiếu ws-01](android-ws01.png)

**Activity 9: Bộ bài POE bản điều chỉnh (Hùng, PR #14).** Bộ 4 bài của tuần 3 được rút còn 3 bài, mỗi bài một dạng toán của Bài 13 (Toán 12 KNTT), và đã ghi vào `DECISIONS.md`:

| Bài | Dạng | Hàm, cận | Nguồn SGK | Đáp án |
| --- | --- | --- | --- | --- |
| 1 | Diện tích, một đồ thị với Ox | y = sin x, [0; 2π] | Ví dụ 2 | S = 4 (∫f = 0) |
| 2 | Thể tích khối tròn xoay | y = 2x − x², [0; 2] | Bài tập 4.17 | V = 16π/15 |
| 3 | Diện tích và thể tích, hai đồ thị | y = √x và y = x², [0; 1] | Bài tập 4.15d | S = 1/3; V = 3π/10 |

Mục tiêu học tập mở rộng thêm diện tích giữa hai đồ thị và khối có lõi rỗng (mặt cắt hình vành khăn). MT5 nêu ba lỗi sai thường gặp để chấm điểm: bỏ dấu giá trị tuyệt đối, quên bình phương bán kính, viết π(f − g)² thay vì π(f² − g²). Mỗi bài có 3 câu dự đoán; app chỉ mở khoá mô hình AR sau khi học sinh nộp dự đoán.

**Activity 10: Lập luận lý thuyết học tập (Thái, PR #7).** Thêm vào `learning_design.md` phần gắn từng tính năng với lý thuyết:
- Đa biểu diễn (Ainsworth): phiếu in và khối AR dùng chung hệ trục; chồng n đĩa nối tổng Riemann với tích phân.
- Học đa phương tiện (Mayer): 5 nguyên tắc — liền kề không gian/thời gian, báo hiệu, mạch lạc, phân đoạn.
- POE (White & Gunstone): khoá mô hình đến khi nộp dự đoán.

Kèm bảng tính năng → lý thuyết → mục tiêu và 8 tài liệu tham khảo.

**Activity 11: Quản lý dự án (Thái).** Viết kế hoạch sprint 4; nộp báo cáo tuần 3; thêm CODEOWNERS theo module; review và merge các PR trong tuần.

## 3. Đóng góp cá nhân

| Thành viên | Việc trong tuần 4 | Sản phẩm | Đóng góp vào tiến độ chung |
| --- | --- | --- | --- |
| Member 1: Trương Văn Thái – 20231627 | Module vẽ đồ thị: interface, parser, đường cong, miền, khối tròn xoay, kiểm tra miền, điểm gián đoạn, chồng đĩa, mặt cắt; prefab và scene thử; lập luận lý thuyết học tập; kế hoạch sprint 4, báo cáo tuần 3, review và merge | PR #4–#7, #10, #12; `Assets/_Project/Graphing`, `Core/IGraphRenderer.cs`; `learning_design.md` (mục lý thuyết); `sprint-04.md` | Bù xong phần chậm của tuần 3; module vẽ sẵn sàng để Tracking và Exercises dùng |
| Member 2: Âu Mạnh Hùng – 20231593 | Viết lại bộ bài thành 3 dạng toán; cập nhật mục tiêu học tập và lỗi sai thường gặp; ghi bộ bài vào `DECISIONS.md` | PR #14; `learning_design.md`, `DECISIONS.md` | Chốt nội dung bài tập làm căn cứ cho dữ liệu bài, chấm điểm và UI |
| Member 3: Đào Khánh Duy – 20231583 | Target ws-01; bộ công cụ hiệu chỉnh gốc O (Editor + máy thật) kèm test; tích hợp prefab `Graph` vào scene Main; xoá license key khỏi repo; build APK và chạy thử trên Pixel 4 XL | PR #13; `Assets/_Project/Tracking/Calibration`, `Tracking/Editor`; `Main.unity` | Lần đầu có đồ thị nổi trên phiếu qua điện thoại; có công cụ để đo và chỉnh độ lệch cho Gate 1 |

## 4. Review mã nguồn

### Thuật toán

- **Tiền xử lý biểu thức:** parser đệ quy xuống theo độ ưu tiên: cộng/trừ → nhân/chia (kể cả nhân ngầm `2x`, `x(x+1)`) → dấu âm một ngôi → luỹ thừa (kết hợp phải) → ², ³ → số/biến/hàm/ngoặc/trị tuyệt đối. Hàm viết không ngoặc nhận đối số là tích phía sau: `sin 2x` = sin(2x), `sin x cos x` = sin(x)·cos(x). Kết quả là chuỗi NCalc đóng ngoặc đầy đủ, nên không phụ thuộc thứ tự phép tính của NCalc. Quy ước: `1/2x` = (1/2)·x, `√2x` = √(2x).
- **Khối tròn xoay:** với N mẫu x₀…x_N và M đoạn góc, đỉnh vòng i là (xᵢ, r·sin θⱼ, r·cos θⱼ) với r = |f(xᵢ)|, θⱼ = j·sweep/M. Dải chứa mẫu NaN/∞ bị bỏ.
- **Chồng đĩa (quy tắc trung điểm):** với n đĩa trên [a; b], Δx = (b − a)/n, đĩa i nằm trên [a + iΔx; a + (i+1)Δx], bán kính rᵢ = |f(a + (i + ½)Δx)|. Tổng thể tích Σ π rᵢ² Δx tiến tới V = π∫f² khi n tăng.
- **Cắt đường cong:** ngắt đoạn khi gặp NaN/∞, khi |y| > yMax (nội suy điểm cắt tại ±yMax), hoặc khi |Δy| lớn mà điểm giữa không nằm giữa hai đầu (bước nhảy).
- **Hiệu chỉnh gốc O:** gốc O của `GraphRoot` = offset mặc định từ manifest + hiệu chỉnh runtime lưu theo `targetId`. Hiệu chỉnh bị xoá khi chữ ký cấu hình mặc định trong APK thay đổi, để bản build mới không dùng số cũ.

### Mã nguồn thêm mới / chỉnh sửa

- Repo: https://github.com/navihat/3d_grapher
- PR #4 – asmdef và `IGraphRenderer`; PR #5 – NCalc, parser, đường cong, miền, khối; PR #6 – kiểm tra miền, điểm gián đoạn; PR #7 – lập luận lý thuyết học tập; PR #10 – prefab `Graph`, scene `ThaiTest`; PR #12 – chồng đĩa, mặt cắt (Thái). PR #13 – hiệu chỉnh gốc O, tích hợp Main (Duy). PR #14 – bộ bài POE bản điều chỉnh (Hùng).
- Code mới, Graphing: `ExpressionPreprocessor`, `CompiledFunction`, `DomainValidator`, `CurveGeometry`, `SolidGeometry`, `DiskStackGeometry`, `CrossSectionGeometry`, `GraphRenderer`, `Sandbox/GraphSandbox`.
- Code mới, Tracking: `Calibration/CalibrationManifest`, `CalibrationPersistence`, `CalibrationTestRig`, `RuntimeCalibrationOverlay`; `Editor/ManifestOriginSyncWindow`, `TargetOriginEditor`; `TargetOrigin` mở rộng.

### Kết quả kiểm thử

- **EditMode, Graphing:** 113/114 test đạt (smoke NCalc, 59 biểu thức của parser gồm cả 4 hàm trong bộ bài, đường cong, khối, kiểm tra miền, chồng đĩa). Test không đạt là `DiskStackGeometryTests.Fill_MidpointRadii_PlacesFourDisksAcrossInterval`: lỗi nằm ở giá trị mong đợi trong test (cạnh phải đĩa thứ 3 ghi 4, đúng phải là 3), còn code dựng đĩa đúng. Sẽ sửa test trong tuần 5.
- **EditMode, Tracking:** 10/10 test đạt.
- **Editor:** dựng đúng đường cong, miền, khối và chồng đĩa cho √x trên [0; 4] (Hình 1).
- **Android:** chạy trên Pixel 4 XL, nhận phiếu ws-01 và dựng khối neo tại gốc O (Hình 2). Chưa đo độ lệch bằng số, chưa thử phiếu in, chưa thử máy thứ hai, chưa đo thời gian dựng lại khi kéo thanh trượt trên máy.

## 5. TODO

### a) Các vấn đề còn tồn đọng

1. Gate 1 chưa đánh giá chính thức: chưa có số sao của marker ws-01, chưa đo lại bảng tracking (khoảng cách × góc × che tay) và độ lệch hệ trục bằng bộ kiểm 1 cm, chưa thử trên phiếu in.
2. Scene Main vẽ biểu thức mặc định của prefab (y = x) thay vì hàm của phiếu ws-01 (y = √x).
3. Bài 3 trong bộ bài mới cần hai đồ thị và mặt cắt hình vành khăn; module vẽ hiện chỉ hỗ trợ một hàm f.
4. `DomainValidator` chưa được gọi trong `GraphRenderer.Draw`, nên miền và khối của hàm có tiệm cận vẫn có gai.
5. Một test chồng đĩa sai giá trị mong đợi (xem mục 4).
6. Chưa bắt đầu phần bài tập và UI trong Unity: dữ liệu bài, nạp bài, luồng POE, bàn phím toán, chấm điểm, log tương tác. Wireframe chưa cập nhật theo bộ bài 3 dạng.
7. Chưa làm: GitHub Projects board; SUS tiếng Việt và mẫu pre/post test; lấy xác nhận giảng viên về hướng bài học; chốt tài liệu quy ước nhóm và ký team contract.

### b) Việc cần làm trong kỳ tới (sprint 5)

**Thái – Vẽ đồ thị**

- [ ] Hỗ trợ hai đồ thị: miền giữa f và g, khối có lõi rỗng, mặt cắt hình vành khăn (cho Bài 3)
- [ ] Gọi `DomainValidator` trong `Draw`; sửa test chồng đĩa
- [ ] Đo thời gian dựng lại khi kéo thanh trượt n và lát cắt trên máy thật
- [ ] GitHub Projects board

**Duy – Tracking và marker**

- [ ] Ghi số sao của ws-01 trên Vuforia Target Manager
- [ ] In phiếu, đo lại bảng tracking và độ lệch hệ trục bằng bộ kiểm 1 cm; xác nhận Extended Tracking khi che tay
- [ ] Đặt biểu thức theo phiếu trong scene Main (tạm thời, đến khi có dữ liệu bài)
- [ ] Thử APK trên máy Android thứ hai

**Hùng – Bài tập và UI**

- [ ] Dữ liệu bài tập (ScriptableObject) cho 3 bài; nạp bài và vẽ qua `IGraphRenderer`
- [ ] Màn hình luồng POE: dự đoán phải nộp trước khi hiện khối
- [ ] Cập nhật wireframe theo bộ bài 3 dạng
- [ ] Bàn phím toán và chấm điểm chỉ ra bước sai (ba lỗi trong MT5)
- [ ] SUS tiếng Việt và mẫu pre/post test

**Cả nhóm**

- [ ] Đánh giá Gate 1 trên phiếu in
- [ ] Gate 2: chốt tính năng lõi, tính năng chưa xong thì cắt
- [ ] Lấy xác nhận giảng viên; ký team contract

### c) Mốc

**Gate 1 (marker tracking ổn định):** đạt khi cả 4 điều sau đúng trên máy Android thật với phiếu in:

1. Marker đạt 4–5 sao trên Vuforia Target Manager.
2. Nhận phiếu ở 20–40 cm, nghiêng tới 60°.
3. Gốc O và trục của đồ thị AR trùng hệ trục in (lệch không quá 2–3 mm khi nhìn thẳng).
4. Che tay một góc phiếu, đồ thị vẫn còn.

Tuần này đã có phần tích hợp (đồ thị nổi trên phiếu qua điện thoại) và bộ kiểm 1 cm để đo; còn thiếu số đo cho cả 4 điều trên.

**Gate 2 (chốt tính năng lõi):** đồ thị, miền, khối, chồng đĩa, mặt cắt và ít nhất một bài POE chạy hết luồng trên điện thoại. Tính năng chưa xong thì cắt.

**Lộ trình 8 tuần**

| Tuần | Mục tiêu | Gate |
| --- | --- | --- |
| 1 | Đăng ký đề, phân tích, kế hoạch, khởi tạo project, quy ước nhóm | |
| 2 | Hướng bài học: thể tích khối tròn xoay; mục tiêu học tập, luồng bài tập, phạm vi MVP | |
| 3 | Vuforia, marker v1, module tracking; mục tiêu học tập, bài POE, wireframe | Trượt Gate 1 |
| 4 | Module vẽ đồ thị đầy đủ (đường cong, miền, khối, chồng đĩa, mặt cắt); hiệu chỉnh gốc O; chạy trên Android; bộ bài 3 dạng | Gate 1 chưa đo |
| 5 | Đo Gate 1; hai đồ thị; dữ liệu bài và màn hình POE; ghép 3 module | **Gate 2:** chốt tính năng lõi |
| 6 | Đủ 3 bài POE; in phiếu chính thức; thử nội bộ | **Gate 3:** sẵn sàng thử nghiệm |
| 7 | Đánh giá với 5–10 bạn cùng lớp: pre-test → học với app → post-test + SUS | |
| 8 | Phân tích số liệu, báo cáo, video demo, slide; nộp trước 13h30 23/12 | |
