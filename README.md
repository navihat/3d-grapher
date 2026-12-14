# 3D Function Grapher on Paper — Đề tài 2615

Ứng dụng AR trên Android giúp học sinh lớp 12 học **diện tích hình phẳng và thể tích khối tròn xoay** (Toán 12 KNTT, Bài 13). Học sinh quét phiếu bài tập in sẵn; app vẽ đồ thị y = f(x), tô miền và dựng khối tròn xoay nổi trên đúng hệ trục in trên giấy. Bài tập đi theo chu trình **Dự đoán – Quan sát – Giải thích (POE)**.

Môn Augmented Reality – 20261 · 8 tuần (02/11 – 23/12/2026).

## Bài toán

Khi học thể tích khối tròn xoay, học sinh phải tự hình dung khối 3D từ hình vẽ 2D trong sách. Nhiều em thuộc công thức V = π∫f(x)²dx nhưng không hiểu vì sao có bình phương, hoặc nhầm π(f − g)² với π(f² − g²) khi khối có lõi rỗng.

App giải quyết bằng cách đặt mô hình 3D lên đúng trang giấy học sinh đang làm:

- Phiếu in có hệ trục và đồ thị; camera nhận ra phiếu và dựng đồ thị, miền, khối tròn xoay trùng với hình in.
- Học sinh **dự đoán trước** (khối có hình gì, công thức nào đúng), app chỉ mở khoá mô hình AR sau khi nộp dự đoán.
- **Chồng n đĩa** (kéo n từ 4 đến 32) và **mặt cắt tại x** nối tổng Riemann với tích phân.
- Chấm điểm chỉ ra bước sai thường gặp: bỏ dấu giá trị tuyệt đối, quên bình phương bán kính, sai công thức vành khăn.

Bộ bài (chốt 02/12, xem [`DECISIONS.md`](Docs/decisions/DECISIONS.md)):

| Phiếu | Dạng | Hàm, đoạn | Đáp án |
| --- | --- | --- | --- |
| WS-01 | Diện tích, một đồ thị với Ox | y = sin x, [0; 2π] | S = 4 |
| WS-02 | Thể tích khối tròn xoay | y = 2x − x², [0; 2] | V = 16π/15 |
| WS-03 | Diện tích và thể tích, hai đồ thị | y = √x và y = x², [0; 1] | S = 1/3; V = 3π/10 |

Thiết kế bài học và lập luận lý thuyết học tập: [`Docs/planning/learning_design.md`](Docs/planning/learning_design.md).

## Tình trạng

| Phần | Đã có | Đang làm |
| --- | --- | --- |
| Tracking (Duy) | Marker A1.5-Universal v2 (`3D_Grapher_final`) WS-01..03 đều đạt 5/5 sao trên Vuforia; gốc O và tỉ lệ theo từng phiếu; tích hợp 3 target vào `Main.unity` và bộ công cụ hiệu chỉnh/đo trên Pixel 4 XL và Huawei P40 Pro | Xuất PDF phiếu in chính thức; ghép prefab UI mới và build APK đánh giá |
| Vẽ đồ thị (Thái) | Parser biểu thức kiểu SGK (NCalc); đường cong, miền, khối tròn xoay; kiểm tra miền xác định; chồng n đĩa; mặt cắt | Hai đồ thị (miền giữa f và g, khối có lõi rỗng) |
| Bài tập và UI (Hùng) | Bộ 3 bài POE; UI 3 bước (quét phiếu → chọn trục → khối và lát cắt) bằng UI Toolkit | Dữ liệu bài tập, bước dự đoán, bàn phím toán, chấm điểm |

Tiến độ theo tuần: [`Docs/sprints/`](Docs/sprints/).

## Công nghệ

- Unity **6000.6.4f1**, URP, C#; UI Toolkit
- Vuforia Engine 11.4.4 (image target, Extended Tracking)
- NCalc 1.3.8 (tính biểu thức), có bước tiền xử lý cú pháp kiểu sách giáo khoa
- Python 3.12 (sinh phiếu và marker: matplotlib, OpenCV, Pydantic)
- Android 10+ (API 29), IL2CPP, ARM64

## Cài đặt

1. Cài **Unity 6000.6.4f1** qua Unity Hub, kèm module **Android Build Support** (gồm OpenJDK và Android SDK & NDK).
2. Cài **Git LFS** (`sudo apt install git-lfs` hoặc tải từ git-lfs.com), rồi chạy `git lfs install` một lần. Ảnh, PDF, DLL và gói Vuforia đi qua LFS; thiếu bước này thì project mở lên bị lỗi.
3. Clone repo, mở thư mục gốc bằng Unity Hub (*Add project from disk*). Lần mở đầu Unity import khá lâu.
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
  Exercises/         dữ liệu bài tập, luồng POE, chấm điểm
  UI/                giao diện UI Toolkit
Assets/Scenes/       Main.unity (build APK) và Sandbox/ (scene thử của từng người)
Assets/Plugins/      thư viện ngoài (NCalc.dll)
Worksheets/          source/ (pipeline sinh phiếu), targets/ (ảnh lên Vuforia), print/ (PDF để in)
Docs/                team/, decisions/, planning/, sprints/, weekly_report/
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
- Báo cáo tuần: [`Docs/weekly_report/`](Docs/weekly_report/)
- Số liệu đo tracking và NCalc trên máy thật: [`Docs/planning/research-notes.md`](Docs/planning/research-notes.md)
