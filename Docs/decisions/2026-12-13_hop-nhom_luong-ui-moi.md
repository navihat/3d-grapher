# Trục tọa độ, bán kính R và r, luồng UI mới, hotspot

- **Ngày:** 2026-12-13
- **Nguồn:** họp nhóm
- **Người tham gia:** <bổ sung>

## Nội dung

1. **Trục tọa độ:** app vẽ thêm trục tọa độ, không chỉ dựa vào hệ trục in trên phiếu.
2. **Bán kính:** vẽ thêm bán kính đặc, mờ cho R và r.
3. **Luồng UI mới:** scene đầu cho chọn 1 trong 3 bài → trả lời câu hỏi của bài đã chọn → cho phép quét marker đúng với bài, có phản hồi nếu quét sai marker.
4. **Hotspot:** học sinh chạm để lấy độ dài và hàm số, rồi tự dùng công thức S, V đã học để tính.

## Luồng UI mới

```mermaid
flowchart TD
    A([Mở app]) --> B["Scene đầu: chọn bài"]
    B --> C1["Bài 1: y = sin x<br/>marker WS-01"]
    B --> C2["Bài 2: y = 2x − x²<br/>marker WS-02"]
    B --> C3["Bài 3: y = √x và y = x²<br/>marker WS-03"]
    C1 --> D["Trả lời câu hỏi dự đoán của bài đã chọn"]
    C2 --> D
    C3 --> D
    D --> E{"Đã trả lời hết?"}
    E -- Chưa --> D
    E -- Rồi --> F["Mở camera, quét phiếu"]
    F --> G{"Marker đúng với bài?"}
    G -- Sai --> H["Phản hồi: sai phiếu,<br/>cần quét phiếu nào"]
    H --> F
    G -- Đúng --> I["Hiện AR: trục tọa độ, đồ thị,<br/>miền, khối, bán kính R và r<br/>chạm hotspot để lấy dữ kiện"]
    I --> J["Giải thích, lập tích phân, nộp đáp số<br/>(theo bài POE hiện có)"]
```

- Hàm số của từng bài và các bước sau khi quét lấy theo [bộ bài POE](../planning/learning_design.md).
- R và r: Bài 2 chỉ có R; Bài 3 có cả R (ngoài) và r (trong); Bài 1 tính diện tích nên không có bán kính.

## Hotspot

Hotspot cung cấp dữ kiện, không làm thay phần tính. Chỉ dùng được sau khi quét đúng marker, tức là sau phần dự đoán.

| Bài | Chạm vào đồ thị | Chạm vào trục Ox / mặt cắt | Học sinh tự làm |
| --- | --- | --- | --- |
| 1 | y = sin x | cận 0 và 2π | tìm nghiệm x = π, tách tích phân, tính S |
| 2 | y = 2x − x² | cận 0 và 2; R tại x đang chọn | lập V = π∫R² dx |
| 3 | y = √x, y = x² | cận 0 và 1; R, r tại x đang chọn | lập S và V = π∫(R² − r²) dx |

- R và r chỉ hiện bằng số (ví dụ Bài 3, x = 0,25: R = 0,5, r ≈ 0,06).
- App không hiện công thức tích phân đã thay số hoặc kết quả trước khi học sinh nộp.

## Quyết định

- App vẽ thêm trục tọa độ → đã ghi vào `DECISIONS.md`
- Vẽ bán kính đặc, mờ cho R và r → đã ghi vào `DECISIONS.md`
- Đổi sang luồng UI: chọn bài → trả lời câu hỏi → quét đúng marker, báo khi sai → đã ghi vào `DECISIONS.md`
- Thêm hotspot cho biết hàm số, cận và độ dài R, r; học sinh tự lập công thức S, V → đã ghi vào `DECISIONS.md`
- Việc mới làm hết trong [sprint 7](../sprints/sprint-07.md), sprint 8 thử nghiệm tiếp và viết báo cáo (lịch trong `DECISIONS.md`) → đã ghi vào `DECISIONS.md`

## Việc phát sinh

Người nhận dưới đây là đề xuất theo phân công module, nhóm xác nhận.

- [ ] Vẽ trục tọa độ (module Graphing) — Thái — <bổ sung> — <bổ sung>
- [ ] Vẽ bán kính R và r (module Graphing) — Thái — <bổ sung> — <bổ sung>
- [ ] Scene chọn bài và màn hình câu hỏi cho 3 bài (module UI, Exercises) — Hùng — <bổ sung> — <bổ sung>
- [ ] Kiểm tra marker theo bài đã chọn và hiện phản hồi khi sai (module Exercises, UI; dùng `ITargetOrigin.TargetId`) — Hùng — <bổ sung> — <bổ sung>
- [ ] Đưa đủ 3 target WS-01..03 vào `Main.unity`, đặt đúng `_targetId` (S6-01, S6-03) — Duy — <bổ sung> — #31, #33
- [ ] Hotspot: bắt cú chạm và hiện thông tin (module UI) — Hùng — <bổ sung> — <bổ sung>
- [ ] Hotspot: cung cấp vị trí và giá trị từ đồ thị (module Graphing; interface mới trong `Core/` cả nhóm duyệt) — Thái — <bổ sung> — <bổ sung>

## Cần làm rõ

- "Bán kính đặc, mờ" là đoạn thẳng nét liền bán trong suốt, hay hình tròn bán kính R và r được tô đặc bán trong suốt?
- Bước "Chọn trục" (Ox / Oy) của giao diện hiện tại còn giữ trong luồng mới không?
