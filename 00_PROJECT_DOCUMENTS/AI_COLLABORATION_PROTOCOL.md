# GIAO THỨC ĐIỀU HÀNH AI – MÔ HÌNH BOSS & WORKERS (`AI_COLLABORATION_PROTOCOL`)

- **Mã tài liệu:** `WMS-GOV-PROTO-001`
- **Tầng ngữ cảnh:** `L1 – Frozen Governance & Operating Protocol`
- **Phiên bản:** `v0.2`
- **Ngày lập / Cập nhật:** `2026-11-25`
- **Chủ sở hữu:** `Antigravity Boss (Tổng chỉ huy thực thi)` & `Người dùng (Phê duyệt)`
- **Căn cứ:** `WMS_MASTER_ROADMAP.xlsx`, `P0_INITIAL_ASSESSMENT.md`, `DECISION_LOG.md` (`v0.2`), `PROJECT_STATE.md` (`v0.2`), `P0_SURVEY_QUESTIONNAIRE.md` (`v0.2`)
- **Kiến trúc nền tảng bảo toàn:** **1 Central Server (HTMV2) + 1 Local Server (HTMV1) + 1 Local Server (HTMV2)**
- **Trạng thái phê duyệt:** `APPROVED WITH CONDITIONS` *(Giữ nguyên phiên bản `v0.2`; áp dụng bắt buộc 2 điều kiện vận hành đối với Tester Mode A / Mode B tại Mục 3.3 & Mục 10)*

---

## 1. KIỂM TRA NĂNG LỰC THỰC TẾ & GIỚI HẠN CỦA NỀN TẢNG ANTIGRAVITY

Phần này ghi nhận **trung thực năng lực kỹ thuật thực có** của nền tảng Antigravity hiện tại, tuyệt đối không giả định tính năng nền, cơ chế bảo mật hay tự động bàn giao ngoài thực tế.

### 1.1. Các năng lực Antigravity THỰC SỰ hỗ trợ

| Câu hỏi kiểm tra | Kết quả thực tế | Cơ chế kỹ thuật có sẵn trên nền tảng |
|---|---|---|
| **1. Có hỗ trợ Boss gọi và điều phối các Subagent/Worker độc lập không?** | **CÓ** | Antigravity hỗ trợ định nghĩa vai trò chuyên biệt (`define_subagent`) với `SystemPrompt` và cờ quyền công cụ toàn cục (`EnableWriteTools: true/false`, luôn có quyền đọc codebase/tài liệu) và khởi chạy từng Worker độc lập (`invoke_subagent`) có `conversationId` và ngữ cảnh làm việc tách biệt. Tham số `Workspace` khai báo 3 chế độ `inherit`, `share`, `branch` *(chi tiết cơ chế thực tế và các đặc tính còn `PENDING – cần kiểm chứng` xem Mục 3.2)*. |
| **2. Có thể giao nhiệm vụ, nhận kết quả và tiếp tục điều phối trong cùng một phiên không?** | **CÓ** | Trong một phiên làm việc đang mở, Boss có thể gọi 1 hoặc nhiều Worker song song/tuần tự. Khi Worker hoàn thành hoặc cần hướng dẫn, hệ thống **tự động đánh thức (reactive wakeup)** Boss và chuyển đầy đủ báo cáo của Worker vào ngữ cảnh của Boss. Boss kiểm tra kết quả, có thể nhắn tiếp cho đúng Worker đó qua `send_message` (giữ nguyên phiên Worker để sửa lỗi), gọi Worker 3 (Tester) kiểm thử độc lập, rồi tổng hợp báo cáo cuối cho người dùng — tất cả diễn ra **trong cùng một phiên làm việc**. |

### 1.2. Các giới hạn thực tế buộc phải thực hiện thủ công hoặc qua Người dùng

| STT | Giới hạn thực tế của nền tảng | Tác động đến quy trình | Cách xử lý bắt buộc (thủ công / qua Người dùng) |
|---|---|---|---|
| **LIM-01** | **Không có Agent chạy nền tự trị 24/7 ngoài phiên tương tác** | Boss và Worker không thể tự thức dậy khi người dùng đóng phiên, không tự theo dõi thư mục `03_EXCEL_DATA/` hay tự khởi chạy giai đoạn mới. | Mọi đợt thực thi đều do **Người dùng kích hoạt phiên làm việc** và ra lệnh cụ thể; kết thúc mỗi mốc, Boss lập **Session Checkpoint** (Mục 9) và dừng lại chờ người dùng duyệt. |
| **LIM-02** | **Định nghĩa Subagent chỉ tồn tại trong phạm vi cuộc hội thoại hiện tại** | Khi mở một cuộc hội thoại hoàn toàn mới, các định nghĩa `worker-backend`, `worker-frontend`, `worker-tester` không tự mang sang trừ khi được định nghĩa lại hoặc đóng gói thành customization/skill được duyệt. | Khi mở phiên mới, Boss đọc **Session Checkpoint** mới nhất (Mục 9) cùng `AI_COLLABORATION_PROTOCOL.md` (`L1`), đối chiếu Workspace và `git status`, rồi khởi tạo lại đúng 3 định nghĩa Worker khi cần. |
| **LIM-03** | **Worker mới khởi chạy có ngữ cảnh trắng (fresh context)** | Worker không tự biết lịch sử hội thoại của Boss hay các quyết định cũ nếu Boss không truyền vào prompt hoặc chỉ định file cần đọc. | Boss bắt buộc đính kèm **Task Contract** + danh sách đường dẫn tài liệu `L0`/`L1` liên quan khi gọi Worker. |
| **LIM-04** | **Không có kênh kết nối trực tiếp tới ChatGPT hay đầu mối con người (`IT`, `Mas-aio`, `HTMV1`, `HTMV2`, `Admin`)** | Boss không thể tự gửi câu hỏi sang ChatGPT, không thể gửi email/chat cho nhà máy hoặc IT, và không thể tự truy cập máy chủ ngoài máy cục bộ. | **Người dùng là cầu nối duy nhất** giữa Antigravity với ChatGPT (Master Planner) và 5 nhóm đầu mối thực tế. Boss soạn gói trình chuẩn hóa để người dùng chuyển tiếp. |
| **LIM-05** | **Cơ chế hoạt động thực tế của `Workspace: share` và `branch` trên Windows với repo chưa có commit nền chưa được kiểm chứng** | Repo `WMS_PROJECT` hiện mới `git init` và chưa có commit nào (`No commits yet`, `DEC-17 = PENDING`); hành vi tạo worktree/clone, đồng bộ và thu hồi thay đổi từ `share`/`branch` về Workspace chính của Boss hiện ở trạng thái **`PENDING – cần kiểm chứng`**. | Mặc định dùng `Workspace: inherit` kết hợp **File Ownership Lock** và điều phối tuần tự/song song chặt chẽ (Mục 3.2 & 3.4). Chỉ thử nghiệm `share`/`branch` sau khi có Git baseline commit được duyệt và đã kiểm chứng thực tế. |
| **LIM-06** | **Không tự phê duyệt `ACCEPTED`, không tự Commit Git, không tự Deploy/Cài đặt** | Dù Tester đã xác nhận `PASS`, hệ thống không được tự chuyển giai đoạn hay đóng gói cài đặt. | **Người dùng trực tiếp kiểm thử, nghiệm thu (`ACCEPTED`) và ra lệnh rõ ràng** cho các thao tác nhạy cảm (Git commit, chuyển giai đoạn, đóng gói P6). |
| **LIM-07** | **Giới hạn dung lượng Context/Token theo từng phiên** | Gọi nhiều vòng Worker với báo cáo dài hoặc dữ liệu Excel thô sẽ gây phình Context, giảm độ chính xác. | Áp dụng nghiêm **Context 4 tầng `L0–L3`** và **`Parse Once – Profile Forever`**; Worker trả báo cáo gọn kèm đường dẫn file/bằng chứng thay vì dán nguyên dữ liệu lớn. |
| **LIM-08** | **`EnableWriteTools` chỉ là cờ nhị phân toàn cục (`true`/`false`), không phân quyền ghi theo thư mục** | Antigravity **không** có cơ chế sandbox cấp nền tảng để cho phép Tester chỉ được ghi trong `05_QC_REPORTS/` và tự động chặn ghi vào `01_SOURCE_CODE/` hay `02_DATABASE/`. | **Mode A (`EnableWriteTools=false`) là chế độ mặc định**; **Mode B chỉ được dùng khi có phê duyệt rõ ràng** (không phải sandbox bảo vệ mã nguồn). Sau mỗi lần chạy Mode B, Boss phải đối chiếu trạng thái Workspace trước/sau gồm cả `modified`, `deleted`, `untracked`, `new files`, **file bị `.gitignore` bỏ qua và file chưa được Git theo dõi** (không coi `git status` sạch là bằng chứng đủ); nếu không xác định chính xác thay đổi thì dừng báo Owner, **không tự ý restore hoặc xóa** (chi tiết tại Mục 3.3). |

