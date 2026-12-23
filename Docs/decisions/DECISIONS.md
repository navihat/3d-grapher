# Decisions

Sổ các quyết định đã thống nhất giữa nhiều người: họp nhóm, báo cáo trên lớp, góp ý của giảng viên (trực tiếp hoặc online). Mỗi quyết định một dòng, mới nhất ở trên. Chi tiết nằm trong file biên bản cùng thư mục, đặt tên `YYYY-MM-DD_<nguồn>_<chủ-đề>.md` theo mẫu [`_template.md`](_template.md).

Nguồn: `hop-nhom` · `hop-gv` · `bao-cao-lop` · `gop-y-online`

Khi quyết định ở đây mâu thuẫn với `Docs/planning/`, quyết định ở đây được ưu tiên.

| Ngày | Quyết định | Nguồn | Biên bản |
| --- | --- | --- | --- |
| 2026-12-22 | Thiết kế lại bước 3 (Giải thích) của phiếu: giáo viên đặt câu hỏi động não, học sinh giơ tay hoặc trả lời trên phiếu; thêm phần tổng hợp công thức S, V để làm bước 4. Người thực hiện: Hùng | `hop-nhom` | [biên bản](2026-12-22_hop-nhom_buoc-giai-thich-va-hien-thi.md) |
| 2026-12-22 | Bài có từ 2 đồ thị trở lên (Bài 3) phải tô màu phân biệt rõ từng đồ thị | `hop-nhom` | [biên bản](2026-12-22_hop-nhom_buoc-giai-thich-va-hien-thi.md) |
| 2026-12-22 | Tăng cỡ chữ hướng dẫn | `hop-nhom` | [biên bản](2026-12-22_hop-nhom_buoc-giai-thich-va-hien-thi.md) |
| 2026-12-20 | Buổi thử nghiệm chỉ phỏng vấn và nghe feedback để tìm thiếu sót và hướng cải tiến của app (đồ án môn học, không phải nghiên cứu); bỏ pre/post-test, SUS, Google Form và mọi xử lý số liệu. Bỏ S7-08, S7-14, S7-39; S7-11 đổi thành bộ câu hỏi phỏng vấn. Thay cho các dòng ngày 2026-12-13 (Google Form) và 2026-11-08 (SUS + pre/post) bên dưới | `hop-nhom` | [sprint 7](../sprints/sprint-07.md), [sprint 8](../sprints/sprint-08.md) |
| 2026-12-13 | Lịch cuối kỳ: sản phẩm hoàn thiện đến 18/12; 19/12 thiết kế phiếu thử nghiệm (Google Form, hỏi trải nghiệm bằng lời); 20 – trưa 22/12 thử tiếp và viết báo cáo; từ trưa 22/12 hoàn thiện báo cáo; KPI 10 người thử. Thay cho "sprint 8 chỉ viết báo cáo" | `hop-nhom` | [sprint 7](../sprints/sprint-07.md), [sprint 8](../sprints/sprint-08.md) |
| 2026-12-13 | Tính năng và việc mới làm hết trong sprint 7 (14–20/12); sprint 8 chỉ viết báo cáo | `hop-nhom` | [biên bản](2026-12-13_hop-nhom_luong-ui-moi.md) |
| 2026-12-13 | Hotspot: chạm để xem hàm số, cận và độ dài R, r (bằng số); học sinh tự dùng công thức S, V để tính, app không hiện công thức thay số hay kết quả trước khi nộp | `hop-nhom` | [biên bản](2026-12-13_hop-nhom_luong-ui-moi.md) |
| 2026-12-13 | Luồng UI mới: scene đầu chọn 1 trong 3 bài → trả lời câu hỏi của bài → quét marker đúng với bài, có phản hồi khi sai marker | `hop-nhom` | [biên bản](2026-12-13_hop-nhom_luong-ui-moi.md) |
| 2026-12-13 | App vẽ thêm trục tọa độ | `hop-nhom` | [biên bản](2026-12-13_hop-nhom_luong-ui-moi.md) |
| 2026-12-13 | Vẽ thêm bán kính đặc, mờ cho R và r | `hop-nhom` | [biên bản](2026-12-13_hop-nhom_luong-ui-moi.md) |
| 2026-12-02 | **Bài 1 – Diện tích hình phẳng với trục Ox:** $y=\sin x$, $x\in[0;2\pi]$; luồng POE gồm 3 câu dự đoán, quan sát hai phần miền đối xứng và giải thích bằng dấu tích phân. Người thực hiện: Hùng. Đáp án: $S=\int_0^{2\pi}\lvert\sin x\rvert\,dx=4$. | `<bổ sung>` | [bài POE](../planning/learning_design.md) |
| 2026-12-02 | **Bài 2 – Thể tích khối tròn xoay:** $y=2x-x^2$, $x\in[0;2]$; luồng POE gồm 3 câu dự đoán, quan sát mặt cắt hình tròn và phát hiện lỗi thiếu bình phương bán kính. Người thực hiện: Hùng. Đáp án: $V=\pi\int_0^2(2x-x^2)^2\,dx=\frac{16\pi}{15}$. | `<bổ sung>` | [bài POE](../planning/learning_design.md) |
| 2026-12-02 | **Bài 3 – Diện tích và thể tích hai đồ thị:** $y=\sqrt{x}$ và $y=x^2$, $x\in[0;1]$; luồng POE gồm 3 câu dự đoán, quan sát miền phẳng và mặt cắt hình vành khăn, nhận xét công thức $\pi(\sqrt{x}-x^2)^2$. Người thực hiện: Hùng. Đáp án: $S=\int_0^1(\sqrt{x}-x^2)\,dx=\frac13$ và $V=\pi\int_0^1[(\sqrt{x})^2-(x^2)^2]\,dx=\frac{3\pi}{10}$. | `<bổ sung>` | [bài POE](../planning/learning_design.md) |
| 2026-11-10 | **(Chưa chốt)** Đề xuất: bài học thể tích khối tròn xoay (Toán 12 KNTT, Bài 13); marker neo hệ trục, app vẽ y = f(x), tô miền, dựng khối quay quanh Ox; học sinh tự lập V = π∫f²dx theo khung POE. Thay hướng Oxyz đưa ra đầu buổi. Chờ GV xác nhận phạm vi | `hop-nhom` | [biên bản](2026-11-10_hop-nhom_the-tich-khoi-tron-xoay.md) |
| 2026-11-09 | Hạn nộp term project: **13h30 thứ Tư 23/12/2026** (thay cho 27/12); tuần 8 chỉ còn 21/12 – sáng 23/12 | `<bổ sung>` | — |
| 2026-11-08 | **(Chưa chốt)** Đề xuất: mỗi marker là một bài tập thực tế có câu hỏi a, b, c; bấm vào hình để chọn vẽ thêm (đường cao, trung tuyến...), bấm vào cạnh để xem độ dài; nhập phương trình để vẽ đồ thị. Còn vướng mục tiêu bài học trong AR, bàn tiếp 2026-11-10 | `hop-nhom` | [biên bản](2026-11-08_hop-nhom_huong-bai-tap-ar.md) |
| 2026-11-08 | Tuần 2 thêm phần nghiên cứu: đọc lại 3 bài + 4 dự án, viết mục tiêu học tập và lập luận lý thuyết học tập (yêu cầu bắt buộc của môn); tô màu theo độ cao chuyển sang tuần 3 | `<bổ sung>` | — |
| 2026-11-08 | Bỏ thử nghiệm ở trường THPT (ngoài phạm vi môn học); vẫn đánh giá SUS + pre/post với 5–10 bạn cùng lớp | `<bổ sung>` | — |
| 2026-11-08 | Chỉ build Android; không build iPhone | `<bổ sung>` | — |
| 2026-11-08 | Kế hoạch 8 tuần (02/11 – 27/12/2026), nộp toàn bộ cuối tuần 8 | `<bổ sung>` | — |
| 2026-11-08 | OCR là tính năng thêm, chỉ làm sau Gate 2 nếu lõi ổn | `<bổ sung>` | — |
| 2026-11-08 | Quản lý mã bằng GitHub + Git LFS; cấu trúc thư mục theo `AGENTS.md` | `<bổ sung>` | — |
