-- Idempotent seed for the public demo feed. Also included at the end of CreateDatabase.sql.
SET NOCOUNT ON;
IF NOT EXISTS (SELECT 1 FROM dbo.Posts WHERE Title=N'Mẹo giữ site hiệu quả khi chơi Sentinel trên Ascent' AND Author=N'Hà Phương' AND AuthorId IS NULL)
BEGIN
    INSERT dbo.Posts (Title, Body, Category, CategoryId, ImageUrl, Author, AuthorRole, AvatarUrl, Likes, Comments, CreatedAt, Status, RejectReason, ApprovedBy, AuthorId, UpdatedAt, IsFeatured)
    VALUES (N'Mẹo giữ site hiệu quả khi chơi Sentinel trên Ascent', N'Mình tổng hợp vài setup Cypher dễ áp dụng cho rank đơn: đặt camera lấy thông tin sớm, giữ tripwire cho đường flank và đừng vội lộ vị trí sau khi có first pick. Có clip minh họa trong bài nhé...', N'Valorant', (SELECT Id FROM dbo.Categories WHERE GameName=N'Valorant'), N'https://images.unsplash.com/photo-1542751371-adc38448a05e?auto=format&fit=crop&w=500&q=80', N'Hà Phương', N'Valorant · Ascendant', N'https://i.pravatar.cc/80?img=12', 0, 0, DATEADD(SECOND, -0, SYSUTCDATETIME()), 'Published', NULL, NULL, NULL, DATEADD(SECOND, -0, SYSUTCDATETIME()), 1);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.Posts WHERE Title=N'Delta Force: chia sẻ loadout dễ dùng cho người mới vào chiến trường' AND Author=N'Đức Anh' AND AuthorId IS NULL)
BEGIN
    INSERT dbo.Posts (Title, Body, Category, CategoryId, ImageUrl, Author, AuthorRole, AvatarUrl, Likes, Comments, CreatedAt, Status, RejectReason, ApprovedBy, AuthorId, UpdatedAt, IsFeatured)
    VALUES (N'Delta Force: chia sẻ loadout dễ dùng cho người mới vào chiến trường', N'Mình đang thử các cấu hình súng cân bằng cho giao tranh tầm trung. Bài viết ghi lại phụ kiện, cách kiểm soát độ giật, vai trò từng class và vài lưu ý khi phối hợp cùng squad — mọi người góp ý thêm nhé.', N'Delta Force', (SELECT Id FROM dbo.Categories WHERE GameName=N'Delta Force'), N'https://images.unsplash.com/photo-1511512578047-dfb367046420?auto=format&fit=crop&w=500&q=80', N'Đức Anh', N'Delta Force · Trinh sát', N'https://i.pravatar.cc/80?img=15', 0, 0, DATEADD(SECOND, -1, SYSUTCDATETIME()), 'Published', NULL, NULL, NULL, DATEADD(SECOND, -1, SYSUTCDATETIME()), 1);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.Posts WHERE Title=N'Tổng hợp thay đổi meta đi rừng trong bản cập nhật mới' AND Author=N'Quang Minh' AND AuthorId IS NULL)
BEGIN
    INSERT dbo.Posts (Title, Body, Category, CategoryId, ImageUrl, Author, AuthorRole, AvatarUrl, Likes, Comments, CreatedAt, Status, RejectReason, ApprovedBy, AuthorId, UpdatedAt, IsFeatured)
    VALUES (N'Tổng hợp thay đổi meta đi rừng trong bản cập nhật mới', N'Sau vài trận thử nghiệm, mình thấy các tướng dọn rừng nhanh đang có lợi thế rõ rệt. Bài này có danh sách lựa chọn ổn định, thứ tự vòng rừng và lúc nào nên đổi mục tiêu sang Rồng hoặc Sứ Giả...', N'Liên Minh', (SELECT Id FROM dbo.Categories WHERE GameName=N'Liên Minh'), N'https://images.unsplash.com/photo-1511512578047-dfb367046420?auto=format&fit=crop&w=500&q=80', N'Quang Minh', N'Liên Minh · Kim Cương', N'https://i.pravatar.cc/80?img=32', 0, 0, DATEADD(SECOND, -2, SYSUTCDATETIME()), 'Published', NULL, NULL, NULL, DATEADD(SECOND, -2, SYSUTCDATETIME()), 1);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.Posts WHERE Title=N'Đội hình F2P vượt La Hoàn: cách xoay kỹ năng dễ nhớ' AND Author=N'Lan Anh' AND AuthorId IS NULL)
