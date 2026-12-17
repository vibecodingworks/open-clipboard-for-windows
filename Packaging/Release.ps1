# Run in PowerShell 7 after building and testing the exact binaries to upload.
[CmdletBinding()]
param([switch]$Publish)

$ErrorActionPreference = 'Stop'
Push-Location -LiteralPath (Split-Path -Parent $PSScriptRoot)
try {
    $repo = 'vibecodingworks/open-clipboard-for-windows'
    $version = ([xml](Get-Content -Raw 'App/OpenClipboard.csproj')).Project.PropertyGroup.Version
    if ($version -notmatch '^\d+\.\d+\.\d+$') { throw 'Expected a Windows version like 0.1.2.' }
    $tag = "windows-$version-preview"
    $notes = "Packaging/Notes/$version.md"
    if (-not (Test-Path -LiteralPath $notes -PathType Leaf)) { throw "Missing $notes" }
    $origin = git remote get-url origin
    if ($LASTEXITCODE -or ($origin -replace '\.git$', '') -notin @(
        "https://github.com/$repo", "git@github.com:$repo", "ssh://git@github.com/$repo"
    )) { throw "Set origin to the Windows repository $repo before releasing." }
    $head = git rev-parse HEAD
    if ($LASTEXITCODE -or (git branch --show-current) -ne 'main' -or (git status --porcelain)) {
        throw 'Release from a clean main checkout.'
    }

    $prefix = "dist/Open-Clipboard-$version-Windows-x64"
    # Previews have no stable /latest redirect. Both landing pages must link
    # directly to the assets and release tag we are about to publish.
    $releases = "https://github.com/$repo/releases"
    $artifact = Split-Path -Leaf $prefix
    foreach ($readme in 'README.md', 'README.en.md') {
        $page = Get-Content -LiteralPath $readme -Raw -Encoding utf8
        # A URL in text (for example after an accidentally closed <a>) is
        # not a download link. Check the actual anchors in the README header.
        $links = @([regex]::Matches($page, '<a\s+[^>]*?\bhref="([^"]+)"[^>]*>') |
            ForEach-Object { $_.Groups[1].Value })
        if ($page -match '<a>\s*href\s*=') { throw "Fix the malformed anchor in $readme." }
        foreach ($link in "tag/$tag", "download/$tag/$artifact.msi", "download/$tag/$artifact.zip") {
            if ($links -cnotcontains "$releases/$link") {
                throw "Update $readme before publishing. Missing link to $releases/$link"
            }
        }
    }
    . (Join-Path $PSScriptRoot 'Layout.ps1')
    Test-OpenClipboardPayload -Files @(Get-OpenClipboardPayload) -Zip "$prefix.zip" -Directory 'dist'
    $assets = @("$prefix.msi", "$prefix.msi.sha256", "$prefix.zip", "$prefix.zip.sha256")
    foreach ($file in "$prefix.msi", "$prefix.zip") {
        $actual = (Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash
        if ($actual -ne (Get-Content -Raw "$file.sha256").Split(' ')[0]) { throw "Checksum mismatch for $file" }
    }
    $exe = Get-Item -LiteralPath 'dist/OpenClipboard.exe'
    if ($exe.VersionInfo.ProductVersion -ne "$version+$head") { throw 'Rebuild the installer from this commit.' }
    $remote = gh api "repos/$repo/git/ref/heads/main" --jq '.object.sha'
    if ($LASTEXITCODE -or $remote -ne $head) { throw 'Push main before publishing.' }
    Write-Host "Verified $tag at $head."
    if (-not $Publish) { return }

    # This repository may only have previews. No existing stable release is required.
    gh release create $tag --repo $repo --target $head --prerelease --latest=false --title "Open Clipboard for Windows $version · 探索版" --notes-file $notes @assets
    if ($LASTEXITCODE) { throw 'Publishing failed. Inspect the draft and tag before retrying.' }

    $release = gh release view $tag --repo $repo --json isDraft,isPrerelease,assets,url | ConvertFrom-Json
    if ($LASTEXITCODE -or $release.isDraft -or -not $release.isPrerelease) { throw 'Unexpected release state.' }
    if ($release.assets.Count -ne $assets.Count) { throw 'Unexpected release asset count.' }
    foreach ($file in $assets) {
        $name = Split-Path -Leaf $file
        $uploaded = $release.assets | Where-Object name -eq $name
        $digest = (Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash
        if ($uploaded.digest -ne "sha256:$digest") { throw "Uploaded asset mismatch for $name" }
    }
    git fetch --no-tags origin "refs/tags/${tag}:refs/tags/$tag"
    if ($LASTEXITCODE -or (git rev-parse $tag) -ne $head) { throw 'Unexpected remote tag target.' }

    Write-Host $release.url
} finally {
    Pop-Location
}
