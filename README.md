# 3D Function Grapher on Paper — Đề tài 26115

Ứng dụng AR trên Android giúp học sinh lớp 12 học **diện tích hình phẳng và thể tích khối tròn xoay** (Toán 12 KNTT, Bài 13). Học sinh quét phiếu bài tập in sẵn; app vẽ đồ thị y = f(x), tô miền và dựng khối tròn xoay nổi trên đúng hệ trục in trên giấy. Bài tập đi theo chu trình **Dự đoán – Quan sát – Giải thích (POE)**.

Môn Augmented Reality – 20261 · 8 tuần (02/11 – 23/12/2026).

## Bài toán

Khi học thể tích khối tròn xoay, học sinh phải tự hình dung khối 3D từ hình vẽ 2D trong sách. Nhiều em thuộc công thức V = π∫f(x)²dx nhưng không hiểu vì sao có bình phương, hoặc nhầm π(f − g)² với π(f² − g²) khi khối có lõi rỗng.

App giải quyết bằng cách đặt mô hình 3D lên đúng trang giấy học sinh đang làm:

- Phiếu in có hệ trục và đồ thị; camera nhận ra phiếu và dựng đồ thị, miền, khối tròn xoay trùng với hình in.
- Học sinh **dự đoán trước** bằng 3 câu trắc nghiệm (khối có hình gì, công thức nào đúng), rồi mới quét phiếu để xem mô hình AR.
- **Chồng n đĩa** (kéo n từ 4 đến 32) nối tổng Riemann với tích phân; **hotspot** chạm vào để xem hàm số, cận và bán kính R, r tại một mặt cắt.
- Các phương án sai được soạn theo lỗi thường gặp: bỏ dấu giá trị tuyệt đối, quên bình phương bán kính, nhầm π(R − r)² với π(R² − r²). Màn kết quả cho điểm n/3 và chỉ ra câu đúng, câu sai.

Bộ bài (chốt 02/12, xem [`DECISIONS.md`](Docs/decisions/DECISIONS.md)):

| Phiếu | Dạng | Hàm, đoạn | Đáp án |
| --- | --- | --- | --- |
| WS-01 | Diện tích, một đồ thị với Ox | y = sin x, [0; 2π] | S = 4 |
| WS-02 | Thể tích khối tròn xoay | y = 2x − x², [0; 2] | V = 16π/15 |
| WS-03 | Diện tích và thể tích, hai đồ thị | y = √x và y = x², [0; 1] | S = 1/3; V = 3π/10 |

Thiết kế bài học và lập luận lý thuyết học tập: [`Docs/planning/learning_design.md`](Docs/planning/learning_design.md).

## Luồng sử dụng

1. Chọn một trong 3 bài (WS-01, WS-02, WS-03).
2. **Dự đoán:** trả lời 3 câu trắc nghiệm; có ảnh minh họa đồ thị, quay lại sửa được câu trước.
3. **Quét phiếu:** đưa camera vào đúng phiếu của bài. App chỉ bật target của phiếu đó và chỉ vẽ khi đã nhận phiếu ổn định 0,1 s; mất dấu thì đồ thị ẩn và hiện lại khi thấy phiếu.
4. **Quan sát:** xem miền phẳng, chọn trục quay Ox để dựng khối tròn xoay.
5. **Khám phá AR:** các tab Miền / Khối / Đĩa, thanh trượt số đĩa, hotspot, xoay mô hình hai trục và zoom hai ngón.
6. **Kết quả:** điểm n/3, so sánh từng câu với đáp án. Làm lại một bài đã xong thì chọn được "Làm lại bài" hoặc vào thẳng "Khám phá AR".

## Tình trạng (bản nộp cuối kỳ, 23/12/2026)

| Phần | Đã hoàn thành |
| --- | --- |
| Tracking (Duy) | Marker A1.5-Universal v2 (`3D_Grapher_final`), WS-01..03 đều đạt 5/5 sao trên Vuforia; gốc O và tỉ lệ riêng từng phiếu; mỗi lần chỉ bật target của bài đang học để tránh nhận nhầm phiếu; phân biệt bám trực tiếp với Extended Tracking; bộ công cụ hiệu chỉnh và đo trên Pixel 4 XL, Huawei P40 Pro; phiếu in chính thức [`Worksheets/print/POE123Final.pdf`](Worksheets/print/POE123Final.pdf) |
| Vẽ đồ thị (Thái) | Parser biểu thức kiểu SGK (NCalc); kiểm tra miền xác định; đường cong, miền, khối tròn xoay; miền giữa hai đồ thị và khối có lõi rỗng; chồng n đĩa; trục tọa độ, bán kính R và r, dữ liệu hotspot |
| Bài tập và UI (Hùng) | 3 bài POE với 3 câu dự đoán mỗi bài, luồng đầy đủ từ chọn bài đến kết quả (UI Toolkit, màn hình dọc), chấm điểm trắc nghiệm, hotspot dạng popover, xoay và zoom mô hình |

