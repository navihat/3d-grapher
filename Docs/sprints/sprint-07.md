# Sprint 7 — 14/12 – 20/12/2026

> Cập nhật 13/12 sau review [sprint 6](sprint-06.md) (Gate 3 chưa đạt) và [họp nhóm 13/12](../decisions/2026-12-13_hop-nhom_luong-ui-moi.md). Sprint này gồm việc dở của sprint 6, tính năng mới, buổi thử, và các sản phẩm ngoài báo cáo. Lịch chốt 13/12: sản phẩm xong T6 18/12; thiết kế phiếu thử nghiệm T7 19/12; thử nghiệm và viết báo cáo CN 20/12 – trưa T3 22/12 (sang [sprint 8](sprint-08.md)); KPI **10 người**.

**Mục tiêu sprint:** đến hết T6 18/12 có sản phẩm hoàn thiện để đưa tới người dùng (cả 3 bài chạy trọn luồng mới trên 2 máy thử, không còn lỗi đã biết làm sai kết quả hoặc dừng bài); T7 19/12 sẵn sàng Google Form và câu hỏi phỏng vấn; bắt đầu thử để đạt 10 người trước trưa 22/12.

**Không có gate.** Tính năng xong hết T4 16/12; T5–T6 (17–18/12) chỉ sửa lỗi.

Đường găng: S6-01, S6-03, S6-07..S6-10 → S7-24, S7-25 (luồng mới) → S7-33 (thử nội bộ) → sửa lỗi → S7-01 (APK) → S7-39 (Google Form) → S7-16 (buổi thử) → S8-15, S8-16 (thử tiếp, xử lý số liệu).

## Việc

### Chuyển tiếp từ sprint 6, đang làm

| Người | Việc | Mã | Hạn mới |
| --- | --- | --- | --- |
| Thái | Báo cáo tuần 6 | S6-18 | T5 17/12 |
| Duy | Sửa `Main.unity`: hiệu chuẩn `ws-01`, thêm `ws-02`, `ws-03`, đặt prefab UI | S6-01, S6-03 | T3 15/12 |
| Hùng | Sửa bài tập POE; UI chạy từ đầu đến cuối (prefab, dữ liệu bài, dự đoán, giải thích, chấm điểm) | S6-07..S6-10 | T3 15/12 |

### Duy — Tracking và marker

| # | Việc | Xong khi | Hạn | Issue | Trạng thái |
| --- | --- | --- | --- | --- | --- |
| S7-01 | Build APK bản thử nghiệm từ `main` sau khi merge tính năng mới và các lỗi chặn của buổi thử nội bộ (S7-33); gắn tag `v1.0-eval` | APK chạy hết các bài dùng trong buổi thử trên Pixel 4 XL và Huawei P40 Pro với phiếu in; tag có trên GitHub; APK lưu trên Drive nhóm | T6 18/12 | | ⬜ |
| S7-02 | Tuyển 10 bạn cùng lớp (thêm 2 người dự phòng), chốt lịch buổi thử | Danh sách người tham gia (lưu trên Drive, không đưa vào repo) có mã ẩn danh P01, P02…; có giờ chính và giờ dự phòng | T5 17/12 | | ⬜ |
| S7-03 | Chuẩn bị thiết bị và phiếu cho buổi thử | Đủ phiếu in WS-01..03 cho mỗi người cộng 2 bộ dự phòng; 2 điện thoại cài APK `v1.0-eval`, sạc đầy; checklist trước buổi thử trong `Docs/evaluation/` | T6 18/12 | | ⬜ |
| S7-04 | Đo bổ sung tracking còn thiếu sau Gate 1: che tay khi ở trạng thái `ExtendedTracked`, WS-02, WS-03 trên Huawei P40 Pro | Bảng đo trong `research-notes.md` | T6 18/12 | | ⬜ |
| S7-05 | Nháp chương báo cáo: marker, tracking, khớp hệ trục, kết quả đo | File nháp trên Drive, có hình và bảng đo | CN 20/12 | | ⬜ |
| S7-21 | Giảm độ giống nhau giữa các target WS-01..03 (S6-02) | `cross_similarity_ok: true`; cả 3 target đạt 4–5 sao; đặt 3 phiếu cạnh nhau không nhận nhầm | T3 15/12 | #32 | ✅ PR #50 (cả 3 target đạt 5/5 sao) |
| S7-22 | In phiếu chính thức WS-01..03 (S6-04), sau S7-21 | PDF trong `Worksheets/print/`; thước 5 cm trên phiếu đo đúng 5,0 cm | T4 16/12 | #34 | ⬜ |
| S7-23 | Build APK cho thử nội bộ (S6-05) | APK chạy 3 phiếu trên Pixel 4 XL và Huawei P40 Pro | T4 16/12 | #35 | ⬜ |
| S7-30 | Release `v1.0` (chuyển từ sprint 8) | Tag `v1.0`, GitHub Release kèm APK, PDF phiếu và cơ sở dữ liệu target | CN 20/12 | | ⬜ |