---

## 2. MÔ HÌNH TỔ CHỨC ĐIỀU HÀNH (5 VAI TRÒ & RANH GIỚI QUYỀN HẠN)

```
                         ┌─────────────────────────────────────┐
                         │         NGƯỜI DÙNG (OWNER)          │
                         │ Duyệt quyết định • Nghiệm thu       │
                         │ Cầu nối ChatGPT & Đầu mối thực tế   │
                         └──────────┬──────────────┬───────────┘
                                    │              │
                     (Khi cần lập   │              │ (Ra lệnh thực thi /
                      Master Plan / │              │  Nghiệm thu mốc)
                      Tư vấn / QC)  ▼              ▼
                  ┌──────────────────────┐   ┌────────────────────────────┐
                  │       ChatGPT        │   │     ANTIGRAVITY BOSS       │
                  │    Master Planner    │   │    Tổng chỉ huy thực thi   │
                  │ • Lập Master Plan    │   │ • Đọc Plan & Decision Log  │
                  │ • Tư vấn kiến trúc   │   │ • Chia việc & khóa phạm vi │
                  │ • Thẩm định độc lập  │   │ • Điều phối & kiểm soát    │
                  └──────────────────────┘   │ • Tổng hợp trình Người dùng│
                                             └─────┬────────┬────────┬────┘
                                                   │        │        │
                      ┌────────────────────────────┘        │        └────────────────────────────┐
                      ▼                                     ▼                                     ▼
        ┌──────────────────────────┐         ┌──────────────────────────┐         ┌──────────────────────────┐
        │   WORKER 1 – BACK-END    │         │   WORKER 2 – FRONT-END   │         │  WORKER 3 – TESTER / QC  │
        │ • DB, API, Nghiệp vụ     │         │ • Giao diện (UI), UX     │         │ • Kiểm thử độc lập       │
        │ • Bảo mật, Phân quyền    │         │ • Kết nối API            │         │ • Kiểm tra W1 & W2       │
        │ • Đồng bộ 3 máy chủ      │         │ • Trạng thái Offline/Sync│         │ • Báo lỗi có mã định danh│
        │   (Central + 2 Local)    │         │ • Chất lượng Frontend    │         │ • CẤM tự sửa code W1/W2  │
        └──────────────────────────┘         └──────────────────────────┘         └──────────────────────────┘
```

### 2.1. Chi tiết trách nhiệm & giới hạn quyền của từng vai trò

1. **ChatGPT – Master Planner**
   - Lập Master Plan tổng thể một lần.
   - Phân tích, tư vấn kiến trúc hoặc thẩm định độc lập các vấn đề trọng yếu **khi người dùng yêu cầu**.
   - **Không** tham gia chia từng tác vụ nhỏ hằng ngày trong phạm vi Master Plan đã duyệt.

2. **Antigravity Boss – Tổng chỉ huy thực thi**
   - Đọc và nắm chắc Master Plan, `PROJECT_STATE.md`, `DECISION_LOG.md` và các quyết định đã duyệt.
   - Phân rã công việc theo giai đoạn, lập Task Contract rõ đầu vào, đầu ra, phạm vi file và tiêu chí nghiệm thu.
   - Chủ động khởi tạo và điều phối Worker 1, 2, 3 theo năng lực thực tế trong phiên làm việc.
   - Kiểm soát trạng thái, tiếp nhận báo cáo của Worker, xác minh chất lượng trước và sau bước Tester, điều phối sửa lỗi nếu `FAILED`.
   - Tổng hợp báo cáo gọn, có bằng chứng thực tế để trình người dùng nghiệm thu.
   - **Không** tự phê duyệt thay người dùng, **không** tự mở rộng phạm vi hoặc đổi kiến trúc đã duyệt.

3. **Worker 1 – Back-End (`worker-backend`)**
   - Phạm vi chuyên môn: Database, Backend API, quy tắc nghiệp vụ, bảo mật/phân quyền, cơ chế đồng bộ & xử lý xung đột trên kiến trúc 3 máy chủ (**Central HTMV2 + Local HTMV1 + Local HTMV2**), xử lý Excel theo chuẩn `Parse Once – Profile Forever`.
   - Chịu trách nhiệm chất lượng kỹ thuật phần Backend và lập hợp đồng API (API Contract) rõ ràng trước khi Worker 2 tích hợp.
   - **Chỉ được sửa các file/module thuộc phạm vi Task Contract được Boss giao.**

4. **Worker 2 – Front-End (`worker-frontend`)**
   - Phạm vi chuyên môn: Giao diện người dùng (UI), trải nghiệm thao tác (UX), kết nối API theo hợp đồng đã chốt, hiển thị cảnh báo QC/Preview/duyệt gộp, trạng thái kết nối Local/Central/Offline và mẫu báo cáo.
   - Chịu trách nhiệm chất lượng phần Frontend.
   - **Không tự suy diễn quy tắc nghiệp vụ chưa được chốt**; khi phát hiện thiếu API hoặc lệch hợp đồng, báo Boss điều phối Worker 1 xử lý.

5. **Worker 3 – Tester / QC (`worker-tester`)**
   - Phạm vi chuyên môn: Kiểm thử độc lập toàn bộ đầu ra của Worker 1 và Worker 2 đối chiếu với yêu cầu đã duyệt; kiểm chứng toàn vẹn dữ liệu (`Extraction Integrity`), kịch bản biên, phân quyền, hồi quy và kịch bản sự cố.
   - **Nguyên tắc độc lập tuyệt đối:** Đọc code/tài liệu cần kiểm tra, chạy các kiểm thử được Boss cho phép, và **không được sửa code Backend hoặc Frontend nếu chưa được Boss giao nhiệm vụ**. Việc lập báo cáo QC tuân thủ đúng Mục 3.3: ở **Mode A (mặc định)**, Tester gửi kết quả và bằng chứng để **Boss trực tiếp ghi báo cáo vào `05_QC_REPORTS/`**; ở **Mode B**, Tester chỉ được ghi báo cáo trực tiếp vào `05_QC_REPORTS/` khi đã có phê duyệt rõ ràng.
   - Chỉ cấp trạng thái `PASS` khi có **bằng chứng kiểm chứng thực tế**.

---

## 3. CẤU TRÚC ĐIỀU HÀNH BOSS – WORKER PHÙ HỢP VỚI ANTIGRAVITY

