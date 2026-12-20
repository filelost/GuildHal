(function () {
    var savedLocalPosts = read('guild.posts', []);
    var localPosts = savedLocalPosts.filter(function (post) { return !/^p\d+$/.test(String(post.id)); });
    var posts = localPosts;
    var likes = read('guild.likes', []);
    var saved = read('guild.saved', []);
    var demoLikes = read('guild.demoLikes', []);
    var demoComments = read('guild.demoComments', {});
    var demoReactions = read('guild.demoReactions', {});
    var followingAuthors = read('guild.followingAuthors', []);
    var demoReports = read('guild.demoReports', []);
    var reactionInfo = { Like:{icon:'👍',label:'Thích'}, Love:{icon:'❤️',label:'Yêu thích'}, Haha:{icon:'😂',label:'Haha'}, Wow:{icon:'😮',label:'Wow'}, Sad:{icon:'😢',label:'Buồn'}, Angry:{icon:'😡',label:'Phẫn nộ'} };
    var view = 'common', categoryFilter = '', searchTerm = '', sortMode = 'recent';
    var postsPage = 1, postsRequest = 0, searchTimer;
    var list = document.getElementById('postsList'), modal = document.getElementById('postModal'), toastTimer;
    var appShell = document.querySelector('.app-shell');
    var nativeFetch = window.fetch.bind(window);
    window.fetch = function (input, init) {
        return nativeFetch(input, init).then(function (response) {
            if (response.status === 500) {
                response.clone().text().then(function (body) {
                    if (/provided anti-forgery token was meant for user/i.test(body)) window.location.reload();
                });
            }
            return response;
        });
    };
    var postsUrl = appShell.getAttribute('data-posts-url'), createPostUrl = appShell.getAttribute('data-create-post-url');
    var authUrls = { status: appShell.getAttribute('data-account-status-url'), login: appShell.getAttribute('data-login-url'), register: appShell.getAttribute('data-register-url'), logout: appShell.getAttribute('data-logout-url') };
    var currentUser = null, currentRole = 'Guest', currentUserId = null, authMode = 'login', editingPostId = null, pendingAuthAction = null;
    var authModal = document.getElementById('authModal');
    var postMedia = document.getElementById('postMedia');
    var postMediaPreview = document.getElementById('postMediaPreview');
    var postMediaObjectUrl = null;
    var originalPostMedia = null;
    function postMediaMarkup(src, video) {
        return video
            ? '<video class="post-image" src="' + escapeHtml(src) + '" controls playsinline preload="metadata" aria-label="Video minh họa"></video>'
            : '<img class="post-image" src="' + escapeHtml(src) + '" alt="Ảnh minh họa bài viết">';
    }
    function showOriginalMedia() {
        postMediaPreview.innerHTML = originalPostMedia && originalPostMedia.image
            ? postMediaMarkup(originalPostMedia.image, originalPostMedia.isVideo) : '';
    }
    function clearMediaPreviewUrl() {
        if (postMediaObjectUrl) URL.revokeObjectURL(postMediaObjectUrl);
        postMediaObjectUrl = null;
    }
    function resetPostMedia(post) {
        clearMediaPreviewUrl();
        originalPostMedia = post || null;
        postMedia.value = '';
        showOriginalMedia();
    }
    postMedia.addEventListener('change', function () {
        clearMediaPreviewUrl();
        var file = postMedia.files[0];
        var error = document.getElementById('postError');
        error.textContent = '';
        if (!file) { showOriginalMedia(); return; }
        if (!/\.(jpe?g|png|mp4)$/i.test(file.name) || !file.size || file.size > 10 * 1024 * 1024) {
            postMedia.value = '';
            showOriginalMedia();
            error.textContent = 'Chọn ảnh JPEG, PNG hoặc video MP4 hợp lệ, tối đa 10 MB.';
            return;
        }
        postMediaObjectUrl = URL.createObjectURL(file);
        postMediaPreview.innerHTML = postMediaMarkup(postMediaObjectUrl, /\.mp4$/i.test(file.name));
    });
    var menuToggle = document.getElementById('mobileMenuToggle'), mainNav = document.getElementById('mainNav');
    function closeMobileMenu() { mainNav.classList.remove('mobile-open'); menuToggle.setAttribute('aria-expanded', 'false'); }
    menuToggle.addEventListener('click', function () { var open = mainNav.classList.toggle('mobile-open'); menuToggle.setAttribute('aria-expanded', String(open)); });
    mainNav.addEventListener('click', function (event) { if (event.target.closest('a')) closeMobileMenu(); });
    document.addEventListener('keydown', function (event) { if (event.key === 'Escape' && mainNav.classList.contains('mobile-open')) { closeMobileMenu(); menuToggle.focus(); } });
    function updateAccount(user) {
        currentUser = user && user.authenticated ? user : null;
        currentRole = currentUser ? (user.role || 'Member') : 'Guest';
        currentUserId = currentUser ? user.userId : null;
        var label = currentUser ? (currentUser.displayName || currentUser.name) : 'Khách';
        document.getElementById('accountBtn').textContent = currentUser ? label : 'Đăng nhập';
        document.getElementById('profileName').textContent = label;
        var profileAvatar = document.getElementById('profileAvatar');
        profileAvatar.src = currentUser && currentUser.avatar ? currentUser.avatar : 'https://i.pravatar.cc/80?img=47';
        var composerAvatar = document.querySelector('.composer .avatar');
        if (composerAvatar) composerAvatar.src = profileAvatar.src;
        document.getElementById('profileRole').textContent = { Admin: 'Quản trị viên', Moderator: 'Kiểm duyệt viên', Member: 'Thành viên' }[currentRole] || 'Chưa đăng nhập';
        document.getElementById('logoutBtn').hidden = !currentUser;
        document.getElementById('accountBtn').classList.toggle('signed-in', !!currentUser);
        document.getElementById('openComposer').hidden = !currentUser;
        document.getElementById('writeBtn').hidden = !currentUser;
        var adminLink = document.getElementById('adminPanelLink'); if (adminLink) adminLink.hidden = currentRole !== 'Admin';
        var profileLink = document.getElementById('myProfileLink');
        profileLink.hidden = !currentUser || !currentUserId;
        if (currentUserId) profileLink.href = appShell.getAttribute('data-article-base').replace(/bai-viet\/$/, 'thanh-vien/') + encodeURIComponent(currentUserId);
        document.getElementById('adminPanelBtn').hidden = currentRole !== 'Admin';
        document.getElementById('memberManageBtn').hidden = currentRole !== 'Moderator' && currentRole !== 'Admin';
        if ((view === 'admin' && currentRole !== 'Admin') || (view === 'members' && currentRole !== 'Moderator' && currentRole !== 'Admin')) setView('common', 'Sảnh chung');
        refreshRolePanels();
        render();
    }
    var accountRefreshPending = false;
    function refreshAccount() {
        if (accountRefreshPending) return;
        accountRefreshPending = true;
        fetch(authUrls.status, { cache: 'no-store', headers: { 'Accept': 'application/json' } })
            .then(function (response) { if (!response.ok) throw new Error(); return response.json(); })
            .then(function (user) {
                var nextRole = user.authenticated ? user.role : 'Guest';
                var nextId = user.authenticated ? user.userId : null;
                if (nextRole === currentRole && nextId === currentUserId) return;
                ++postsRequest;
                posts = [];
                document.getElementById('moderationReports').replaceChildren();
                document.getElementById('managedUsers').replaceChildren();
                updateAccount(user);
                if (view !== 'admin' && view !== 'members') loadServerPosts();
            })
            .catch(function () {})
            .finally(function () { accountRefreshPending = false; });
    }
    function openAuth(mode, action) {
        pendingAuthAction = action || null;
        setAuthMode(mode || 'login'); document.getElementById('authError').textContent = '';
        authModal.classList.add('open'); authModal.setAttribute('aria-hidden', 'false');
        setTimeout(function () { document.getElementById('authEmail').focus(); }, 40);
    }
    function closeAuth() { authModal.classList.remove('open'); authModal.setAttribute('aria-hidden', 'true'); }
    function setAuthMode(mode) {
        authMode = mode;
        document.querySelectorAll('.auth-tab').forEach(function (tab) { tab.classList.toggle('active', tab.dataset.authMode === mode); });
        document.getElementById('authTitle').textContent = mode === 'register' ? 'Tạo tài khoản' : 'Đăng nhập';
        document.getElementById('authSubmit').innerHTML = mode === 'register' ? 'Đăng ký <span>↗</span>' : 'Đăng nhập <span>↗</span>';
        document.getElementById('nameField').hidden = mode !== 'register';
        document.getElementById('authName').required = mode === 'register';
        document.getElementById('rememberField').hidden = mode !== 'login';
        document.getElementById('authPassword').setAttribute('autocomplete', mode === 'register' ? 'new-password' : 'current-password');
    }
    function loadServerPosts(append) {
        var request = ++postsRequest, page = append === true ? postsPage + 1 : 1;
        var query = new URLSearchParams({ page: page, scope: view === 'mine' || view === 'saved' ? view : 'common', category: categoryFilter, search: searchTerm, sort: sortMode });
        var more = document.getElementById('loadMorePosts');
        more.disabled = true;
        fetch(postsUrl + '?' + query.toString(), { headers: { 'Accept': 'application/json' } }).then(function (response) {
            if (!response.ok) throw new Error('Lỗi tải bài viết');
            var hasMore = response.headers.get('X-Has-More') === 'true';
            return response.json().then(function (items) { return { items: items, hasMore: hasMore }; });
        }).then(function (result) {
            if (request !== postsRequest) return;
            posts = page === 1 ? result.items : posts.concat(result.items);
            postsPage = page; more.hidden = !result.hasMore; more.disabled = false;
            render();
            if (/^#post-db-\d+$/.test(location.hash)) { var target = document.getElementById(location.hash.slice(1)); if (target) target.scrollIntoView(); }
        }).catch(function () { if (request !== postsRequest) return; more.disabled = false; if (page === 1) posts = []; render(); showToast('Không tải được bài viết. Vui lòng thử lại.'); });
    }
    document.getElementById('loadMorePosts').addEventListener('click', function () { loadServerPosts(true); });
    function loadGameCategories() {
        var container = document.getElementById('gameCategories');
        fetch(container.dataset.url, { headers: { 'Accept': 'application/json' } }).then(function (response) {
            if (!response.ok) throw new Error('Không tải được danh mục game.');
            return response.json();
        }).then(function (items) {
            container.innerHTML = items.map(function (item) {
                return '<a class="nav-item category-link" href="#category" data-category="' + escapeHtml(item.GameName) + '"><span class="category-dot dot-green"></span>' + escapeHtml(item.GameName) + '<span class="nav-chevron">›</span></a>';
            }).join('');
            document.getElementById('trendingTopics').innerHTML = items.map(function (item) { return '<div class="trending-item"><span class="topic-icon">🎮</span><span class="topic-text"><b>' + escapeHtml(item.GameName) + '</b><span>' + item.PostCount + ' bài viết</span></span></div>'; }).join('');
            var select = document.getElementById('postCategory'), selected = select.value;
            select.innerHTML = items.map(function (item) { return '<option value="' + item.Id + '">' + escapeHtml(item.GameName) + '</option>'; }).join('');
            if (items.some(function (item) { return String(item.Id) === selected; })) select.value = selected;
        }).catch(function () { container.textContent = 'Không tải được danh mục game.'; });
    }
    function read(key, fallback) { try { var value = localStorage.getItem(key); return value ? JSON.parse(value) : (Array.isArray(fallback) ? fallback.slice() : fallback); } catch (e) { return Array.isArray(fallback) ? fallback.slice() : fallback; } }
    function persist() { localStorage.setItem('guild.likes', JSON.stringify(likes)); localStorage.setItem('guild.saved', JSON.stringify(saved)); localStorage.setItem('guild.demoLikes', JSON.stringify(demoLikes)); localStorage.setItem('guild.demoComments', JSON.stringify(demoComments)); localStorage.setItem('guild.demoReactions', JSON.stringify(demoReactions)); localStorage.setItem('guild.followingAuthors', JSON.stringify(followingAuthors)); localStorage.setItem('guild.demoReports', JSON.stringify(demoReports)); }
    function escapeHtml(value) { return String(value || '').replace(/[&<>"']/g, function (c) { return {'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c]; }); }
    function formatCommentDate(value) { var match=/Date\((-?\d+)/.exec(String(value||''));var date=match?new Date(Number(match[1])):new Date(value);return isNaN(date.getTime())?'':date.toLocaleString('vi-VN'); }
    function commentMarkup(comments) {
        comments = comments.filter(function(c){return !c.hidden;});
        if (!comments.length) return '<p class="comment-empty">Chưa có bình luận. Hãy là người đầu tiên chia sẻ nhé.</p>';
        return comments.map(function (c) {
            var tools = '';
            if (currentRole === 'Moderator' || currentRole === 'Admin') tools = '<span class="comment-tools"><button type="button" data-comment-action="hide" data-comment-id="' + c.id + '">Ẩn</button><button type="button" data-comment-action="delete" data-comment-id="' + c.id + '">Xóa</button></span>';
            if (currentRole !== 'Guest') tools += '<span class="comment-tools"><button type="button" data-comment-action="report" data-comment-id="' + c.id + '">Báo cáo</button></span>';
            return '<div class="comment-row" data-comment-id="' + c.id + '"><img src="' + escapeHtml(c.avatar) + '" alt=""><div class="comment-bubble"><b>' + escapeHtml(c.author) + '</b><p>' + escapeHtml(c.content) + '</p><small>' + escapeHtml(formatCommentDate(c.createdAt)) + '</small></div>' + tools + '</div>';
        }).join('');
    }
    function loadComments(post, article, page) {
        page = page || 1;
        var panel = article.querySelector('.comment-panel'), target = panel.querySelector('.comment-list');
        if (/^db-\d+$/.test(String(post.id))) {
            var url = appShell.getAttribute('data-post-comments-url') + '?id=' + encodeURIComponent(String(post.id).replace('db-', '')) + '&page=' + page;
            fetch(url, {headers:{'Accept':'application/json'}}).then(function(r){if(!r.ok)throw new Error();var more=r.headers.get('X-Has-More')==='true';return r.json().then(function(items){return {items:items,more:more};});}).then(function(result){var old=target.querySelector('[data-more-comments]');if(old)old.remove();if(page===1)target.innerHTML=commentMarkup(result.items);else target.insertAdjacentHTML('beforeend', commentMarkup(result.items));if(result.more){var button=document.createElement('button');button.type='button';button.dataset.moreComments='true';button.textContent='Xem thêm bình luận';button.addEventListener('click',function(){loadComments(post,article,page+1);});target.appendChild(button);}}).catch(function(){if(page===1)target.innerHTML='<p class="comment-empty">Không tải được bình luận.</p>';});
        } else target.innerHTML = commentMarkup(demoComments[post.id] || []);
    }
    function updateEngagement(article, post) {
        var reaction = /^db-\d+$/.test(String(post.id)) ? post.reaction : demoReactions[post.id];
        var info = reactionInfo[reaction] || {icon:'👍',label:'Thích'};
        var liked = !!reaction;
        var count = Number(post.likes || 0) + (!/^db-\d+$/.test(String(post.id)) && liked ? 1 : 0);
        article.querySelector('[data-action="like"] .action-icon').textContent = liked ? info.icon : '👍';
        article.querySelector('[data-action="like"] .like-label').textContent = liked ? info.label : 'Thích';
        article.querySelector('[data-action="like"]').classList.toggle('liked', liked);
        article.querySelector('.summary-reactions').textContent = liked ? info.icon : '👍';
        article.querySelector('[data-like-count]').textContent = count;
        article.querySelector('[data-comment-count]').textContent = post.comments || 0;
    }
    function sendPost(url, values) {
        var data = new URLSearchParams(values || {}); data.append('__RequestVerificationToken', document.querySelector('input[name="__RequestVerificationToken"]').value);
        return fetch(url, {method:'POST',headers:{'Content-Type':'application/x-www-form-urlencoded; charset=UTF-8','Accept':'application/json'},body:data.toString()}).then(function(r){
            if(r.status===401||r.status===403)return r.text().then(function(t){var message=(t||'').trim();if(!message || /<html|<!doctype/i.test(message))message=r.status===401?'Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.':'Tài khoản không có quyền thực hiện thao tác này.';throw new Error(message);});
            if(!r.ok)return r.text().then(function(t){var message=t||'Không thể thực hiện thao tác.';if(/<html|<!doctype/i.test(message)){var doc=new DOMParser().parseFromString(message,'text/html');message=(doc.body.textContent||'').replace(/\\s+/g,' ').trim().slice(0,180)||'Máy chủ từ chối yêu cầu.';}throw new Error(message);});
            return r.json();
        });
    }
    function openReportForm(target, url, id) {
        var form = target.querySelector('.abuse-report-form');
        if (form) { form.querySelector('textarea').focus(); return; }
        form = document.createElement('form');
        form.className = 'reject-post-form abuse-report-form';
        form.innerHTML = '<label>Lý do báo cáo<textarea rows="3" maxlength="1000" required></textarea></label><button type="submit" class="secondary-action">Gửi báo cáo</button> <button type="button" class="secondary-action">Hủy</button>';
        target.appendChild(form);
        var field = form.querySelector('textarea');
        field.focus();
        form.querySelector('[type=button]').onclick = function () { form.remove(); };
        form.onsubmit = function (event) {
            event.preventDefault();
            var reason = field.value.trim();
            if (!reason) { field.focus(); showToast('Vui lòng nhập lý do báo cáo.'); return; }
            var submit = form.querySelector('[type=submit]');
            submit.disabled = true;
            sendPost(url + '?id=' + encodeURIComponent(id), { reason: reason })
                .then(function () { form.remove(); showToast('Đã gửi báo cáo.'); })
                .catch(function (error) { submit.disabled = false; showToast(error.message); });
        };
    }

    var reportsPanel = document.getElementById('moderationReports');
    var moreReports = document.getElementById('moreReports');
    function loadReports(page) {
        moreReports.disabled = true;
        fetch(reportsPanel.dataset.url + '?page=' + page, { cache: 'no-store' })
            .then(function (response) { if (!response.ok) throw new Error(); return response.json(); })
            .then(function (result) {
                var markup = result.items.map(function (report) {
                    var label = report.CommentId ? 'Bình luận' : 'Bài viết';
                    var link = report.PostId ? ' <a href="' + escapeHtml(appShell.getAttribute('data-article-base') + report.PostId) + '">Mở bài viết</a>' : '';
                    var action = report.IsHidden ? '<p>Bình luận đã ẩn</p>' : report.CommentId && report.Content != null
                        ? '<button type="button" class="secondary-action" data-hide-reported-comment="' + report.CommentId + '">Ẩn bình luận</button>' : '';
                    return '<article class="post-card"><strong>' + label + '</strong>' + link + '<p>' + escapeHtml(report.Content || 'Nội dung không còn khả dụng.') + '</p><p>Lý do: ' + escapeHtml(report.Reason) + '</p>' + action + '</article>';
                }).join('');
                if (page === 1) reportsPanel.innerHTML = markup || '<p>Chưa có báo cáo.</p>';
                else reportsPanel.insertAdjacentHTML('beforeend', markup);
                moreReports.hidden = !result.more;
                moreReports.dataset.page = page + 1;
            }).catch(function () { if (page === 1) reportsPanel.textContent = 'Không tải được báo cáo.'; else showToast('Không tải được báo cáo.'); })
            .finally(function () { moreReports.disabled = false; });
    }
    moreReports.onclick = function () { loadReports(Number(moreReports.dataset.page)); };
    reportsPanel.onclick = function (event) {
        var button = event.target.closest('[data-hide-reported-comment]');
        if (!button) return;
        button.disabled = true;
        sendPost(appShell.getAttribute('data-mod-hide-comment-url') + '?id=' + encodeURIComponent(button.dataset.hideReportedComment), {})
            .then(function () { showToast('Đã ẩn bình luận.'); loadReports(1); })
            .catch(function (error) { button.disabled = false; showToast(error.message); });
    };

    function adminPost(url, values, onSuccess) {
        var data = new URLSearchParams(values || {}); data.append('__RequestVerificationToken', document.querySelector('input[name="__RequestVerificationToken"]').value);
        fetch(url, { method:'POST', headers:{'Content-Type':'application/x-www-form-urlencoded; charset=UTF-8','Accept':'application/json'}, body:data.toString() })
            .then(function (r) { if (!r.ok) return r.text().then(function (t) { throw apiError(r,t,'Không đủ quyền.'); }); return r.json(); })
            .then(function (result) { if (onSuccess) onSuccess(result); }).catch(function (error) { showToast(error.message); });
    }
    function refreshRolePanels() {
        if (currentRole !== 'Moderator' && currentRole !== 'Admin') return;
        fetch(appShell.getAttribute('data-mod-members-url'), { headers:{'Accept':'application/json'} }).then(function(r){if(!r.ok)throw new Error('Không tải được danh sách thành viên');return r.json();}).then(function(users){
            document.getElementById('managedUsers').innerHTML = users.map(function(u){
                var details = '<span><b>'+escapeHtml(u.name)+'</b><small>'+escapeHtml(u.role)+' · '+escapeHtml(u.status)+(u.bannedUntil?' · đến '+escapeHtml(u.bannedUntil):'')+'</small></span>';
                var muteDate = /Date\((-?\d+)/.exec(u.mutedUntil || '');
                if (muteDate && Number(muteDate[1]) > Date.now()) details += '<small>Đang hạn chế tương tác</small>';
                var actions = '';
                if (currentRole === 'Admin' && u.role !== 'Admin') actions = '<select data-role-select="'+u.id+'"><option '+(u.role==='Member'?'selected':'')+'>Member</option><option '+(u.role==='Moderator'?'selected':'')+'>Moderator</option></select><button class="secondary-action" data-set-role="'+u.id+'">Lưu vai trò</button><button class="secondary-action" data-account-ban="'+u.id+'" data-ban-action="'+(u.status==='Banned'?'unban':'ban')+'">'+(u.status==='Banned'?'Bỏ khóa':'Khóa vĩnh viễn')+'</button>';
                else if (u.role === 'Member' && u.status === 'Active') actions = '<button class="secondary-action" data-mute-member="'+u.id+'">Hạn chế tương tác 24 giờ</button>';
                return '<div class="managed-user">'+details+'<div class="managed-user-actions">'+actions+'</div></div>';
            }).join('');
            document.getElementById('adminMembers').innerHTML = currentRole === 'Admin' ? document.getElementById('managedUsers').innerHTML : '';
        }).catch(function(){});
        if (currentRole === 'Admin') { loadAdminCategories(); loadAdminTags(); }
    }
    function loadAdminCategories() {
        fetch(appShell.getAttribute('data-admin-categories-url'), {headers:{'Accept':'application/json'}}).then(function(r){return r.json();}).then(function(items){
            document.getElementById('adminCategories').innerHTML = items.map(function(x){return '<div class="admin-list-row"><span>'+escapeHtml(x.GameName||x.gameName)+' <small>'+escapeHtml(x.Slug||x.slug)+'</small></span><button class="secondary-action" data-edit-category="'+(x.Id||x.id)+'" data-name="'+escapeHtml(x.GameName||x.gameName)+'" data-slug="'+escapeHtml(x.Slug||x.slug)+'">Sửa</button><button class="secondary-action" data-delete-category="'+(x.Id||x.id)+'">Xóa</button></div>';}).join('');
        }).catch(function(){});
    }
    function loadAdminTags() {
        fetch(appShell.getAttribute('data-admin-tags-url'), {headers:{'Accept':'application/json'}}).then(function(r){return r.json();}).then(function(items){document.getElementById('adminTags').innerHTML=items.map(function(x){return '<div class="admin-list-row"><span>'+escapeHtml(x.Name||x.name)+' <small>'+escapeHtml(x.Slug||x.slug)+'</small></span><button class="secondary-action" data-delete-tag="'+(x.Id||x.id)+'">Xóa</button></div>';}).join('');}).catch(function(){});
    }
    function categoryClass(category) { return category === 'Công nghệ' ? 'tech' : category === 'Sáng tạo' ? 'creative' : category === 'Đời sống' ? 'life' : ''; }
    function render() {
        var publicLinks = document.querySelector('.public-post-links');
        if (publicLinks) publicLinks.hidden = view !== 'common' || !!categoryFilter || !!searchTerm;
        var filtered = posts.filter(function (p) {
            var text = (p.title + ' ' + (p.body || p.excerpt) + ' ' + p.author + ' ' + p.category).toLowerCase();
            return (!categoryFilter || p.category === categoryFilter) && (!searchTerm || text.indexOf(searchTerm.toLowerCase()) > -1) && (view !== 'mine' || p.mine) && (view !== 'saved' || p.saved || saved.indexOf(p.id) > -1) && (view !== 'following' || followingAuthors.indexOf(p.author) > -1);
        });
        if (sortMode === 'popular') filtered.sort(function (a,b) { return b.likes - a.likes; });
        list.innerHTML = filtered.length ? filtered.map(function (p) {
            var isDbPost = /^db-\d+$/.test(String(p.id));
            var reaction = isDbPost ? p.reaction : demoReactions[p.id], liked = !!reaction, activeReaction = reactionInfo[reaction] || {icon:'👍',label:'Thích'}, isSaved = p.saved || saved.indexOf(p.id) > -1;
            var status = p.status && p.status !== 'Published' ? '<span class="post-status status-' + escapeHtml(p.status.toLowerCase()) + '">' + escapeHtml(p.status) + (p.rejectReason ? ' · ' + escapeHtml(p.rejectReason) : '') + '</span>' : '';
            var fullBody = p.body || p.excerpt || '';
            var hasMore = fullBody.length > 100;
            var moreContent = hasMore ? '<div class="post-full-content" hidden>' + escapeHtml(fullBody) + '</div><button type="button" class="read-more" data-action="read-more" aria-expanded="false">Đọc thêm</button>' : '';
            var ownerActions = p.canEdit ? '<button class="post-action" data-action="edit">Sửa</button><button class="post-action" data-action="delete">Xóa</button>' : '';
            var followed = followingAuthors.indexOf(p.author) > -1;
            var postMenu = '<div class="post-menu-wrap"><button class="post-menu" data-action="post-menu" aria-label="Tùy chọn bài viết" aria-expanded="false">•••</button><div class="post-menu-panel" hidden><button type="button" data-action="follow-author">' + (followed ? 'Bỏ theo dõi tác giả' : 'Theo dõi tác giả') + '</button><button type="button" data-action="share-post">Sao chép liên kết bài viết</button></div></div>';
            var modActions = p.canModerate && p.status === 'Pending' ? '<button class="post-action" data-action="approve">Duyệt</button><button class="post-action" data-action="reject">Từ chối</button>' : '';
            if (p.canModerate && p.status === 'Published') modActions += '<button class="post-action" data-action="feature">' + (p.featured ? 'Bỏ ghim' : 'Ghim bài') + '</button><button class="post-action" data-action="hide">Ẩn bài</button>';
            if (p.canModerate && p.status === 'Hidden') modActions += '<button class="post-action" data-action="unhide">Khôi phục bài</button>';
            var reactionButtons = Object.keys(reactionInfo).map(function(key){return '<button type="button" class="reaction-option" data-action="choose-reaction" data-reaction="'+key+'" aria-label="'+reactionInfo[key].label+'" title="'+reactionInfo[key].label+'">'+reactionInfo[key].icon+'</button>';}).join('');
            var likeControl = '<div class="like-control"><button class="post-action like-main ' + (liked ? 'liked' : '') + '" data-action="like"><span class="action-icon">' + (liked ? activeReaction.icon : '👍') + '</span><span class="like-label">' + (liked ? activeReaction.label : 'Thích') + '</span></button><button class="reaction-toggle" type="button" data-action="toggle-reactions" aria-label="Chọn cảm xúc" aria-expanded="false">⌄</button><div class="reaction-picker" role="group" aria-label="Chọn cảm xúc">' + reactionButtons + '</div></div>';
            var interact = p.status === 'Published' ? '<div class="post-social-summary"><span><span class="summary-reactions">' + (liked ? activeReaction.icon : '👍') + '</span> <b data-like-count>' + (Number(p.likes || 0) + (!isDbPost && liked ? 1 : 0)) + '</b> lượt thích</span><button type="button" data-action="comment"><b data-comment-count>' + (p.comments || 0) + '</b> bình luận</button></div><div class="post-social-actions">' + likeControl + '<button class="post-action" data-action="comment"><span class="action-icon">▢</span> Bình luận</button>' + (currentRole !== 'Guest' ? '<button class="post-action ' + (isSaved ? 'saved' : '') + '" data-action="save"><span class="action-icon">♧</span>' + (isSaved ? 'Đã lưu' : 'Lưu') + '</button><button class="post-action" data-action="report">Báo cáo</button>' : '') + '</div><section class="comment-panel" hidden><div class="comment-list"></div>' + (currentRole !== 'Guest' ? '<form class="comment-composer" data-comment-form><img src="' + escapeHtml(currentUser && currentUser.avatar || 'https://i.pravatar.cc/80?u=' + encodeURIComponent(currentUserId || 'member')) + '" alt=""><input name="content" maxlength="2000" placeholder="Viết bình luận..." required><button type="submit">Gửi</button></form>' : '<p class="comment-login-note"><button type="button" data-action="login">Đăng nhập</button> để viết bình luận.</p>') + '</section>' : '';
            var authorName = escapeHtml(p.author), profileUrl = appShell.getAttribute('data-article-base').replace(/bai-viet\/$/, 'thanh-vien/');
            var authorLabel = p.authorId ? '<a class="author-profile-link" href="' + escapeHtml(profileUrl + p.authorId) + '">' + authorName + '</a>' : authorName;
            return '<article class="post-card" id="post-' + escapeHtml(p.id) + '" data-id="' + escapeHtml(p.id) + '"><div class="post-author"><img src="' + escapeHtml(p.avatar) + '" alt=""><div class="author-meta"><b>' + authorLabel + (p.featured ? ' <span class="verified">✦</span>' : '') + '</b><span>' + escapeHtml(p.role) + '</span></div>' + postMenu + '</div><div class="post-body"><div class="post-text">' + status + '<span class="post-category ' + categoryClass(p.category) + '">' + escapeHtml(p.category) + '</span><h2 class="post-title">' + escapeHtml(p.title) + '</h2><p class="post-excerpt">' + escapeHtml(p.excerpt) + '</p>' + moreContent + '</div>' + postMediaMarkup(p.image || 'https://images.unsplash.com/photo-1455390582262-044cdead277a?auto=format&fit=crop&w=500&q=80', p.isVideo) + '</div>' + interact + '<div class="post-footer">' + ownerActions + modActions + '<span class="post-read">' + escapeHtml(p.time) + '</span></div></article>';
        }).join('') : '<div class="empty-state"><b>' + (view === 'following' ? 'Bạn chưa theo dõi game thủ nào' : 'Chưa có bài viết ở đây') + '</b>' + (view === 'following' ? 'Mở menu ••• trên bài viết và chọn “Theo dõi tác giả” để thấy bài của họ ở đây.' : 'Thử đổi bộ lọc hoặc bắt đầu chia sẻ một ý tưởng nhé.') + '</div>';
    }
    function showToast(message) { var el = document.getElementById('toast'); el.textContent = message; el.classList.add('show'); clearTimeout(toastTimer); toastTimer = setTimeout(function () { el.classList.remove('show'); }, 2300); }
    function apiError(response, text, fallback) {
        if (response.status === 401) return new Error('Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.');
        if (response.status === 403) return new Error(/^Tài khoản đang bị hạn chế tương tác/.test(text || '') ? text : 'Tài khoản không có quyền thực hiện thao tác này.');
        var message = String(text || '').trim();
        if (/<html|<!doctype/i.test(message)) { var doc = new DOMParser().parseFromString(message, 'text/html'); message = (doc.body.textContent || '').replace(/\s+/g, ' ').trim().slice(0, 180); }
        return new Error(message || fallback || 'Không thể hoàn thành thao tác.');
    }
    function copyText(value, successMessage) {
        if (navigator.clipboard && navigator.clipboard.writeText) navigator.clipboard.writeText(value).then(function(){showToast(successMessage);}).catch(function(){showToast('Không thể truy cập clipboard trên trình duyệt này.');});
        else { var field=document.createElement('textarea');field.value=value;field.style.position='fixed';field.style.opacity='0';document.body.appendChild(field);field.select();var copied=false;try{copied=document.execCommand('copy');}catch(e){}field.remove();showToast(copied?successMessage:'Không thể sao chép liên kết.'); }
    }
    function openModal(post) { editingPostId = post ? post.id.replace('db-', '') : null; document.getElementById('postTitle').value = post ? post.title : ''; document.getElementById('postBody').value = post ? (post.body || post.excerpt) : ''; document.getElementById('postError').textContent = ''; resetPostMedia(post); if (post) document.getElementById('postCategory').value = String(post.categoryId); document.getElementById('modalTitle').textContent = post ? 'Sửa bài viết' : 'Đăng bài mới'; modal.classList.add('open'); modal.setAttribute('aria-hidden', 'false'); setTimeout(function () { document.getElementById('postTitle').focus(); }, 50); }
    function closeModal() { resetPostMedia(); modal.classList.remove('open'); modal.setAttribute('aria-hidden', 'true'); }
    function setView(next, label, category) {
        var management = next === 'admin' || next === 'members';
        view = next; categoryFilter = category || ''; searchTerm = ''; sortMode = 'recent';
        appShell.dataset.screen = next;
        document.getElementById('searchInput').value = '';
        document.getElementById('crumbTitle').textContent = label;
        document.getElementById('adminPanel').hidden = next !== 'admin';
        document.getElementById('memberManagement').hidden = next !== 'members';
        document.querySelector('.welcome').hidden = management;
        document.querySelector('.composer').hidden = management || next === 'mine' || next === 'saved';
        document.querySelector('.feed-toolbar').hidden = management;
        document.querySelector('.feed-tabs').hidden = next === 'mine' || next === 'saved';
        list.hidden = management;
        document.getElementById('loadMorePosts').hidden = true;
        document.getElementById('pageTitle').innerHTML = next === 'mine' ? 'Góc viết<br/><em>của bạn.</em>' : next === 'saved' ? 'Những điều<br/><em>đã lưu.</em>' : next === 'game' ? 'Sảnh riêng<br/><em>' + escapeHtml(categoryFilter) + '.</em>' : next === 'following' ? 'Bài viết từ<br/><em>người bạn theo dõi.</em>' : 'Sảnh chung<br/><em>mọi game thủ.</em>';
        document.querySelector('.welcome-copy').textContent = next === 'mine' ? 'Theo dõi bài viết của bạn, bao gồm bản nháp và bài đang chờ duyệt.' : next === 'saved' ? 'Tìm lại những bài viết bạn đã lưu trong cộng đồng.' : next === 'game' ? 'Chia sẻ kinh nghiệm, chiến thuật và tìm đồng đội trong sảnh game này.' : 'Chia sẻ meta, hướng dẫn, tin game và tìm đồng đội cho trận đấu tiếp theo của bạn.';
        document.querySelectorAll('.nav-item').forEach(function (n) { n.classList.toggle('active', next === 'admin' ? n.id === 'adminPanelLink' : n.dataset.view === next || (next === 'game' && n.dataset.category === categoryFilter)); });
        document.querySelectorAll('.feed-tab').forEach(function (tab) { tab.classList.toggle('selected', tab.dataset.sort === 'recent'); });
        render();
        if (!management) loadServerPosts();
    }
    document.getElementById('openComposer').addEventListener('click', function () { if (!currentUser) return openAuth('login'); openModal(); });
    document.getElementById('writeBtn').addEventListener('click', function () { if (!currentUser) return openAuth('login'); openModal(); });
    document.getElementById('closeModal').addEventListener('click', closeModal);
    modal.addEventListener('click', function (e) { if (e.target === modal) closeModal(); });
    document.getElementById('accountBtn').addEventListener('click', function () { if (!currentUser) openAuth('login'); else if (currentUserId) window.location.href = document.getElementById('myProfileLink').href; });
    document.getElementById('closeAuth').addEventListener('click', closeAuth);
    authModal.addEventListener('click', function (e) { if (e.target === authModal) closeAuth(); });
    document.querySelectorAll('.auth-tab').forEach(function (tab) { tab.addEventListener('click', function () { setAuthMode(tab.dataset.authMode); document.getElementById('authError').textContent = ''; }); });
    document.getElementById('authForm').addEventListener('submit', function (e) {
        e.preventDefault();
        var form = new URLSearchParams();
        form.append('email', document.getElementById('authEmail').value.trim());
        form.append('password', document.getElementById('authPassword').value);
        form.append('__RequestVerificationToken', document.querySelector('input[name="__RequestVerificationToken"]').value);
        var endpoint = authMode === 'register' ? authUrls.register : authUrls.login;
        if (authMode === 'register') form.append('name', document.getElementById('authName').value.trim());
        else form.append('remember', document.getElementById('rememberMe').checked ? 'true' : 'false');
        fetch(endpoint, { method: 'POST', headers: { 'Content-Type': 'application/x-www-form-urlencoded; charset=UTF-8', 'Accept': 'application/json' }, body: form.toString() }).then(function (response) {
            return response.text().then(function (text) {
                var result = null;
                try { result = text ? JSON.parse(text) : null; } catch (ignore) {}
                if (!response.ok) {
                    if (/anti-forgery token|antiforgery/i.test(text)) throw new Error('Phiên xác thực đã hết hạn. Trang sẽ được tải lại, vui lòng thử lại.');
                    if (result && result.message) throw new Error(result.message);
                    if (/<html|<!doctype/i.test(text)) {
                        var doc = new DOMParser().parseFromString(text, 'text/html');
                        var detail = (doc.body.textContent || '').replace(/\s+/g, ' ').trim();
                        throw new Error(detail && !/Server Error in|Runtime Error/i.test(detail) ? detail.slice(0, 200) : 'Máy chủ từ chối xác thực. Vui lòng tải lại trang và thử lại.');
                    }
                    throw new Error(text || 'Không thể xác thực tài khoản.');
                }
                if (!result || typeof result !== 'object') throw new Error('Máy chủ trả về dữ liệu xác thực không hợp lệ. Vui lòng tải lại trang.');
                return result;
            });
        }).then(function (result) {
            var resumeAction = pendingAuthAction;
            pendingAuthAction = null;
            if (resumeAction) {
                closeAuth();
                refreshAccount();
                setTimeout(function () { resumeEngagement(resumeAction); }, 180);
                return;
            }
            // The rendered MVC anti-forgery field is bound to the identity that loaded this page.
            // Refresh after changing identity so the next mutation gets a matching token.
            window.location.reload();
        }).catch(function (error) {
            document.getElementById('authError').textContent = error.message;
            if (/Phiên xác thực đã hết hạn/.test(error.message)) setTimeout(function () { window.location.reload(); }, 1400);
        });
    });
    (function bindPasswordPeek() {
        var password = document.getElementById('authPassword');
        var toggle = document.getElementById('togglePassword');
        function conceal() {
            password.type = 'password';
            toggle.setAttribute('aria-pressed', 'false');
            toggle.setAttribute('aria-label', 'Hiện mật khẩu');
            toggle.textContent = 'Hiện';
        }
        function reveal() {
            password.type = 'text';
            toggle.setAttribute('aria-pressed', 'true');
            toggle.setAttribute('aria-label', 'Ẩn mật khẩu');
            toggle.textContent = 'Ẩn';
        }
        toggle.addEventListener('pointerdown', function (event) {
            if (event.pointerType === 'mouse' && event.button !== 0) return;
            event.preventDefault();
            reveal();
        });
        ['pointerup', 'pointerleave', 'pointercancel', 'lostpointercapture'].forEach(function (name) {
            toggle.addEventListener(name, conceal);
        });
        toggle.addEventListener('keydown', function (event) {
            if (event.key === ' ' || event.key === 'Enter') { event.preventDefault(); reveal(); }
        });
        toggle.addEventListener('keyup', function (event) {
            if (event.key === ' ' || event.key === 'Enter' || event.key === 'Escape') conceal();
        });
        toggle.addEventListener('blur', conceal);
    })();
    function resumeEngagement(action) {
        var article = Array.prototype.find.call(list.querySelectorAll('.post-card'), function (item) { return item.dataset.id === String(action.postId); });
        var post = posts.find(function (item) { return String(item.id) === String(action.postId); });
        if (!article || !post) return;
        if (action.type === 'comment') {
            var panel = article.querySelector('.comment-panel');
            panel.hidden = false;
            loadComments(post, article);
            var composer = panel.querySelector('.comment-composer');
            if (composer) composer.elements.content.focus();
            article.scrollIntoView({ behavior: 'smooth', block: 'center' });
            return;
        }
        var likeButton = article.querySelector('[data-action="like"]');
        if (likeButton) likeButton.click();
    }
    document.getElementById('logoutBtn').addEventListener('click', function () {
        var form = new URLSearchParams(); form.append('__RequestVerificationToken', document.querySelector('input[name="__RequestVerificationToken"]').value);
        fetch(authUrls.logout, { method: 'POST', headers: { 'Content-Type': 'application/x-www-form-urlencoded; charset=UTF-8' }, body: form.toString() }).then(function (response) {
            if (!response.ok) return response.text().then(function (text) { throw new Error(text || 'Không thể đăng xuất. Hãy tải lại trang rồi thử lại.'); });
            window.location.reload();
        }).catch(function (error) { showToast(error.message || 'Không thể đăng xuất.'); });
    });
    document.addEventListener('keydown', function (e) { if (e.key === 'Escape') closeModal(); if ((e.metaKey || e.ctrlKey) && e.key.toLowerCase() === 'k') { e.preventDefault(); document.getElementById('searchInput').focus(); } });
    document.getElementById('postForm').addEventListener('submit', function (e) {
        e.preventDefault(); var title = document.getElementById('postTitle').value.trim(), body = document.getElementById('postBody').value.trim();
        if (!title || !body) return;
        var payload = new FormData();
        payload.append('title', title); payload.append('body', body); payload.append('categoryId', document.getElementById('postCategory').value); var file = postMedia.files[0]; if (file) payload.append('mediaFile', file);
        payload.append('action', e.submitter && e.submitter.dataset.saveMode === 'draft' ? 'draft' : 'submit');
        if (editingPostId) payload.append('id', editingPostId);
        payload.append('__RequestVerificationToken', document.querySelector('input[name="__RequestVerificationToken"]').value);
        fetch(createPostUrl, { method: 'POST', headers: { 'Accept': 'application/json' }, body: payload }).then(function (response) {
            if (!response.ok) return response.text().then(function (message) { throw apiError(response, message, 'Không thể đăng bài.'); });
            return response.json();
        }).then(function (result) {
            document.getElementById('postForm').reset(); closeModal();
            editingPostId = null; document.getElementById('postForm').reset(); closeModal();
            loadServerPosts(); setView('mine', 'Bài viết của tôi'); showToast(result.status === 'Draft' ? 'Đã lưu bản nháp.' : 'Bài viết đang chờ Moderator duyệt.');
        }).catch(function (error) {
            document.getElementById('postError').textContent = error.message || 'Không thể lưu bài viết.'; showToast(error.message || 'Không thể lưu bài viết.');
        });
    });
    document.querySelectorAll('[data-view]').forEach(function (el) { el.addEventListener('click', function (e) { e.preventDefault(); var labels = { common: 'Sảnh chung', mine: 'Bài viết của tôi', saved: 'Đã lưu' }; setView(el.dataset.view, labels[el.dataset.view] || el.textContent.trim()); }); });
    document.getElementById('gameCategories').addEventListener('click', function (e) { var el = e.target.closest('.category-link'); if (!el) return; e.preventDefault(); setView('game', 'Sảnh ' + el.dataset.category, el.dataset.category); });
    document.querySelector('.brand').addEventListener('click', function (e) { e.preventDefault(); setView('common', 'Sảnh chung'); closeMobileMenu(); });
    document.querySelectorAll('.feed-tab').forEach(function (el) { el.addEventListener('click', function () { document.querySelectorAll('.feed-tab').forEach(function (t) { t.classList.remove('selected'); }); el.classList.add('selected'); if(el.dataset.sort==='following'){view='following';categoryFilter='';document.getElementById('crumbTitle').textContent='Đang theo dõi';document.getElementById('pageTitle').innerHTML='Bài viết từ<br/><em>người bạn theo dõi.</em>';}else if(view==='following'){view='common';categoryFilter='';document.getElementById('crumbTitle').textContent='Bảng tin';document.getElementById('pageTitle').innerHTML='Sảnh chung<br/><em>mọi game thủ.</em>';} sortMode = el.dataset.sort === 'popular' ? 'popular' : 'recent'; loadServerPosts(); }); });
    document.getElementById('searchInput').addEventListener('input', function (e) { searchTerm = e.target.value.trim(); clearTimeout(searchTimer); searchTimer = setTimeout(function () { loadServerPosts(); }, 300); });
    list.addEventListener('click', function (e) {
        var button = e.target.closest('[data-action],[data-comment-action]'); if (!button) return;
        var article = button.closest('.post-card'), post = posts.find(function (p) { return p.id === article.dataset.id; }); if (!post) return;
        if (button.dataset.action === 'login') { openAuth('login'); return; }
        if (button.dataset.action === 'read-more') { var full=article.querySelector('.post-full-content'), expanded=button.getAttribute('aria-expanded')==='true';full.hidden=expanded;button.setAttribute('aria-expanded',expanded?'false':'true');button.textContent=expanded?'Đọc thêm':'Thu gọn';return; }
        if (button.dataset.action === 'post-menu') { var menu=article.querySelector('.post-menu-panel'), opening=menu.hidden;document.querySelectorAll('.post-menu-panel').forEach(function(m){m.hidden=true;});document.querySelectorAll('.post-menu[aria-expanded="true"]').forEach(function(b){b.setAttribute('aria-expanded','false');});menu.hidden=!opening;button.setAttribute('aria-expanded',opening?'true':'false');return; }
        if (button.dataset.action === 'share-post') { var sharedId = String(post.id); var sharedUrl = /^db-\d+$/.test(sharedId) && post.status === 'Published' ? appShell.getAttribute('data-article-base') + sharedId.slice(3) : location.origin+location.pathname+location.search+'#post-'+encodeURIComponent(sharedId); copyText(sharedUrl,'Đã sao chép liên kết bài viết.');article.querySelector('.post-menu-panel').hidden=true;return; }
        if (button.dataset.action === 'follow-author') { if(!currentUser){openAuth('login');return;}var alreadyFollowing=followingAuthors.indexOf(post.author)>-1;followingAuthors=alreadyFollowing?followingAuthors.filter(function(name){return name!==post.author;}):followingAuthors.concat([post.author]);persist();showToast(alreadyFollowing?'Đã bỏ theo dõi '+post.author+'.':'Đang theo dõi '+post.author+'.');render();return; }
        if (button.dataset.action === 'toggle-reactions') { var picker=article.querySelector('.like-control');picker.classList.toggle('reactions-open');button.setAttribute('aria-expanded',picker.classList.contains('reactions-open')?'true':'false');return; }
        if (button.dataset.action === 'comment') { if (currentRole === 'Guest') { openAuth('login', { type:'comment', postId:post.id }); return; } var panel=article.querySelector('.comment-panel'); var opening=panel.hidden; panel.hidden=!opening; if(opening) loadComments(post,article); return; }
        if (button.dataset.action === 'like' || button.dataset.action === 'choose-reaction') {
            if (currentRole === 'Guest') { openAuth('login', { type:'like', postId:post.id }); return; }
            var oldReaction=/^db-\d+$/.test(String(post.id))?post.reaction:demoReactions[post.id];
            var newReaction=button.dataset.action==='choose-reaction'?button.dataset.reaction:(oldReaction||'Like');
            if (/^db-\d+$/.test(String(post.id))) sendPost(appShell.getAttribute('data-post-react-url')+'?id='+encodeURIComponent(String(post.id).replace('db-','')),{reaction:newReaction}).then(function(result){post.liked=result.liked;post.reaction=result.reaction;post.likes=result.likes;article.querySelector('.like-control').classList.remove('reactions-open');article.querySelector('[data-action="toggle-reactions"]').setAttribute('aria-expanded','false');updateEngagement(article,post);showToast(result.liked?'Đã thả '+(reactionInfo[result.reaction]||reactionInfo.Like).label.toLowerCase()+'.':'Đã bỏ cảm xúc.');}).catch(function(error){showToast(error.message);});
            else { var selected=button.dataset.action==='choose-reaction'?button.dataset.reaction:'Like';if(oldReaction===selected)delete demoReactions[post.id];else demoReactions[post.id]=selected;persist();article.querySelector('.like-control').classList.remove('reactions-open');article.querySelector('[data-action="toggle-reactions"]').setAttribute('aria-expanded','false');updateEngagement(article,post);showToast(demoReactions[post.id]?'Đã thả '+reactionInfo[demoReactions[post.id]].label.toLowerCase()+'.':'Đã bỏ cảm xúc.'); }
            return;
        }
        if (button.dataset.commentAction) {
            var commentRow=button.closest('.comment-row'), commentId=button.dataset.commentId, action=button.dataset.commentAction;
            if (action === 'report') { openReportForm(commentRow, appShell.getAttribute('data-mod-report-comment-url'), commentId); return; }
            if(String(commentId).indexOf('local-')===0){if(action==='delete'&&!confirm('Xóa bình luận này?'))return;Object.keys(demoComments).some(function(key){var comments=demoComments[key]||[],index=comments.findIndex(function(c){return String(c.id)===String(commentId);});if(index<0)return false;if(action==='hide')comments[index].hidden=true;else comments.splice(index,1);demoComments[key]=comments;return true;});persist();commentRow.remove();post.comments=Math.max(0,(post.comments||0)-1);article.querySelector('[data-comment-count]').textContent=post.comments;showToast(action==='hide'?'Đã ẩn bình luận mẫu.':'Đã xóa bình luận mẫu.');return;}
            if(action==='delete'&&!confirm('Xóa vĩnh viễn bình luận này?'))return;
            var url=action==='hide'?appShell.getAttribute('data-mod-hide-comment-url'):appShell.getAttribute('data-mod-delete-comment-url');
            adminPost(url+'?id='+commentId,{},function(){if(action==='hide')commentRow.querySelector('.comment-bubble').innerHTML='<b>Bình luận đã được ẩn</b>';else commentRow.remove();post.comments=Math.max(0,(post.comments||0)-1);article.querySelector('[data-comment-count]').textContent=post.comments;showToast(action==='hide'?'Đã ẩn bình luận.':'Đã xóa bình luận.');});return;
        }
        if (button.dataset.action === 'edit') { openModal(post); return; }
        function securedPost(url, values, success) {
            var form = new URLSearchParams(values || {}); form.append('__RequestVerificationToken', document.querySelector('input[name="__RequestVerificationToken"]').value);
            fetch(url, { method:'POST', headers:{'Content-Type':'application/x-www-form-urlencoded; charset=UTF-8','Accept':'application/json'}, body:form.toString() }).then(function(r){ if(!r.ok) return r.text().then(function(t){throw apiError(r,t,'Không đủ quyền.');}); return r.json(); }).then(function(){ if(success) success(); loadServerPosts(); }).catch(function(err){showToast(err.message);});
        }
        var postId = String(post.id).replace('db-', '');
        if (button.dataset.action === 'delete') { if(!confirm('Xóa bài viết này?'))return;securedPost(appShell.getAttribute('data-post-delete-url') + '?id=' + encodeURIComponent(postId), {}, function(){showToast('Đã xóa bài viết.');}); return; }
        if (button.dataset.action === 'approve') { securedPost(appShell.getAttribute('data-post-review-url') + '?id=' + encodeURIComponent(postId), {decision:'approve'}, function(){showToast('Đã duyệt bài viết.');}); return; }
        if (button.dataset.action === 'reject') {
            var existingForm = article.querySelector('.reject-post-form');
            if (existingForm) { existingForm.querySelector('textarea').focus(); return; }
            var rejectForm = document.createElement('form');
            rejectForm.className = 'reject-post-form';
            rejectForm.innerHTML = '<label>Lý do từ chối<textarea rows="3" maxlength="1000" required></textarea></label><button type="submit" class="secondary-action">Xác nhận từ chối</button> <button type="button" class="secondary-action">Hủy</button>';
            article.appendChild(rejectForm);
            var reasonField = rejectForm.querySelector('textarea');
            reasonField.focus();
            rejectForm.querySelector('[type=button]').addEventListener('click', function () { rejectForm.remove(); button.focus(); });
            rejectForm.addEventListener('submit', function (event) {
                event.preventDefault();
                var reason = reasonField.value.trim();
                if (!reason) { showToast('Vui lòng nhập lý do từ chối.'); reasonField.focus(); return; }
                var submit = rejectForm.querySelector('[type=submit]');
                submit.disabled = true;
                sendPost(appShell.getAttribute('data-post-review-url') + '?id=' + encodeURIComponent(postId), { decision: 'reject', rejectReason: reason })
                    .then(function () { showToast('Đã từ chối bài viết.'); loadServerPosts(); })
                    .catch(function (error) { submit.disabled = false; showToast(error.message); });
            });
            return;
        }
        if (button.dataset.action === 'feature') { securedPost(appShell.getAttribute('data-post-feature-url') + '?id=' + encodeURIComponent(postId), {featured:post.featured?'false':'true'}, function(){showToast('Đã cập nhật bài nổi bật.');}); return; }
        if (button.dataset.action === 'hide' || button.dataset.action === 'unhide') { securedPost(appShell.getAttribute('data-post-hide-url') + '?id=' + encodeURIComponent(postId), {hidden:button.dataset.action==='hide'?'true':'false'}, function(){showToast(button.dataset.action==='hide'?'Đã ẩn bài viết.':'Đã khôi phục bài viết.');}); return; }
        if (button.dataset.action === 'report') { openReportForm(article, appShell.getAttribute('data-post-report-url'), postId); return; }
        if (button.dataset.action === 'save') { if(/^db-\d+$/.test(String(post.id))) securedPost(appShell.getAttribute('data-post-bookmark-url') + '?id=' + encodeURIComponent(postId), {}, function(){ showToast(post.saved ? 'Đã bỏ lưu bài viết.' : 'Đã lưu bài viết.'); });else {if(saved.indexOf(post.id)>-1){saved=saved.filter(function(id){return id!==post.id;});showToast('Đã bỏ lưu bài viết.');}else{saved.push(post.id);showToast('Đã lưu bài viết.');}persist();render();} return; }
    });
    list.addEventListener('submit', function(e){
        var form=e.target.closest('form[data-comment-form]');if(!form)return;e.preventDefault();
        var article=form.closest('.post-card'), post=posts.find(function(p){return p.id===article.dataset.id;}), input=form.elements.content, content=input.value.trim();if(!content||!post)return;
        if(/^db-\d+$/.test(String(post.id))) sendPost(appShell.getAttribute('data-post-comment-url')+'?id='+encodeURIComponent(String(post.id).replace('db-','')),{content:content}).then(function(result){post.comments=result.comments;input.value='';article.querySelector('[data-comment-count]').textContent=post.comments;loadComments(post,article);showToast('Đã đăng bình luận.');}).catch(function(error){showToast(error.message);});
        else {var bucket=demoComments[post.id]||[];bucket.push({id:'local-'+Date.now(),userId:currentUserId,author:currentUser&&(currentUser.displayName||currentUser.name)||'Thành viên',content:content,avatar:'https://i.pravatar.cc/80?u='+encodeURIComponent(currentUserId||'member'),createdAt:new Date().toISOString()});demoComments[post.id]=bucket;post.comments=(post.comments||0)+1;persist();input.value='';article.querySelector('[data-comment-count]').textContent=post.comments;loadComments(post,article);showToast('Đã đăng bình luận.');}
    });
    document.getElementById('inviteBtn').addEventListener('click', function () { copyText(location.origin+location.pathname,'Đã sao chép liên kết cộng đồng.'); });
    document.getElementById('memberManageBtn').addEventListener('click', function(){ if(currentRole !== 'Moderator' && currentRole !== 'Admin') return; setView('members', 'Thành viên'); refreshRolePanels(); loadReports(1); window.scrollTo(0, 0); });
    document.getElementById('adminPanelBtn').addEventListener('click', function(){ if(currentRole!=='Admin')return; setView('admin', 'Quản trị'); refreshRolePanels(); window.scrollTo(0, 0); });
    document.getElementById('adminPanelLink').addEventListener('click', function(e){e.preventDefault();document.getElementById('adminPanelBtn').click();});
    document.querySelectorAll('[data-close-panel]').forEach(function(b){b.addEventListener('click',function(){setView('common', 'Sảnh chung');});});
    document.getElementById('managedUsers').addEventListener('click', function(e){
        var mute=e.target.closest('[data-mute-member]'); if(mute){adminPost(appShell.getAttribute('data-mod-mute-url')+'?id='+mute.dataset.muteMember,{hours:'24'},function(){showToast('Đã hạn chế tương tác thành viên trong 24 giờ.');refreshRolePanels();});return;}
        var setRole=e.target.closest('[data-set-role]'); if(setRole){var id=setRole.dataset.setRole,select=document.querySelector('[data-role-select="'+id+'"]');adminPost(appShell.getAttribute('data-admin-set-role-url')+'?id='+id,{role:select.value},function(){showToast('Đã cập nhật vai trò.');refreshRolePanels();});return;}
        var ban=e.target.closest('[data-account-ban]'); if(ban){var id=ban.dataset.accountBan,endpoint=ban.dataset.banAction==='unban'?'data-admin-unban-url':'data-admin-ban-url';adminPost(appShell.getAttribute(endpoint)+'?id='+id,{},function(){showToast('Đã cập nhật trạng thái tài khoản.');refreshRolePanels();});}
    });
    document.getElementById('adminMembers').addEventListener('click', function(e){ var b=e.target.closest('[data-account-ban],[data-set-role]'); if(!b)return; var id=b.dataset.accountBan||b.dataset.setRole; if(b.dataset.setRole){var select=document.querySelector('#adminMembers [data-role-select="'+id+'"]');adminPost(appShell.getAttribute('data-admin-set-role-url')+'?id='+id,{role:select.value},refreshRolePanels);} else {var endpoint=b.dataset.banAction==='unban'?'data-admin-unban-url':'data-admin-ban-url';adminPost(appShell.getAttribute(endpoint)+'?id='+id,{},refreshRolePanels);} });
    document.getElementById('adminPanel').addEventListener('click', function(e){var edit=e.target.closest('[data-edit-category]');if(edit){document.getElementById('categoryAdminForm').dataset.editId=edit.dataset.editCategory;document.getElementById('adminGameName').value=edit.dataset.name;document.getElementById('adminGameSlug').value=edit.dataset.slug;document.getElementById('categoryAdminForm').querySelector('[type=submit]').textContent='Lưu danh mục';document.getElementById('cancelCategoryEdit').hidden=false;document.getElementById('adminGameName').focus();return;}var c=e.target.closest('[data-delete-category]');if(c){adminPost(appShell.getAttribute('data-admin-delete-category-url')+'?id='+c.dataset.deleteCategory,{},function(){showToast('Đã xóa danh mục.');loadAdminCategories();loadGameCategories();});return;}var t=e.target.closest('[data-delete-tag]');if(t)adminPost(appShell.getAttribute('data-admin-delete-tag-url')+'?id='+t.dataset.deleteTag,{},function(){loadAdminTags();});});
    function resetCategoryForm(){var form=document.getElementById('categoryAdminForm');form.reset();delete form.dataset.editId;form.querySelector('[type=submit]').textContent='Thêm danh mục';document.getElementById('cancelCategoryEdit').hidden=true;}
    document.getElementById('cancelCategoryEdit').addEventListener('click',resetCategoryForm);
    document.getElementById('categoryAdminForm').addEventListener('submit',function(e){e.preventDefault();var values={gameName:document.getElementById('adminGameName').value,slug:document.getElementById('adminGameSlug').value};if(e.target.dataset.editId)values.id=e.target.dataset.editId;adminPost(appShell.getAttribute('data-admin-save-category-url'),values,function(){resetCategoryForm();loadAdminCategories();loadGameCategories();loadServerPosts();showToast('Đã lưu danh mục game.');});});
    document.getElementById('tagAdminForm').addEventListener('submit',function(e){e.preventDefault();adminPost(appShell.getAttribute('data-admin-save-tag-url'),{name:document.getElementById('adminTagName').value,slug:document.getElementById('adminTagSlug').value},function(){e.target.reset();loadAdminTags();showToast('Đã thêm tag.');});});
    document.getElementById('shareCommunity').addEventListener('click', function () { copyText(location.origin+location.pathname,'Đã sao chép liên kết cộng đồng.'); });
    document.getElementById('notificationBtn').addEventListener('click', function () { showToast('Bạn chưa có thông báo mới.'); });
    document.getElementById('communityOptions').addEventListener('click', function () { showToast('Đây là sảnh chung của cộng đồng game thủ.'); });
    document.getElementById('seeTopics').addEventListener('click', function () { document.querySelector('.categories-label').scrollIntoView({behavior:'smooth'}); showToast('Chọn chủ đề ở menu bên trái để khám phá'); });
    render();
    refreshAccount();
    window.addEventListener('focus', refreshAccount);
    window.setInterval(function () { if (currentUser && !document.hidden) refreshAccount(); }, 3000);
    if (location.hash === '#my-posts') setView('mine', 'Bài viết của tôi');
    else if (location.hash === '#saved') setView('saved', 'Đã lưu');
    loadGameCategories();
    loadServerPosts();
}());