BEGIN
    INSERT dbo.Posts (Title, Body, Category, CategoryId, ImageUrl, Author, AuthorRole, AvatarUrl, Likes, Comments, CreatedAt, Status, RejectReason, ApprovedBy, AuthorId, UpdatedAt, IsFeatured)
    VALUES (N'Đội hình F2P vượt La Hoàn: cách xoay kỹ năng dễ nhớ', N'Mình chia sẻ đội hình không cần nhân vật giới hạn và thứ tự xoay kỹ năng cho từng nửa. Nếu thiếu một nhân vật, mình cũng ghi sẵn phương án thay thế để mọi người dễ thử...', N'Genshin Impact', (SELECT Id FROM dbo.Categories WHERE GameName=N'Genshin Impact'), N'https://images.unsplash.com/photo-1518709268805-4e9042af9f23?auto=format&fit=crop&w=500&q=80', N'Lan Anh', N'Genshin Impact · AR 60', N'https://i.pravatar.cc/80?img=5', 0, 0, DATEADD(SECOND, -3, SYSUTCDATETIME()), 'Published', NULL, NULL, NULL, DATEADD(SECOND, -3, SYSUTCDATETIME()), 0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.Posts WHERE Title=N'Tìm squad chơi tối cuối tuần — mic vui vẻ, ưu tiên teamwork' AND Author=N'Bảo Ngọc' AND AuthorId IS NULL)
BEGIN
    INSERT dbo.Posts (Title, Body, Category, CategoryId, ImageUrl, Author, AuthorRole, AvatarUrl, Likes, Comments, CreatedAt, Status, RejectReason, ApprovedBy, AuthorId, UpdatedAt, IsFeatured)
    VALUES (N'Tìm squad chơi tối cuối tuần — mic vui vẻ, ưu tiên teamwork', N'Bọn mình thường chơi từ 20:30, thích call thông tin rõ và hỗ trợ nhau hơn là try-hard. Còn thiếu một người chơi support hoặc scout; để lại khu vực và giờ online nếu muốn ghép đội...', N'PUBG', (SELECT Id FROM dbo.Categories WHERE GameName=N'PUBG'), N'https://images.unsplash.com/photo-1560253023-3ec5d502959f?auto=format&fit=crop&w=500&q=80', N'Bảo Ngọc', N'PUBG · Squad finder', N'https://i.pravatar.cc/80?img=44', 0, 0, DATEADD(SECOND, -4, SYSUTCDATETIME()), 'Published', NULL, NULL, NULL, DATEADD(SECOND, -4, SYSUTCDATETIME()), 0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.Posts WHERE Title=N'Đột kích: chia vai squad 4 người để chiếm mục tiêu nhanh' AND Author=N'Minh Khoa' AND AuthorId IS NULL)