### Thái — Vẽ đồ thị và xử lý số liệu

| # | Việc | Xong khi | Hạn | Issue | Trạng thái |
| --- | --- | --- | --- | --- | --- |
| S7-06 | Sửa lỗi Graphing phát hiện ở buổi thử nội bộ (S7-33) | Lỗi chặn đã merge trước S7-01; lỗi không chặn ghi vào Issue để làm sau buổi thử | T5 17/12 | | ⬜ |
| S7-07 | Đo thời gian dựng lại khi kéo thanh trượt n và lát cắt trên máy thật (S5-08, #22), dùng APK `v1.0-eval` | Số đo trên Pixel 4 XL và Huawei P40 Pro ghi vào `research-notes.md` | T6 18/12 | #22 | ⬜ |
| S7-08 | Script xử lý số liệu, viết và thử trước buổi thử: điểm pre/post theo MT1–MT5, gain chuẩn hoá, kiểm định Wilcoxon (mẫu nhỏ); điểm SUS; đọc log JSON (S6-11) ra thời gian mỗi bước, số lần thử, số gợi ý và dạng lỗi khi nộp đáp số | Script chạy được trên dữ liệu giả và ra bảng và biểu đồ; script đặt ngoài `Assets/` (ví dụ `Tools/analysis/`); không có dữ liệu thật trong repo | T5 17/12 | | ⬜ |
| S7-10 | Nháp chương báo cáo: module vẽ đồ thị (parser, đường cong, miền, khối, chồng đĩa, mặt cắt, hiệu năng) và lập luận lý thuyết học tập | File nháp trên Drive | CN 20/12 | | ⬜ |
| S7-26 | Vẽ trục tọa độ trên app | Trục Ox, Oy hiện trùng hệ trục in trên cả 3 phiếu; có test | T3 15/12 | | ⬜ |
| S7-27 | Vẽ bán kính đặc, mờ cho R và r | Bài 2 hiện R; Bài 3 hiện R và r; đi theo vị trí lát cắt; có test | T3 15/12 | | ⬜ |
| S7-28 | Hotspot, phần dữ liệu: vị trí và giá trị (hàm số, cận, R, r) qua interface trong `Core/` (cả nhóm duyệt) | Interface merge; test giá trị R, r của Bài 2, 3 | T3 15/12 | | ⬜ |

### Hùng — Bài tập và UI

| # | Việc | Xong khi | Hạn | Issue | Trạng thái |
| --- | --- | --- | --- | --- | --- |
| S7-11 | Bộ câu hỏi đánh giá bản in: pre-test và post-test tương đương (mỗi đề 5 câu, mỗi câu một mục tiêu MT1–MT5), SUS tiếng Việt, 4–5 câu phỏng vấn ngắn (gồm S6-12 chuyển sang) | Cả nhóm duyệt; có đáp án và thang chấm cho từng câu; file in lưu trên Drive | T7 19/12 | | ⬜ |
| S7-12 | Kịch bản buổi thử: pre-test 10 phút → dùng app 30–45 phút → post-test 10 phút → SUS 5 phút → phỏng vấn 5 phút; lời dẫn cho người tham gia; khi nào nhóm được can thiệp; mẫu ghi chú quan sát | File `Docs/evaluation/protocol.md`; cả nhóm đọc trước buổi thử | T7 19/12 | | ⬜ |
| S7-13 | Sửa lỗi UI và luồng POE phát hiện ở buổi thử nội bộ (S7-33) | Lỗi chặn đã merge trước S7-01 | T5 17/12 | | ⬜ |
| S7-14 | Chấm pre/post test theo thang chấm của S7-11 | Bảng điểm theo mã ẩn danh trên Drive, gửi Thái cho S8-16 | CN 20/12, tiếp ở S8-15 | | ⬜ |
| S7-15 | Nháp chương báo cáo: mục tiêu học tập, thiết kế bài POE, luồng bài tập và chấm điểm | File nháp trên Drive | CN 20/12 | | ⬜ |
| S7-39 | Google Form thử nghiệm (pre-test, post-test, SUS từ S7-11) và câu hỏi trải nghiệm hỏi miệng | Form dùng mã P01…, tắt thu thập email, không hỏi tên hay MSSV; làm thử một lượt trong nhóm | T7 19/12 | | ⬜ |
| S7-24 | Scene chọn 1 trong 3 bài → câu hỏi dự đoán → quét phiếu | Chạy đủ luồng cho cả 3 bài trên máy thật | T3 15/12 | | ⬜ |
| S7-25 | Kiểm tra marker đúng bài đã chọn, phản hồi khi quét sai | Quét sai phiếu hiện thông báo tiếng Việt nêu phiếu cần quét, không hiện AR; có test | T3 15/12 | | ⬜ |
| S7-29 | Hotspot, phần giao diện: chạm để xem hàm số, cận, R, r theo [biên bản 13/12](../decisions/2026-12-13_hop-nhom_luong-ui-moi.md) | Chạm trên máy thật hiện đúng dữ kiện của 3 bài; không hiện công thức thay số hay kết quả | T4 16/12 | | ⬜ |
| S7-32 | Ghi log tương tác (S6-11) | File log JSON đọc được sau một lượt; không có dữ liệu cá nhân | T4 16/12 | #40 | ⬜ |

### Cả nhóm

| # | Việc | Người chính | Xong khi | Hạn | Trạng thái |
| --- | --- | --- | --- | --- | --- |
| S7-16 | Thử nghiệm đợt 1 (hướng tới đủ 10 người; đợt 2 ở S8-15) | Hùng (chủ trì), cả nhóm có mặt | Mỗi người tham gia có đủ Google Form, log JSON và ghi chú phỏng vấn | T7 19/12 – CN 20/12 | ⬜ |
| S7-17 | Dàn ý báo cáo cuối và chia chương: mục tiêu học tập, lý thuyết, thiết kế, cài đặt, đánh giá (pre/post + SUS), hạn chế | Thái | Dàn ý trên Drive; mỗi chương có người viết và hạn | T3 15/12 | ⬜ |
| S7-19 | Lấy xác nhận giảng viên về hướng bài học (S5-20, #25), nếu vẫn chưa có | Thái | `DECISIONS.md` ghi đã chốt, hoặc ghi trong báo cáo là chưa có | T4 16/12 | ⬜ |
| S7-20 | Review sprint 7, lập sprint 8 | Cả nhóm | Mục Review bên dưới được điền; `sprint-08.md` được chốt | CN 20/12 | ⬜ |
| S7-33 | Thử nội bộ với 2 người ngoài nhóm (S6-13) | Hùng | Ghi lại lỗi; lỗi chặn sửa trước khi build S7-01 | T4 16/12 | ⬜ |
| S7-34 | Ký `team-contract.md` (S6-14) | Hùng | Cả 3 người ký | T3 15/12 | ⬜ |
| S7-35 | Chốt tính năng cắt (S6-16) | Cả nhóm | Ghi vào `DECISIONS.md` | T2 14/12 | ⬜ |
| S7-36 | Kịch bản và video demo 2–3 phút (chuyển từ sprint 8) | Duy, Hùng | Video trên Drive, có phụ đề hoặc thuyết minh tiếng Việt | CN 20/12 | ⬜ |
| S7-37 | Slide trình bày (chuyển từ sprint 8) | Hùng | Slide trên Drive; kết quả đánh giá điền sau S8-16 | CN 20/12 | ⬜ |
| S7-38 | Cập nhật `README.md` cho người chấm (chuyển từ sprint 8) | Thái | Cách cài APK, in phiếu, chạy 3 bài, chạy test | CN 20/12 | ⬜ |

## Lịch trong tuần

| Ngày | Việc |
| --- | --- |
| T2 14/12 | Chốt tính năng cắt (S7-35) và hai điểm còn treo trong biên bản 13/12 |
| T3 15/12 | `Main.unity` và UI đầu cuối (S6-01, S6-03, S6-07..S6-10); luồng mới (S7-24, S7-25); trục, bán kính, dữ liệu hotspot (S7-26..S7-28); dàn ý báo cáo (S7-17) |
| T4 16/12 | Giao diện hotspot (S7-29); log (S7-32); APK nội bộ và thử với 2 người (S7-23, S7-33). Hết ngày: xong tính năng |
| T5 17/12 | Sửa lỗi (S7-06, S7-13); báo cáo tuần 6 (S6-18); chốt 10 người tham gia (S7-02); script số liệu (S7-08) |
| T6 18/12 | APK `v1.0-eval` hoàn thiện (S7-01); chạy lại cả 3 bài trên 2 máy; chuẩn bị thiết bị và phiếu (S7-03) |
| T7 19/12 | Google Form, câu hỏi phỏng vấn, kịch bản (S7-39, S7-11, S7-12); bắt đầu thử (S7-16) |
| CN 20/12 | Thử nghiệm (S7-16); viết nháp chương (S7-05, S7-10, S7-15); release, video, slide, README (S7-30, S7-36..S7-38); review, chốt sprint 8 (S7-20) |

## Rủi ro

| Rủi ro | Dấu hiệu sớm | Phương án |
| --- | --- | --- |
| Gate 3 trượt, app chưa chạy hết 3 bài | Đã xảy ra: review sprint 6 ghi Gate 3 chưa đạt | Buổi thử chỉ dùng những bài đã chạy được; post-test vẫn đủ 5 câu, ghi rõ hạn chế trong báo cáo |
| Quá tải: việc dở của sprint 6 cộng tính năng mới | Đến tối T3 15/12 luồng mới chưa chạy trên máy | Cắt theo thứ tự: hotspot (S7-28, S7-29) → bán kính (S7-27) → trục (S7-26); giữ luồng chọn bài và POE |
| App lỗi khi quay video | Cảnh nào đó quay lại quá 3 lần | Quay từng bài riêng rồi ghép; không sửa code sau khi đóng băng |
| Không đủ 10 người tham gia | Đến T5 17/12 chưa có 10 người xác nhận | Hẹn thêm lượt đến trưa T3 22/12; mời thêm lớp khác cùng môn; báo cáo ghi rõ cỡ mẫu |
| App lỗi giữa buổi thử | Lần chạy lại ngày T6 18/12 còn lỗi | Hai điện thoại chạy song song; giữ bản APK cũ chạy được làm dự phòng; ghi lại lỗi, không sửa code trong lúc thử |
| Mất log hoặc log thiếu trường | Lần chạy lại T6 18/12 không ra file log đầy đủ | Kiểm tra log ngay sau mỗi người; ghi tay thời gian mỗi bước làm dự phòng |
| Lộ dữ liệu cá nhân | Có tên hoặc MSSV trong file số liệu | Chỉ dùng mã P01…; danh sách đối chiếu tên – mã giữ trên Drive, không đưa vào repo (`AGENTS.md`, quy tắc 6) |
| Sửa lỗi sau khi đóng băng làm vỡ build | PR mới vào `main` sau T6 18/12 | Chỉ merge lỗi chặn; build lại APK và chạy lại các bài trước khi dùng |

## Review (điền ở buổi họp CN)

- **Đạt mục tiêu?**
- **Số người tham gia, số bài đã dùng:**
- **Việc chuyển sang sprint sau:**
- **Retro:** giữ … · bỏ … · thử …
