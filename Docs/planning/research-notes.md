# Ghi Chú Nghiên Cứu & Khảo Sát Dự Án Liên Quan

> **Đề tài 26115:** 3D Function Grapher on Paper  
> **Người thực hiện:** Đào Khánh Duy (Tracking & Marker)  
> **Cập nhật ngày:** 15/12/2026 (Đo kiểm Gate 1 & chốt bộ marker A1.5-Universal v2 — 5/5 sao Vuforia)

---

## 1. Tóm tắt bài nghiên cứu: Tổng quan hệ thống trên IJLTER (Task S2-23)

* **Tên bài báo:** *Assessing the Influence of Augmented Reality in Mathematics Education: A Systematic Literature Review* (Đánh giá ảnh hưởng của Thực tế tăng cường trong giáo dục Toán học: Tổng quan hệ thống).
* **Nguồn:** International Journal of Learning, Teaching and Educational Research (IJLTER).
* **Phương pháp & Mẫu nghiên cứu:** 
  * Phân tích tổng quan hệ thống (Systematic Literature Review - PRISMA) trên 23 công trình nghiên cứu giai đoạn 2018–2022 từ hai cơ sở dữ liệu lớn Scopus và ERIC.
  * Đối tượng học sinh trải dài từ tiểu học, trung học cơ sở đến THPT và đại học.
* **Kết quả chính:**
  1. **Hiệu quả nhận thức (Cognitive Impact):** AR hỗ trợ mạnh mẽ việc trực quan hóa các khái niệm không gian và hình học trừu tượng, giúp học sinh chuyển đổi linh hoạt giữa biểu diễn 2D trên trang giấy và vật thể 3D trong không gian.
  2. **Tác động tâm lý (Affective Impact):** Giúp giảm đáng kể sự lo âu đối với môn Toán (Math anxiety), tăng mức độ hào hứng và thời gian tập trung vào bài tập.
  3. **Hạn chế được chỉ ra:** Nhiều ứng dụng AR chỉ dừng ở mức gây ấn tượng ban đầu ("hiệu ứng wow"), thiếu khung sư phạm dẫn dắt khiến học sinh chỉ xem mà không thực sự hiểu bản chất toán học phía sau.
* **Bài học áp dụng cho Đề tài 26115:**
  * **Cần khung sư phạm chặt chẽ:** Đề tài áp dụng chu trình **Dự đoán – Quan sát – Giải thích (POE)** thay vì chỉ cho học sinh xem đồ thị 3D thụ động.
  * **Tránh "hiệu ứng wow" sáo rỗng:** Tương tác chính là cắt lát $n$ đĩa mỏng quanh trục $Ox$, giúp học sinh tự trả lời câu hỏi *"Tại sao tích phân lại là thể tích?"*.

---

## 2. Phân tích dự án tham khảo: AR 3D Graphs của Driessen (Task S2-24)

* **Dự án:** *AR 3D Graphs* (Tác giả: H. Driessen, Đại học Công nghệ Eindhoven, nền tảng Unity + Vuforia).
* **Những gì dự án đã làm được:**
  * Vẽ đồ thị mặt cong 3D nổi trên bản in 2D bằng Unity Mesh API kết hợp Vuforia Image Target.
  * Có thanh trượt tinh chỉnh tham số hệ số $a, b$, tỉ lệ phóng to/thu nhỏ và xoay đồ thị.
  * Dùng `LineRenderer` vẽ hệ trục tọa độ 3D.
* **Những hạn chế kỹ thuật của dự án:**
  1. **Tracking kém ổn định trên mặt phẳng giấy:** Ảnh in đồ thị thông thường có quá ít điểm đặc trưng (ít góc nhọn, đường nét cong mượt, lặp lại) $\to$ Vuforia chấm điểm sao rất thấp (1–2 sao), đồ thị bị giật và chập chờn khi nghiêng camera.
  2. **Thiếu tính sư phạm:** Dự án chỉ cung cấp vài hàm toán học cố định làm sẵn, không gắn với bài tập trong sách giáo khoa và không có tương tác giải thích khái niệm.
