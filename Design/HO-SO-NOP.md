# Hồ sơ đối chiếu tiêu chí GuildHal

| Tiêu chí | Minh chứng trong dự án | Tình trạng |
|---|---|---|
| Giao diện do nhóm thiết kế, có hồ sơ và file nguồn | Thư mục này có mockup SVG chỉnh sửa được cho đăng nhập, đăng ký, kiểm duyệt, đăng/sửa bài, bài cá nhân, bài đã lưu và quản trị. `create_mobile.py` và `generate_extra_screens.js` là nguồn tạo mockup tương ứng. Mã giao diện nằm trong `Views/`, `Content/site.css` và `Scripts/`. | Có hồ sơ kỹ thuật. Việc xác nhận phần do từng thành viên thực hiện cần bằng chứng thật của nhóm, chẳng hạn lịch sử chỉnh sửa Figma, commit hoặc bản nháp có ngày. |
| Responsive | `Content/site.css` điều chỉnh bố cục ở 1250, 760 và 430 px, có menu mở trên mobile và bố cục hồ sơ cho màn hình nhỏ. | Có triển khai. |
| SEO | Layout có tiêu đề, mô tả, canonical, Open Graph và viewport. Có trang chi tiết bài công khai và tuyến `robots.txt`, `sitemap.xml`. Trang tài khoản riêng dùng noindex khi không có canonical. | Có SEO kỹ thuật cơ bản. Khi triển khai công khai, đặt `PublicSiteUrl` và kiểm tra lại theo tên miền thật. |
| Front-End và Back-End | Người dùng có bảng tin, sảnh game, tài khoản, hồ sơ, đăng bài, tương tác và báo cáo. Moderator có hàng đợi báo cáo, kiểm duyệt bài/bình luận và hạn chế tương tác. Admin quản lý game, tag, tài khoản và vai trò. | Có giao diện và xử lý máy chủ cho các luồng nêu trên. |
| Xử lý phía client | Bảng bên dưới nêu yêu cầu từng trang và cách xử lý bằng DOM, sự kiện JavaScript, CSS và Fetch. | Có mã và mô tả. |
| Đối tượng nội tại phía server | `Request` lấy thông tin yêu cầu, `Response` đặt mã HTTP/header, `Session` giữ thông tin phiên, `HttpContext` truy cập danh tính và dữ liệu phiên, `Server.MapPath` xác định đường dẫn lưu ảnh và video. `TempData` chuyển thông báo qua redirect. | Có sử dụng trong controller và bộ lọc phân quyền. |
| Lưu trữ | SQL Server và Entity Framework lưu tài khoản, vai trò, nội dung, danh mục, báo cáo và nhật ký. Ảnh và video tải lên được lưu trong thư mục máy chủ. | SQL Server đáp ứng lựa chọn CSDL của đề. Text file và Application chỉ cần khi bài toán có nhu cầu tương ứng. |
| Xác thực và phân quyền | Forms Authentication, cookie đăng nhập, chống giả mạo biểu mẫu. Bộ lọc `RequireRole` kiểm tra vai trò và trạng thái trong CSDL. Sửa bài kiểm tra quyền sở hữu. Các vai trò gồm Guest, Member, Moderator và Admin. | Có triển khai ở API và giao diện. |
| ASP.NET | `GuildHal.sln`, `GuildHal.csproj`, các Controller C# và View Razor. Dự án ASP.NET MVC chạy trên .NET Framework 4.7.2. | Có mã nguồn. |

## Yêu cầu tương tác phía client

