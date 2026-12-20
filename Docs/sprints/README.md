# Sprints

Mỗi sprint kéo dài 1 tuần (thứ Hai – Chủ nhật), trùng với tuần trong kế hoạch 8 tuần (`Docs/planning/`) và báo cáo tuần (`Docs/weekly_report/`).

## Nhịp làm việc

| Khi nào | Việc |
| --- | --- |
| CN, họp cuối tuần | Review sprint vừa xong (demo, đánh dấu trạng thái, retro) → lập sprint mới từ [`_template.md`](_template.md) |
| Giữa tuần (T4) | Cập nhật trạng thái trong file sprint, báo việc bị chặn |
| CN, sau họp | Viết báo cáo tuần từ mục "Review" của file sprint |

- Tên file: `sprint-NN.md` (ví dụ `sprint-02.md`).
- Mã việc: `S<sprint>-<số>` (ví dụ `S2-07`). Khi đã có GitHub Projects, mỗi việc tạo một Issue và ghi số Issue vào cột `Issue`.
- Trạng thái: ⬜ chưa làm · 🔄 đang làm · ✅ xong · ⛔ bị chặn · ➡️ chuyển sprint sau.
- "Xong" theo [`team-contract.md`](../team/team-contract.md): đã merge vào `main`, có test với phần logic, đã chạy trên điện thoại thật nếu liên quan AR/UI.
- Chỉ lập chi tiết sprint sắp tới; các sprint sau chỉ có mục tiêu ở bảng dưới và được chi tiết hoá ở buổi họp CN trước đó.

## Lộ trình

Cập nhật 16/11 theo hướng thể tích khối tròn xoay ([biên bản 10/11](../decisions/2026-11-10_hop-nhom_the-tich-khoi-tron-xoay.md), chờ giảng viên xác nhận).

| Sprint | Ngày | Mục tiêu sprint | Gate | File |
| --- | --- | --- | --- | --- |
| 1 | 02–08/11 | Đăng ký đề, khởi tạo project + repo, quy ước nhóm | | xem báo cáo tuần 1 |
| 2 | 09–15/11 | Quét phiếu in v1, đồ thị y = f(x) và khối tròn xoay nổi đúng trên hệ trục in, chạy trên Android thật; nghiên cứu lại tài liệu, viết mục tiêu học tập và lý thuyết học tập | Gate 1 trượt, dời sang 22/11 | [sprint-02.md](sprint-02.md) (chưa xong, chuyển sang sprint 3) |
| 3 | 16–22/11 | Làm bù việc sprint 2 còn dở; parser + bộ test; đường cong y = f(x), tô miền, khối tròn xoay quanh Ox; khớp hệ trục AR với hệ trục in; cấu trúc dữ liệu bài tập | **Gate 1 (22/11):** marker tracking ổn định | [sprint-03.md](sprint-03.md) |
| 4 | 23–29/11 | Chồng n đĩa mỏng với thanh trượt n; chọn và sửa hệ số hàm; bàn phím toán nhập đáp số; nhiều target nếu kịp; luồng POE và chấm điểm chỉ ra bước sai; ghi log | **Gate 1 (thử lại, 29/11)** | [sprint-04.md](sprint-04.md) |
| 5 | 30/11–06/12 | Ghép 3 phần vào Main scene; Extended Tracking; nháp nội dung bài tập và câu hỏi pre/post | **Gate 2 (06/12):** chốt tính năng lõi | [sprint-05.md](sprint-05.md) |
| 6 | 07–13/12 | Đủ 3–4 bài POE; in phiếu chính thức; thử nội bộ với 2 người; nhập hàm tự do và OCR chỉ khi lõi đã ổn | **Gate 3 (13/12):** app sẵn sàng thử nghiệm | [sprint-06.md](sprint-06.md) |
| 7 | 14–20/12 | Làm nốt sprint 6 và tính năng mới (luồng chọn bài, trục, bán kính, hotspot); sản phẩm hoàn thiện 18/12; bộ câu hỏi phỏng vấn 19/12; bắt đầu thử (KPI 10 người); video, slide, release | | [sprint-07.md](sprint-07.md) |
| 8 | 21–23/12 | Thử tiếp và viết báo cáo đến trưa 22/12, sau đó hoàn thiện báo cáo; nộp trước 13h30 23/12 | | [sprint-08.md](sprint-08.md) |

Hành động khi trượt gate (theo planning mục 6.1):

- **Gate 1:** marker vẫn tracking kém → đổi thiết kế phiếu hoặc chuyển sang bản web dự phòng.
- **Gate 2:** tính năng chưa xong thì cắt, không lùi lịch; từ đây chỉ sửa lỗi và thêm nội dung.
- **Gate 3:** app chưa ổn định → giảm số bài trong buổi thử nghiệm, không lùi buổi thử nghiệm.