### 3.1. Ánh xạ kỹ thuật trên nền tảng Antigravity
Khi được người dùng cho phép bắt đầu thực thi một giai đoạn/nhiệm vụ:
1. **Bước chuẩn bị phiên (Session Bootstrap):** Boss nạp **Session Checkpoint** mới nhất (Mục 9), tầng `L0` (`PROJECT_STATE.md`) và tầng `L1` (`DECISION_LOG.md`, `AI_COLLABORATION_PROTOCOL.md`), đồng thời đối chiếu hiện trạng Workspace và `git status` trước khi giao việc.
2. **Định nghĩa 3 Worker (`define_subagent`):**
   - `worker-backend`: SystemPrompt khóa đúng vai trò Back-End + ràng buộc bảo toàn kiến trúc 3 máy chủ + cấm sửa ngoài allow-list.
   - `worker-frontend`: SystemPrompt khóa đúng vai trò Front-End + ràng buộc bám API Contract + cấm sửa ngoài allow-list.
   - `worker-tester`: SystemPrompt khóa vai trò QC độc lập + cấu hình quyền theo đúng 2 chế độ thực tế tại Mục 3.3 + bắt buộc xuất báo cáo lỗi có mã định danh và bằng chứng + **không sửa code của W1/W2**.
3. **Điều phối trong phiên (`invoke_subagent` & `send_message`):**
   - Phân loại rõ nhiệm vụ độc lập (song song) và nhiệm vụ phụ thuộc (tuần tự) theo đúng quy định tại Mục 3.4.
   - Khi Tester trả `FAILED`: Boss dùng `send_message` gửi đúng phiếu lỗi (`BUG-ID`) tới `conversationId` của Worker đã làm phần đó (giữ nguyên ngữ cảnh làm việc của Worker mà không phải khởi tạo lại từ đầu).
4. **Cơ chế chống đụng độ file giữa nhiều Worker:**
   - **Quy tắc bắt buộc – File Ownership Lock:** Mỗi Task Contract ghi rõ danh sách `Allowed Files / Folders`. Hai Worker **không bao giờ** được phép cùng sửa một file hoặc một chức năng trong cùng một lượt nếu chưa có điểm hợp nhất do Boss kiểm soát.
   - **Lựa chọn chế độ Workspace:** Tuân thủ nghiêm bảng phân tích `inherit` / `share` / `branch` tại Mục 3.2; mặc định dùng `inherit` + File Ownership Lock cho đến khi `share`/`branch` được kiểm chứng thực tế sau khi có Git baseline commit.
5. **Quản lý Context & Excel lớn khi giao việc cho Worker:**
   - Boss chỉ gửi đường dẫn file cần thiết theo vai trò (`L0/L1` + phần `L2` liên quan + hồ sơ cấu trúc `Schema/Formula Profile` nhẹ).
   - **Cấm** đính kèm hoặc yêu cầu Worker nạp toàn bộ file Excel gốc vào Context.

### 3.2. Quy định chi tiết 3 chế độ Workspace (`inherit`, `share`, `branch`)

Căn cứ đúng đặc tả tham số `Workspace` của công cụ `invoke_subagent` và tình trạng thực tế của repo `WMS_PROJECT`, phân biệt rõ 3 chế độ như sau:

| Chế độ Workspace | Cơ chế theo đặc tả công cụ | Khả năng nhìn thấy thay đổi | Nguy cơ xung đột file | Quy định áp dụng trong dự án WMS |
|---|---|---|---|---|
| **`inherit`** *(mặc định)* | Worker dùng chung **chính thư mục Workspace hiện tại** của Boss (`E:\0000. PHẦN MỀM KHO\1. WMS_PROJECT`). *(Đã xác nhận)* | Boss và mọi Worker dùng `inherit` nhìn thấy thay đổi của nhau **ngay lập tức** trên cùng cây thư mục làm việc. | **Cao** nếu 2 Worker ghi đồng thời vào cùng file hoặc tệp phụ thuộc nhau. | **Chế độ mặc định hiện hành.** Bắt buộc áp dụng kèm **File Ownership Lock** (không giao 2 Worker cùng sửa 1 file) và kiểm soát điều phối song song/tuần tự (Mục 3.4). |
| **`share`** | Theo đặc tả công cụ: tạo một cây thư mục làm việc (working tree) mới nhưng **dùng chung thư mục kho chứa gốc** của Boss (tương tự `git worktree` hoặc `hg share`), cho phép phân nhánh độc lập mà không nhân bản toàn bộ dữ liệu kho. **Hành vi thực tế trên Windows với repo hiện tại (`No commits yet`) và cách hợp nhất về Workspace chính: `PENDING – cần kiểm chứng`.** | Theo đặc tả `git worktree`, file đang chỉnh trong working tree tách biệt khỏi working tree của Boss cho đến khi hợp nhất; nhưng thao tác ở mức kho `.git` (nhánh/ref/lock) dùng chung. **Mức độ tách biệt & cơ chế nhìn thấy thay đổi thực tế trên Antigravity Windows: `PENDING – cần kiểm chứng`.** | Thấp hơn `inherit` khi sửa đồng thời khác file, nhưng **vẫn có xung đột hợp nhất (merge conflict)** nếu 2 Worker sửa cùng file, và rủi ro khóa/xung đột trạng thái `.git` dùng chung. | **Chưa tự khẳng định là Workspace cô lập hoàn toàn và chưa áp dụng ngay.** Chỉ xem xét thử nghiệm từ giai đoạn code sau khi có Git baseline commit (`DEC-17`) và đã kiểm chứng thực tế hành vi tạo/hợp nhất/xóa working tree. |
| **`branch`** | Theo đặc tả công cụ: tạo một Workspace cô lập mới được **phân nhánh hoặc nhân bản (branched/cloned)** từ Workspace của Boss. **Hành vi thực tế trên Windows với repo hiện tại (`No commits yet`) và quy trình kéo thay đổi về Workspace chính: `PENDING – cần kiểm chứng`.** | Cô lập hoàn toàn trong lúc Worker chạy; Boss không thấy thay đổi trong Workspace chính cho đến khi đối chiếu/hợp nhất. Lưu ý đã xác nhận theo đặc tả `manage_subagents`: khi `kill` subagent, **branched workspace sẽ bị xóa** → bắt buộc thu nhận/hợp nhất kết quả trước khi hủy Worker. | Không xung đột ghi trực tiếp lúc chạy song song, nhưng **vẫn có nguy cơ merge conflict** khi hợp nhất nhiều nhánh sửa cùng file và tốn dung lượng lưu trữ hơn `share`. | **Chưa áp dụng ở P0.** Chỉ xem xét cho các tác vụ code lớn/rủi ro cao từ P1 trở đi sau khi có Git baseline commit và đã kiểm chứng thực tế cơ chế thu hồi/hợp nhất. |

### 3.3. Cấu hình quyền thực tế cho Worker 3 – Tester / QC

**Kiểm tra năng lực phân quyền thực tế của Antigravity (`define_subagent`):**
- Tham số `EnableWriteTools` chỉ nhận giá trị nhị phân toàn cục (`true` hoặc `false`: bật hoặc tắt toàn bộ quyền tạo/sửa file và chạy lệnh).
- **Giới hạn đã xác minh:** Nền tảng Antigravity **KHÔNG hỗ trợ giới hạn quyền ghi theo từng thư mục** (không thể cấu hình `EnableWriteTools` để chỉ cho phép ghi vào `05_QC_REPORTS/` và tự động khóa cứng `01_SOURCE_CODE/` hay `02_DATABASE/`). Do đó, giao thức này **không tuyên bố có cơ chế sandbox thư mục ở mức nền tảng**.

