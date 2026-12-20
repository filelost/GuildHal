param([string]$BaseUrl = 'http://localhost:61713')
$ErrorActionPreference = 'Stop'
$name = 'SecurityTest' + [Guid]::NewGuid().ToString('N').Substring(0, 12)
$email = $name.ToLowerInvariant() + '@example.invalid'
$password = [Guid]::NewGuid().ToString('N') + '!Aa9'
$userId = 0
function Sql([string]$query) {
    $connection = [System.Data.SqlClient.SqlConnection]::new('Data Source=.\SQLEXPRESS;Initial Catalog=GuildHal;Integrated Security=True')
    try { $connection.Open(); $cmd = $connection.CreateCommand(); $cmd.CommandText = $query; return $cmd.ExecuteNonQuery() } finally { $connection.Dispose() }
}
function Token($page) { $match = [regex]::Match($page.Content, 'name="__RequestVerificationToken" type="hidden" value="([^"]+)"'); if (!$match.Success) { throw 'Antiforgery token missing' }; return $match.Groups[1].Value }
try {
    $page = Invoke-WebRequest "$BaseUrl/" -SessionVariable session -UseBasicParsing
    $registered = Invoke-RestMethod "$BaseUrl/Account/Register" -Method Post -WebSession $session -Body @{ name=$name; email=$email; password=$password; __RequestVerificationToken=(Token $page) }
    $userId = [int]$registered.id
    $page = Invoke-WebRequest "$BaseUrl/" -WebSession $session -UseBasicParsing
    $token = Token $page
    $post = Invoke-RestMethod "$BaseUrl/Posts/Create" -Method Post -WebSession $session -Body @{ title=$name; body='Security test post'; categoryId=1; action='submit'; __RequestVerificationToken=$token }
    if ($post.status -ne 'Pending') { throw 'Post did not enter Pending' }
    Sql "UPDATE dbo.Users SET MutedUntil=DATEADD(hour,1,SYSUTCDATETIME()) WHERE Id=$userId" | Out-Null
    try { Invoke-WebRequest "$BaseUrl/Posts/React?id=1" -Method Post -WebSession $session -Body @{ __RequestVerificationToken=$token } -UseBasicParsing | Out-Null; throw 'Muted user could react' } catch { if ($_.Exception.Response.StatusCode.value__ -ne 403) { throw } }
    $status = Invoke-RestMethod "$BaseUrl/Account/Status" -WebSession $session
    if (!$status.authenticated) { throw 'Muted user was signed out' }
    Sql "UPDATE dbo.Users SET MutedUntil=NULL, Role='Moderator', RoleId=(SELECT Id FROM dbo.Roles WHERE Name='Moderator') WHERE Id=$userId" | Out-Null
    $moderatorPosts = Invoke-RestMethod "$BaseUrl/Posts/Index?search=$name" -WebSession $session
    if (@($moderatorPosts | Where-Object { $_.status -eq 'Pending' }).Count -ne 1) { throw 'Moderator cannot view pending post' }
    Sql "UPDATE dbo.Users SET Status='Banned' WHERE Id=$userId" | Out-Null
    $bannedPosts = Invoke-RestMethod "$BaseUrl/Posts/Index?search=$name" -WebSession $session
    if (@($bannedPosts | Where-Object { $_.status -ne 'Published' }).Count -ne 0) { throw 'Banned moderator can read unpublished posts' }
    $status = Invoke-RestMethod "$BaseUrl/Account/Status" -WebSession $session
    if ($status.authenticated) { throw 'Banned user remains authenticated' }
    Sql "UPDATE dbo.Users SET Status='Active' WHERE Id=$userId" | Out-Null
    $loginPage = Invoke-WebRequest "$BaseUrl/" -WebSession $session -UseBasicParsing
    Invoke-RestMethod "$BaseUrl/Account/Login" -Method Post -WebSession $session -Body @{ email=$email; password=$password; __RequestVerificationToken=(Token $loginPage) } | Out-Null
    $resetToken = [Guid]::NewGuid().ToString('N') + [Guid]::NewGuid().ToString('N')
    $sha = [System.Security.Cryptography.SHA256]::Create()
    try { $tokenHash = [Convert]::ToBase64String($sha.ComputeHash([Text.Encoding]::UTF8.GetBytes($resetToken))) } finally { $sha.Dispose() }
    Sql "INSERT dbo.PasswordResetTokens(TokenHash,UserId,ExpiresAt) VALUES ('$tokenHash',$userId,DATEADD(minute,30,SYSUTCDATETIME()))" | Out-Null
    $resetPage = Invoke-WebRequest "$BaseUrl/Account/ResetPassword?token=$resetToken" -WebSession $session -UseBasicParsing
    $newPassword = [Guid]::NewGuid().ToString('N') + '!Aa9'
    $result = Invoke-WebRequest "$BaseUrl/Account/ResetPassword" -Method Post -WebSession $session -Body @{ token=$resetToken; password=$newPassword; confirmation=$newPassword; __RequestVerificationToken=(Token $resetPage) } -UseBasicParsing
    if ($result.Content -notmatch 'role="status"') { throw 'Password reset failed' }
    $replay = Invoke-WebRequest "$BaseUrl/Account/ResetPassword" -Method Post -WebSession $session -Body @{ token=$resetToken; password=$newPassword; confirmation=$newPassword; __RequestVerificationToken=(Token $resetPage) } -UseBasicParsing
    if ($replay.Content -notmatch 'role="alert"') { throw 'Reset token could be reused' }
    $status = Invoke-RestMethod "$BaseUrl/Account/Status" -WebSession $session
    if ($status.authenticated) { throw 'Old session survived password reset' }
    Write-Output 'PASS: pending post, mute, banned moderator, one-time password reset.'
} finally {
    if ($userId -gt 0) {
        Sql "DELETE FROM dbo.SecurityAudit WHERE ActorId=$userId; DELETE FROM dbo.PasswordResetTokens WHERE UserId=$userId; DELETE FROM dbo.Posts WHERE AuthorId=$userId AND Title='$name'; DELETE FROM dbo.Users WHERE Id=$userId AND Email='$email'" | Out-Null
    }
}