| Trang hoặc chức năng | Yêu cầu và cách xử lý |
|---|---|
| Bảng tin và sảnh game | Bấm menu để đổi sảnh. Ô tìm kiếm đợi người dùng ngừng gõ trước khi gọi API. Đổi cách sắp xếp hoặc bấm xem thêm sẽ tải lại danh sách hoặc nối trang. |
| Thẻ bài viết | Mở rộng nội dung, chọn cảm xúc, lưu bài, mở và gửi bình luận, gửi lý do báo cáo. Sự kiện DOM gọi Fetch rồi cập nhật thẻ hoặc hiển thị thông báo phục vụ thao tác. |
| Đăng nhập, đăng ký, đăng xuất | Đổi tab và bật/tắt hiển thị mật khẩu. Form kiểm tra trường bắt buộc, gửi yêu cầu kèm token, hiển thị lỗi và cập nhật phiên. |
| Quên và đặt lại mật khẩu | Trình duyệt kiểm tra định dạng email, dữ liệu bắt buộc và độ dài mật khẩu. Biểu mẫu gửi lên MVC để kiểm tra token, mật khẩu xác nhận và xử lý email. |
| Đăng và sửa bài | Mở form, kiểm tra dữ liệu nhập, chọn ảnh/video bằng bộ chọn tệp, xem trước bằng URL tạm rồi gửi FormData. Chọn lưu nháp hoặc gửi duyệt bằng hai nút riêng. |
| Bài viết của tôi và Đã lưu | Chuyển phạm vi bảng tin, lấy bài qua API và hiển thị trạng thái hoặc lý do từ chối. |
| Chi tiết bài viết | Trang Razor hiển thị nội dung công khai, liên kết hồ sơ và trình phát video có nút điều khiển của trình duyệt. |
| Hồ sơ thành viên | Chủ hồ sơ chọn và xem trước ảnh đại diện/ảnh bìa từ thiết bị, sửa tiểu sử và gửi form multipart. Khách xem bài công khai của thành viên. |
| Kiểm duyệt | Hiện thao tác theo vai trò, gửi quyết định duyệt hoặc lý do từ chối. Danh sách báo cáo tải theo trang và cập nhật khi ẩn bình luận. |
| Admin Panel | Thêm, sửa, xóa danh mục, quản lý tag, lưu vai trò, khóa và bỏ khóa bằng các form/nút gọi API. Phiên người dùng đọc lại vai trò để cập nhật các thao tác được hiển thị. |

## Phân công 3 thành viên theo mục 2, 3, 4

Hùng phụ trách nhánh tích hợp `main` và làm phần việc riêng trên nhánh `trưởng-nhóm`. Tỷ lệ dưới đây là khối lượng dự kiến. Điền liên kết PR sau khi mỗi thành viên hoàn thành phần việc của mình.

| Người phụ trách | Nhánh | 2. Giao diện | 3. Xử lý client | 4. Xử lý phía server |
|---|---|---|---|---|
| Hùng (trưởng nhóm), **50%** | `trưởng-nhóm` | Bảng tin, sảnh game, đăng/sửa bài, trang chi tiết và Admin Panel | Tìm kiếm, lọc, phân trang, xem trước tệp, lưu nháp/gửi duyệt, duyệt/từ chối và quản trị | API bài viết, lưu media, kiểm duyệt bài, danh mục, tag, vai trò, khóa tài khoản, SEO và tích hợp |
| Kiên, **25%** | `kiên` | Đăng nhập, đăng ký, quên/đặt lại mật khẩu và hồ sơ | Đổi form, hiện mật khẩu, gửi xác thực, chọn và xem trước ảnh hồ sơ | Xác thực, phiên, đặt lại mật khẩu, cập nhật và lưu ảnh hồ sơ |
| Đức Anh, **25%** | `đức-anh` | Cảm xúc, bình luận, lưu bài và báo cáo vi phạm | Gửi/tải bình luận, thả cảm xúc, lưu bài, gửi báo cáo và ẩn bình luận từ hàng đợi | API tương tác, báo cáo, kiểm duyệt bình luận và hạn chế tương tác |

### Hùng (trưởng nhóm) · trưởng-nhóm

- **Mục 2.** `Views/Home/Index.cshtml` — menu game, bảng tin, `postModal`, `adminPanel` và phần danh sách thành viên. `Views/Home/Article.cshtml`, `Views/Shared/_Layout.cshtml` — trang bài và metadata. `Content/site.css` — bố cục chung, responsive, thẻ bài, media và form quản trị. `Design/10-*`, `11-*`, `13-*` và hồ sơ này.
- **Mục 3.** `Scripts/app.js` — `setView`, `loadServerPosts`, `loadGameCategories`, `openModal`, xử lý `postForm` và chọn/xem trước media. Trong `render`, phụ trách bố cục thẻ, trạng thái bài và nút tác giả/kiểm duyệt bài. Phụ trách `refreshAccount` đồng bộ vai trò, `refreshRolePanels`, quản lý danh mục/tag và nút lưu vai trò, khóa/bỏ khóa.
- **Mục 4.** `Controllers/PostsController.cs` — `Index`, `Create`, `Media`, `Review`, `Delete`, `Feature`, `Hide` và các hàm phụ lưu/dọn media. `Controllers/HomeController.cs` — toàn bộ trừ `ProfilePage`. Toàn bộ `Controllers/AdminController.cs`, `App_Start/`, `Global.asax*` và `Models/AccessControl.cs`. Phụ trách `Models/Post.cs`, `Category.cs`, `Tag.cs`, `Role.cs`, cấu hình dự án và các phần còn lại của schema chung. Tích hợp, review và build sau khi gộp PR.