Để bảo đảm Tester thực hiện đầy đủ 4 mục tiêu (**đọc code/tài liệu**, **chạy kiểm thử được Boss cho phép**, **tạo/cập nhật báo cáo QC trong `05_QC_REPORTS/`**, và **không sửa code Backend/Frontend**), áp dụng **2 chế độ cấu hình rõ ràng kèm cơ chế kiểm soát thay thế**:

| Chế độ cấu hình Tester | Khi nào dùng | Thiết lập công cụ | Cơ chế kiểm soát bắt buộc để bảo vệ code BE/FE |
|---|---|---|---|
| **Mode A – Read-Only tuyệt đối** *(Chế độ mặc định bắt buộc)* | Mặc định cho mọi lượt kiểm tra (tài liệu quản trị, đặc tả kiến trúc, review mã nguồn tĩnh, kiểm chứng trên log test đã có sẵn). | `EnableWriteTools=false` | **Khóa cứng 100% ở mức nền tảng:** Tester đọc toàn bộ code/tài liệu cần kiểm tra nhưng không thể sửa bất kỳ file nào. Tester trả toàn bộ nội dung báo cáo QC (kèm `BUG-ID` & bằng chứng) về cho **Boss**; **Boss trực tiếp ghi/cập nhật báo cáo QC nguyên văn vào `05_QC_REPORTS/`**. |
| **Mode B – Thực thi kiểm thử có hậu kiểm** *(Chỉ dùng khi có phê duyệt rõ ràng; KHÔNG phải sandbox bảo vệ mã nguồn)* | Chỉ được kích hoạt khi có **phê duyệt rõ ràng** cho nhu cầu Tester trực tiếp chạy bộ test được phép hoặc ghi/cập nhật file báo cáo QC trong `05_QC_REPORTS/`. | `EnableWriteTools=true` | Vì Mode B **không phải sandbox bảo vệ mã nguồn**, bắt buộc áp dụng đồng thời **3 lớp kiểm soát thay thế**:<br>1. **Khóa phạm vi trong `SystemPrompt` & Task Contract:** Ghi rõ Tester chỉ được chạy các lệnh kiểm thử trong danh sách được phê duyệt và chỉ được ghi báo cáo trực tiếp trong `05_QC_REPORTS/` khi đã có phê duyệt rõ ràng; **cấm tuyệt đối sửa bất kỳ file nào trong `01_SOURCE_CODE/`, `02_DATABASE/`, `00_PROJECT_DOCUMENTS/`**.<br>2. **Hậu kiểm toàn diện Workspace trước/sau bởi Boss (kể cả file bị `.gitignore` bỏ qua):** Trước khi chạy Mode B, Boss ghi nhận trạng thái Workspace (danh sách tệp, kích thước, thời gian sửa đổi/hash). Ngay sau mỗi lần Tester chạy ở Mode B, **Boss phải đối chiếu trạng thái trước/sau trên toàn bộ Workspace, kiểm tra đầy đủ `modified`, `deleted`, `untracked`, `new files`, bao gồm cả file bị `.gitignore` bỏ qua và file chưa được Git theo dõi** (ví dụ kiểm tra hệ thống tệp trực tiếp và `git status --ignored`, `git diff`), đồng thời **kiểm tra nội dung các file phát sinh hoặc thay đổi kể cả file không được Git theo dõi**. **Không xem `git status` sạch là bằng chứng đủ** để kết luận Workspace không thay đổi. Nếu phát hiện thay đổi ngoài phạm vi cho phép hoặc **không đủ khả năng xác định chính xác thay đổi** → dừng công nhận `PASS` và **báo Owner; tuyệt đối KHÔNG tự ý xóa hoặc `restore`** khi chưa xác định chính xác nội dung cần giữ.<br>3. **Tùy chọn an toàn tối đa (Split Execution):** Với các bài test nhạy cảm, giữ Tester ở **Mode A (`EnableWriteTools=false`)**; Boss trực tiếp chạy lệnh kiểm thử đã duyệt, xuất kết quả/log vào `05_QC_REPORTS/`, rồi giao Tester (chỉ đọc) thẩm định độc lập mã nguồn + log để ra kết luận `PASS`/`FAILED`. |

> **2 Điều kiện vận hành bắt buộc (theo kết luận phê duyệt `APPROVED WITH CONDITIONS`):**
> 1. **Tester Mode A (`EnableWriteTools=false`) là chế độ mặc định.** Mode B chỉ được dùng khi có phê duyệt rõ ràng; **đây không phải sandbox bảo vệ mã nguồn**.
> 2. **Sau mỗi lần Tester chạy ở Mode B, Boss phải đối chiếu trạng thái trước/sau và kiểm tra đầy đủ mọi thay đổi trong workspace, gồm `modified`, `deleted`, `untracked`, `new files`, kể cả file bị `.gitignore` bỏ qua và file chưa được Git theo dõi (không xem `git status` sạch là bằng chứng đủ), đồng thời kiểm tra nội dung các file phát sinh/thay đổi. Nếu không đủ khả năng xác định chính xác thay đổi thì dừng và báo Owner; tuyệt đối không tự ý `restore` hoặc xóa nếu chưa xác định chính xác nội dung cần giữ.**

### 3.4. Điều kiện điều phối Song song và Tuần tự

Boss phải phân loại rõ bản chất từng nhiệm vụ trước khi gọi `invoke_subagent`:

1. **Nhiệm vụ độc lập → Có thể chạy SONG SONG (Parallel):**
   - Chỉ được giao song song khi thỏa mãn đồng thời 4 điều kiện:
     1. Đầu ra của Worker này **không** phải đầu vào bắt buộc của Worker kia.
     2. Danh sách `Allowed Files / Folders` của các Worker **không giao nhau** (tách biệt hoàn toàn về file và chức năng).
     3. Cả 2 Worker đều đã có đủ **đầu vào bắt buộc đã được khóa**.
     4. Không có quyết định `PENDING` nào đang chặn phần việc được giao.
   - *Ví dụ hợp lệ:* W1 (Back-End) soạn `P0_ARCHITECTURE_AND_INFRA.md` đồng thời W2 (Front-End) soạn `P0_UX_AND_CLIENT_SURVEY.md` sau khi kết quả khảo sát đầu mối đã có đủ.

2. **Nhiệm vụ phụ thuộc → Bắt buộc chạy TUẦN TỰ (Sequential):**
   - Mọi nhiệm vụ mà bước sau phụ thuộc vào thiết kế, hợp đồng dữ liệu, mã nguồn hoặc bản kiểm chứng của bước trước **bắt buộc phải chạy tuần tự**.
   - Chỉ được giao bước tiếp theo sau khi **Boss đã kiểm tra và xác nhận đầu ra bước trước đạt đầy đủ tiêu chí bàn giao**.

3. **4 quy định khóa cứng điểm bàn giao (Mandatory Handoff Gates):**
   - **Cổng 1 (BE → FE):** **Không cho Front-End (W2) tích hợp** khi **API Contract** (endpoint, payload, mã lỗi, phân quyền, hành vi offline) của Back-End (W1) chưa được Boss kiểm tra và xác nhận khớp yêu cầu đã duyệt.
   - **Cổng 2 (W1/W2 → Tester):** **Không cho Tester (W3) kiểm thử** khi chưa có **phiên bản đầu ra xác định** (cố định danh sách file, mã phiên bản tài liệu hoặc trạng thái code cụ thể; cấm kiểm thử trên mục tiêu đang sửa dở).
   - **Cổng 3 (Đủ đầu vào bắt buộc):** **Không chuyển nhiệm vụ sang bước tiếp theo khi còn thiếu bất kỳ đầu vào bắt buộc nào** (thiếu dữ liệu mẫu, thiếu câu trả lời khảo sát hoặc quyết định đang `PENDING` → dừng phần liên quan và báo Người dùng).
   - **Cổng 4 (Trách nhiệm của Boss):** **Boss chịu trách nhiệm trực tiếp xác nhận từng điểm bàn giao** (đối chiếu Output vs Input của bước kế tiếp + `git status` kiểm tra phạm vi file) trước khi mở bước tiếp theo; không có bàn giao tự động bỏ qua Boss.

