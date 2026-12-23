# PROGRESS REPORT — Tuần 5 (bản tiếng Việt để đọc)

> Bản dịch của `Progress Report Week 5 – Project 2615 (EN).md`. Bản nộp là bản tiếng Anh.

| Mục | Nội dung |
| --- | --- |
| Course | Augmented Reality – 20261 |
| Project code | 2615 |
| Project title | 3D Function Grapher on Paper – Vẽ đồ thị hàm số 2D/3D trên phiếu bài tập bằng AR |
| Design thinking page | https://www.figma.com/board/eeyqr3DnJk9avPdyrD8QcS/Design-thinking---AR-app?node-id=44-218 |
| Members | 1. Trương Văn Thái – 20231627 · 2. Âu Mạnh Hùng – 20231593 · 3. Đào Khánh Duy – 20231583 |
| Reported working period | Tuần 5/8 (sprint 5) |

## 1. Tóm tắt tiến độ

Mục tiêu tuần 5 gồm ba việc: đạt Gate 1 trên phiếu in, thêm trường hợp hai đồ thị cho Bài 3, và bắt đầu phần bài tập và UI trong Unity. Mục đích là có ít nhất một bài POE chạy hết luồng trên điện thoại (Gate 2). Nhóm đã merge 5 pull request (#15–#19), còn 2 PR đang chờ review (#27, #28).

Đã có:
- **Tracking (Duy):** đạt Gate 1 trên phiếu in. Có pipeline sinh phiếu và marker WS-01..03 từ một file dữ liệu; cả 3 target đạt 4/5 sao. Đã đo chi tiết WS-01 trên Pixel 4 XL. App có NCalc chạy được trên máy thứ hai (Huawei P40 Pro).
- **UI (Hùng):** luồng AR 3 bước (quét phiếu → chọn trục → miền / khối / chồng đĩa). Controller chỉ gọi Tracking và Graphing qua interface Core, có test EditMode.
- **Vẽ đồ thị (Thái):** kiểm tra miền trước khi vẽ, nên hàm có tiệm cận đứng giờ báo lỗi tiếng Việt thay vì vẽ gai. Thêm miền giữa hai đồ thị, khối có lõi rỗng và mặt cắt hình vành khăn cho Bài 3 (Hình 1–2). Cả hai phần đang nằm trong PR chờ review.

Chưa xong: **Gate 2 chưa đạt.** Chưa có bài POE nào chạy hết luồng trên điện thoại, vì ba lý do:
- `Main.unity` chưa ghép UI và vẫn dùng hiệu chuẩn cũ của phiếu;
- module Exercises chưa có code (dữ liệu bài, bước Dự đoán, chấm điểm);
- các việc trên đã chuyển sang sprint 6.

Tiến độ cộng dồn: hết tuần 5/8. Tracking và Graphing đã sẵn sàng để ghép. Đường găng hiện là module Exercises và việc ghép `Main.unity`, cần xong trước Gate 3 (13/12).

## 2. Các hoạt động kỹ thuật

**Activity 1: Bộ công cụ đo Gate 1 (Duy, PR #15).**
- `CalibrationMeasurementSession` và `CalibrationReport` ghi Bảng 1 (khoảng cách × góc × che tay) và Bảng 2 (độ lệch hệ trục). Hai lớp này tự so với ngưỡng Gate 1 và xuất file JSON, CSV, Markdown.
- Bảng hiệu chỉnh trên máy có 3 tab: hiệu chỉnh, Bảng 1, Bảng 2. Thêm HUD cho biết marker nào đang được track, cảnh báo khi marker được track không khớp với phiếu đang đo, và mỗi target có phiên đo riêng.
- Có unit test cho WS-02/WS-03, phiên đo, xuất file và đồng bộ target ID.

**Activity 2: Pipeline phiếu và marker A1.5 (Duy, PR #15).** Thư mục `Worksheets/source/` sinh ảnh phiếu, PDF để in và `manifest.json` (offset gốc O và tỉ lệ của từng phiếu) từ `exercises.json` chỉ bằng một lệnh, kèm test Python. Database Vuforia mới `3D_Grapher` gồm `ws-01`, `ws-02`, `ws-03`; cả ba đạt **4/5 sao** trên Vuforia Target Manager.

**Activity 3: Kết quả Gate 1 (Duy, PR #15).** Đo trên Google Pixel 4 XL với phiếu WS-01 in giấy:

| Tiêu chí | Ngưỡng | Kết quả |
| --- | --- | --- |
| Số sao của marker | 4–5 sao | 4/5 sao (WS-01..03) |
| Nhận phiếu ở 20–40 cm, nghiêng tới 60° | nhận được | 8/8 ô ở 20–40 cm đều nhận (4 ô ở 60 cm cũng nhận) |
| Độ lệch hệ trục khi nhìn thẳng | ≤ 2–3 mm | lớn nhất 3,0 mm (điểm Ox2) |
| Che tay một góc phiếu | đồ thị vẫn còn | vẫn còn (Tracked) |

NCalc chạy trên Android (IL2CPP) không lỗi. Trên Pixel 4 XL, lần vẽ đầu mất 5,79 ms, các lần sau 2,65–2,92 ms. Máy thứ hai (Huawei P40 Pro, HarmonyOS 4.2) chạy được APK và nhận marker.

Ghi chú khi review:
- ở một số ô "60°", góc đo thực chỉ 21–45°;
- ở các ô che tay, target vẫn ở trạng thái `Tracked`, nên Extended Tracking chưa thật sự được thử;
- WS-02, WS-03 và máy Huawei mới chỉ được ghi nhận định tính, chưa có bảng đo đầy đủ.

**Activity 4: Luồng UI AR (Hùng, PR #16).** `ARMathUIController` (UI Toolkit) chạy 3 bước: quét phiếu, chọn trục quay, rồi hiện miền, khối hoặc chồng đĩa, có thanh trượt cho n và vị trí lát cắt. Controller chỉ giao tiếp với Tracking và Graphing qua `ITargetOrigin` và `IGraphRenderer` trong Core. Hiện UI vẫn vẽ cứng y = x trên [0; 2]; nạp hàm từ dữ liệu bài là việc S6-08.

**Activity 5: Sửa lỗi sau review (Thái, PR #17, #18).**
- Chuyển các file UI vào `Assets/_Project/UI/` cùng file `.meta`, giữ nguyên GUID.
- Xoá controller prototype bị trùng.
- Test UI dựng giao diện qua một `UIDocument` tạm, để sự kiện đến được panel khi chạy batchmode. Số test đạt tăng từ 1/5 lên 5/5.
- Sửa mũi tên tỉ lệ trên WS-00 (trước đo π/2 → π thay vì 0 → 1).
- Sửa giá trị mong đợi sai trong một test chồng đĩa; Graphing đạt 114/114.

**Activity 6: Kiểm tra miền trước khi vẽ (Thái, PR #27, đang mở).** `GraphRenderer.Draw` và `UpdateRange` gọi `DomainValidator` trước. Nếu có lỗi, hai hàm trả thông báo tiếng Việt và giữ nguyên hình đang vẽ. `DomainValidator` giờ còn phát hiện được tiệm cận đứng nằm **giữa** hai mẫu; ví dụ với tan x trên [0; 2], không mẫu nào trúng đúng π/2. Cách làm: khi hai mẫu liền nhau chênh nhau hơn 1 thì kiểm tra f tại trung điểm. Nếu giá trị đó không nằm giữa hai mẫu, hàm báo "Hàm số không liên tục gần x = 1,57 …".

**Activity 7: Hai đồ thị, khối có lõi rỗng, mặt cắt hình vành khăn (Thái, PR #28, đang mở).** Phục vụ Bài 3, với y = √x nằm trên y = x² trên [0; 1]:
- Core có thêm `IGraphRenderer.Draw(upper, lower, a, b, parent)` và `SliceInnerRadius`.
- Miền được tô giữa hai đồ thị; đồ thị dưới vẽ màu cam.
- Khối gồm mặt ngoài bán kính R = f(x), mặt trong bán kính r = g(x) có pháp tuyến hướng vào trục (tạo lõi rỗng), và hai nắp hình vành khăn.
- Mặt cắt tại x là hình vành khăn giữa r và R. Khi không có đồ thị dưới thì r = 0 và mọi hình giữ nguyên như cũ, nên Bài 1 và Bài 2 không bị ảnh hưởng.
- `DomainValidator.ValidateBetween` yêu cầu 0 ≤ g(x) ≤ f(x). Chồng đĩa chưa hỗ trợ trường hợp hai đồ thị.

![Hình 1 – y = √x và y = x² trên [0; 1]: khối có lõi rỗng (Unity Editor, nửa khối nổi trên giấy)](unity-hollow-solid.png)

![Hình 2 – Mặt cắt tại x = 0,25: hình vành khăn R = 0,5, r = 0,0625 (Unity Editor)](unity-annulus-slice.png)

Tại x = 0,25, hình vành khăn có diện tích π(R² − r²) ≈ 0,246π. Công thức π(R − r)² mà học sinh hay viết chỉ cho ≈ 0,191π. Đây chính là lỗi sai mà Bài 3 nhắm tới.

**Activity 8: Quản lý dự án (Thái, PR #19).**
- Viết lại `README.md` gốc: bài toán, tình trạng từng module, cài đặt, cách chạy, test, pipeline phiếu.
- Viết review sprint 5 và kế hoạch sprint 6, gồm tiêu chí Gate 3 và đường găng.
- Tạo GitHub Issue #20–#26 cho các việc còn mở.
- Review và merge PR #15–#19.

## 3. Đóng góp cá nhân

| Thành viên | Việc trong tuần 5 | Sản phẩm | Đóng góp vào tiến độ chung |
| --- | --- | --- | --- |
| Member 1: Trương Văn Thái – 20231627 | Kiểm tra miền trước khi vẽ; hai đồ thị, khối có lõi rỗng, mặt cắt hình vành khăn; sửa lỗi sau review PR #15–#16; README, review sprint 5, kế hoạch sprint 6; tạo Issue; review và merge | PR #17–#19 (đã merge), #27, #28 (đang mở); `Assets/_Project/Graphing`, `Core/IGraphRenderer.cs`; `README.md`, `sprint-05.md`, `sprint-06.md` | Module vẽ đáp ứng đủ 3 bài; có kế hoạch cho Gate 3 |
| Member 2: Âu Mạnh Hùng – 20231593 | Luồng UI AR 3 bước qua interface Core, kèm test | PR #16; `Assets/_Project/UI` | UI đầu tiên trong Unity, làm nền cho các màn hình POE |
| Member 3: Đào Khánh Duy – 20231583 | Bộ công cụ đo Gate 1; pipeline phiếu và marker A1.5; đo Gate 1 trên 2 máy; ký team contract | PR #15; `Assets/_Project/Tracking/Calibration`, `Worksheets/source`, `research-notes.md` | Đạt Gate 1; có 3 phiếu 4 sao sẵn sàng để in |

## 4. Review mã nguồn

### Thuật toán

- **Tiệm cận nằm giữa hai mẫu:** lấy 401 mẫu của f trên [a; b]. Với hai mẫu liền nhau (x₀, y₀), (x₁, y₁) có |y₁ − y₀| > 1, tính f(m) tại m = (x₀ + x₁)/2. Hàm liên tục trên một khoảng ngắn sẽ cho f(m) nằm giữa y₀ và y₁. Nếu có tiệm cận đứng hoặc bước nhảy ở giữa, f(m) sẽ nằm ngoài khoảng đó hoặc không xác định.
- **Khối có lõi rỗng:** với N mẫu và M đoạn góc, vòng ngoài thứ i là (xᵢ, R·sin θⱼ, R·cos θⱼ) với R = |f(xᵢ)|; vòng trong thứ i có cùng dạng với r = |g(xᵢ)|.
  - Mỗi tứ giác giữa vòng i và vòng i + 1 được chia thành hai tam giác.
  - Mặt trong dùng thứ tự đỉnh ngược với mặt ngoài, nên pháp tuyến hướng vào trục.
  - Nắp ở x = a và x = b nối vòng trong với vòng ngoài tại cùng một x.
- **Mặt cắt hình vành khăn:** gồm vòng trong bán kính r và vòng ngoài bán kính R tại cùng một x, nối bằng các tứ giác (mỗi đoạn góc 2 tam giác). Tam giác được ghi theo cả hai chiều để nhìn được từ hai phía. Khi r = 0, vòng trong co về tâm và ta có lại hình tròn đặc như cũ.
- **Đo Gate 1 (Duy):** mỗi ô chỉ được ghi sau khi trạng thái tracking ổn định trong 1,5 s. Độ lệch hệ trục là khoảng cách giữa vạch AR và vạch in tại các điểm O, Ox1, Ox2, Oy1, Oy2.

### Mã nguồn thêm mới / chỉnh sửa

- Repo: https://github.com/navihat/3d_grapher
- Đã merge:
  - PR #15 – bộ công cụ Gate 1, pipeline A1.5, database Vuforia, số đo (Duy);
  - PR #16 – luồng UI AR (Hùng);
  - PR #17 – sửa lỗi sau review, PR #18 – test chồng đĩa, PR #19 – README và sprint 5–6 (Thái).
- Đang mở: PR #27 – kiểm tra miền; PR #28 – hai đồ thị (Thái).
- Code mới, Tracking: `Calibration/CalibrationMeasurementSession`, `CalibrationReport`; `RuntimeCalibrationOverlay`, `ManifestOriginSyncWindow`, `TargetOrigin` mở rộng; `Worksheets/source/` (Python).
- Code mới, UI: `ARMathUIController`, `ARMathUIStep`, `Toolkit/ARMathUI.uxml`, `.uss`.
- Graphing:
  - `DomainValidator`: thêm phát hiện tiệm cận nằm giữa hai mẫu và hàm `ValidateBetween`;
  - `SolidGeometry`: mặt trong, nắp hình vành khăn;
  - `CrossSectionGeometry`: mặt cắt hình vành khăn;
  - `CurveGeometry`: miền giữa hai đồ thị;
  - `GraphRenderer`;
  - `Sandbox/GraphSandbox`: nút Bài 3.

### Kết quả kiểm thử

- **EditMode trên `main`:** Graphing 114/114, Tracking 16/16, UI 5/5.
- **EditMode khi có PR #27 + #28:** 161/161 (Graphing 140, Tracking 16, UI 5). Các test mới kiểm tra:
  - vòng ngoài √x và vòng trong x²;
  - pháp tuyến mặt trong;
  - nắp hình vành khăn;
  - diện tích mặt cắt π(R² − r²) tại x = 0,25;
  - miền giữa hai đồ thị;
  - `ValidateBetween`;
  - lỗi mà `Draw` trả về khi gặp tiệm cận và khi hai đồ thị cắt nhau.
- **Unity Editor:** `GraphRenderer` dùng prefab `Graph` vẽ được Bài 3 (Hình 1–2). Tại x = 0,25 có `SliceRadius` = 0,5 và `SliceInnerRadius` = 0,0625. Dựng lại với hai đồ thị mất 8,67 ms trong Editor; chưa đo trên điện thoại.
- **Android:** bảng Gate 1 trên Pixel 4 XL (Activity 3); APK chạy được trên Huawei P40 Pro.
- **Pipeline phiếu:** `pytest` 18/18.

## 5. TODO

### a) Các vấn đề còn tồn đọng

1. Gate 2 chưa đạt: chưa có bài POE nào chạy hết luồng trên điện thoại.
2. `Main.unity` đã dùng `ws-01` nhưng vẫn giữ hiệu chuẩn cũ (offset (−16,5; −18) mm, tỉ lệ 0,01). Vì vậy đồ thị lệch gốc khoảng 12–13 mm và sai tỉ lệ 10%. Giá trị đúng có trong `DuyTest.unity`.
3. QA của pipeline báo độ giống nhau ORB giữa WS-01..03 là 39–42%, vượt ngưỡng 15%. Nguyên nhân là ba phiếu dùng chung khung góc A1.5, nên app có thể nhận nhầm phiếu này thành phiếu khác.
4. Gate 1 còn thiếu: góc nghiêng 60° thực, Extended Tracking thật sự (target rời trạng thái `Tracked`), và bảng đo đầy đủ cho WS-02/03 cùng máy thứ hai.
5. UI còn vẽ cứng y = x. Chưa có dữ liệu bài, bước Dự đoán, chấm điểm và log tương tác.
6. Chưa đo thời gian dựng lại khi kéo thanh trượt n và lát cắt trên điện thoại. Chồng đĩa chưa hỗ trợ hai đồ thị.
7. Chưa có xác nhận của giảng viên về hướng bài học. Chưa lập GitHub Projects board (đã có Issue). Hùng chưa ký team contract.

### b) Việc cần làm trong kỳ tới (sprint 6, 07/12 – 13/12)

**Duy – Tracking và marker**

- [ ] Chép hiệu chuẩn `ws-01` từ `DuyTest.unity` sang `Main.unity`; đo lại bằng Main
- [ ] Giảm độ giống nhau giữa WS-01..03 xuống dưới 15% mà vẫn giữ 4–5 sao
- [ ] Thêm `ws-02`, `ws-03` và prefab UI của Hùng vào `Main.unity`
- [ ] In phiếu chính thức WS-01..03; build APK cho buổi thử nội bộ

**Thái – Vẽ đồ thị**

- [ ] Review và merge PR #27, #28
- [ ] Đo thời gian dựng lại khi kéo thanh trượt trên điện thoại
- [ ] Lập Projects board; lấy xác nhận của giảng viên

**Hùng – Bài tập và UI**

- [ ] Prefab UI trong `Sandbox/HungTest.unity`
- [ ] Dữ liệu bài tập (ScriptableObject) cho 3 bài; nạp hàm theo phiếu đang được track
- [ ] Bước Dự đoán (khoá mô hình AR đến khi nộp) và bước Giải thích
- [ ] Nhập đáp số và chấm điểm chỉ ra bước sai (ba lỗi trong MT5)
- [ ] Log tương tác (ẩn danh); SUS tiếng Việt và mẫu pre/post test

**Cả nhóm**

- [ ] Thử nội bộ với 2 người ngoài nhóm
- [ ] Chốt các tính năng bị cắt sau Gate 2 (bàn phím toán, trục Oy, nhập hàm tự do, OCR)

### c) Mốc

**Gate 1 (marker tracking ổn định):** đạt ở tuần 5 với số đo ở Activity 3; các phần còn thiếu nằm ở mục TODO a) 4.

**Gate 2 (chốt tính năng lõi):** chưa đạt. Đồ thị, miền, khối, chồng đĩa và mặt cắt đã chạy, nhưng chưa có bài POE nào chạy hết luồng trên điện thoại. Theo luật Gate 2, tính năng chưa xong thì cắt chứ không lùi lịch (xem sprint 6).

**Gate 3 (13/12, sẵn sàng thử nghiệm):** đạt khi APK build từ `Main.unity` chạy được cả 3 phiếu in WS-01..03, mỗi phiếu đi hết Dự đoán → Quan sát → Giải thích → nộp đáp số, và 2 người ngoài nhóm tự làm xong ít nhất một bài mà không cần nhóm hướng dẫn.

**Lộ trình 8 tuần**

| Tuần | Mục tiêu | Gate |
| --- | --- | --- |
| 1 | Đăng ký đề, phân tích, kế hoạch, khởi tạo project, quy ước nhóm | |
| 2 | Hướng bài học: thể tích khối tròn xoay; mục tiêu học tập, luồng bài tập, phạm vi MVP | |
| 3 | Vuforia, marker v1, module tracking; mục tiêu học tập, bài POE, wireframe | Trượt Gate 1 |
| 4 | Module vẽ đồ thị đầy đủ; hiệu chỉnh gốc O; chạy trên Android; bộ bài 3 dạng | Gate 1 chưa đo |
| 5 | Gate 1 trên phiếu in; hai đồ thị; luồng UI AR | **Đạt Gate 1**, chưa đạt Gate 2 |
| 6 | 3 bài POE trên `Main.unity`; phiếu chính thức; thử nội bộ | **Gate 3:** sẵn sàng thử nghiệm |
| 7 | Đánh giá với 5–10 bạn cùng lớp: pre-test → học với app → post-test + SUS | |
| 8 | Phân tích số liệu, báo cáo, video demo, slide; nộp trước 13h30 23/12 | |
