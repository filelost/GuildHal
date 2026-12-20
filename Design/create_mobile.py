from pathlib import Path
from html import escape

out = Path(__file__).parent
def rect(x,y,w,h,fill='#1B2921',r=12):
    return f'<rect x="{x}" y="{y}" width="{w}" height="{h}" rx="{r}" fill="{fill}"/>'
def txt(x,y,s,size=14,color='#F3F1E7',weight=400):
    return f'<text x="{x}" y="{y}" font-family="Roboto,Arial" font-size="{size}" font-weight="{weight}" fill="{color}">{escape(s)}</text>'
def group(name,body): return f'<g id="{name}">{body}</g>'
def button(y,label,primary=True):
    return group('Button-'+label,rect(24,y,342,48,'#D4BA72' if primary else '#26382D')+txt(195,y+30,label,14,'#142018' if primary else '#F3F1E7',700).replace('x="195"','x="195" text-anchor="middle"'))
def field(y,label,placeholder,password=False):
    return group('Input-'+label,txt(24,y,label,13,'#B9C5BB')+rect(24,y+12,342,48)+txt(40,y+42,placeholder,14,'#8E9F93')+(txt(316,y+42,'Hiện',12,'#D4BA72',700) if password else ''))
def base(title,subtitle):
    return rect(0,0,390,844,'#101A15',24)+txt(24,30,'9:41',12,weight=700)+txt(306,30,'▮ ▮ ▰',12)+txt(24,84,'GUILD / GAME HUB',13,'#D4BA72',700)+txt(24,155,title,30,weight=700)+txt(24,185,subtitle,13,'#A7B7AA')
screens={}
screens['07-Dang-nhap-mobile']=base('Chào mừng trở lại','Đăng nhập để kết nối cùng đồng đội.')+field(245,'Email','ban@email.com')+field(345,'Mật khẩu','••••••••',True)+txt(24,445,'□  Ghi nhớ đăng nhập',13)+txt(252,445,'Quên mật khẩu?',12,'#D4BA72')+button(480,'Đăng nhập')+txt(82,570,'Chưa có tài khoản?',13,'#A7B7AA')+txt(207,570,'Đăng ký ngay',13,'#D4BA72',700)+button(695,'← Quay về bảng tin',False)+txt(24,805,'Cùng chơi. Cùng chia sẻ. Cùng tiến bộ.',12,'#829588')
screens['08-Dang-ky-mobile']=base('Gia nhập Guild','Tạo tài khoản, bắt đầu hành trình của bạn.')+field(225,'Tên hiển thị','Tên game thủ của bạn')+field(320,'Email','ban@email.com')+field(415,'Mật khẩu','Ít nhất 8 ký tự',True)+txt(24,510,'□  Tôi đồng ý điều khoản cộng đồng',12,'#A7B7AA')+button(545,'Tạo tài khoản')+txt(85,630,'Đã có tài khoản?',13,'#A7B7AA')+txt(198,630,'Đăng nhập',13,'#D4BA72',700)+button(695,'← Quay về bảng tin',False)
body=base('Kiểm duyệt','MODERATOR · Quản lý nội dung cộng đồng')+rect(24,215,164,75)+txt(40,241,'CHỜ DUYỆT',11,'#A7B7AA')+txt(40,273,'12',26,'#D4BA72',700)+rect(202,215,164,75)+txt(218,241,'ĐÃ DUYỆT HÔM NAY',10,'#A7B7AA')+txt(218,273,'28',26,weight=700)+txt(24,325,'Hàng đợi bài viết',18,weight=700)+txt(264,325,'Tất cả game ⌄',12,'#D4BA72')
for i,(game,title,author) in enumerate([('Delta Force','Loadout M4A1 cho người mới','Hoàng Nguyễn'),('Valorant','Cách giữ site hiệu quả','Minh Anh'),('Liên Minh','Meta đi rừng mùa mới','Quang Minh')]):
    y=345+i*130
    body+=group('Review-card-'+str(i),rect(24,y,342,116)+txt(40,y+23,game,11,'#D4BA72',700)+txt(40,y+49,title,15,weight=700)+txt(40,y+71,author+' · Chờ duyệt',11,'#A7B7AA')+group('Button-Approve',rect(40,y+82,140,26,'#D4BA72',7)+txt(87,y+100,'Duyệt',12,'#142018',700))+group('Button-Reject',rect(193,y+82,155,26,'#3D2B2B',7)+txt(242,y+100,'Từ chối',12,'#E2AAA4',700)))
body+=button(755,'← Quay về bảng tin',False)
screens['09-Kiem-duyet-mobile']=body
for name,body in screens.items():
    svg='<svg xmlns="http://www.w3.org/2000/svg" width="390" height="844" viewBox="0 0 390 844">'+group(name,body)+'</svg>'
    (out/(name+'.svg')).write_text(svg,encoding='utf-8')
print('\n'.join(str(out/(name+'.svg')) for name in screens))
