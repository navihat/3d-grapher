# Sprint 6 — 07/12 – 13/12/2026

**Mục tiêu sprint:** đủ 3 bài POE chạy trên `Main.unity`; in phiếu chính thức; thử nội bộ với 2 người; nhập hàm tự do và OCR chỉ khi lõi đã ổn

**Gate 3 (13/12):** app sẵn sàng thử nghiệm. Đạt khi APK build từ `Main.unity` chạy được cả 3 phiếu in WS-01..03, mỗi phiếu đi hết Dự đoán → Quan sát → Giải thích → nộp đáp số, và 2 người ngoài nhóm làm xong ít nhất một bài mà không cần nhóm hướng dẫn.

Hiện trạng đầu sprint (07/12): Gate 1 đạt; Gate 2 chưa đạt (xem [sprint 5](sprint-05.md)). Đây là sprint cuối trước buổi đánh giá tuần 7, nên việc lõi đi trước, tính năng thêm chỉ làm khi lõi đã chạy trên máy.

Đường găng: S6-01 (hiệu chuẩn Main) và S6-07 (prefab UI) → S6-03 (ghép Main) → S6-08, S6-09 (dữ liệu bài, luồng POE) → S6-05 (APK) → S6-13 (thử nội bộ).

## Việc

### Duy — Tracking và marker

| # | Việc | Xong khi | Hạn | Issue | Trạng thái |
| --- | --- | --- | --- | --- | --- |
| S6-01 | Ánh xạ hiệu chuẩn `ws-01` từ `DuyTest.unity` sang `Main.unity` (chuyển từ sprint 5) | `TargetOrigin` của `ws-01` trong Main có `_targetId: WS-01`, offset `(−28.2; −5.05) mm`, scale `0.011` giống DuyTest và `manifest.json`; đo lại trên máy thật bằng Main: lệch nhìn thẳng không quá 3 mm | T3 08/12 | #31 | 🔄 |
| S6-02 | Giảm độ giống nhau giữa các target WS-01..03 (chuyển từ sprint 5) | `qa_report.json` có `cross_similarity_ok: true` (ORB < 15%); cả 3 target vẫn đạt 4–5 sao trên Target Manager; đặt 3 phiếu cạnh nhau trên máy thật, phiên đo không có mẫu lệch marker (`markerMismatchCount = 0`) | T5 10/12 | #32 | ➡️ S7-21 |
| S6-03 | Cập nhật `Main.unity` với phần đã làm của Duy và prefab UI của Hùng: (1) thêm `ws-02`, `ws-03` từ `DuyTest.unity`, mỗi target kèm `TargetOrigin`, `GraphRoot`, prefab `Graph` và hiệu chuẩn theo `manifest.json`; (2) giữ một `RuntimeCalibrationOverlay`; (3) đặt prefab `UI` của Hùng (S6-07), nối *Target Origin Source* và *Graph Renderer Source* | Bấm Play với webcam: quét lần lượt 3 phiếu, đồ thị nổi đúng gốc O; UI chạy hết 3 bước với `ws-01`; vùng chạm mở overlay không đè nút menu của UI; PR ghi rõ các object đã thêm/sửa | T6 11/12 | #33 | 🔄 |
| S6-04 | In phiếu chính thức WS-01..03 | PDF trong `Worksheets/print/` (qua LFS); in tỉ lệ 100%, đo thước 5 cm trên phiếu đúng 5,0 cm | T4 09/12 | #34 | ➡️ S7-22 |
| S6-05 | Build APK từ `Main.unity` cho buổi thử nội bộ | APK chạy trên Pixel 4 XL và Huawei P40 Pro với 3 phiếu in | T7 12/12 | #35 | ➡️ S7-23 |

### Thái — Vẽ đồ thị

| # | Việc | Xong khi | Hạn | Issue | Trạng thái |
| --- | --- | --- | --- | --- | --- |
| S6-06 | Review và merge 3 nhánh: `fix/pr15-pr16-followups`, `fix/graphing-disk-stack-test`, `docs/sprint-05-06-readme` | Trên `main`: UI 5/5, Graphing 114/114, Tracking 16/16 test đạt | T3 08/12 | | ✅ PR #17–#19 merge 07/12 |
| S6-18 | Báo cáo tuần 6 (kỳ 07–13/12, chuyển từ sprint 7) | Lưu trong `Docs/weekly_report/week6/` | T5 17/12 | | 🔄 |

### Hùng — Bài tập và UI

| # | Việc | Xong khi | Hạn | Issue | Trạng thái |
| --- | --- | --- | --- | --- | --- |
| S6-07 | Prefab `UI` trong scene thử `Sandbox/HungTest.unity`: `UIDocument` (`ARMathUI.uxml`, `MobilePanelSettings`) + `ARMathUIController` | Bấm Play trong HungTest chạy hết 3 bước; prefab nằm trong `Assets/_Project/UI/`; báo Duy để ghép vào Main (S6-03) | T4 09/12 | #36 | 🔄 |
| S6-08 | Dữ liệu bài tập (ScriptableObject) cho 3 bài: target ID, hàm, cận, câu dự đoán, đáp án; UI lấy hàm theo phiếu đang track thay cho y = x viết cứng (chuyển từ sprint 5) | Test EditMode đọc dữ liệu; quét WS-01 vẽ sin x, WS-02 vẽ 2x − x² | T5 10/12 | #37 | 🔄 |
| S6-09 | Bước Dự đoán (3 câu trắc nghiệm, khoá mô hình AR đến khi nộp) và Giải thích (chuyển từ sprint 5) | Chạy hết một bài trong HungTest | T5 10/12 | #38 | 🔄 |
| S6-10 | Nộp đáp số và chấm điểm chỉ ra bước sai: bỏ dấu giá trị tuyệt đối, quên bình phương, π(f − g)² thay vì π(f² − g²) (chuyển từ sprint 5) | Test EditMode cho từng dạng sai, thông báo tiếng Việt | T6 11/12 | #39 | 🔄 |
| S6-11 | Ghi log tương tác (lần thử, số gợi ý, thời gian mỗi bước), mã ẩn danh | File log JSON đọc được sau một lượt; không có dữ liệu cá nhân | T7 12/12 | #40 | ➡️ S7-32 |
| S6-12 | SUS tiếng Việt và mẫu pre/post test (chuyển từ sprint 5) | File lưu trên Drive nhóm, cả nhóm duyệt | T6 11/12 | #41 | ➡️ S7-11 |