**Giới hạn đã biết** (chi tiết và hướng cải tiến nằm trong báo cáo cuối kỳ):

- Chỉ quay quanh trục Ox.
- Học sinh trả lời bằng trắc nghiệm, chưa có bàn phím toán để tự nhập biểu thức tích phân.
- Có sẵn hình học mặt cắt (`CrossSectionGeometry`) nhưng UI chưa bật lớp này; thông tin mặt cắt hiện hiển thị qua hotspot và ghi chú.
- Dữ liệu bài và phần chấm điểm đang nằm trong `UI/ARMathUIController.cs`; module `Exercises/` mới chỉ có asmdef.
- Góp ý của người dùng thử chưa xử lý xong: mô hình nằm sát mặt giấy, khó nhìn khi ngồi; chưa có hướng dẫn cho người dùng lần đầu. Màu phân biệt hai đồ thị và nhãn trục x, y, z đã có từ PR #66.

Tiến độ theo tuần: [`Docs/sprints/`](Docs/sprints/).

## Công nghệ

- Unity **6000.6.4f1**, URP, C#; UI Toolkit
- Vuforia Engine 11.4.4 (image target, Extended Tracking)
- NCalc 1.3.8 (tính biểu thức), có bước tiền xử lý cú pháp kiểu sách giáo khoa
- Python 3.12 (sinh phiếu và marker: matplotlib, OpenCV, Pydantic)
- Android 10+ (API 29), IL2CPP, ARM64

## Cài nhanh bằng APK