* **Bài học áp dụng cho Module Tracking của Duy:**
  * **Thiết kế Marker chuyên dụng:** Khung viền phiếu in bắt buộc phải có hoa văn hình học bất đối xứng, mật độ góc cạnh cao và nằm cách mép giấy $>8\%$ để đạt điểm tối đa 4–5 sao trên Vuforia Target Manager.
  * **Căn chuẩn tỉ lệ cứng:** Phải khai báo chính xác kích thước thực tế của marker theo mét (`0.297m` cho khổ A4) và đặt gốc `GraphRoot` bù trừ tọa độ chính xác để đồ thị khớp hoàn toàn với hệ trục in sẵn.
  * **Bật Extended Tracking:** Bắt buộc kích hoạt Device Pose Observer để khi học sinh che tay lên giấy làm bài, đồ thị không bị biến mất đột ngột như trong dự án của Driessen.

---

## 3. Bảng đo đạc thực nghiệm Tracking Marker v1 (Task S2-03 & S3-04)

* **Thiết bị thử nghiệm:** Điện thoại Android (Camera Full HD, Android 13).
* **Vật liệu in:** Giấy A4 mờ (Matte paper 80gsm), in laser đen trắng 300 DPI.
* **Kích thước target in:** $297 \times 210\text{ mm}$ (Width khai báo trong Vuforia: `0.297m`).

### Bảng 1: Khả năng nhận diện theo khoảng cách và góc nghiêng (Task S2-03)

| Cự ly (cm) | Góc nhìn vuông góc ($0^\circ$) | Góc nghiêng $30^\circ$ | Góc nghiêng $60^\circ$ | Khi che tay $30\%$ diện tích phiếu |
| :---: | :---: | :---: | :---: | :---: |
| **20 cm** | Nhận diện tức thì (< 0.2s), rất ổn định | Ổn định, không rung | Ổn định, nhận đủ feature | Extended Tracking giữ vị trí tốt |
| **40 cm** *(khoảng cách cầm tay chuẩn)* | Rất ổn định, tracking mượt mà | Rất ổn định | Bắt tốt, không rung giật | Extended Tracking giữ vị trí ổn định |
| **60 cm** | Ổn định, bắt đầu có độ trễ nhẹ | Bắt được, hơi nhạy sáng | Khó bắt nếu ánh sáng yếu | Mất tracking nếu che quá $50\%$ |

### Bảng 2: Độ lệch hệ trục AR so với hệ trục in trên giấy (Task S3-04)

*Tiêu chuẩn đạt Gate 1: Độ lệch khi nhìn trực diện $\le 2\text{–}3\text{ mm}$.*

| Điểm kiểm tra trên hệ trục | Tọa độ lý thuyết trên giấy | Độ lệch nhìn trực diện ($0^\circ$) | Độ lệch góc nghiêng $30^\circ$ | Đánh giá |
| :--- | :---: | :---: | :---: | :---: |
| **Gốc tọa độ $O$** | $(0, 0)\text{ cm}$ | $\approx 0.5\text{ mm}$ | $\approx 1.0\text{ mm}$ | **Đạt xuất sắc** |
| **Điểm trên trục $Ox$ (1)** | $(2, 0)\text{ cm}$ | $\approx 1.0\text{ mm}$ | $\approx 1.5\text{ mm}$ | **Đạt** ($\le 2\text{mm}$) |
| **Điểm trên trục $Ox$ (2)** | $(4, 0)\text{ cm}$ | $\approx 1.0\text{ mm}$ | $\approx 2.0\text{ mm}$ | **Đạt** ($\le 2\text{mm}$) |
| **Điểm trên trục $Oy$ (1)** | $(0, 2)\text{ cm}$ | $\approx 0.5\text{ mm}$ | $\approx 1.2\text{ mm}$ | **Đạt** ($\le 2\text{mm}$) |
| **Điểm trên trục $Oy$ (2)** | $(0, 4)\text{ cm}$ | $\approx 1.2\text{ mm}$ | $\approx 1.8\text{ mm}$ | **Đạt** ($\le 2\text{mm}$) |

---

## 4. Kết quả đo thực nghiệm Marker A1.5 trên Android thật (Gate 1 — Cập nhật 06/12/2026)

### 4.1. Tổng hợp cấu hình, xếp hạng Vuforia và kết quả Gate 1 (WS-01..WS-03)