BEGIN
    INSERT dbo.Posts (Title, Body, Category, CategoryId, ImageUrl, Author, AuthorRole, AvatarUrl, Likes, Comments, CreatedAt, Status, RejectReason, ApprovedBy, AuthorId, UpdatedAt, IsFeatured)
    VALUES (N'Đột kích: chia vai squad 4 người để chiếm mục tiêu nhanh', N'Đội hình mình hay dùng gồm trinh sát mở góc, công binh phá tuyến, hỗ trợ giữ nhịp và y tế bám đội. Chia sẻ thêm cách call hướng tiến công và xử lý khi bị kẹp hai đầu.', N'Delta Force', (SELECT Id FROM dbo.Categories WHERE GameName=N'Delta Force'), N'https://images.unsplash.com/photo-1542751371-adc38448a05e?auto=format&fit=crop&w=500&q=80', N'Minh Khoa', N'Delta Force · Đột kích', N'https://i.pravatar.cc/80?img=60', 0, 0, DATEADD(SECOND, -5, SYSUTCDATETIME()), 'Published', NULL, NULL, NULL, DATEADD(SECOND, -5, SYSUTCDATETIME()), 1);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.Posts WHERE Title=N'Cách phối hợp smoke và flash khi retake site' AND Author=N'Thu Trang' AND AuthorId IS NULL)
BEGIN
    INSERT dbo.Posts (Title, Body, Category, CategoryId, ImageUrl, Author, AuthorRole, AvatarUrl, Likes, Comments, CreatedAt, Status, RejectReason, ApprovedBy, AuthorId, UpdatedAt, IsFeatured)
    VALUES (N'Cách phối hợp smoke và flash khi retake site', N'Đừng ném toàn bộ kỹ năng cùng lúc. Chờ đồng đội sẵn sàng, smoke đường nhìn dài trước rồi mới dùng flash để tạo khoảng trống cho người vào site. Có vài tình huống mẫu trong bài.', N'Valorant', (SELECT Id FROM dbo.Categories WHERE GameName=N'Valorant'), N'https://images.unsplash.com/photo-1493711662062-fa541adb3fc8?auto=format&fit=crop&w=500&q=80', N'Thu Trang', N'Valorant · Controller', N'https://i.pravatar.cc/80?img=47', 0, 0, DATEADD(SECOND, -6, SYSUTCDATETIME()), 'Published', NULL, NULL, NULL, DATEADD(SECOND, -6, SYSUTCDATETIME()), 0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.Posts WHERE Title=N'Kiểm soát tầm nhìn trước Rồng: checklist cho cả đội' AND Author=N'Hoàng Long' AND AuthorId IS NULL)
BEGIN
    INSERT dbo.Posts (Title, Body, Category, CategoryId, ImageUrl, Author, AuthorRole, AvatarUrl, Likes, Comments, CreatedAt, Status, RejectReason, ApprovedBy, AuthorId, UpdatedAt, IsFeatured)
    VALUES (N'Kiểm soát tầm nhìn trước Rồng: checklist cho cả đội', N'Đẩy lính trước khi vào sông, cắm mắt ở lối vào rừng và giữ máy quét cho nhịp giao tranh. Mình ghi lại checklist ngắn để cả đội phối hợp mục tiêu đỡ rối hơn.', N'Liên Minh', (SELECT Id FROM dbo.Categories WHERE GameName=N'Liên Minh'), N'https://images.unsplash.com/photo-1511512578047-dfb367046420?auto=format&fit=crop&w=500&q=80', N'Hoàng Long', N'Liên Minh · Hỗ trợ', N'https://i.pravatar.cc/80?img=13', 0, 0, DATEADD(SECOND, -7, SYSUTCDATETIME()), 'Published', NULL, NULL, NULL, DATEADD(SECOND, -7, SYSUTCDATETIME()), 0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.Posts WHERE Title=N'Gợi ý đội hình dễ ghép cho người mới khám phá Teyvat' AND Author=N'Gia Hân' AND AuthorId IS NULL)
