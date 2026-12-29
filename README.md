# 3D Function Grapher on Paper

**Đưa điện thoại vào tờ giấy, đồ thị hàm số trên giấy dựng thành khối 3D.**

Ứng dụng AR trên Android giúp hình dung **diện tích hình phẳng** và **thể tích khối tròn xoay**, phần tích phân của Toán 12. App nhận ra phiếu bài tập in sẵn, rồi vẽ đường cong, miền phẳng và khối tròn xoay trùng với hệ trục trên giấy.

| Trên giấy | Qua camera |
| :---: | :---: |
| <img src="Worksheets/targets/WS-02.png" width="390" alt="Phiếu in có đồ thị y = 2x − x²"> | <img src="Docs/images/ar-solid.png" width="390" alt="Khối tròn xoay hiện trên phiếu, trùng với đồ thị in"> |

**[Tải APK](https://github.com/navihat/3d-grapher/releases/latest)** · **[Tải phiếu để in](Worksheets/print/POE123Final.pdf)** · [Dùng thử](#dung-thu) · [Cách hoạt động](#cach-hoat-dong) · [Build từ mã nguồn](#build-tu-ma-nguon)

## Vì sao có app này

Sách vẽ hình phẳng, còn bài toán hỏi về một khối 3D. Người học có thể thuộc công thức V = π∫f(x)²dx mà vẫn không rõ vì sao phải bình phương. App cho xem trực tiếp từng lớp hình:

| Miền phẳng | Khối tròn xoay |
| :---: | :---: |
| <img src="Docs/images/ar-area.png" width="390" alt="Miền giữa y = sin x và trục Ox được tô màu"> | <img src="Docs/images/ar-revolution.png" width="390" alt="Khối tạo thành khi quay miền quanh trục Ox"> |
| Phần cần tính diện tích | Quay miền quanh trục Ox |
| **Chồng đĩa** | **Khối có lõi rỗng** |
| <img src="Docs/images/ar-disks.png" width="390" alt="Khối tròn xoay được xấp xỉ bằng các đĩa mỏng"> | <img src="Docs/images/ar-hollow.png" width="390" alt="Khối có lõi rỗng tạo bởi hai đồ thị"> |
| Kéo từ 4 đến 32 đĩa để thấy tổng thể tích tiến dần tới tích phân | Miền giữa hai đồ thị, mặt cắt là hình vành khăn |

Có thể xoay, phóng to mô hình và chạm vào các điểm sáng để xem hàm số, cận và bán kính.

## Một bài học diễn ra thế nào

Người học **dự đoán trước, xem mô hình sau**, theo chu trình Dự đoán – Quan sát – Giải thích (POE). App không hiện sẵn lời giải; phần lập và tính tích phân làm trên giấy.

![Chu trình bốn bước: dự đoán, quan sát, giải thích, tính toán, với hoạt động trên app và trên phiếu](Docs/images/learning-cycle.png)

### Ba bài có sẵn

| Bài | Dạng | Hàm số | Lỗi hay gặp |
| --- | --- | --- | --- |
| 1 | Diện tích hình phẳng | y = sin x trên [0; 2π] | Bỏ dấu giá trị tuyệt đối |
| 2 | Thể tích khối tròn xoay | y = 2x − x² trên [0; 2] | Quên bình phương bán kính |
| 3 | Diện tích và thể tích, hai đồ thị | y = √x và y = x² trên [0; 1] | Nhầm π(R − r)² với π(R² − r²) |

<details>
<summary>Xem đáp án</summary>

- Bài 1: S = 4
- Bài 2: V = 16π/15
- Bài 3: S = 1/3; V = 3π/10

</details>

<a id="dung-thu"></a>

## Dùng thử

Cần điện thoại **Android 10 trở lên (ARM64)** và một máy in.

1. Tải APK ở trang [Releases](https://github.com/navihat/3d-grapher/releases/latest) và cài đặt. Điện thoại sẽ hỏi quyền cài ứng dụng từ nguồn ngoài.
2. In [phiếu bài tập](Worksheets/print/POE123Final.pdf) ở **tỉ lệ 100%**, không chọn "Fit to page".
3. Mở app, chọn bài và trả lời 3 câu dự đoán.
4. Đặt phiếu phẳng, đủ sáng, rồi đưa camera vào **đúng phiếu của bài đã chọn**.

Chưa có máy in thì mở phiếu trên màn hình máy tính và quét thử, như trong các ảnh ở trên.

<a id="cach-hoat-dong"></a>

## Cách hoạt động

```mermaid
flowchart LR
    A["Camera thấy phiếu"] --> B["Vuforia nhận diện<br/>phiếu và tư thế"]
    B --> C["Đặt gốc O và tỉ lệ<br/>trùng hệ trục in"]
    C --> D["Dựng đồ thị,<br/>miền và khối"]
    D --> E["Hình bám theo<br/>tờ giấy"]
```

### Từ biểu thức đến khối 3D

Hình được tính từ biểu thức của hàm số lúc app chạy, không dùng mô hình dựng sẵn.

<p align="center"><img src="Docs/images/graphing-pipeline.png" width="760" alt="Sơ đồ xử lý: đọc biểu thức, kiểm tra điều kiện, lấy mẫu, dựng đường cong, miền, khối, chồng đĩa và trục tọa độ"></p>

### Kiến trúc mã nguồn

```mermaid
flowchart TD
    UI["<b>UI</b><br/>luồng bài học, màn hình, chấm điểm"] -->|gọi qua interface| Core["<b>Core</b><br/>interface chung"]
    Tracking["<b>Tracking</b><br/>nhận diện phiếu, gốc tọa độ"] -->|cài đặt interface| Core
    Graphing["<b>Graphing</b><br/>biểu thức, đồ thị, khối"] -->|cài đặt interface| Core
    Tracking --> Vuforia["Vuforia Engine"]
    Graphing --> NCalc["NCalc"]
```

Tracking và Graphing không phụ thuộc nhau, nên có thể thử phần vẽ mà không cần camera hay phiếu in.

```
Assets/_Project/   mã nguồn, chia theo các module ở trên
Assets/Scenes/     Main.unity là scene của app
Worksheets/        phiếu in và công cụ sinh phiếu
Docs/              thiết kế bài học, quy ước code, ghi chép quá trình làm
```

**Công nghệ:** Unity 6000.6.4f1 (URP, UI Toolkit) · C# · Vuforia Engine 11.4.4 · NCalc 1.3.8 · Python 3.12 để sinh phiếu

<a id="build-tu-ma-nguon"></a>

## Build từ mã nguồn

1. Cài **Unity 6000.6.4f1** kèm module **Android Build Support** (gồm OpenJDK, Android SDK & NDK).
2. Cài [Git LFS](https://git-lfs.com) rồi clone. Ảnh, DLL và gói Vuforia nằm trong LFS, thiếu nó project sẽ lỗi khi mở.

   ```bash
   git lfs install
   git clone https://github.com/navihat/3d-grapher.git
   ```

3. Mở thư mục bằng Unity Hub. Lần đầu import khá lâu.
4. Lấy license key ở [Vuforia Developer Portal](https://developer.vuforia.com/), dán vào *Window → Vuforia Configuration → App License Key*. Đừng commit key này.
5. Mở `Assets/Scenes/Main.unity`. Nhấn Play để thử bằng webcam, hoặc chọn *File → Build Profiles → Android → Switch Platform*, rồi *Build And Run* để chạy trên điện thoại.

<details>
<summary><b>Chạy test</b></summary>

Đóng Unity Editor trước khi chạy (đường dẫn dưới đây là của Linux):

```bash
~/Unity/Hub/Editor/6000.6.4f1/Editor/Unity -batchmode -nographics -projectPath . \
  -runTests -testPlatform EditMode -testResults Logs/test-results.xml
```

Trong Editor: *Window → General → Test Runner*.

</details>

<details>
<summary><b>Tạo phiếu bài tập mới</b></summary>

Phiếu, ảnh nhận diện và thông số căn chỉnh đều sinh từ [`exercises.json`](Worksheets/source/config/exercises.json):

```mermaid
flowchart LR
    J["exercises.json"] --> B["python -m src.cli build"]
    B --> P["PDF để in"]
    B --> T["Ảnh nhận diện"] --> V["Vuforia Target Manager"] --> U["Unity"]
    B --> M["manifest.json<br/>gốc O và tỉ lệ"] --> U
```

```bash
cd Worksheets/source
python3 -m venv .venv && source .venv/bin/activate
pip install -r requirements.txt
python -m src.cli build
```

Câu hỏi và hàm số của từng bài hiện khai báo trong `Assets/_Project/UI/ARMathUIController.cs`, nên thêm bài mới phải sửa cả file này. Chi tiết về phiếu: [`Worksheets/source/README.md`](Worksheets/source/README.md).

</details>

## Giới hạn hiện tại

- Có 3 bài cố định, chưa cho người dùng tự nhập hàm số.
- Chỉ quay quanh trục Ox, chưa vẽ mặt z = f(x, y).
- Chỉ có bản Android.
- Mô hình nằm sát mặt giấy nên hơi khó nhìn khi ngồi; chưa có hướng dẫn cho người mở app lần đầu.
- Mới thử với 7 người để lấy góp ý, chưa đo hiệu quả học tập.

## Tìm hiểu thêm

- [Thiết kế bài học và cơ sở lý thuyết](Docs/planning/learning_design.md)
- [Số liệu đo tracking trên máy thật](Docs/planning/research-notes.md)
- [Quy ước code](Docs/team/coding-conventions.md) và [quy trình nhánh, PR](Docs/team/gitflow.md), nếu bạn muốn đóng góp

## Tác giả

Trương Văn Thái (đồ thị và hình 3D) · Âu Mạnh Hùng (bài học và giao diện) · Đào Khánh Duy (nhận diện phiếu)
