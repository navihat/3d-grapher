# Sprint 5 — 30/11 – 06/12/2026

**Mục tiêu sprint:** ghép 3 phần vào Main scene; Extended Tracking; nháp nội dung bài tập và câu hỏi pre/post

**Gate 2 (06/12):** chốt tính năng lõi. Đạt khi đồ thị, miền, khối, chồng đĩa, mặt cắt và ít nhất một bài POE chạy hết luồng trên điện thoại. Tính năng chưa xong thì cắt, không lùi lịch.

Hiện trạng đầu sprint (30/11): module vẽ đồ thị đã đủ một hàm (đường cong, miền, khối, chồng đĩa, mặt cắt); Main chạy trên Pixel 4 XL nhưng vẽ biểu thức mặc định y = x và mới thử trên phiếu hiển thị trên laptop; Gate 1 chưa đo; phần bài tập và UI trong Unity chưa bắt đầu. Danh sách việc lấy từ mục TODO của báo cáo tuần 4.

Trạng thái dưới đây ghi theo những gì đã merge vào `main` (PR #13–#16). Việc của Duy và Hùng chưa xong được chuyển sang sprint 6; việc của Thái chưa xong để ⬜ và hoàn thiện trong sprint 5 (nộp muộn).

## Việc

### Duy — Tracking và marker

| # | Việc | Xong khi | Issue | Trạng thái |
| --- | --- | --- | --- | --- |
| S5-01 | Ghi số sao của marker trên Vuforia Target Manager | Số sao ghi vào `research-notes.md`; đạt 4–5 sao | PR #15 | ✅ WS-01..03 đều 4/5 sao |
| S5-02 | Pipeline sinh phiếu và marker A1.5 (WS-01..03) từ `exercises.json` | Ảnh target, PDF phiếu, `manifest.json` sinh từ một lệnh; có test | PR #15 | ✅ |
| S5-03 | In phiếu, đo lại bảng tracking (20/40/60 cm × 0/30/60° × che tay) và độ lệch hệ trục; xác nhận Extended Tracking khi che tay | Hai bảng đo trong `research-notes.md`; lệch nhìn thẳng ≤ 3 mm | PR #13, #15 | ✅ Đo chi tiết WS-01 trên Pixel 4 XL; xem ghi chú ở Review |
| S5-04 | Thử APK có NCalc trên máy Android thứ hai | Ghi tên máy và kết quả vào `research-notes.md` | PR #15 | ✅ Huawei P40 Pro |
| S5-05 | Đặt biểu thức và hiệu chuẩn theo phiếu trong `Main.unity` | Main vẽ đúng hàm của WS-01 tại đúng gốc O và tỉ lệ | | ➡️ S6-01, S6-03 |

### Thái — Vẽ đồ thị

| # | Việc | Xong khi | Issue | Trạng thái |
| --- | --- | --- | --- | --- |
| S5-06 | Hai đồ thị: miền giữa f và g, khối có lõi rỗng, mặt cắt hình vành khăn (cho Bài 3) | Vẽ được √x và x² trên [0; 1] trong Sandbox; test EditMode | #20, PR #28, #30 | ✅ 161/161 test; thử trong ThaiTest. Chồng đĩa chưa hỗ trợ hai đồ thị |
| S5-07 | Gọi `DomainValidator` trong `GraphRenderer.Draw`; sửa giá trị mong đợi trong test chồng đĩa | Hàm có tiệm cận báo lỗi tiếng Việt thay vì vẽ gai; Graphing 114/114 test đạt | #21, PR #18, #27 | ✅ |
| S5-08 | Đo thời gian dựng lại khi kéo thanh trượt n và lát cắt trên máy thật | Số đo ghi vào `research-notes.md` | #22 | ⬜ Cần điện thoại (đã có số đo lúc vẽ lần đầu: 2,65–5,79 ms trên Pixel 4 XL, PR #15; hai đồ thị trong Editor: 8,67 ms) |
| S5-09 | GitHub Projects board | Việc của sprint có Issue, số Issue ghi vào file sprint | #23 | ✅ [Board](https://github.com/users/navihat/projects/1); Issue #20–#26 (sprint 5), #31–#45 (sprint 6) |
| S5-10 | Review và merge PR của nhóm | PR #13–#16 được review | | ✅ |

### Hùng — Bài tập và UI

| # | Việc | Xong khi | Issue | Trạng thái |
| --- | --- | --- | --- | --- |
| S5-11 | Bộ 3 bài POE và ghi vào `DECISIONS.md` | Có hàm, cận, câu dự đoán, đáp án cho 3 bài | PR #14 | ✅ |
| S5-12 | UI luồng AR 3 bước: quét phiếu → chọn trục → miền/khối/chồng đĩa | Controller gọi Tracking và Graphing qua interface Core; test EditMode đạt | PR #16 | ✅ Test sửa ở nhánh `fix/pr15-pr16-followups` (1/5 → 5/5) |
| S5-13 | Dữ liệu bài tập (ScriptableObject) cho 3 bài; nạp bài và vẽ qua `IGraphRenderer` | Không viết cứng hàm trong code (UI hiện vẽ cứng y = x trên [0; 2]) | | ➡️ S6-08 |
| S5-14 | Bước Dự đoán trong luồng POE: phải nộp trước khi hiện khối | Chạy hết một bài trong Sandbox | | ➡️ S6-09 |
| S5-15 | Cập nhật wireframe theo bộ bài 3 dạng | Wireframe trên Figma, cả nhóm đồng ý | #24 | ⬜ Hùng xác nhận |
| S5-16 | Bàn phím toán và chấm điểm chỉ ra bước sai (ba lỗi trong MT5) | Test EditMode cho từng dạng sai, thông báo tiếng Việt | | ➡️ S6-10 |
| S5-17 | SUS tiếng Việt và mẫu pre/post test | File lưu trên Drive nhóm | | ➡️ S6-12 |

### Cả nhóm

| # | Việc | Người chính | Xong khi | Trạng thái |
| --- | --- | --- | --- | --- |
| S5-18 | Đánh giá Gate 1 trên phiếu in | Duy | Đủ 4 tiêu chí Gate 1 có số đo | ✅ PR #15 |
| S5-19 | Gate 2: chốt tính năng lõi | Cả nhóm | Một bài POE chạy hết luồng trên điện thoại | ⛔ Chưa đạt, xem Review |
| S5-20 | Lấy xác nhận giảng viên về hướng bài học | Thái | `DECISIONS.md` ghi đã chốt | ⬜ #25 |
| S5-21 | Ký `team-contract.md` | Cả nhóm | Cả 3 người ký | 🔄 Duy ký 07/12, Thái ký 08/12; còn Hùng |
| S5-22 | Viết báo cáo tuần 4 (kỳ 23–29/11) | Thái | Lưu trong `Docs/report/week4/` | ✅ #26; kèm báo cáo tuần 5 trong `week5/` |

## Review (điền ở buổi họp CN)

- **Đạt mục tiêu / gate?** Gate 1 đạt (PR #15). Gate 2 chưa đạt: chưa có bài POE nào chạy hết luồng; `Main.unity` chưa ghép UI và chưa dùng hiệu chuẩn phiếu mới; module Exercises chưa có code.
- **Ghi chú số đo Gate 1 (review PR #15):** góc thực đo ở một số ô 60° chỉ 21–45°; ô che tay đều ở trạng thái `Tracked` nên Extended Tracking chưa thật sự được thử; WS-02, WS-03 và Huawei P40 Pro chỉ ghi nhận định tính.
- **Việc chưa xong của Thái:** S5-06 – S5-09, S5-20, hoàn thiện trong sprint 5 (nộp muộn), không chuyển sang sprint 6.
- **Việc chuyển sang sprint sau:** S5-05, S5-13, S5-14, S5-16, S5-17, cùng hai lỗi phát hiện khi review PR #15 (07/12), Duy sửa ở sprint 6:
  - ➡️ [S6-01](sprint-06.md): `Main.unity` đã chuyển sang target `ws-01` của database `3D_Grapher` nhưng `TargetOrigin` vẫn giữ hiệu chuẩn cũ (`_targetId: worksheet_lesson13_01`, offset `(−16.5; −18) mm`, scale `0.01`). Đồ thị trong Main lệch gốc khoảng 12–13 mm và sai tỉ lệ 10%. Giá trị đúng có trong `DuyTest.unity`.
  - ➡️ [S6-02](sprint-06.md): QA của pipeline `Worksheets/source` báo `all_passed: false`. Độ giống nhau ORB giữa các cặp WS-01..03 là 39–42%, vượt ngưỡng 15%. Ba phiếu dùng chung khung góc A1.5 nên dễ nhận nhầm phiếu này thành phiếu khác.
- **Tính năng cắt theo luật Gate 2:** nhóm chốt ở buổi họp.
- **Retro:** giữ … · bỏ … · thử …