---

## 4. QUY TRÌNH ĐIỀU HÀNH 9 BƯỚC BẮT BUỘC

Mọi công việc trong phạm vi Master Plan đã duyệt phải đi qua đúng **9 bước tuần tự** sau:

| Bước | Chủ thể | Hành động bắt buộc | Đầu ra kiểm soát |
|---|---|---|---|
| **1** | **Boss** | Đọc Master Plan, `PROJECT_STATE.md`, `DECISION_LOG.md` và xác định nhiệm vụ cụ thể trong phiên hiện tại. | Danh sách Task & phạm vi khóa chặt |
| **2** | **Boss** | Chia nhiệm vụ cho đúng Worker (W1 / W2 / W3) bằng **Task Contract 8 trường + Allow-list file**. | Phiếu Task Contract gửi Worker |
| **3** | **Worker (W1/W2)** | Thực hiện đúng phạm vi được giao; không tự đổi kiến trúc, không tự mở rộng phạm vi, không đụng file ngoài allow-list. | Sản phẩm tài liệu/thiết kế/chức năng theo Task |
| **4** | **Worker (W1/W2)** | Báo cáo về Boss theo mẫu chuẩn: kết quả đạt được, danh sách file đã thay đổi, bằng chứng tự kiểm tra và vấn đề còn tồn tại (`PENDING`/rủi ro). | Worker Completion Report |
| **5** | **Boss** | Tiếp nhận báo cáo của Worker, kiểm tra tính đúng phạm vi, đối chiếu quyết định đã duyệt; nếu thiếu/sai phạm vi yêu cầu bổ sung trước khi chuyển QC. | Xác nhận đủ điều kiện chuyển `TESTING` |
| **6** | **Worker 3 (Tester)** *(+ Boss ghi báo cáo ở Mode A)* | Kiểm thử độc lập sản phẩm của W1 và W2 theo Acceptance Criteria & kịch bản biên/hồi quy (đồng bộ Mục 3.3): **Mode A (mặc định):** Tester gửi kết quả và bằng chứng cho Boss để Boss trực tiếp ghi báo cáo vào `05_QC_REPORTS/`. **Mode B (chỉ khi có phê duyệt rõ ràng):** Tester chỉ được ghi báo cáo trực tiếp vào `05_QC_REPORTS/` khi đã được phê duyệt, sau đó Boss bắt buộc hậu kiểm toàn diện Workspace trước/sau. | Báo cáo QC (`PASS` hoặc `FAILED` kèm bằng chứng) tại `05_QC_REPORTS/` *(do Boss ghi ở Mode A; chỉ do Tester ghi ở Mode B khi có phê duyệt rõ ràng)* |
| **7** | **Boss → Worker (nếu `FAILED`)** | Nếu Tester báo `FAILED`, Boss rà soát phiếu lỗi (`BUG-ID`) và giao **đúng Worker sở hữu lỗi** khắc phục, sau đó quay lại Bước 4 → 6 (kèm kiểm thử hồi quy). | Bản sửa lỗi & xác nhận đóng `BUG-ID` |
| **8** | **Boss (khi `PASS`)** | Chỉ khi Tester xác nhận `PASS` kèm bằng chứng đầy đủ, Boss cập nhật trạng thái nhiệm vụ sang `PASS` và điều phối bước tiếp theo trong phạm vi đã được phép. | Cập nhật trạng thái & Checkpoint (nếu có) |
| **9** | **Boss → Người dùng** | Cuối mỗi nhiệm vụ / mốc công việc, Boss tổng hợp báo cáo (kết quả, file thay đổi, bằng chứng QC, mục `PENDING`/rủi ro) trình **Người dùng kiểm tra & nghiệm thu (`ACCEPTED`)**, rồi **dừng lại chờ lệnh**. | Báo cáo tổng hợp trình Người dùng |

> **Khóa nguyên tắc chuyển giai đoạn & P6 (bắt buộc):**
> - Trạng thái `PASS` (Tester xác nhận) **không đồng nghĩa** `ACCEPTED` (Người dùng nghiệm thu). Không tự chuyển giai đoạn khi chưa đạt `ACCEPTED`.
> - Riêng giai đoạn đóng gói & cài đặt **P6** bị khóa cứng theo chuỗi 5 bước:
>   **`Web Demo → Người dùng kiểm thử → Người dùng nghiệm thu → Người dùng ra lệnh rõ ràng → P6 đóng gói và cài đặt.`**

---

## 5. CHUẨN GIAO VIỆC, BÀN GIAO, KIỂM THỬ & XỬ LÝ LỖI

### 5.1. Mẫu Phiếu Giao Việc (Task Contract – 8 trường + Khóa file)
Mỗi khi Boss giao việc cho Worker 1, 2 hoặc 3, phải cung cấp đủ các trường sau:

```markdown
- Task ID: <VD: P1-BE-001>
- Owner: <Worker 1 (Back-End) | Worker 2 (Front-End) | Worker 3 (Tester)>
- Receiver: <Boss → Worker 3 (Tester) | Boss → Worker 2 (Front-End) | Boss → Người dùng>
- Status: NOT STARTED → IN PROGRESS
- Allowed Files / Scope: <Danh sách file/thư mục ĐƯỢC PHÉP sửa; cấm sửa ngoài danh sách>
- Input (Đã khóa): <Đường dẫn tài liệu L0/L1/L2, mã DEC liên quan, bản hợp đồng API/Schema>
- Output (Bắt buộc): <Danh sách tệp/sản phẩm cần tạo hoặc cập nhật>
- Acceptance Criteria: <Tiêu chí kiểm chứng cụ thể, đo lường được>
- Handoff Protocol: <Nộp báo cáo theo Mục 8.1 về Boss trong phiên; không tự bàn giao bỏ qua Boss>
- Failure Handling: <Nếu thiếu dữ liệu/mâu thuẫn → dừng & gắn PENDING báo Boss; nếu FAILED → sửa đúng phạm vi BUG-ID>
```

### 5.2. Quy trình Bàn giao (Handoff Protocol)
1. **Tất cả bàn giao đều đi qua Boss (Hub-and-Spoke):** `Worker 1 → Boss → Worker 2` và `Worker 1/2 → Boss → Worker 3`. Không để Worker tự bàn giao chéo bỏ qua bước kiểm tra phạm vi của Boss.
2. **Contract-First giữa Worker 1 và Worker 2:** Worker 1 phải chốt đặc tả API/Schema/Mã lỗi và được Boss xác nhận khớp yêu cầu trước khi Worker 2 tích hợp giao diện.
3. **Bàn giao không thiếu bằng chứng:** Mọi bàn giao chuyển sang `TESTING` phải nêu rõ phạm vi thay đổi, danh sách file tác động và cách kiểm tra.

### 5.3. Chuẩn Báo cáo Lỗi (Bug Ticket) & Quy trình Xử lý Lỗi (Failure Handling)
Khi Worker 3 (Tester) phát hiện lỗi, thiếu chức năng hoặc sai yêu cầu, **mỗi lỗi bắt buộc có đầy đủ 6 thông tin định danh**:

| Trường bắt buộc | Mô tả quy chuẩn |
|---|---|
| **Mã định danh lỗi** | `BUG-<GIAI_ĐOẠN>-<SỐ_THỨ_TỰ>` (ví dụ `BUG-P1-001`) |
| **Mức độ nghiêm trọng** | `Critical` (chặn luồng/sai dữ liệu/lỗ hổng bảo mật) / `High` / `Medium` / `Low` |
| **Nguyên nhân & Mô tả sai lệch** | Trích dẫn rõ yêu cầu/quyết định đã duyệt vs hành vi/kết quả thực tế (kèm bước tái hiện hoặc dòng tài liệu) |
| **Phạm vi ảnh hưởng** | File, module, chức năng liên quan và khả năng ảnh hưởng tới chức năng đã `PASS` |
| **Worker chịu trách nhiệm** | Chỉ định rõ `Worker 1 (Back-End)` hoặc `Worker 2 (Front-End)` (hoặc cả 2 theo phần tách biệt) |
| **Tiêu chí xác nhận đã sửa** | Điều kiện cụ thể để Tester xác minh đóng lỗi + danh sách kiểm thử hồi quy cần chạy lại |

**Quy tắc xử lý khi có lỗi hoặc tắc nghẽn (Failure Handling):**
- **Lỗi kỹ thuật rõ nguyên nhân:** Boss gửi đúng `BUG-ID` qua `send_message` cho đúng Worker sở hữu → Worker sửa đúng phạm vi → Tester re-test lỗi đó + hồi quy phần liên quan.
- **Ngưỡng chặn vòng lặp lỗi (Anti-Spin Rule):** Nếu cùng một `BUG-ID` bị `FAILED` quá **2 vòng sửa liên tiếp**, Boss **dừng vòng lặp sửa chữa**, phân tích nguyên nhân gốc (lỗi kiến trúc, thiếu thông tin hay mâu thuẫn yêu cầu) và báo cáo Người dùng (hoặc soạn gói trình ChatGPT nếu liên quan kiến trúc).
- **Thiếu thông tin / mâu thuẫn yêu cầu:** Dừng ngay hạng mục bị ảnh hưởng, đánh dấu `PENDING`, không cho Worker tự đoán để viết tiếp, báo cáo Người dùng quyết định.
- **Rủi ro làm hỏng phần đã `PASS`/`ACCEPTED`:** Dừng thay đổi, kiểm tra diff và thực hiện rollback về Git Checkpoint gần nhất (khi giai đoạn code & Git checkpoint đã được kích hoạt).

---

## 6. QUY TẮC CHỐNG LÀM VIỆC VÒNG LẶP

8 nguyên tắc kỷ luật bắt buộc đối với Boss và cả 3 Worker:

1. **Không tự ý thay đổi kiến trúc hoặc yêu cầu đã duyệt** (bảo toàn kiến trúc 3 máy chủ `Central HTMV2 + Local HTMV1 + Local HTMV2` và toàn bộ `DECISION_LOG.md`).
2. **Không tự mở rộng phạm vi công việc** ngoài Task Contract được giao.
3. **Bảo vệ thành quả đã `PASS`:** Không yêu cầu Worker làm lại phần đã `PASS` nếu không có bằng chứng lỗi thực tế (`BUG-ID` cụ thể).
4. **Định danh mọi lỗi:** Mọi lỗi phải có mã định danh, nguyên nhân, phạm vi ảnh hưởng và tiêu chí xác nhận đã sửa trước khi giao khắc phục.
5. **Chống đụng độ file:** Không để nhiều Worker cùng sửa một file hoặc một chức năng nếu chưa có cơ chế phối hợp/phân vùng rõ ràng do Boss phê duyệt.
6. **Bằng chứng bắt buộc cho `PASS`:** Không báo `PASS` khi chưa có bằng chứng kiểm tra độc lập từ Worker 3 (Tester).
7. **Dừng khi thiếu thông tin hoặc mâu thuẫn:** Boss phải dừng phần công việc liên quan, đánh dấu `PENDING` và báo cáo Người dùng thay vì suy diễn.
8. **Không tự phê duyệt thay Người dùng:** Mọi quyết định nghiệp vụ, chuyển giai đoạn, Git commit, deploy hoặc đóng gói P6 đều phải chờ lệnh rõ ràng từ Người dùng.

---

## 7. QUY TẮC GIAO TIẾP & GÓI TRÌNH CHATGPT (MASTER PLANNER)

### 7.1. Nguyên tắc phân vai tự chủ
- **Antigravity Boss tự chủ điều hành** toàn bộ việc phân rã nhiệm vụ, giao việc cho Worker 1/2/3, kiểm thử và sửa lỗi **trong phạm vi Master Plan đã được người dùng duyệt**; không phụ thuộc vào ChatGPT để chia từng việc nhỏ.
- **Chỉ đề xuất tham vấn ChatGPT** khi gặp một trong 3 trường hợp:
  1. Cần cập nhật/điều chỉnh lớn ở tầm Master Plan tổng thể.
  2. Phát sinh bài toán kiến trúc phức tạp có nhiều phương án đánh đổi cần tư vấn chuyên sâu.
  3. Người dùng yêu cầu thẩm định độc lập một tài liệu hoặc quyết định quan trọng.

### 7.2. Mẫu Gói Trình ChatGPT bắt buộc (không gửi câu hỏi chung chung)
Khi cần ChatGPT hỗ trợ (gửi thông qua Người dùng), Boss bắt buộc biên soạn đúng **5 mục đầy đủ dữ liệu**:

```markdown
### GÓI TRÌNH THAM VẤN CHATGPT – [MÃ VẤN ĐỀ]
1. Vấn đề cụ thể: <Nêu chính xác điểm vướng, phạm vi giai đoạn, ràng buộc liên quan>
2. Công việc đã thực hiện: <Tóm tắt các bước/tài liệu đã hoàn thành và trạng thái hiện tại>
3. Bằng chứng thực tế: <Số liệu khảo sát, cấu trúc file, log lỗi, thông số hạ tầng đã xác minh; nêu rõ phần nào còn PENDING>
4. Các phương án đã xem xét:
   - Phương án A: <Mô tả | Ưu điểm | Nhược điểm | Tác động chi phí/rủi ro>
   - Phương án B: <Mô tả | Ưu điểm | Nhược điểm | Tác động chi phí/rủi ro>
5. Nội dung cần ChatGPT quyết định hoặc tư vấn: <Danh sách câu hỏi chốt cụ thể để ra quyết định>
```

---

## 8. MẪU BÁO CÁO CHUẨN (TỐI ƯU CONTEXT & MINH BẠCH BẰNG CHỨNG)

### 8.1. Mẫu Báo cáo của Worker gửi Boss
- **Task ID & Owner:** `<ID> – <W1/W2/W3>`
- **Trạng thái đề xuất:** `TESTING` *(từ W1/W2)* hoặc `PASS` / `FAILED` *(từ W3)*
- **Kết quả đã thực hiện:** Tóm tắt ngắn gọn theo gạch đầu dòng.
- **Danh sách file đã tạo/thay đổi:** Đường dẫn chính xác từng file *(riêng W3 ở Mode A mặc định ghi `Không có – Read-Only`; ở Mode B khi có phê duyệt rõ ràng chỉ ghi file báo cáo trong `05_QC_REPORTS/` và chờ Boss hậu kiểm toàn diện Workspace)*.
- **Bằng chứng kiểm tra:** Kết quả kiểm chứng / bảng đối chiếu / nội dung báo cáo QC gửi Boss ghi vào `05_QC_REPORTS/` *(Mode A)* hoặc đường dẫn báo cáo QC đã được phê duyệt ghi tại `05_QC_REPORTS/` *(Mode B)*.
- **Vấn đề tồn tại / Mục `PENDING` / Rủi ro:** Liệt kê trung thực, không che giấu.

