$ErrorActionPreference = 'Stop'
$testName = 'ProfileTest' + [Guid]::NewGuid().ToString('N').Substring(0, 12)
$testEmail = $testName.ToLowerInvariant() + '@example.invalid'
$testPassword = [Guid]::NewGuid().ToString('N') + '!aA9'
$baseUrl = 'http://localhost:61704'
$testImagePath = Join-Path ([IO.Path]::GetTempPath()) ($testName + '.png')
$invalidImagePath = Join-Path ([IO.Path]::GetTempPath()) ($testName + '-invalid.png')
$uploadedNames = @()
try {
    [IO.File]::WriteAllBytes($testImagePath, [Convert]::FromBase64String('iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+/a9sAAAAASUVORK5CYII='))
    [IO.File]::WriteAllText($invalidImagePath, 'not an image')
    $firstPage = Invoke-WebRequest "$baseUrl/" -SessionVariable testSession -UseBasicParsing
    $token = [regex]::Match($firstPage.Content, 'name="__RequestVerificationToken" type="hidden" value="([^"]+)"').Groups[1].Value
    if (-not $token) { throw 'Missing initial antiforgery token' }
    $registration = Invoke-RestMethod "$baseUrl/Account/Register" -Method Post -WebSession $testSession -Body @{ name = $testName; email = $testEmail; password = $testPassword; __RequestVerificationToken = $token }
    $testId = [int]$registration.id
    $authenticatedPage = Invoke-WebRequest "$baseUrl/" -WebSession $testSession -UseBasicParsing
    $token = [regex]::Match($authenticatedPage.Content, 'name="__RequestVerificationToken" type="hidden" value="([^"]+)"').Groups[1].Value
    if (-not $token) { throw 'Missing authenticated antiforgery token' }
    $ownerBefore = Invoke-WebRequest "$baseUrl/thanh-vien/$testId" -WebSession $testSession -UseBasicParsing
    if ($ownerBefore.Content -notmatch 'enctype="multipart/form-data"' -or $ownerBefore.Content -notmatch 'name="avatarFile" type="file"' -or $ownerBefore.Content -notmatch 'name="coverFile" type="file"' -or $ownerBefore.Content -match 'name="avatarUrl"|name="coverUrl"') { throw 'Profile file selectors not rendered correctly' }
    if ($ownerBefore.Content -notmatch '<label class="profile-cover-picker" for="coverFile">' -or $ownerBefore.Content -notmatch '<label class="profile-avatar-picker" for="avatarFile">' -or ([regex]::Matches($ownerBefore.Content, 'form="profileForm"').Count -ne 2) -or $ownerBefore.Content -match 'profile-upload-button') { throw 'Image pickers are not attached to the profile images and form' }
    $newName = $testName + ' edited'
    $update = Invoke-WebRequest "$baseUrl/Account/UpdateProfile" -Method Post -WebSession $testSession -Form @{ displayName = $newName; bio = 'Xin chao cong dong'; avatarFile = Get-Item -LiteralPath $testImagePath; coverFile = Get-Item -LiteralPath $testImagePath; __RequestVerificationToken = $token } -UseBasicParsing
    $uploadedNames = @([regex]::Matches($update.Content, '/Content/ProfileImages/([a-f0-9]{32}\.png)') | ForEach-Object { $_.Groups[1].Value } | Select-Object -Unique)
    if ($update.Content -notmatch [regex]::Escape($newName) -or $update.Content -notmatch 'Xin chao cong dong' -or $uploadedNames.Count -ne 2) { throw 'Profile update or image upload did not persist' }
    foreach ($imageName in $uploadedNames) { $imageResponse = Invoke-WebRequest "$baseUrl/Content/ProfileImages/$imageName" -UseBasicParsing; if ($imageResponse.StatusCode -ne 200 -or $imageResponse.Headers['Content-Type'] -notmatch 'image/png') { throw 'Uploaded image is not accessible as PNG' } }
    $unchanged = Invoke-WebRequest "$baseUrl/Account/UpdateProfile" -Method Post -WebSession $testSession -Form @{ displayName = $newName; bio = 'Xin chao cong dong'; __RequestVerificationToken = $token } -UseBasicParsing
    foreach ($imageName in $uploadedNames) { if ($unchanged.Content -notmatch [regex]::Escape($imageName)) { throw 'Existing image changed when no replacement selected' } }
    $bookmark = Invoke-RestMethod "$baseUrl/Posts/Bookmark?id=1" -Method Post -WebSession $testSession -Body @{ __RequestVerificationToken = $token }
    if (-not $bookmark.saved) { throw 'Bookmark not saved' }
    $ownProfile = Invoke-WebRequest "$baseUrl/thanh-vien/$testId" -WebSession $testSession -UseBasicParsing
    $guestProfile = Invoke-WebRequest "$baseUrl/thanh-vien/$testId" -UseBasicParsing
    if ($ownProfile.Content -notmatch 'id="saved-posts"' -or $ownProfile.Content -notmatch '/bai-viet/1') { throw 'Saved article missing for owner' }
    if ($guestProfile.Content -match 'id="saved-posts"|name="avatarFile"|name="displayName"') { throw 'Private owner content visible to guest' }
    $otherProfile = Invoke-WebRequest "$baseUrl/thanh-vien/2" -WebSession $testSession -UseBasicParsing
    if ($testId -ne 2 -and $otherProfile.Content -match 'id="saved-posts"|name="avatarFile"|name="displayName"') { throw 'Private owner content visible to another account' }
    $invalidUpdate = Invoke-WebRequest "$baseUrl/Account/UpdateProfile" -Method Post -WebSession $testSession -Form @{ displayName = $newName; bio = 'invalid'; avatarFile = Get-Item -LiteralPath $invalidImagePath; __RequestVerificationToken = $token } -UseBasicParsing
    if ($invalidUpdate.Content -notmatch 'Xin chao cong dong' -or $invalidUpdate.Content -notmatch [regex]::Escape($uploadedNames[0])) { throw 'Invalid image was not rejected or old image changed' }
    Write-Output 'PASS: upload, persisted profile images and bio, rejected invalid image, owner bookmark and guest privacy.'
} finally {
    if ($testId -gt 0) {
        $cleanupQuery = "SET XACT_ABORT ON; BEGIN TRAN; DELETE FROM dbo.Bookmarks WHERE UserId=$testId AND EXISTS (SELECT 1 FROM dbo.Users WHERE Id=$testId AND Email='$testEmail'); DELETE FROM dbo.Users WHERE Id=$testId AND Email='$testEmail'; COMMIT;"
        & sqlcmd -S '.\SQLEXPRESS' -d GuildHal -E -b -Q $cleanupQuery | Out-Null
        if ($LASTEXITCODE -ne 0) { throw "Could not clean up temporary test user $testId" }
    }
    foreach ($imageName in $uploadedNames) {
        if ($imageName -match '^[a-f0-9]{32}\.png$') { Remove-Item -LiteralPath (Join-Path 'D:\GuildHal\Content\ProfileImages' $imageName) -ErrorAction SilentlyContinue }
    }
    Remove-Item -LiteralPath $testImagePath, $invalidImagePath -ErrorAction SilentlyContinue
}