BEGIN
    INSERT dbo.Posts (Title, Body, Category, CategoryId, ImageUrl, Author, AuthorRole, AvatarUrl, Likes, Comments, CreatedAt, Status, RejectReason, ApprovedBy, AuthorId, UpdatedAt, IsFeatured)
    VALUES (N'Gợi ý đội hình dễ ghép cho người mới khám phá Teyvat', N'Một đội hình cân bằng có thể đi xa mà không cần đủ nhân vật giới hạn: chọn một chủ lực, nhân vật hỗ trợ phản ứng, hồi phục và một vị trí linh hoạt theo nguyên tố của khu vực.', N'Genshin Impact', (SELECT Id FROM dbo.Categories WHERE GameName=N'Genshin Impact'), N'https://images.unsplash.com/photo-1518709268805-4e9042af9f23?auto=format&fit=crop&w=500&q=80', N'Gia Hân', N'Genshin Impact · Nhà Lữ Hành', N'https://i.pravatar.cc/80?img=25', 0, 0, DATEADD(SECOND, -8, SYSUTCDATETIME()), 'Published', NULL, NULL, NULL, DATEADD(SECOND, -8, SYSUTCDATETIME()), 0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.Posts WHERE Title=N'Chọn điểm đáp an toàn và xoay bo cùng squad' AND Author=N'Tuấn Vũ' AND AuthorId IS NULL)
BEGIN
    INSERT dbo.Posts (Title, Body, Category, CategoryId, ImageUrl, Author, AuthorRole, AvatarUrl, Likes, Comments, CreatedAt, Status, RejectReason, ApprovedBy, AuthorId, UpdatedAt, IsFeatured)
    VALUES (N'Chọn điểm đáp an toàn và xoay bo cùng squad', N'Nếu muốn giữ quân số đến cuối trận, hãy thống nhất điểm đáp phụ, loot theo cụm nhỏ và di chuyển sớm khi vòng bo bất lợi. Bản đồ tuyến đường gợi ý ở trong bài.', N'PUBG', (SELECT Id FROM dbo.Categories WHERE GameName=N'PUBG'), N'https://images.unsplash.com/photo-1560253023-3ec5d502959f?auto=format&fit=crop&w=500&q=80', N'Tuấn Vũ', N'PUBG · IGL', N'https://i.pravatar.cc/80?img=68', 0, 0, DATEADD(SECOND, -9, SYSUTCDATETIME()), 'Published', NULL, NULL, NULL, DATEADD(SECOND, -9, SYSUTCDATETIME()), 0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.Posts WHERE Title=N'Cuối tuần này chơi gì? Rủ nhau lập party khám phá game mới' AND Author=N'Ngọc Mai' AND AuthorId IS NULL)
BEGIN
    INSERT dbo.Posts (Title, Body, Category, CategoryId, ImageUrl, Author, AuthorRole, AvatarUrl, Likes, Comments, CreatedAt, Status, RejectReason, ApprovedBy, AuthorId, UpdatedAt, IsFeatured)
    VALUES (N'Cuối tuần này chơi gì? Rủ nhau lập party khám phá game mới', N'Mở chủ đề để mọi người giới thiệu game co-op, chia sẻ lịch chơi và tìm thêm đồng đội. Để lại nền tảng, khung giờ online và phong cách chơi bạn thích nhé.', N'Game khác', (SELECT Id FROM dbo.Categories WHERE GameName=N'Game khác'), N'https://images.unsplash.com/photo-1493711662062-fa541adb3fc8?auto=format&fit=crop&w=500&q=80', N'Ngọc Mai', N'Cộng đồng · Tin game', N'https://i.pravatar.cc/80?img=49', 0, 0, DATEADD(SECOND, -10, SYSUTCDATETIME()), 'Published', NULL, NULL, NULL, DATEADD(SECOND, -10, SYSUTCDATETIME()), 0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.Posts WHERE Title=N'Mẹo giữ tuyến và hồi sinh đồng đội khi giao tranh kéo dài' AND Author=N'Phúc Nguyễn' AND AuthorId IS NULL)
