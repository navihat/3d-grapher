# Đề tài 26115 – Đồ thị hàm số 3D trên giấy: Phân tích & Kế hoạch

Oct 28, 2026 · @Trương Văn Thái · Cập nhật 08/11/2026: kế hoạch 8 tuần, OCR thành tính năng thêm; bỏ thử nghiệm ở trường THPT và build iPhone, đánh giá với 5–10 bạn cùng lớp; tuần 2 thêm phần nghiên cứu (mục tiêu học tập, lý thuyết học tập) · Cập nhật 09/11/2026: hạn nộp 13h30 ngày 23/12/2026 · Cập nhật 16/11/2026: chuyển sang hướng thể tích khối tròn xoay theo họp nhóm 10/11 (chờ giảng viên xác nhận)

> **Hướng bài học từ 10/11 (chưa chốt, chờ giảng viên xác nhận phạm vi):** học sinh lớp 12, SGK Toán 12 KNTT tập 2, Bài 13 – Ứng dụng hình học của tích phân. Marker neo hệ trục in trên phiếu; app vẽ y = f(x) trên [a, b], tô miền giữa đồ thị và Ox, dựng khối tròn xoay quanh Ox nổi lên khỏi trang giấy; học sinh tự lập V = π∫f(x)²dx theo khung POE. Mặt z = f(x, y), miền giữa hai đồ thị, nhiều trục quay và OCR nằm ngoài MVP. Chi tiết: [biên bản 10/11](../decisions/2026-11-10_hop-nhom_the-tich-khoi-tron-xoay.md). Nếu giảng viên không đồng ý, các mục 2, 3, 5.3 và 6 phải sửa lại.

## 1. Đề bài 26115 tóm tắt

Đề 26115 yêu cầu một ứng dụng AR nhận diện phiếu bài tập in và vẽ đồ thị hàm số 2D/3D nổi trên trang giấy, kèm bài tập có hướng dẫn. Thời gian thực hiện 8 tuần (02/11 – 23/12/2026, hạn nộp 13h30 ngày 23/12), nhóm tối đa 3 người.

| Mục | Nguyên văn (EN) | Dịch |
| --- | --- | --- |
| Tên đề | 3D Function Grapher on Paper | Vẽ đồ thị hàm số 3D trên giấy |
| Yêu cầu kỹ thuật tối thiểu | Unity + Vuforia image target; plotting scripts in C# | Unity + Vuforia image target; script vẽ đồ thị bằng C# |
| Hoạt động phát triển | Design worksheet marker; input equations; plot 2D/3D graphs above the page; guided exercises | Thiết kế marker phiếu bài tập; nhập phương trình; vẽ đồ thị 2D/3D nổi trên trang; bài tập có hướng dẫn |
| Sản phẩm kỳ vọng | Grapher for functions and surfaces; worksheet | Công cụ vẽ hàm số và mặt cong; phiếu bài tập |
| Thiết bị | Most Android phones and iPhones | Hầu hết Android và iPhone |

Yêu cầu chung bắt buộc cho mọi đề (nguyên văn):

> "Every project should include: a stated learning objective, a short justification grounded in learning theory, and a small usability or learning evaluation with 5–10 real users (e.g. SUS plus a pre/post quiz)."

- Mục tiêu học tập được phát biểu rõ.
- Lập luận ngắn dựa trên lý thuyết học tập.
- Đánh giá khả dụng hoặc học tập nhỏ với 5–10 người dùng thật (ví dụ SUS + bài kiểm tra trước/sau).

## 2. Điểm chưa rõ trong đề bài

Đề chỉ có 4 dòng mô tả, nên có 9 điểm nhóm cần tự quyết hoặc hỏi giảng viên trước khi làm. Cột "Đề xuất" là lựa chọn mặc định nếu giảng viên không quy định.