### 8.2. Mẫu Báo cáo của Boss trình Người dùng (cuối mỗi nhiệm vụ / mốc)
- **Mục tiêu & Phạm vi phiên làm việc**
- **Bảng tổng hợp kết quả theo Worker (W1 / W2 / W3)**
- **Danh sách file đã tạo hoặc thay đổi**
- **Kết quả kiểm thử độc lập của Tester (`PASS`/`FAILED` + mã `BUG-ID` nếu có)**
- **Xác nhận tuân thủ giới hạn quyền & kiến trúc 3 máy chủ**
- **Các mục `PENDING` / Rủi ro & Quyết định cần Người dùng phê duyệt**
- **Trạng thái dừng:** Khẳng định đã dừng chờ lệnh tiếp theo của Người dùng.

---

## 9. CƠ CHẾ SESSION CHECKPOINT & KHÔI PHỤC PHIÊN LÀM VIỆC MỚI

Vì Antigravity không chạy nền tự trị ngoài phiên tương tác (`LIM-01`) và định nghĩa Subagent không tự mang sang cuộc hội thoại mới (`LIM-02`), cuối mỗi phiên hoặc mỗi mốc công việc lớn Boss phải lưu **Session Checkpoint** vào thư mục `06_CHECKPOINTS/` *(chỉ tạo tệp checkpoint thực tế khi dự án bước vào vận hành phiên thực thi; quy chuẩn đặt tên: `06_CHECKPOINTS/SESSION_CHECKPOINT_YYYYMMDD_<SEQ>.md`)*.

### 9.1. Nội dung bắt buộc của một Session Checkpoint (9 hạng mục)

```markdown
# SESSION CHECKPOINT – [YYYYMMDD-SEQ]
1. Session ID & Thời điểm cập nhật: <Conversation/Session ID> | <YYYY-MM-DD HH:MM+07:00>
2. Giai đoạn & Task ID hiện tại: <VD: P0 | P0-T06>
3. Trạng thái từng Worker:
   - Worker 1 (Back-End): <Hoàn thành | Đang làm | Bị lỗi | Chưa bắt đầu> – <Mô tả ngắn & Task ID>
   - Worker 2 (Front-End): <Hoàn thành | Đang làm | Bị lỗi | Chưa bắt đầu> – <Mô tả ngắn & Task ID>
   - Worker 3 (Tester/QC): <Hoàn thành | Đang làm | Bị lỗi | Chưa bắt đầu> – <Mô tả ngắn & Task ID>
4. Danh sách file đã tạo/sửa & Phiên bản tương ứng:
   - <Đường dẫn file> | <Phiên bản / trạng thái>
5. BUG-ID đang mở & Lịch sử sửa lỗi:
   - <BUG-ID> | <Owner> | <Số vòng sửa (tối đa 2)> | <Trạng thái: OPEN / RETEST / CLOSED / ESCALATED>
6. Kết quả Tester mới nhất:
   - <PASS / FAILED / Chưa chạy> | <Đường dẫn báo cáo trong 05_QC_REPORTS/>
7. Quyết định đã duyệt & Nội dung còn PENDING:
   - Đã duyệt: <Danh sách DEC đã APPROVED / APPROVED WITH CONDITIONS>
   - Còn PENDING: <Danh sách DEC / VM / GAP còn PENDING hoặc DEFERRED>
8. Việc tiếp theo ĐƯỢC PHÉP thực hiện:
   - <Danh sách bước tiếp theo nằm trong phạm vi đã duyệt và đã đủ đầu vào>
9. Hành động BỊ CẤM hoặc đang chờ Người dùng phê duyệt:
   - <Danh sách giới hạn quyền hiện hành, cổng chờ duyệt, khóa P6...>
```

### 9.2. Quy trình bắt buộc khi mở phiên Antigravity mới (Session Resume Protocol)

Khi bắt đầu một phiên làm việc mới, Boss **phải thực hiện tuần tự 4 bước sau trước khi giao bất kỳ nhiệm vụ nào cho Worker**:
1. **Đọc Checkpoint & Tầng L0/L1:** Đọc `Session Checkpoint` mới nhất trong `06_CHECKPOINTS/` (nếu đã có), `PROJECT_STATE.md` (`L0`), `DECISION_LOG.md` (`L1`) và `AI_COLLABORATION_PROTOCOL.md` (`L1`).
2. **Đối chiếu thực tế Workspace và `git status`:** Kiểm tra danh sách tệp thực tế trên đĩa và chạy `git status` (chỉ đọc, không commit) để xác nhận hiện trạng khớp với Checkpoint (phát hiện mọi thay đổi thủ công do người dùng thực hiện giữa 2 phiên, ví dụ người dùng vừa đặt 3 file Excel mẫu vào `03_EXCEL_DATA/`).
3. **Xử lý sai lệch (nếu có):** Nếu Workspace hoặc `git status` có khác biệt ngoài Checkpoint → Boss báo rõ điểm khác biệt để Người dùng xác nhận trước khi tiếp tục.
4. **Tiếp tục đúng điểm dừng – Không chạy lại việc đã xong:** Chỉ thực hiện từ mục **"Việc tiếp theo được phép thực hiện"**; **tuyệt đối không tự chạy lại các công việc đã hoàn thành (`PASS`/`ACCEPTED`) nếu không có lý do rõ ràng hoặc bằng chứng lỗi mới (`BUG-ID`)**.

---

## 10. RÀNG BUỘC QUYỀN THỰC THI & ĐIỀU KIỆN PHÊ DUYỆT HIỆN HÀNH (`v0.2 – APPROVED WITH CONDITIONS`)

- Tài liệu `AI_COLLABORATION_PROTOCOL.md` (`v0.2`) đã được phê duyệt ở trạng thái **`APPROVED WITH CONDITIONS`** với **2 điều kiện vận hành bắt buộc**:
  1. **Tester Mode A (`EnableWriteTools=false`) là chế độ mặc định.** Mode B chỉ được dùng khi có phê duyệt rõ ràng; đây không phải sandbox bảo vệ mã nguồn.
  2. **Sau mỗi lần Tester chạy ở Mode B, Boss phải đối chiếu trạng thái trước/sau và kiểm tra đầy đủ mọi thay đổi trong workspace, gồm `modified`, `deleted`, `untracked`, `new files`, kể cả file bị `.gitignore` bỏ qua và file chưa được Git theo dõi (không xem `git status` sạch là bằng chứng đủ), đồng thời kiểm tra nội dung các file phát sinh hoặc thay đổi. Nếu không đủ khả năng xác định chính xác thay đổi thì dừng và báo Owner; tuyệt đối không tự ý `restore` hoặc xóa nếu chưa xác định chính xác nội dung cần giữ.**
- **TUYỆT ĐỐI KHÔNG** thực hiện các hành vi sau khi chưa có lệnh cho phép riêng từ Owner: viết code WMS, tạo Database, sửa cấu hình triển khai, package/tạo bộ cài, install/cài đặt phần mềm, deploy ứng dụng, commit Git, thay đổi kiến trúc 3 máy chủ (`Central HTMV2 + Local HTMV1 + Local HTMV2`) hoặc thay đổi quyết định nghiệp vụ đã duyệt.
- **Không sửa bất kỳ tài liệu quản trị nào khác** (`PROJECT_STATE.md`, `DECISION_LOG.md`, `P0_SURVEY_QUESTIONNAIRE.md`, `WMS_MASTER_ROADMAP.xlsx`) khi chưa có lệnh của Owner.

---

## 11. CHANGE LOG (`v0.1 → v0.2`)