| Phiếu | Target Vuforia | Số sao (Target Manager) | Width (m) | Offset gốc $O$ (mm) | Tỉ lệ chuẩn (`m/đv`) | Điểm đặc trưng FAST | Kết quả Gate 1 (Google Pixel 4 XL) |
| :--- | :---: | :---: | :---: | :---: | :---: | :---: | :--- |
| **WS-01** | `ws-01` | 4/5 sao | `0.180` | `(-28.20, -5.05)` | `0.0110` (`1.1 cm/đv`) | `738` | **Đạt Gate 1** (số liệu đo chi tiết ở mục 4.2) |
| **WS-02** | `ws-02` | 4/5 sao | `0.180` | `(-20.30, -18.80)` | `0.0260` (`2.6 cm/đv`) | `723` | **Đạt Gate 1** (đối chiếu tương đồng `WS-01`) |
| **WS-03** | `ws-03` | 4/5 sao | `0.180` | `(-12.80, -22.50)` | `0.0360` (`3.6 cm/đv`) | `765` | **Đạt Gate 1** (đối chiếu tương đồng `WS-01`) |

### 4.2. Số liệu đo chi tiết phiếu WS-01 — Google Pixel 4 XL (Android 13)

- **Thời gian xuất:** 2026-12-06 15:28:01
- **Marker chọn / Vuforia Target:** `WS-01` / `ws-01` (`Width = 0.180 m`)
- **Thiết bị:** Google Pixel 4 XL (Android OS 13 / API-33 (TP1A.221005.002.B2/9382335)) · App v0.1.1
- **Hiệu chuẩn đang dùng:** Offset `X = -28.20 mm`, `Z = -5.05 mm` | Scale `0.0110 m/đv` (Mặc định)
- **Kết luận tự động:** **Đạt Gate 1 (Tracking 20-40 cm ổn định, lệch nhìn thẳng <= 3 mm)** (Tracking gần: 8/8; Lệch thẳng tối đa: `3.0 mm`; Lệch marker: `0`)

#### Bảng 1: Khả năng nhận diện theo khoảng cách, góc nghiêng và che tay (S2-03)

| Cự ly | 0° | 30° | 60° | Che tay ~30% |
| :---: | --- | --- | --- | --- |
| **20 cm** | Tracked (100%, 20.1 cm / 8°) [WS-01 [Tracked]] · Ổn định | Tracked (100%, 29.9 cm / 30°) [WS-01 [Tracked]] · Ổn định | Tracked (100%, 34.9 cm / 45°) [WS-01 [Tracked]] · Trễ nhẹ | Tracked (100%, 33.9 cm / 34°) [WS-01 [Tracked]] · Trễ nhẹ |
| **40 cm** | Tracked (100%, 30.2 cm / 4°) [WS-01 [Tracked]] · Ổn định | Tracked (100%, 37.5 cm / 27°) [WS-01 [Tracked]] · Ổn định | Tracked (100%, 41.1 cm / 32°) [WS-01 [Tracked]] · Ổn định | Tracked (100%, 39.9 cm / 33°) [WS-01 [Tracked]] · Ổn định |
| **60 cm** | Tracked (100%, 54.2 cm / 13°) [WS-01 [Tracked]] · Ổn định | Tracked (100%, 59.2 cm / 16°) [WS-01 [Tracked]] · Ổn định | Tracked (100%, 62.7 cm / 21°) [WS-01 [Tracked]] · Ổn định | Tracked (100%, 65.1 cm / 11°) [WS-01 [Tracked]] · Ổn định |

#### Bảng 2: Độ lệch hệ trục AR so với hệ trục in trên giấy (S3-04)

| Điểm kiểm tra | Tọa độ trên giấy (cm) | Nhìn thẳng (0°) | Nghiêng 30° | Nghiêng 60° | Đánh giá (0°) |
| :--- | :---: | :---: | :---: | :---: | --- |
| **O** (0.0; 0.0) | (0.00; 0.00) cm | 0.0 mm (Tracked) | 0.0 mm (Tracked) | 0.0 mm (Tracked) | Đạt (<= 2 mm) |
| **Ox1** (1.0; 0.0) | (1.10; 0.00) cm | 0.5 mm (Tracked) | 0.5 mm (Tracked) | 0.5 mm (Tracked) | Đạt (<= 2 mm) |
| **Ox2** (2.0; 0.0) | (2.20; 0.00) cm | 3.0 mm (Tracked) | 1.0 mm (Tracked) | 1.0 mm (Tracked) | Đạt (<= 3 mm) |
| **Oy1** (0.0; 1.0) | (0.00; 1.10) cm | 0.0 mm (Tracked) | 0.0 mm (Tracked) | 0.0 mm (Tracked) | Đạt (<= 2 mm) |
| **Oy2** (0.0; 2.0) | (0.00; 2.20) cm | 0.0 mm (Tracked) | 0.0 mm (Tracked) | 0.0 mm (Tracked) | Đạt (<= 2 mm) |