| # | Điểm chưa rõ | Câu hỏi cụ thể | Đề xuất đã quyết định | Hỏi GV? |
| --- | --- | --- | --- | --- |
| 1 | Đối tượng và nội dung Toán | Lớp mấy? Hàm một biến (y = f(x)) hay hai biến (z = f(x,y))? Có mặt tham số, mặt phẳng, mặt cầu không? | Lớp 12, Bài 13 – Ứng dụng hình học của tích phân (SGK Toán 12 KNTT tập 2): hàm một biến y = f(x) ≥ 0 trên [a, b], khối tròn xoay quanh Ox; không dùng toàn hàm bậc nhất, có √x, sin x trên [0, π] | Có |
| 2 | "Input equations" nhập bằng cách nào | Gõ trên app, chọn từ danh sách, hay đọc từ giấy (OCR)? | MVP: chọn hoặc sửa hệ số trong danh sách hàm có sẵn; gõ tự do để sau Gate 2; OCR là tính năng nâng cao | Không |
| 3 | Một marker hay nhiều marker | Cả phiếu một target, hay mỗi bài tập một target? | MVP: một marker neo hệ trục; mỗi bài tập một target nếu kịp | Không |
| 4 | Đồ thị "above the page" đặt thế nào | Gốc tọa độ ở đâu? Đơn vị trục bằng bao nhiêu cm trên giấy? | In hệ trục lên phiếu, 1 đơn vị có thể tùy chỉnh (mặc định 1 đơn vị = 1 cm), đồ thị AR trùng hình in, có gốc tọa độ, hệ trục tọa độ | Không |
| 5 | "Guided exercises" gồm những gì | Bao nhiêu bài? Có chấm điểm tự động không? Có gợi ý từng bước không? | 3–4 bài, từ nhận diện miền đến phát hiện lỗi; mỗi bài: xem đồ thị và miền → dự đoán khối → xem khối → lập tích phân, nộp đáp số; chấm tự động, chỉ ra bước sai \<Tự xây kịch bản sư phạm và kịch bản AR → sau đó sẽ hỏi thầy> | Có |
| 6 | Mức "2D/3D" | Phải có cả hai, hay 3D là chính? | Cả hai: đường cong 2D và miền phẳng trùng hệ trục in + khối tròn xoay 3D nổi trên trang | Không |
| 7 | Công nghệ bắt buộc hay gợi ý | "Minimum technical requirements" có bắt buộc Unity + Vuforia không? Được làm bản web (MindAR.js + Three.js) không? | Làm Unity + Vuforia; bản web chỉ là phương án dự phòng | Không |
| 8 | Thiết kế đánh giá | Pre/post quiz có cần nhóm đối chứng (học bằng giấy/GeoGebra) không? 5–10 người có phải là học sinh không? | Một nhóm, phỏng vấn và nghe feedback (không pre/post, SUS), 10 người dùng là bạn cùng lớp; không thử nghiệm ở trường THPT (ngoài phạm vi môn học) | Không |
| 9 | Sản phẩm nộp | Nộp APK, video demo, báo cáo, mã nguồn? Định dạng báo cáo? Tiêu chí chấm? | APK + video + báo cáo + repo GitHub | Không |

## 3. Vấn đề khúc mắc và hướng giải quyết

