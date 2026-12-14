# Hệ thống Sinh Marker Vuforia AR (A1.5-Universal v2) Tự Động

Pipeline **Single Source of Truth** từ [`config/exercises.json`](config/exercises.json) phục vụ tạo bộ marker AR chuẩn **A1.5-Universal v2** trên **Unity + Vuforia Engine** (tách riêng nội dung câu hỏi POE khỏi marker).

Một lệnh build xuất đồng bộ các đầu ra khớp nhau chính xác từng milimet:
1. **Ảnh Target PNG (300 DPI, `2126 × 1594 px`, RGB 24-bit)** & vector **SVG** chuẩn bị nạp trực tiếp lên **Vuforia Target Manager** (`Width = 0.18 m`).
2. **File PDF in A4 tỉ lệ 1:1** (`out/print/WS-0x_A4.pdf` & `All_Worksheets_A4.pdf`) kèm dấu cắt góc ngoài khung `180 × 135 mm` và thước kiểm chuẩn `5.0 cm`.
3. **Bản vẽ thông số kỹ thuật `WS-00`** (`SVG`, `PNG`, `PDF A4`) để kiểm chuẩn kích thước vật lý `180 × 135 mm`, 4 hộp lõi góc `12.6 × 12.6 mm`, `BL SplitCode 18-bit` và bảng tọa độ gốc `O`.
4. **Tệp hiệu chuẩn [`out/unity/manifest.json`](out/unity/manifest.json)** + Script Unity [`WorksheetData.cs`](unity/Runtime/WorksheetData.cs) và [`WorksheetManifestImporter.cs`](unity/Editor/WorksheetManifestImporter.cs) tự động căn chỉnh `GraphRoot`.

---

## 1. Cấu trúc thư mục

```text
.
├── config/
│   └── exercises.json                 # Nguồn dữ liệu bài tập WS-01..WS-03 (mở rộng tới WS-31+)
├── src/
│   ├── __init__.py
│   ├── bl_barcode.py                  # Mã hóa/giải mã BL SplitCode 18-bit (9+9, CRC-3, BL18_MASK_V93)
│   ├── schemas.py                     # Kiểm tra đầu vào bằng Pydantic v2 & SymPy
│   ├── corner_a15.py                  # Dựng 4 góc tham số A1.5-v2 (L-frame, TL, TR 4×4, BL, BR)
│   ├── graph_plotter.py               # Tiêu đề TL, dòng quy trình TR, 3 cụm biên nét đậm & đồ thị Oxy
│   ├── exporter.py                    # Xuất PNG/SVG target, PDF A4 1:1, manifest.json & WS-00
│   ├── spec_sheet.py                  # Sinh bản vẽ thông số kỹ thuật CAD WS-00 (SVG, PNG, PDF A4)
│   ├── qa_validator.py                # Cổng kiểm định 5 cửa (Margin, FAST 4 góc/4 biên, 640px, ORB+RANSAC, BL)
│   └── cli.py                         # Điểm chạy CLI (python -m src.cli build)
├── unity/
│   ├── Runtime/
│   │   └── WorksheetData.cs           # ScriptableObject & helper gắn GraphRoot vào ImageTarget
│   └── Editor/
│       └── WorksheetManifestImporter.cs # Editor Tool đọc manifest.json & sinh WorksheetData.asset
├── tests/
│   └── test_pipeline.py               # Bộ kiểm thử tự động pytest
├── requirements.txt
└── README.md
```

---

## 2. Chạy Pipeline & Kiểm thử (Build + Test)

### Sinh toàn bộ target, PDF A4 1:1, WS-00 spec và manifest
```bash
python -m src.cli build
```
Hoặc chỉ định đường dẫn tùy chỉnh:
```bash
python -m src.cli build --config config/exercises.json --out out
```

Đầu ra sau khi chạy thành công:
- `out/targets/WS-01.png` ... `WS-03.png` (300 DPI, `2126 × 1594 px`, RGB 24-bit, `< 2.25 MB`, lề trắng `15 mm` sạch; mặc định ẩn miền `(H)` khi `show_region_h: false`).
- `out/targets/WS-01.svg` ... `WS-03.svg`.
- `out/print/WS-01_A4.pdf` ... `All_Worksheets_A4.pdf` (khổ A4 1:1 + dấu cắt góc + thước `5.0 cm`).
- `out/spec/WS-00.svg`, `out/spec/WS-00.png`, `out/spec/WS-00_A4.pdf` (tách riêng khỏi `targets/` và `manifest.json`).
- `out/unity/manifest.json` (kèm `bl_code18`, `unit_scale_meters`, `originOffsetMeters`).
- `out/qa_report.json` (báo cáo kiểm định 5 cửa: lề `15 mm`, FAST 4 góc `>= 100` & cân bằng `<= 2.2x`, 4 vùng biên, tầng `640×480` `>= 30`, ORB `< 12%` & RANSAC Inliers `< 12`, BL roundtrip 18-bit).

### Chạy kiểm thử tự động
```bash
pytest -v
```