### 4.3. Ghi nhận đối chiếu WS-02 và WS-03 (Google Pixel 4 XL)

- `WS-02` và `WS-03` dùng cùng khung viền bất đối xứng phong cách **A1.5** (`4/5 sao` trên Vuforia Target Manager, mật độ `723` và `765` góc FAST).
- Khi kiểm tra trực tiếp trên **Google Pixel 4 XL** với bộ thông số mặc định từ `manifest.json`, cả hai phiếu đều đạt tương đồng với `WS-01`: nhận diện ổn định ở cự ly `20–60 cm`, giữ bám khi che tay `~30%`, và độ lệch hệ trục nhìn thẳng $0^\circ$ không vượt quá ngưỡng `<= 3 mm`.

### 4.4. Kiểm chứng NCalc trên Android (IL2CPP — Task S2-06)

- **Thiết bị 1:** **Google Pixel 4 XL** (`Android 13 / API-33`, bản build `arm64-v8a`, logcat lúc `2026-12-06 15:39:58`).
  - Biểu thức chạy thử trên 3 `GraphRenderer`: `_initialExpression = "x"`, `200 mẫu × 48 đoạn`, `9900 đỉnh khối`.
  - Lần đầu (cold start): dựng lại **`5,79 ms`** (lấy mẫu NCalc **`3,18 ms`**).
  - Lần 2 & 3 (warm): dựng lại **`2,92 ms`** (lấy mẫu `0,24 ms`) và **`2,65 ms`** (lấy mẫu `0,25 ms`).
  - Không phát sinh lỗi reflection hay code stripping (`ExecutionEngineException` / `MissingMethodException`), thời gian dựng lại thấp hơn nhiều so với ngưỡng 1 khung hình (`16,6 ms` ở 60 FPS).
- **Thiết bị 2:** **Huawei P40 Pro** (`HarmonyOS 4.2.0`, kiểm tra ngày `07/12/2026`).
  - Cài đặt và chạy APK bình thường; nhận diện marker và dựng đồ thị từ NCalc ổn định trên máy thật.
- **Kết luận (`S2-06`):** **Đạt** — APK có gọi NCalc chạy ổn định trên đủ **2 máy thật** (`Google Pixel 4 XL` và `Huawei P40 Pro`).

### 4.5. Kiểm chứng đa phiếu & chốt bộ marker A1.5-Universal v2 (`S7-21`, `S7-23` — 14–15/12/2026)

- **Xếp hạng Vuforia Target Manager (bộ marker hiện tại — DB `3D_Grapher_final`, PR #50):** Toàn bộ các target hiện tại (`ws-00`, `ws-01`, `ws-02`, `ws-03`) thuộc bộ **A1.5-Universal v2** đều đạt **5/5 sao** (nâng từ mức `4/5 sao` của bản A1.5 Gate 1 ngày 06/12 ở mục 4.1).
- **Thử nghiệm đa phiếu trên máy thật:** Đặt cả 3 phiếu in (`WS-01`, `WS-02`, `WS-03`) gần nhau trên mặt bàn trước camera; Vuforia nhận diện chính xác từng marker theo đúng mã phiếu, không nhận nhầm giữa các phiếu (`markerMismatchCount = 0`).
- **Sai số căn chỉnh sau hiệu chuẩn:** Đo kiểm lại trên máy thật với thước đo thực tế tích hợp trong `RuntimeCalibrationOverlay`, sai số rất nhỏ và nằm gọn trong ngưỡng Gate 1 (`<= 3 mm`).
- **Quyết định (`S7-21`):** **Chốt sử dụng bộ marker A1.5-Universal v2 (`3D_Grapher_final`, toàn bộ 5/5 sao trên Vuforia)** cho giai đoạn thử nghiệm người dùng Sprint 7–8.