Tải file APK ở trang [Releases](https://github.com/navihat/3d-grapher/releases), cài lên điện thoại Android 10+ (ARM64; cần cho phép cài app từ nguồn ngoài), rồi in [`Worksheets/print/POE123Final.pdf`](Worksheets/print/POE123Final.pdf) ở tỉ lệ 100%.

## Cài đặt từ mã nguồn

1. Cài **Unity 6000.6.4f1** qua Unity Hub, kèm module **Android Build Support** (gồm OpenJDK và Android SDK & NDK).
2. Cài **Git LFS** (`sudo apt install git-lfs` hoặc tải từ git-lfs.com), rồi chạy `git lfs install` một lần. Ảnh, PDF, DLL và gói Vuforia đi qua LFS; thiếu bước này thì project mở lên bị lỗi.
3. Clone repo (`git clone https://github.com/navihat/3d-grapher.git`), mở thư mục gốc bằng Unity Hub (*Add project from disk*). Lần mở đầu Unity import khá lâu.
4. **License key Vuforia:** repo không chứa key. Lấy key ở [Vuforia Developer Portal](https://developer.vuforia.com/), dán vào *Window → Vuforia Configuration → App License Key*. **Không commit** thay đổi trong `Assets/Resources/VuforiaConfiguration.asset`.
5. VS Code: cài extension **Unity** (kèm C# Dev Kit); trong Unity chọn *Edit → Preferences → External Tools → Visual Studio Code*.

## Chạy

**Trong Editor:** mở `Assets/Scenes/Main.unity` (scene build APK) hoặc scene thử của từng người trong `Assets/Scenes/Sandbox/`. Vuforia dùng webcam của máy tính; đưa phiếu in (hoặc ảnh trong `Worksheets/targets/`) vào camera.

**Trên Android:**

1. *File → Build Profiles → Android → Switch Platform*.
2. Bật *Developer options* và *USB debugging* trên điện thoại, cắm cáp.
3. *Build And Run*. Scene build là `Main.unity`.
4. In phiếu ở tỉ lệ 100% (không "Fit to page") để hệ trục AR trùng hệ trục in.

Trên máy thật, chạm 3 lần vào góc trên phải màn hình (hoặc nhấn F9 trong Editor) để mở bảng hiệu chỉnh gốc O và đo Gate 1.

## Kiểm thử

Test EditMode chạy không cần mở Editor (đóng Unity Editor trước):

```bash
~/Unity/Hub/Editor/6000.6.4f1/Editor/Unity -batchmode -nographics -projectPath . \
  -runTests -testPlatform EditMode -testResults Logs/test-results.xml
```

Thêm `-assemblyNames Grapher.Graphing.Tests` để chỉ chạy một module. Trong Editor: *Window → General → Test Runner*.

## Sinh phiếu bài tập và marker

Phiếu, ảnh target và thông số hiệu chuẩn được sinh từ một nguồn là [`Worksheets/source/config/exercises.json`](Worksheets/source/config/exercises.json):

```bash
cd Worksheets/source
python3 -m venv .venv && source .venv/bin/activate
pip install -r requirements.txt
python -m src.cli build      # ảnh target, PDF phiếu A4, manifest.json → out/
pytest -v
```

- `out/targets/*.png` tải lên Vuforia Target Manager (chiều rộng 0,18 m), rồi tải database về `Assets/StreamingAssets/Vuforia/`.
- `out/unity/manifest.json` nạp vào Unity qua *Tools → Grapher → Calibration → Sync Origins From Manifest* để cập nhật offset và tỉ lệ cho từng target.
- `out/qa_report.json` kiểm tra lề, số điểm đặc trưng và độ giống nhau giữa các phiếu.

Chi tiết: [`Worksheets/source/README.md`](Worksheets/source/README.md).

## Cấu trúc thư mục

```
Assets/_Project/     code và asset của nhóm, chia theo module
  Core/              interface chung (ITargetOrigin, IGraphRenderer)
  Tracking/          Vuforia, gốc tọa độ theo target, hiệu chỉnh và đo Gate 1
  Graphing/          parser, đường cong, miền, khối tròn xoay, chồng đĩa, mặt cắt
  Exercises/         asmdef để sẵn cho dữ liệu bài tập (hiện chưa có code)
  UI/                giao diện UI Toolkit, luồng POE, dữ liệu 3 bài, chấm điểm
Assets/Scenes/       Main.unity (build APK) và Sandbox/ (scene thử của từng người)
Assets/Plugins/      thư viện ngoài (NCalc.dll)
Worksheets/          source/ (pipeline sinh phiếu), targets/ (ảnh lên Vuforia), print/ (PDF để in)
Docs/                team/, decisions/, planning/, sprints/, weekly_report/, report/ (báo cáo và slide cuối kỳ)
```

Chiều phụ thuộc giữa các module (asmdef): `Core ← Tracking, Graphing ← Exercises, UI`. Exercises và UI chỉ gọi Tracking và Graphing qua interface trong Core. Kiến trúc và luồng chạy: [`Docs/team/project-overview.md`](Docs/team/project-overview.md).

## Làm việc nhóm

| Thành viên | Phụ trách |
| --- | --- |
| Trương Văn Thái | Vẽ đồ thị (`Graphing/`), quản lý dự án |
| Âu Mạnh Hùng | Bài tập và UI (`Exercises/`, `UI/`), thiết kế bài học |
| Đào Khánh Duy | Tracking và marker (`Tracking/`, `Worksheets/`), scene `Main.unity` |

- Nhánh, commit, PR, review: [`Docs/team/gitflow.md`](Docs/team/gitflow.md). Mỗi PR gắn một Issue; chỉ Duy sửa `Main.unity`.
- Quy ước code: [`Docs/team/coding-conventions.md`](Docs/team/coding-conventions.md). Thông báo hiển thị cho người dùng viết bằng tiếng Việt.
- Làm việc với scene, prefab, file `.meta`: [`Docs/team/unity-workflow.md`](Docs/team/unity-workflow.md).
- Quy tắc cho AI agent: [`AGENTS.md`](AGENTS.md).

## Tài liệu

- Quyết định đã chốt: [`Docs/decisions/DECISIONS.md`](Docs/decisions/DECISIONS.md) (ưu tiên hơn tài liệu planning khi mâu thuẫn)
- Phân tích và kế hoạch 8 tuần: [`Docs/planning/`](Docs/planning/)
- Kế hoạch từng tuần: [`Docs/sprints/`](Docs/sprints/)
- Báo cáo tiến độ tuần 1–6: [`Docs/weekly_report/`](Docs/weekly_report/). Tuần 7–8 gộp vào báo cáo cuối kỳ.
- Báo cáo cuối kỳ: [`26115-report-final.docx`](Docs/report/final/26115-report-final.docx)
- Slide thuyết trình: [`Docs/report/slide/`](Docs/report/slide/)
- Số liệu đo tracking và NCalc trên máy thật: [`Docs/planning/research-notes.md`](Docs/planning/research-notes.md)
