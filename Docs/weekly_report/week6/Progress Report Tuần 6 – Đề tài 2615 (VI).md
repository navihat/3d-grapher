# PROGRESS REPORT — Tuần 6 (bản tiếng Việt để đọc)

> Bản dịch của `Progress Report Week 6 – Project 2615 (EN).md`. Bản nộp là bản tiếng Anh.

| Mục | Nội dung |
| --- | --- |
| Course | Augmented Reality – 20261 |
| Project code | 2615 |
| Project title | 3D Function Grapher on Paper – Vẽ đồ thị hàm số 2D/3D trên phiếu bài tập bằng AR |
| Design thinking page | https://www.figma.com/board/eeyqr3DnJk9avPdyrD8QcS/Design-thinking---AR-app?node-id=44-218 |
| Members | 1. Trương Văn Thái – 20231627 · 2. Âu Mạnh Hùng – 20231593 · 3. Đào Khánh Duy – 20231583 |
| Reported working period | Tuần 6/8 (sprint 6) |

## 1. Tóm tắt tiến độ

Tuần 6 tập trung ghép các module vào `Main.unity` và thiết kế luồng người dùng cho bài học. Nhóm đã merge 4 pull request (#46–#49).

Đã có:
- **Ghép app (Duy):** `Main.unity` đã có đủ 3 phiếu WS-01..03 kèm hiệu chuẩn, bộ tự chọn phiếu đang được track và UI AR của Hùng. Thêm thước đo 2 điểm để bù gốc O và tỉ lệ ngay trên máy.
- **UI và luồng (Hùng):** chỉnh màn 3 của UI AR, và thiết kế luồng người dùng 8 màn: chọn bài, dự đoán, quét phiếu, quan sát, xem lại đáp án, khám phá (Hình 1–2).
- **Dự án (Thái):** lập GitHub Projects board; ghi biên bản họp 13/12 (trục tọa độ, bán kính R và r, luồng mới, hotspot); lập lại sprint 7–8.

Tiến độ cộng dồn: hết tuần 6/8. Sản phẩm phải xong trước hết ngày 18/12, sau đó thử với 10 người từ 19/12 đến 22/12.

## 2. Các hoạt động kỹ thuật

**Activity 1: Theo dõi công việc (Thái, PR #46).** Ghi số Issue #31–#45 vào kế hoạch sprint 6, liên kết GitHub Projects board và cập nhật trạng thái các việc của sprint 5.

**Activity 2: Màn 3 của UI AR (Hùng, PR #47).** Tiêu đề đổi thành "3 • Quan sát đồ thị 3D", tab "Lát cắt / Đĩa" đổi thành "Đĩa", nút lập tích phân được thay bằng "Đổi trục quay" (quay về màn chọn trục). Cập nhật test EditMode. Nhánh được rebase theo cấu trúc thư mục mới trước khi merge.

**Activity 3: Thiết kế luồng người dùng (Hùng).** Luồng gồm 8 màn, thiết kế cho WS-01.
- Màn 1 liệt kê bài học; màn 2 hỏi 3 câu dự đoán, chỉ đi tiếp khi đã trả lời đủ.
- Màn 3 quét toàn bộ marker của phiếu (4 góc và nội dung, không dùng QR), lặp lại tới khi nhận được.
- Màn 4–5 hiện y = sin x trên [0; 2π], cho chọn trục Ox và hiện mô hình 3D.
- Màn 6–7 xem lại lần lượt 3 câu; đáp án đúng tô xanh, sai tô đỏ.
- Màn 8 quay lại mô hình AR, có thanh trượt số đĩa n.

![Hình 1 – Luồng thiết kế, màn 1–3: chọn bài, dự đoán, quét phiếu (Hùng thiết kế)](flow-scenes-1-3.png)

![Hình 2 – Luồng thiết kế, màn 4–8: quan sát, xem đáp án, khám phá (Hùng thiết kế)](flow-scenes-4-8.png)

**Activity 4: Họp nhóm và lập lại kế hoạch (Thái, PR #48).**
- App sẽ tự vẽ trục tọa độ và hiện bán kính R, r dạng đặc, mờ.
- Luồng mới: chọn 1 trong 3 bài → trả lời câu hỏi của bài → quét đúng phiếu, báo khi quét sai.
- Hotspot: học sinh chạm để lấy hàm số, cận, R, r rồi tự áp dụng công thức S, V.
- Review sprint 6, lập sprint 7 và 8.

**Activity 5: Tracking nhiều phiếu (Duy, PR #49).** `ActiveTargetOriginRouter` chọn phiếu đang dùng trong WS-01..03. Target `Tracked` được ưu tiên hơn `ExtendedTracked`, và target hiện tại được giữ khi còn đủ tốt, nên gốc tọa độ không nhảy qua lại giữa các phiếu.

**Activity 6: Thước hiệu chuẩn trên máy (Duy, PR #49).** Bảng hiệu chuẩn hiện thêm khoảng cách từ camera tới giấy. Tab mới cho chấm 2 điểm A, B trên giấy, rồi dùng đoạn đo được để bù lệch gốc O hoặc bù tỉ lệ in.

**Activity 7: Ghép `Main.unity` (Duy, PR #49).** WS-01..03 có `TargetOrigin` riêng, hiệu chuẩn theo `manifest.json`; `TrackingRig` chứa router và bảng hiệu chuẩn; `ARMathUI` nối với router và đồ thị của WS-01. Theo mô tả PR, độ lệch hệ trục đo trên máy thật không quá 3 mm.

## 3. Đóng góp cá nhân

Vai trò cố định: Duy – Tracking và marker; Thái – Vẽ đồ thị AR + AI; Hùng – Bài tập và tương tác AR.

| Thành viên | Việc trong tuần 6 | Sản phẩm | Đóng góp vào tiến độ chung |
| --- | --- | --- | --- |
| Member 1: Trương Văn Thái – 20231627 | Projects board và trạng thái việc; đưa phần sửa UI của Hùng lên main; ghi biên bản họp 13/12; review sprint 6, lập sprint 7–8; review và merge PR; ký team contract | PR #46, #48; merge #47, #49; `Docs/sprints`, `Docs/decisions` | Kế hoạch có ngày cho 2 tuần cuối và ghi lại luồng mới |
| Member 2: Âu Mạnh Hùng – 20231593 | Chỉnh màn 3 của UI AR; thiết kế luồng 8 màn | PR #47; bản thiết kế luồng (Hình 1–2) | Có thiết kế từng màn để dựng luồng POE |
| Member 3: Đào Khánh Duy – 20231583 | Bộ chọn phiếu; thước hiệu chuẩn; ghép 3 phiếu và UI vào `Main.unity` | PR #49; `Assets/_Project/Tracking`, `Assets/Scenes/Main.unity` | Scene đầu tiên nối Tracking, Graphing và UI |

## 4. Review mã nguồn

### Thuật toán

- **Chọn phiếu:** mỗi khung hình router chọn theo thứ tự: target hiện tại nếu đang `Tracked`; target khác đang `Tracked`; target hiện tại nếu `ExtendedTracked`; target khác `ExtendedTracked`; cuối cùng là target hiện tại hoặc target đầu tiên còn bật.
- **Thước 2 điểm:** tia từ camera qua điểm chạm được cắt với mặt phẳng phiếu, cho A và B theo tọa độ cục bộ của target. Vector B − A dùng để bù offset gốc O; tỉ số giữa độ dài đo trên AR và độ dài đo bằng thước thật dùng để bù số mét mỗi đơn vị, có kẹp trong khoảng an toàn.

### Mã nguồn thêm mới / chỉnh sửa

- Repo: https://github.com/navihat/3d_grapher
- Đã merge: PR #46 – trạng thái sprint (Thái); PR #47 – màn 3 UI AR (Hùng); PR #48 – biên bản họp và sprint 7–8 (Thái); PR #49 – tracking nhiều phiếu, thước hiệu chuẩn, `Main.unity` (Duy).
- Tracking: mới `ActiveTargetOriginRouter`, `Calibration/PaperDistanceRuler`; mở rộng `RuntimeCalibrationOverlay`, `TargetOrigin`, `CalibrationToolTests`.
- UI: `ARMathUIController`, `ARMathUI.uxml`, `.uss` và test.

### Kết quả kiểm thử

- **EditMode, PR #47:** 161/161 đạt.
- **EditMode, PR #49:** tác giả báo đạt toàn bộ.
- **Trên máy thật:** độ lệch hệ trục sau hiệu chuẩn không quá 3 mm (theo PR #49).

## 5. TODO

### a) Việc cần làm trong kỳ tới (14/12 – 20/12, sprint 7)

**Duy – Tracking và marker**

- [ ] Hoàn thiện thước hiệu chuẩn và `Main.unity`
- [ ] Giảm độ giống nhau giữa WS-01..03; in phiếu chính thức
- [ ] Build APK thử nội bộ, rồi APK đánh giá `v1.0-eval`

**Thái – Vẽ đồ thị**

- [ ] Vẽ trục tọa độ và bán kính R, r
- [ ] Cung cấp dữ liệu hotspot qua interface trong Core
- [ ] Script xử lý số liệu đánh giá

**Hùng – Bài tập và UI**

- [ ] Chọn bài, câu hỏi dự đoán, kiểm tra đúng phiếu
- [ ] Bước Giải thích, chấm đáp số, giao diện hotspot, log tương tác
- [ ] Pre/post test, SUS tiếng Việt và Google Form

**Cả nhóm**

- [ ] Chốt nội dung Bài 1 và luồng bài học
- [ ] Thử nội bộ với 2 người; đánh giá với 10 người

### b) Mốc

**Mốc kế tiếp (18/12, sản phẩm hoàn thiện):** cả 3 bài chạy trọn luồng mới trên 2 máy thử. Tính năng xong hết ngày 16/12; 17–18/12 kiểm thử và hoàn thiện.

**Lộ trình 8 tuần**

| Tuần | Mục tiêu | Gate |
| --- | --- | --- |
| 1 | Đăng ký đề, phân tích, kế hoạch, khởi tạo project, quy ước nhóm | |
| 2 | Hướng bài học: thể tích khối tròn xoay; mục tiêu học tập, luồng bài tập, phạm vi MVP | |
| 3 | Vuforia, marker v1, module tracking; mục tiêu học tập, bài POE, wireframe |  |
| 4 | Module vẽ đồ thị đầy đủ; hiệu chỉnh gốc O; chạy trên Android; bộ bài 3 dạng |  |
| 5 | Gate 1 trên phiếu in; hai đồ thị; luồng UI AR | **Đạt Gate 1** |
| 6 | Ghép 3 phiếu và UI AR vào `Main.unity`; thiết kế luồng bài học; kế hoạch sprint 7–8 | |
| 7 | Luồng mới, trục, hotspot; xong sản phẩm ngày 18/12; bắt đầu đánh giá | |
| 8 | Đánh giá xong trước trưa 22/12; báo cáo, video demo, slide; nộp trước 13h30 23/12 | |
