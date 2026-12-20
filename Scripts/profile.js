(function () {
    var form = document.getElementById('profileForm');
    if (!form) return;
    var error = document.getElementById('profileUploadError');
    var files = [
        { input: document.getElementById('avatarFile'), preview: document.getElementById('avatarPreview'), fallback: document.getElementById('avatarFallback'), objectUrl: null },
        { input: document.getElementById('coverFile'), preview: document.getElementById('coverPreview'), fallback: null, objectUrl: null }
    ];
    files.forEach(function (entry) {
        var initialSrc = entry.preview.getAttribute('src');
        function restoreOriginal() {
            if (initialSrc) entry.preview.src = initialSrc;
            else entry.preview.removeAttribute('src');
            entry.preview.hidden = !initialSrc;
            if (entry.fallback) entry.fallback.hidden = !!initialSrc;
        }
        entry.input.addEventListener('change', function () {
            if (entry.objectUrl) { URL.revokeObjectURL(entry.objectUrl); entry.objectUrl = null; }
            restoreOriginal();
            error.hidden = true;
            var file = entry.input.files[0];
            if (!file) return;
            if (['image/jpeg', 'image/png'].indexOf(file.type) === -1 || file.size > 5 * 1024 * 1024) {
                error.textContent = 'Vui lòng chọn ảnh JPEG hoặc PNG, tối đa 5 MB cho mỗi ảnh.';
                error.hidden = false;
                entry.input.value = '';
                return;
            }
            entry.objectUrl = URL.createObjectURL(file);
            entry.preview.src = entry.objectUrl;
            entry.preview.hidden = false;
            if (entry.fallback) entry.fallback.hidden = true;
        });
    });
    window.addEventListener('pagehide', function () { files.forEach(function (entry) { if (entry.objectUrl) URL.revokeObjectURL(entry.objectUrl); }); });
}());