BEGIN
    INSERT dbo.Posts (Title, Body, Category, CategoryId, ImageUrl, Author, AuthorRole, AvatarUrl, Likes, Comments, CreatedAt, Status, RejectReason, ApprovedBy, AuthorId, UpdatedAt, IsFeatured)
    VALUES (N'Mẹo giữ tuyến và hồi sinh đồng đội khi giao tranh kéo dài', N'Đừng tách quá xa medic của đội. Mình chia sẻ cách chọn vị trí hồi sinh an toàn, dùng smoke che góc bắn và giữ một người quan sát sườn khi cả đội đang chiếm điểm.', N'Delta Force', (SELECT Id FROM dbo.Categories WHERE GameName=N'Delta Force'), N'https://images.unsplash.com/photo-1542751371-adc38448a05e?auto=format&fit=crop&w=500&q=80', N'Phúc Nguyễn', N'Delta Force · Hậu cần', N'https://i.pravatar.cc/80?img=11', 0, 0, DATEADD(SECOND, -11, SYSUTCDATETIME()), 'Published', NULL, NULL, NULL, DATEADD(SECOND, -11, SYSUTCDATETIME()), 0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.Posts WHERE Title=N'Call thông tin ngắn gọn để cả đội phản ứng nhanh hơn' AND Author=N'Khánh Linh' AND AuthorId IS NULL)
BEGIN
    INSERT dbo.Posts (Title, Body, Category, CategoryId, ImageUrl, Author, AuthorRole, AvatarUrl, Likes, Comments, CreatedAt, Status, RejectReason, ApprovedBy, AuthorId, UpdatedAt, IsFeatured)
    VALUES (N'Call thông tin ngắn gọn để cả đội phản ứng nhanh hơn', N'Một call hữu ích nên có vị trí, số lượng và hướng di chuyển. Ghi lại vài mẫu call dễ nhớ cho lúc retake, giữ site và khi cần xoay nhanh sang khu vực khác.', N'Valorant', (SELECT Id FROM dbo.Categories WHERE GameName=N'Valorant'), N'https://images.unsplash.com/photo-1493711662062-fa541adb3fc8?auto=format&fit=crop&w=500&q=80', N'Khánh Linh', N'Valorant · Initiator', N'https://i.pravatar.cc/80?img=45', 0, 0, DATEADD(SECOND, -12, SYSUTCDATETIME()), 'Published', NULL, NULL, NULL, DATEADD(SECOND, -12, SYSUTCDATETIME()), 0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.Posts WHERE Title=N'Bộ quy tắc call xe và di chuyển bo cho người chơi mới' AND Author=N'Đình Bảo' AND AuthorId IS NULL)
BEGIN
    INSERT dbo.Posts (Title, Body, Category, CategoryId, ImageUrl, Author, AuthorRole, AvatarUrl, Likes, Comments, CreatedAt, Status, RejectReason, ApprovedBy, AuthorId, UpdatedAt, IsFeatured)
    VALUES (N'Bộ quy tắc call xe và di chuyển bo cho người chơi mới', N'Thống nhất ai lái xe, ai quan sát và điểm dừng kế tiếp trước khi xuất phát. Đội mình tổng hợp các quy tắc đơn giản để hạn chế bị bất ngờ khi vào bo.', N'PUBG', (SELECT Id FROM dbo.Categories WHERE GameName=N'PUBG'), N'https://images.unsplash.com/photo-1560253023-3ec5d502959f?auto=format&fit=crop&w=500&q=80', N'Đình Bảo', N'PUBG · Scout', N'https://i.pravatar.cc/80?img=59', 0, 0, DATEADD(SECOND, -13, SYSUTCDATETIME()), 'Published', NULL, NULL, NULL, DATEADD(SECOND, -13, SYSUTCDATETIME()), 0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.Posts WHERE Title=N'Rủ bạn đi farm nguyên liệu và đánh boss tuần' AND Author=N'Yến Nhi' AND AuthorId IS NULL)