### Kiên · kiên

- **Mục 2.** `Views/Home/Index.cshtml` — `authModal`, nút tài khoản, đăng xuất và liên kết hồ sơ. Toàn bộ `Views/Account/ForgotPassword.cshtml`, `Views/Account/ResetPassword.cshtml`, `Views/Home/Profile.cshtml`. `Content/site.css` — nhóm CSS đăng nhập, mật khẩu và hồ sơ. `Design/07-Dang-nhap-mobile.svg` và `08-Dang-ky-mobile.svg`.
- **Mục 3.** Toàn bộ `Scripts/profile.js`. Trong `Scripts/app.js`, phụ trách `openAuth`, `closeAuth`, `setAuthMode`, gửi biểu mẫu đăng nhập/đăng ký, hiện mật khẩu, đăng xuất và cập nhật thông tin hồ sơ trong `updateAccount`.
- **Mục 4.** Toàn bộ `Controllers/AccountController.cs`, phương thức `ProfilePage` trong `Controllers/HomeController.cs` và `Models/User.cs` cho thông tin tài khoản/hồ sơ. `App_Data/AddUserProfile.sql`, `TestProfile.ps1` và phần cột hồ sơ, dữ liệu giới hạn đăng nhập, đặt lại mật khẩu trong SQL chung.

### Đức Anh · đức-anh

- **Mục 2.** `Views/Home/Index.cshtml` — vùng `moderationReports` và nút `moreReports`. Trong `Scripts/app.js`, phần HTML sinh ra cho nút cảm xúc, khung bình luận và báo cáo. `Content/site.css` — nhóm CSS tương tác, khung bình luận và báo cáo. `Design/09-Kiem-duyet-mobile.svg`.
- **Mục 3.** `Scripts/app.js` — `commentMarkup`, `loadComments`, `updateEngagement`, `openReportForm`, `loadReports` và các sự kiện gửi bình luận, chọn cảm xúc, bookmark, gửi báo cáo và ẩn bình luận. Dùng chung hàm gửi yêu cầu với trưởng nhóm.
- **Mục 4.** `Controllers/PostsController.cs` — chỉ các phương thức `React`, `Bookmark`, `Comment`, `GetComments`, `Report`. Toàn bộ `Controllers/ModerationController.cs`, `Models/Comment.cs`, `Models/Interaction.cs`. Phụ trách các bảng bình luận, cảm xúc, bookmark, báo cáo và cột hạn chế tương tác trong SQL chung.

### Quy ước commit và bằng chứng đóng góp

- Trưởng nhóm phụ trách ghép các thay đổi của `Models/GuildHalContext.cs`, `Migrations/InitialCreate.cs`, `App_Data/CreateDatabase.sql`, `App_Data/UpgradeSecurity.sql` và `GuildHal.csproj`. Hai thành viên đưa phần schema hoặc cấu hình mình thực hiện vào PR để đối chiếu trước khi ghép.
- Với tệp dùng chung, chỉ stage đoạn mình thực hiện bằng `git add -p -- <đường-dẫn-tệp>` và kiểm tra bằng `git diff --cached`. Nếu tệp mới chưa được Git theo dõi, hãy đưa bản nền dùng chung vào `main` trước hoặc thống nhất người tạo tệp trong PR đầu tiên. Các PR sau cập nhật trên nền đã có để tránh ba nhánh cùng thêm một tệp.
- Mỗi thành viên tự commit phần mình thực hiện, push bằng tài khoản GitHub riêng và mở PR vào `main`. Trong PR, ghi rõ tệp/hàm thuộc mục **2, 3, 4**, kết quả kiểm tra và liên kết commit. Trưởng nhóm review và kiểm tra build sau khi tích hợp.

## Kịch bản trình bày

1. Mở mockup SVG và đối chiếu giao diện thật ở desktop và mobile. Đính kèm lịch sử làm việc thật của nhóm nếu cần chứng minh quá trình.
2. Dùng Guest xem bài, tìm kiếm và chuyển sảnh. Dùng Member gửi bài có tệp, bình luận hoặc báo cáo.
3. Dùng Moderator duyệt bài và xử lý báo cáo. Dùng Admin sửa danh mục hoặc đổi vai trò trên tài khoản thử.
4. Mở `robots.txt`, `sitemap.xml` và mã nguồn trang bài viết để chỉ ra canonical và mô tả.
5. Mở `AccountController.cs`, `AccessControl.cs` và `App_Data/CreateDatabase.sql` để trình bày phiên, phân quyền và lưu trữ. Cấu hình triển khai được mô tả trong `App_Data/VanHanh.md`.