| Phiên bản | Ngày | Mục chỉnh sửa | Nội dung thay đổi |
|---|---|---|---|
| `v0.1` | 2026-11-25 | Khởi tạo | Ban hành bản nháp đầu tiên mô hình điều hành Boss & Workers. |
| `v0.2` | 2026-11-25 | Mục 1.1, `LIM-05`, Mục 3.1, Mục 3.2 (`#1`) | Làm rõ chính xác cơ chế, khả năng nhìn thấy thay đổi và nguy cơ xung đột file của 3 chế độ Workspace (`inherit`, `share`, `branch`); bỏ câu khẳng định sớm về `share`; đánh dấu **`PENDING – cần kiểm chứng`** các đặc tính chưa xác minh trên Windows với repo chưa có commit nền. |
| `v0.2` | 2026-11-25 | Mục 1.1, `LIM-08`, Mục 2.1 (W3), Mục 3.1, Mục 3.3 (`#2`) | Ghi nhận trung thực giới hạn `EnableWriteTools` là cờ nhị phân toàn cục (không khóa ghi theo thư mục); thiết lập 2 chế độ cấu hình quyền cho Worker 3 (Mode A `EnableWriteTools=false` mặc định; Mode B `EnableWriteTools=true` kèm 3 lớp kiểm soát thay thế). |
| `v0.2` | 2026-11-25 | Mục 3.1, Mục 3.4 (`#3`) | Bổ sung quy định phân biệt nhiệm vụ độc lập (song song) và nhiệm vụ phụ thuộc (tuần tự), cùng 4 cổng bàn giao khóa cứng (chặn FE tích hợp trước API Contract, chặn Tester kiểm thử khi chưa cố định phiên bản đầu ra, chặn chuyển bước khi thiếu đầu vào, Boss xác nhận điểm bàn giao). |
| `v0.2` | 2026-11-25 | `LIM-01`, `LIM-02`, Mục 3.1, Mục 9 (`#4`) | Bổ sung cơ chế **Session Checkpoint** đủ 9 hạng mục bắt buộc và **Quy trình khôi phục phiên mới** (đọc Checkpoint, đối chiếu Workspace & `git status`, không chạy lại việc đã xong nếu không có lý do). |
| `v0.2` *(cập nhật kết luận review)* | 2026-11-25 | Đầu trang, `LIM-08`, Mục 3.3, Mục 10, cuối trang | Chuyển trạng thái phê duyệt từ `Draft / PENDING` sang **`APPROVED WITH CONDITIONS`** (giữ nguyên phiên bản `v0.2`); bổ sung rõ 2 điều kiện vận hành cho Tester Mode A/Mode B. |
| `v0.2` *(hiệu chỉnh cuối)* | 2026-11-25 | `LIM-08`, Mục 2.1, Mục 3.3, Mục 4 (Bước 6), Mục 8.1, Mục 10 | (1) Đồng bộ quy trình lập báo cáo QC giữa Mục 2.1, 3.3, 4 (Bước 6) và 8.1: Mode A Boss trực tiếp ghi `05_QC_REPORTS/`, Mode B Tester chỉ ghi trực tiếp khi có phê duyệt rõ ràng; (2) Siết chặt hậu kiểm Mode B: kiểm tra cả file bị `.gitignore` bỏ qua và file chưa được Git theo dõi, không xem `git status` sạch là bằng chứng đủ, đối chiếu trạng thái trước/sau và kiểm tra nội dung file phát sinh/thay đổi, nếu không xác định chính xác thì dừng báo Owner và không tự ý xóa/restore. |

---

## 12. BÁO CÁO ĐỐI CHIẾU 4 NỘI DUNG TRƯỚC / SAU (`v0.1 → v0.2`)

| # | Nội dung chỉnh sửa | Trước (`v0.1`) | Sau (`v0.2`) | Vị trí cập nhật |
|---|---|---|---|---|
| **1** | **Quy định 3 chế độ Workspace (`inherit`, `share`, `branch`)** | Nêu gọn `share`/`branch` là "tách thư mục làm việc riêng khi có Git commit" và khuyến nghị ưu tiên `share` ở P1 mà chưa phân tích cơ chế dùng chung `.git`, khả năng thấy thay đổi, nguy cơ merge conflict và các đặc tính chưa kiểm chứng trên Windows. | Bổ sung bảng phân tích riêng cho từng chế độ `inherit`, `share`, `branch` (cơ chế theo đặc tả công cụ, khả năng nhìn thấy thay đổi, nguy cơ xung đột ghi/merge conflict, xóa branched workspace khi `kill`); đánh dấu rõ **`PENDING – cần kiểm chứng`** các hành vi thực tế chưa chạy thử trên Windows/repo chưa có commit; giữ `inherit` + File Ownership Lock làm chuẩn mặc định hiện hành. | Mục 1.1, `LIM-05`, Mục 3.1 (điểm 4), **Mục 3.2** |
| **2** | **Quyền thực tế của Worker 3 – Tester / QC** | Ghi `EnableWriteTools: false hoặc chỉ được phép xuất báo cáo vào 05_QC_REPORTS/`, dễ gây hiểu nhầm rằng `EnableWriteTools` hỗ trợ phân quyền ghi theo thư mục. | Nêu rõ giới hạn kỹ thuật (`LIM-08`): `EnableWriteTools` chỉ là cờ nhị phân toàn cục (`true`/`false`), **không có path-level write ACL**. Quy định 2 chế độ: **Chế độ A** (`EnableWriteTools: false`, khóa cứng mức nền tảng, Boss ghi báo cáo vào `05_QC_REPORTS/`) và **Chế độ B** (`EnableWriteTools: true`, chạy test/ghi `05_QC_REPORTS/` kèm 3 lớp kiểm soát thay thế, bắt buộc Boss hậu kiểm `git status`/`git diff` sau mỗi lượt). | Mục 1.1, `LIM-08`, Mục 2.1 (W3), Mục 3.1 (điểm 2), **Mục 3.3** |
| **3** | **Điều kiện điều phối song song và tuần tự** | Chỉ nêu 2 dòng ví dụ ngắn về chạy song song và tuần tự trong Mục 3.1; chưa khóa đủ 4 điều kiện chặn chuyển bước. | Bổ sung **Mục 3.4** tách rõ tiêu chí chạy song song (4 điều kiện bắt buộc) và tuần tự; khóa cứng 4 cổng bàn giao: (1) cấm FE tích hợp khi BE chưa chốt API Contract được Boss xác nhận; (2) cấm Tester kiểm thử khi chưa có phiên bản đầu ra xác định; (3) cấm chuyển bước khi thiếu đầu vào bắt buộc; (4) Boss chịu trách nhiệm xác nhận từng điểm bàn giao. | Mục 3.1 (điểm 3), **Mục 3.4** |
| **4** | **Cơ chế Session Checkpoint & Khôi phục phiên mới** | Mới nhắc chung ở `LIM-02` là đọc lại giao thức khi mở phiên mới; chưa có cấu trúc Checkpoint 9 hạng mục và chưa có quy trình đối chiếu Workspace/`git status`. | Bổ sung **Mục 9** quy định đầy đủ mẫu **Session Checkpoint 9 hạng mục** (Session ID & thời điểm, Phase/Task ID, trạng thái từng Worker, file & phiên bản, `BUG-ID` & lịch sử sửa, kết quả Tester, quyết định duyệt & mục `PENDING`, việc tiếp theo được phép, hành động bị cấm/chờ duyệt) và **Quy trình khôi phục 4 bước** (đọc Checkpoint → đối chiếu Workspace & `git status` → xử lý sai lệch → không tự chạy lại phần đã hoàn thành). | `LIM-01`, `LIM-02`, Mục 3.1 (điểm 1), **Mục 9** |

---

*Hết tài liệu `AI_COLLABORATION_PROTOCOL.md` (`v0.2 – APPROVED WITH CONDITIONS`). Đang dừng lại chờ Owner xác nhận bước tiếp theo.*