BEGIN
    INSERT dbo.Posts (Title, Body, Category, CategoryId, ImageUrl, Author, AuthorRole, AvatarUrl, Likes, Comments, CreatedAt, Status, RejectReason, ApprovedBy, AuthorId, UpdatedAt, IsFeatured)
    VALUES (N'Rủ bạn đi farm nguyên liệu và đánh boss tuần', N'Mình lập nhóm co-op thân thiện, hỗ trợ người mới farm nguyên liệu nâng cấp nhân vật. Để lại UID trong phần bình luận của bài trên website sau khi đăng nhập nhé.', N'Genshin Impact', (SELECT Id FROM dbo.Categories WHERE GameName=N'Genshin Impact'), N'https://images.unsplash.com/photo-1518709268805-4e9042af9f23?auto=format&fit=crop&w=500&q=80', N'Yến Nhi', N'Genshin Impact · Co-op', N'https://i.pravatar.cc/80?img=24', 0, 0, DATEADD(SECOND, -14, SYSUTCDATETIME()), 'Published', NULL, NULL, NULL, DATEADD(SECOND, -14, SYSUTCDATETIME()), 0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.Posts WHERE Title=N'Đọc bản đồ nhỏ và phối hợp dịch chuyển trong giao tranh' AND Author=N'Trọng Phạm' AND AuthorId IS NULL)
BEGIN
    INSERT dbo.Posts (Title, Body, Category, CategoryId, ImageUrl, Author, AuthorRole, AvatarUrl, Likes, Comments, CreatedAt, Status, RejectReason, ApprovedBy, AuthorId, UpdatedAt, IsFeatured)
    VALUES (N'Đọc bản đồ nhỏ và phối hợp dịch chuyển trong giao tranh', N'Hãy để ý lính ở hai cánh trước khi gọi giao tranh. Bài này ghi lại vài dấu hiệu nên mở giao tranh, lúc cần nhường mục tiêu và cách báo dịch chuyển cho đồng đội.', N'Liên Minh', (SELECT Id FROM dbo.Categories WHERE GameName=N'Liên Minh'), N'https://images.unsplash.com/photo-1511512578047-dfb367046420?auto=format&fit=crop&w=500&q=80', N'Trọng Phạm', N'Liên Minh · Đường trên', N'https://i.pravatar.cc/80?img=70', 0, 0, DATEADD(SECOND, -15, SYSUTCDATETIME()), 'Published', NULL, NULL, NULL, DATEADD(SECOND, -15, SYSUTCDATETIME()), 0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.Posts WHERE Title=N'Danh sách party tối nay: tìm người chơi vui vẻ, tôn trọng nhau' AND Author=N'Mai Anh' AND AuthorId IS NULL)
BEGIN
    INSERT dbo.Posts (Title, Body, Category, CategoryId, ImageUrl, Author, AuthorRole, AvatarUrl, Likes, Comments, CreatedAt, Status, RejectReason, ApprovedBy, AuthorId, UpdatedAt, IsFeatured)
    VALUES (N'Danh sách party tối nay: tìm người chơi vui vẻ, tôn trọng nhau', N'Bạn đang tìm nhóm chơi không toxic? Chia sẻ game, nền tảng và khung giờ để kết nối với thành viên cùng sở thích. Cộng đồng ưu tiên giao tiếp lịch sự và chơi vui.', N'Game khác', (SELECT Id FROM dbo.Categories WHERE GameName=N'Game khác'), N'https://images.unsplash.com/photo-1493711662062-fa541adb3fc8?auto=format&fit=crop&w=500&q=80', N'Mai Anh', N'Cộng đồng · Tìm đồng đội', N'https://i.pravatar.cc/80?img=38', 0, 0, DATEADD(SECOND, -16, SYSUTCDATETIME()), 'Published', NULL, NULL, NULL, DATEADD(SECOND, -16, SYSUTCDATETIME()), 0);
END;
