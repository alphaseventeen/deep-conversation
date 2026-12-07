param([switch]$Quiet)
$ErrorActionPreference = 'Stop'
$OutputEncoding = [System.Text.UTF8Encoding]::new($false)
[Console]::OutputEncoding = [System.Text.UTF8Encoding]::new($false)

function Say($msg, $color = 'Gray') { if (-not $Quiet) { Write-Host $msg -ForegroundColor $color } }
function Fail($msg) {
    if (-not $Quiet) {
        Write-Host ""
        Write-Host "[失败] $msg" -ForegroundColor Red
        Write-Host "没有改动任何文件。" -ForegroundColor Yellow
    } else {
        Write-Host "FAIL $msg"
    }
    exit 1
}

# 包名（改名过：旧的 @local/hold-talk，新的 @local/deep-conversation）
$pkgName   = '@local/deep-conversation'
$legacyName = '@local/hold-talk'

# 插件真身就在本文件夹的 plugin\ 里，不再往 AppData 复制（只存在一个位置）
$src = Join-Path $PSScriptRoot 'plugin'
if (-not (Test-Path (Join-Path $src 'package.json'))) { Fail "安装包不完整：找不到 plugin\package.json" }

$profRoot = Join-Path $env:USERPROFILE '.dsh\profiles'
if (-not (Test-Path $profRoot)) { Fail "找不到 DSH 配置目录：$profRoot（先装 DSH 并启动过一次）" }

$prof = Join-Path $profRoot 'desktop'
if (-not (Test-Path (Join-Path $prof 'package.json'))) {
    $cand = Get-ChildItem $profRoot -Directory | Where-Object { Test-Path (Join-Path $_.FullName 'package.json') } | Select-Object -First 1
    if (-not $cand) { Fail "在 $profRoot 下找不到任何带 package.json 的配置" }
    $prof = $cand.FullName
}

$pkgPath = Join-Path $prof 'package.json'
$nmDir   = Join-Path $prof 'node_modules\@local'
$nmPath  = Join-Path $nmDir 'deep-conversation'
$legacyNm = Join-Path $nmDir 'hold-talk'
$linkPath = $src.TrimEnd('\').Replace('\', '/')

$raw = Get-Content $pkgPath -Raw -Encoding UTF8
$json = $raw | ConvertFrom-Json

# 迁移：把旧包名的登记、链接清掉，避免同名插件加载两份
$legacySeen = $false
if (Test-Path $legacyNm) {
    Remove-Item $legacyNm -Recurse -Force -ErrorAction SilentlyContinue
    $legacySeen = $true
}
if ($json.dependencies -and $json.dependencies.PSObject.Properties[$legacyName]) {
    $json.dependencies.PSObject.Properties.Remove($legacyName)
    $legacySeen = $true
}
if ($json.dsh -and $json.dsh.profile -and $json.dsh.profile.bundles) {
    $old = @($json.dsh.profile.bundles)
    $kept = @($old) | Where-Object { $_ -ne $legacyName }
    if ($kept.Count -ne $old.Count) {
        $json.dsh.profile | Add-Member -NotePropertyName bundles -NotePropertyValue $kept -Force
        $legacySeen = $true
    }
}
if ($legacySeen) { Say "已清理旧包名 $legacyName 的登记" }

# 再看现状：依赖登记对不对、链接指不指得回来
$depNow = $null
if ($json.dependencies -and $json.dependencies.PSObject.Properties[$pkgName]) {
    $depNow = $json.dependencies.$pkgName
}
$bundleOk = $false
if ($json.dsh -and $json.dsh.profile -and $json.dsh.profile.bundles) {
    $bundleOk = @($json.dsh.profile.bundles) -contains $pkgName
}
$linkOk = $false
if (Test-Path $nmPath) {
    $item = Get-Item $nmPath -Force
    if ($item.LinkType -and $item.Target) {
        $t = @($item.Target)[0]
        $linkOk = ($t.TrimEnd('\') -ieq $src.TrimEnd('\'))
    }
}

if ($depNow -eq "link:$linkPath" -and $bundleOk -and $linkOk -and -not $legacySeen) {
    Say "已经装好了，什么都没改。"
    Write-Host "OK"
    exit 0
}

# 需要改动，才备份
Copy-Item $pkgPath "$pkgPath.bak-deeptalk-$(Get-Date -Format 'yyyyMMdd-HHmmss')" -Force
Say "DSH 配置：$prof"

if (-not $json.dependencies) { $json | Add-Member -NotePropertyName dependencies -NotePropertyValue ([pscustomobject]@{}) }
$json.dependencies | Add-Member -NotePropertyName $pkgName -NotePropertyValue "link:$linkPath" -Force

if (-not $json.dsh) { Fail "配置里没有 dsh 字段，DSH 版本可能不匹配" }
if (-not $json.dsh.profile) { $json.dsh | Add-Member -NotePropertyName profile -NotePropertyValue ([pscustomobject]@{}) }
$bundles = @()
if ($json.dsh.profile.bundles) { $bundles = @($json.dsh.profile.bundles) }
if ($bundles -notcontains $pkgName) { $bundles += $pkgName }
$json.dsh.profile | Add-Member -NotePropertyName bundles -NotePropertyValue $bundles -Force

$out = $json | ConvertTo-Json -Depth 20
[System.IO.File]::WriteAllText($pkgPath, $out, (New-Object System.Text.UTF8Encoding($false)))
Say "已登记到 DSH 配置"

New-Item -ItemType Directory -Force -Path $nmDir | Out-Null
if (Test-Path $nmPath) { Remove-Item $nmPath -Recurse -Force }
New-Item -ItemType Junction -Path $nmPath -Target $src | Out-Null
Say "已链接：$nmPath -> $src"

Say ""
Say "装好了。完全退出 DSH 再打开，输入框下方状态行右侧会出现『深度沟通』角标。" 'Green'
Write-Host "CHANGED"
