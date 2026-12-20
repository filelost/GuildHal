# Vận hành Guild Game Hub

## Cập nhật cơ sở dữ liệu

Trước khi chạy phiên bản mới với database đã có, sao lưu database rồi chạy `UpgradeSecurity.sql` trên database `GuildHal`. Script có thể chạy nhiều lần. Database tạo mới bằng `CreateDatabase.sql` đã có các bảng và cột cần thiết.

## Email đặt lại mật khẩu

Trong cấu hình triển khai, đặt `PublicSiteUrl` thành địa chỉ HTTPS chính thức (không có dấu `/` cuối) và `ResetMailFrom` thành email gửi hợp lệ. Cấu hình SMTP TLS trong `system.net/mailSettings/smtp` của máy chủ, với thông tin đăng nhập được lưu trong cấu hình bảo mật của môi trường triển khai, không đưa mật khẩu SMTP vào mã nguồn hay Git. Cấu hình DNS và chính sách gửi thư của nhà cung cấp trước khi sử dụng.

Liên kết dùng một lần, hết hạn sau 30 phút; sau khi đổi mật khẩu, phiên đăng nhập cũ không còn hợp lệ. Nếu chưa cấu hình địa chỉ HTTPS và email gửi, trang sẽ báo chưa cấu hình. Cần thử gửi và nhận email thật trên máy chủ SMTP trước khi sử dụng.

## HTTPS và SEO

Triển khai với chứng chỉ TLS hợp lệ và cấu hình IIS chuyển HTTP sang HTTPS. Bản Release yêu cầu cookie bảo mật HTTPS; không dùng cấu hình này qua HTTP. Kiểm tra canonical, `robots.txt` và `sitemap.xml` với tên miền thật, sau đó đăng ký sitemap với công cụ quản trị tìm kiếm. Kiểm tra lại giao diện và khả năng truy cập trên thiết bị thật trước khi phát hành.

## Sao lưu

Lập lịch sao lưu SQL Server ra ổ lưu trữ riêng bằng công cụ quản trị SQL Server, đồng thời sao lưu thư mục `Content/ProfileImages` cùng thời điểm. Giới hạn quyền truy cập bản sao lưu, giữ bản sao ở vị trí khác và định kỳ thử khôi phục cả hai phần trên máy thử nghiệm. Không đặt bản sao lưu trong thư mục web công khai. Khi thay ảnh, ứng dụng chỉ xóa tệp ảnh do ứng dụng tạo khi không còn hồ sơ nào tham chiếu.

## Giám sát

Bảng `SecurityAudit` ghi thao tác quản trị/kiểm duyệt thành công, không ghi mật khẩu. Bảng `LoginAttempts` phục vụ giới hạn đăng nhập và yêu cầu đặt lại mật khẩu. Cần theo dõi lỗi ứng dụng, dung lượng lưu trữ và sao lưu; với nhiều máy chủ cần cấu hình khóa máy chủ, phiên và bộ nhớ lưu tệp dùng chung, đồng thời rà soát giới hạn đăng nhập theo hạ tầng proxy thực tế.