### Cả nhóm

| # | Việc | Người chính | Xong khi | Hạn | Trạng thái |
| --- | --- | --- | --- | --- | --- |
| S6-13 | Thử nội bộ với 2 người ngoài nhóm | Hùng | Ghi lại lỗi và chỗ người thử bị vướng; sửa lỗi chặn trước buổi đánh giá | CN 13/12 | ➡️ S7-33 #42 |
| S6-14 | Ký `team-contract.md` | Thái, Hùng | Cả 3 người ký | T3 08/12 | ➡️ S7-34 #43 Thái ký 08/12; còn Hùng |
| S6-15 | Báo cáo tuần 4 (commit) và tuần 5 (kỳ 30/11–06/12, PR #15–#16) | Thái | Lưu trong `Docs/weekly_report/` | T5 10/12 | ✅ PR #29 |
| S6-16 | Chốt tính năng cắt sau Gate 2 (bàn phím toán, trục Oy, nhập hàm tự do, OCR) | Cả nhóm | Ghi vào `DECISIONS.md` | T3 08/12 | ➡️ S7-35 #44 |
| S6-17 | Demo Gate 3, review sprint 6, lập sprint 7 (buổi đánh giá) | Cả nhóm | Mục Review bên dưới được điền | CN 13/12 | ✅ 13/12, chưa demo được #45 |

## Lịch trong tuần

| Ngày | Việc |
| --- | --- |
| T2 07/12 | Merge PR #15, #16; review PR |
| T3 08/12 | Hiệu chuẩn Main (S6-01); merge 3 nhánh sửa lỗi và docs (S6-06); chốt tính năng cắt (S6-16) |
| T4 09/12 | Prefab UI trong HungTest (S6-07); in phiếu chính thức (S6-04); cập nhật trạng thái giữa tuần |
| T5 10/12 | Dữ liệu bài tập (S6-08); bước Dự đoán (S6-09); giảm độ giống nhau giữa target (S6-02) |
| T6 11/12 | Ghép Main (S6-03); chấm điểm (S6-10); SUS, pre/post (S6-12) |
| T7 12/12 | APK cho thử nội bộ (S6-05); log tương tác (S6-11) |
| CN 13/12 | Thử nội bộ (S6-13); demo Gate 3; review sprint 6, lập sprint 7 |

## Rủi ro

| Rủi ro | Dấu hiệu sớm | Phương án |
| --- | --- | --- |
| Sprint quá tải vì gánh việc của sprint 5 | S6-08 chưa xong vào T5 | Giữ đường găng; cắt theo S6-16; nhập đáp số bằng trắc nghiệm nếu bàn phím toán chưa kịp |
| UI chỉ nối được một target (controller nhận một `TargetOrigin` và một `GraphRenderer`) | Ghép Main xong chỉ `ws-01` có UI | Trong S6-08, controller tự tìm `ITargetOrigin` đang track qua interface Core (không tham chiếu Tracking) |
| Hai đồ thị (Bài 3, S5-06) không kịp | Chưa merge vào T6 11/12 | Buổi thử dùng Bài 1 và 2; Bài 3 chỉ phần diện tích |
| Camera nhận nhầm phiếu khi để nhiều phiếu gần nhau | Phiên đo có `markerMismatchCount > 0` | Buổi thử phát từng phiếu một; S6-02 tiếp tục ở sprint 7 |
| Ghép Main làm vỡ scene khi nhiều người cùng sửa | Xung đột merge `Main.unity` | Chỉ Duy sửa Main; Hùng và Thái gửi prefab từ scene Sandbox |
| Chưa có giảng viên xác nhận | Chưa trả lời vào T4 | Tiếp tục theo bộ bài 02/12; ghi lại trong báo cáo |

## Review (điền ở buổi họp CN)

- **Đạt mục tiêu / gate?** Không. Đến 13/12, `main` chưa có hiệu chuẩn mới trong `Main.unity`, prefab UI, dữ liệu bài tập, APK; chưa thử nội bộ.
- **Đang làm, tiếp tục sang [sprint 7](sprint-07.md):** Thái viết báo cáo tuần 6 (S6-18); Duy sửa `Main.unity` (S6-01, S6-03); Hùng sửa bài tập POE và làm UI chạy từ đầu đến cuối (S6-07..S6-10).
- **Việc chuyển sang sprint sau:** S6-02, S6-04, S6-05, S6-11..S6-14, S6-16 (mã mới ghi ở cột Trạng thái).
- **Retro:** giữ … · bỏ … · thử …