Rủi ro lớn nhất là marker nhận diện kém: một dự án Unity + Vuforia gần giống đề này đã ghi nhận ảnh đồ thị có ít điểm đặc trưng, đạt điểm thấp và tracking chập chờn ([AR 3D Graphs](https://hdriessen.itch.io/ar-3d-graphs/devlog/418697/assignment-23-report)). Cần xử lý vấn đề này ngay trong tuần 2, trước Gate 1 (15/11).

### 3.1 Kỹ thuật

| Vấn đề | Vì sao khó | Hướng giải quyết |
| --- | --- | --- |
| Marker ít đặc trưng | Lưới ô và đường cong lặp lại, mảnh; Vuforia không lấy đặc trưng ở \~8% viền ngoài ảnh | Khung viền nhiều chi tiết sắc nét, không lặp, phân bố đều; mục tiêu 4–5 sao; PNG/JPEG RGB dưới 2.25 MB; in giấy mờ ([Vuforia best practices](https://developer.vuforia.com/library/objects/best-practices-designing-and-developing-image-based-targets)) |
| Tay che marker khi thao tác | Mất tracking, đồ thị biến mất | Bật Device Pose Observer / Extended Tracking để giữ đồ thị khi marker bị che ([Vuforia Image Targets](https://developer.vuforia.com/library/objects/image-targets)) |
| Khớp hệ trục AR với hệ trục in | Sai tỉ lệ thì đồ thị AR không trùng hình in | Nhập đúng chiều rộng thật của target (mét); đặt gốc O tại vị trí cố định trên phiếu; quy ước 1 đơn vị = 1–2 cm |
| Đọc biểu thức người dùng gõ | Viết tắt kiểu giáo khoa: 2x, sin x, x²; lỗi thứ tự ưu tiên (một số parser tính -2^2 = 4) | Bước tiền xử lý chuẩn hóa (thêm dấu nhân ngầm, ngoặc cho hàm); bộ test đơn vị cho 30–50 biểu thức; báo lỗi cú pháp bằng tiếng Việt |
| Giá trị vô hạn, không xác định | 1/x, tan x, √(x) âm, ln x ≤ 0 sinh NaN/∞, lưới bị kéo dài | MVP chỉ nhận f(x) ≥ 0 xác định trên [a, b]; bỏ tam giác có đỉnh NaN; cắt đường cong tại điểm gián đoạn |
| Hiệu năng sinh lưới | Kéo thanh trượt (số đĩa n, hệ số) phải tính lại toàn bộ lưới | Giới hạn số lát theo x và số múi quanh trục, đo trên máy thật; biên dịch biểu thức thành delegate một lần; chỉ cập nhật vị trí đỉnh, không tạo mesh mới |
| Hiển thị khối dễ đọc | Khối đặc che mất đồ thị và miền phẳng bên dưới; mặt trong bị ẩn; khó phân biệt từng đĩa | Khối bán trong suốt; viền từng đĩa; shader hai mặt |
| Gõ công thức trên điện thoại | Bàn phím mặc định thiếu ^, √, π | MVP: chọn hàm từ danh sách và sửa hệ số; bàn phím toán riêng (giống máy tính Casio) để nhập đáp số; nhập hàm tự do để sau Gate 2 |
| Build iPhone | Unity cần Mac + Xcode để build iOS | Chỉ build Android; iPhone ngoài phạm vi |

### 3.2 Sư phạm và đánh giá

| Vấn đề | Hướng giải quyết |
| --- | --- |
| AR chỉ gây "wow", không có ích học tập | Mỗi bài theo chu trình Dự đoán – Quan sát – Giải thích (POE): học sinh đoán khối tạo thành trước, xem khối, rồi tự lập tích phân; tương tác chính là chồng n đĩa mỏng, kéo thanh trượt tăng n đến khi khớp khối, để trả lời "vì sao tích phân là thể tích" |
| Đồ thị 3D ngoài chương trình THPT | Lõi bám Bài 13 Toán 12 (thể tích khối tròn xoay quanh Ox); z = f(x,y) ngoài MVP |
| Câu hỏi "khác GeoGebra 3D ở đâu" | Chuẩn bị câu trả lời trước buổi báo cáo: gắn với phiếu giấy, bài tập POE có chấm và chỉ ra bước sai |
| Thiếu nhóm đối chứng | Chỉ một nhóm, đánh giá bằng phỏng vấn; ghi rõ hạn chế trong báo cáo |
| Người tham gia đánh giá không phải học sinh THPT | Đánh giá với bạn cùng lớp; ghi rõ hạn chế này trong báo cáo; không thu thập thông tin cá nhân |
| Công cụ đo | Bộ câu hỏi phỏng vấn sau khi dùng app (trải nghiệm, chỗ khó hiểu, hotspot, luồng POE, theo MT1–MT5) để tìm thiếu sót; không dùng pre/post test, SUS hay xử lý số liệu |

## 4. Tech stack và thư viện

Lõi dùng Unity + Vuforia theo đúng đề, parser NCalc (MIT) và Mesh API của Unity. Phần AI nâng cao là OCR công thức bằng pix2tex chạy trên server FastAPI; đây là tính năng thêm, chỉ làm sau khi lõi xong (mỗi bài đã có marker gắn sẵn hàm nên luồng chính không cần OCR; OCR chỉ phục vụ ô "tự khám phá" nơi học sinh viết tay phương trình của mình).

| Tầng | Chọn chính | Phương án khác | Ghi chú |
| --- | --- | --- | --- |
| Engine | Unity bản LTS mới nhất được Vuforia hỗ trợ | — | Kiểm tra bảng tương thích Unity–Vuforia trước khi cài |
| AR tracking | [Vuforia Engine](https://developer.vuforia.com/library/objects/image-targets), image target, giấy phép Basic miễn phí | Instant image target (tạo target ngay trong Unity Editor) | Có Device Pose Observer cho Extended Tracking |
| Đọc biểu thức | [NCalc](https://github.com/ncalc/ncalc): MIT, .NET Standard 2.0, biên dịch thành lambda | [mXparser](https://mathparser.org/mxparser-license/): nhiều hàm toán, miễn phí cho giáo dục, thương mại phải trả phí; hoặc tự viết (shunting-yard) | Tránh [codewriter Expression Parser](https://github.com/codewriter-packages/Expression-Parser/blob/main/README.md): không có sin/cos và tính -2^2 = 4 |
| Sinh khối tròn xoay và đĩa mỏng | Unity Mesh API, quay đường y = f(x) quanh Ox thành lưới đỉnh + tam giác | Point graph theo [Catlike Coding](https://catlikecoding.com/unity/tutorials/basics/mathematical-surfaces/) | Tutorial có sẵn mặt, mặt cầu, morphing theo tham số |
| Đường cong 2D, hệ trục | LineRenderer | Mesh dạng ống | Nhãn trục dùng TextMeshPro |
| Giao diện | uGUI + bàn phím toán tự làm, thanh trượt tham số | UI Toolkit | — |
| Bài tập, chấm điểm | ScriptableObject hoặc JSON mô tả bài | — | Mỗi bài: target ID, hàm mặc định, cận a và b, câu hỏi, đáp án |
| Ghi log học tập | File JSON cục bộ | Firebase | Dùng cho phân tích thời gian, số lần thử |
| AI nâng cao: OCR công thức (tính năng thêm) | [pix2tex (LaTeX-OCR)](https://github.com/lukas-blecher/LaTeX-OCR): ViT + Transformer, MIT, có API và Docker | Pix2Text, Mathpix (trả phí) | Chỉ làm sau Gate 2 nếu lõi ổn; chạy trên FastAPI/Docker; viết tay mới hỗ trợ một phần; cần bước chuyển LaTeX sang biểu thức |
| Bản web dự phòng | [MindAR.js](https://github.com/webarkit/mind-ar-js) (MIT) + Three.js + math.js | AR.js | Chạy cả iOS và Android qua trình duyệt, cần HTTPS |
| Thiết kế phiếu | Figma hoặc Canva, xuất PNG | Inkscape | Kiểm tra số sao trên Vuforia Target Manager sau mỗi bản |
| Quản lý mã | GitHub + Git LFS + .gitignore Unity | Unity Version Control | Phân công scene riêng để tránh xung đột |
| Khảo sát | Phỏng vấn trực tiếp | — | Ghi chú phỏng vấn, gom thành danh sách cải tiến |

## 5. Dự án và nghiên cứu đã có

Đã có ít nhất một dự án Unity + Vuforia làm gần đúng ý tưởng này, nhưng chỉ dùng vài hàm có sẵn. Khoảng trống 26115 có thể lấp là: bài tập có hướng dẫn theo chương trình Việt Nam (thể tích khối tròn xoay, Toán 12) gắn với phiếu giấy; nhập hàm tùy ý và đọc công thức từ giấy là phần mở rộng.

### 5.1 Dự án tham khảo

| Dự án | Công nghệ | Làm được gì | Bài học cho 26115 |
| --- | --- | --- | --- |
| [AR 3D Graphs (Driessen)](https://hdriessen.itch.io/ar-3d-graphs/devlog/418697/assignment-23-report) | Unity + Vuforia, LineRenderer cho trục, mesh cho mặt | Đồ thị 3D nổi trên bản in 2D; thanh trượt tham số a, b, tỉ lệ, xoay | Ảnh giống đồ thị tracking kém; đặt marker nằm phẳng; mỗi đồ thị một layer ánh sáng; chỉ có vài hàm có sẵn |
| [Math World (UBC Emerging Media Lab)](https://wiki.ubc.ca/Documentation:Math_World) | Unity + AR Foundation, thư viện ExpressionSolver | Nhập hàm z = f(x,y) tùy ý và xem trong AR | Có parser lúc chạy; nhóm nhấn mạnh chất lượng tracking là quyết định; chưa có số liệu đánh giá học tập |
| [Catlike Coding – Mathematical Surfaces](https://catlikecoding.com/unity/tutorials/basics/mathematical-surfaces/) | Unity C# | Thư viện hàm, mặt cong, mặt cầu, xuyến, morphing | Mẫu code cho phần vẽ mặt và chuyển đổi giữa các hàm |
| GeoGebra 3D Calculator (chế độ AR) | ARKit/ARCore, đặt trên mặt phẳng | Vẽ mọi hàm 3D trong AR | Sản phẩm chuẩn để so sánh; không gắn với phiếu giấy và bài tập |

### 5.2 Bài nghiên cứu

| Bài | Mẫu và phương pháp | Kết quả chính | Dùng cho 26115 |
| --- | --- | --- | --- |
| [Cheong et al., 2024, IEEE Access](https://doaj.org/article/be3fcd3ed7a14ebba5a0c49fce7c87e1) – GeoGebra 3D với AR trong Giải tích nhiều biến | 67 sinh viên: 39 nhóm AR, 28 nhóm PowerPoint | AR khả dụng hơn có ý nghĩa thống kê; không khác biệt về thái độ và mức tham gia | Trích dẫn cho phần lý do và thiết kế đánh giá khả dụng |
| [Ahmad & Junaini, 2020, iJET](https://online-journals.org/index.php/i-jet/article/view/14961) – AR học Toán, tổng quan hệ thống | 19 bài báo Scopus 2015–2019, PRISMA | Chia 8 chủ đề: loại app, công cụ, lợi ích, cách kiểm thử, chủ đề Toán | Khung tham khảo khi viết tổng quan |
| [IJLTER – Ảnh hưởng của AR trong giáo dục Toán, tổng quan hệ thống](https://ijlter.org/index.php/ijlter/article/view/7227) | 23 bài 2018–2022 từ Scopus và ERIC, PRISMA | AR dùng từ tiểu học đến đại học; hỗ trợ giảm lo âu Toán; cần nghiên cứu tác động dài hạn | Đặt 26115 trong bối cảnh nghiên cứu hiện có |

### 5.3 Lý thuyết học tập nền

- **Đa biểu diễn (Ainsworth):** công thức tích phân, đồ thị 2D và miền in trên phiếu, khối tròn xoay 3D trong AR bổ sung cho nhau; học sinh học cách chuyển đổi giữa các biểu diễn.
- **Học đa phương tiện và mã hóa kép (Mayer, Paivio):** chữ và hình đặt sát nhau (nguyên tắc liền kề không gian) — đồ thị nổi ngay trên đề bài.
- **Dự đoán – Quan sát – Giải thích (POE):** cấu trúc cho mỗi bài tập có hướng dẫn.

Đây mới là danh sách ban đầu. Tuần 2 nhóm đọc lại 3 bài ở mục 5.2 và 4 dự án ở mục 5.1, rồi viết mục tiêu học tập và lập luận lý thuyết học tập đầy đủ trong `Docs/planning/learning-design.md`.

## 6. Kế hoạch 8 tuần

Dự án chạy 8 tuần, từ 02/11 đến 23/12/2026, nộp toàn bộ sản phẩm trước 13h30 thứ Tư 23/12 (tuần 8). Tính năng lõi phải chốt trước 06/12 (hết tuần 5), để còn 3 tuần cho nội dung, thử nghiệm và báo cáo. So với bản 2.5 tháng: rút ngắn khoảng 2 tuần, phần nội dung + thử nghiệm + báo cáo từ 4 tuần còn 3 tuần, OCR chuyển thành tính năng thêm.

### 6.1 Lịch theo tuần

| Tuần | Ngày | Giai đoạn | Đầu ra chính | Gate |
| --- | --- | --- | --- | --- |
| 1 | 02–08/11 | Đăng ký, khởi tạo | Đăng ký đề; gửi câu hỏi ở mục 2; tạo project Unity + repo; cấu trúc thư mục và quy ước nhóm | |
| 2 | 09–15/11 | Prototype + nghiên cứu | Đọc lại 3 bài nghiên cứu và 4 dự án; viết mục tiêu học tập và lập luận lý thuyết học tập; chọn bộ hàm theo SGK Toán 12 Bài 13; app thử 1 target + đồ thị y = f(x) và khối tròn xoay chạy trên máy thật; phiếu bài tập bản 1 đạt 4–5 sao | Gate 1 trượt, dời sang 22/11 |
| 3 | 16–22/11 | Xây lõi (1) | Làm bù việc tuần 2 còn dở; parser + bộ test; vẽ đường cong y = f(x), tô miền, dựng khối tròn xoay quanh Ox; khớp hệ trục AR với hệ trục in; cấu trúc dữ liệu bài tập | **Gate 1 (22/11):** marker tracking ổn định |
| 4 | 23–29/11 | Xây lõi (2) | Chồng n đĩa mỏng với thanh trượt n; chọn và sửa hệ số hàm; bàn phím toán nhập đáp số; nhiều target nếu kịp; luồng POE và chấm điểm chỉ ra bước sai; ghi log | |
| 5 | 30/11–06/12 | Ghép và hoàn thiện lõi | Ghép 3 phần vào Main scene; Extended Tracking; bản nháp nội dung bài tập và bộ câu hỏi pre/post | **Gate 2 (06/12):** chốt tính năng lõi |
| 6 | 07–13/12 | Nội dung và thử nội bộ | Đủ 3–4 bài theo POE; in phiếu chính thức; chạy thử với 2 người để sửa lỗi; nhập hàm tự do và OCR (pix2tex + FastAPI) chỉ khi lõi đã ổn | **Gate 3 (13/12):** app sẵn sàng thử nghiệm |
| 7 | 14–20/12 | Thử nghiệm | Học với app 30–45 phút → phỏng vấn, nghe feedback với 10 bạn cùng lớp | |
| 8 | 21–23/12 | Báo cáo và nộp | Gom phản hồi thành danh sách cải tiến; viết báo cáo; quay video demo; chuẩn bị slide; nộp trước 13h30 23/12 | |

Hành động tại mỗi gate:

- **Gate 1:** nếu đến 22/11 marker vẫn tracking kém, đổi thiết kế phiếu hoặc chuyển sang bản web dự phòng.
- **Gate 2:** tính năng nào chưa xong thì cắt, không lùi lịch; từ đây chỉ sửa lỗi và thêm nội dung.
- **Gate 3:** nếu app chưa ổn định, giảm số bài dùng trong buổi thử nghiệm thay vì lùi buổi thử nghiệm.

### 6.2 Cần chuẩn bị ngay

- [ ] Cài thử app mẫu Vuforia trên cả 2 máy Android
- [ ] Tạo tài khoản Vuforia Developer, lấy license key Basic
- [ ] Cài Unity LTS tương thích Vuforia trên cả 3 máy tính; tạo repo GitHub + Git LFS
- [ ] Chuẩn bị máy in và giấy A4 mờ
- [ ] Soạn bộ câu hỏi phỏng vấn (thay cho SUS và pre/post test)

### 6.3 Phân công 3 người

| Thành viên | Phần AR phụ trách (đầu cuối) | Việc phụ (nội dung + đánh giá) | Đầu ra demo được |
| --- | --- | --- | --- |
| Duy – Tracking và marker | Cài Vuforia; thiết kế và test phiếu/marker đạt 4–5 sao; nhiều target, mỗi bài một target; khớp hệ trục AR với hệ trục in; Extended Tracking; build APK | Tuyển 5–10 bạn cùng lớp tham gia đánh giá | Quét phiếu bất kỳ, hệ trục AR hiện đúng vị trí, không mất khi che tay |
| Thái – Vẽ đồ thị trong AR + AI | Parser; sinh đường cong y = f(x), tô miền và dựng khối tròn xoay quanh Ox trên marker; chồng n đĩa mỏng; xử lý gián đoạn; thanh trượt cập nhật thời gian thực; OCR công thức (tính năng thêm, sau lõi) | Lập luận lý thuyết học tập; ghi log sự kiện, gom phản hồi phỏng vấn | Chọn hàm → đồ thị và khối tròn xoay nổi trên giấy; kéo n thấy chồng đĩa khớp dần với khối |
| Hùng – Bài tập AR và tương tác | Luồng bài tập POE trong AR (dự đoán → quan sát → trả lời); chạm chọn điểm trên đồ thị (raycast); gợi ý theo bậc; chấm điểm bằng luật, chỉ ra bước sai (quên bình phương, quên π, sai cận); bàn phím toán và UI | Mục tiêu học tập; soạn nội dung bài tập và bộ câu hỏi phỏng vấn; chủ trì buổi thử nghiệm | Làm trọn một bài tập trong AR, có điểm và phản hồi |

Cả 3 người đều làm một phần AR chạy trên điện thoại, khoảng 80–85% thời gian. Việc nội dung và đánh giá chia đều, mỗi người khoảng 15–20%; cả nhóm cùng có mặt buổi thử nghiệm. Mỗi người viết chương báo cáo về phần mình làm và review code của người khác hàng tuần. Ba phần ghép qua giao diện chung: Duy cung cấp gốc tọa độ theo target, Thái cung cấp hàm vẽ đồ thị, Hùng gọi cả hai trong bài tập.

### 6.4 Sản phẩm bàn giao

- File APK và mã nguồn trên GitHub
- Bộ phiếu bài tập in (PDF) kèm cơ sở dữ liệu target
- Báo cáo: mục tiêu học tập, lý thuyết, thiết kế, phản hồi người dùng và hướng cải tiến
- Video demo 2–3 phút và slide trình bày

## Nguồn

- [Vuforia – Image Targets](https://developer.vuforia.com/library/objects/image-targets)
- [Vuforia – Best Practices for Designing and Developing Image-Based Targets](https://developer.vuforia.com/library/objects/best-practices-designing-and-developing-image-based-targets)
- [AR 3D Graphs – Assignment 2/3 Report (itch.io)](https://hdriessen.itch.io/ar-3d-graphs/devlog/418697/assignment-23-report)
- [Math World – UBC Wiki](https://wiki.ubc.ca/Documentation:Math_World)
- [Catlike Coding – Mathematical Surfaces](https://catlikecoding.com/unity/tutorials/basics/mathematical-surfaces/)
- [NCalc (GitHub)](https://github.com/ncalc/ncalc)
- [mXparser – License](https://mathparser.org/mxparser-license/)
- [codewriter Expression Parser – README](https://github.com/codewriter-packages/Expression-Parser/blob/main/README.md)
- [pix2tex / LaTeX-OCR (GitHub)](https://github.com/lukas-blecher/LaTeX-OCR)
- [MindAR.js (GitHub)](https://github.com/webarkit/mind-ar-js)
- [Cheong et al. (2024), Implementing GeoGebra 3D Calculator With Augmented Reality in Multivariable Calculus Education, IEEE Access](https://doaj.org/article/be3fcd3ed7a14ebba5a0c49fce7c87e1)
- [Ahmad & Junaini (2020), Augmented Reality for Learning Mathematics: A Systematic Literature Review, iJET](https://online-journals.org/index.php/i-jet/article/view/14961)
- [Assessing the Influence of Augmented Reality in Mathematics Education: A Systematic Literature Review, IJLTER](https://ijlter.org/index.php/ijlter/article/view/7227)
