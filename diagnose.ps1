$ErrorActionPreference = 'Continue'
$OutputEncoding = [System.Text.UTF8Encoding]::new($false)
[Console]::OutputEncoding = [System.Text.UTF8Encoding]::new($false)

$here = $PSScriptRoot
$bad = 0
$warn = 0
$report = New-Object System.Collections.Generic.List[string]
function Add-Line($tag, $text) {
    $color = 'Gray'
    if ($tag -eq 'OK ') { $color = 'Green' }
    elseif ($tag -eq '!! ') { $color = 'Red' }
    elseif ($tag -eq '?? ') { $color = 'Yellow' }
    Write-Host "$tag $text" -ForegroundColor $color
    $script:report.Add("$tag $text")
}

Write-Host ""
Write-Host "===== 深度沟通 诊断 =====" -ForegroundColor Cyan
Write-Host ""

# 1. DSH 是否安装
$dshExe = 'D:\deepseek\DeepSeek Harness.exe'
$dshVer = $null
if (Test-Path $dshExe) {
    $dshVer = (Get-Item $dshExe).VersionInfo.FileVersion
    Add-Line 'OK ' "DSH 已安装，版本 $dshVer"
} else {
    Add-Line '!! ' "没找到 DSH：$dshExe"
    $bad++
}

# 2. DSH 是否在跑
$dshProc = Get-Process -Name 'DeepSeek Harness' -ErrorAction SilentlyContinue | Select-Object -First 1
if ($dshProc) { Add-Line 'OK ' "DSH 正在运行（PID $($dshProc.Id)）" }
else { Add-Line '?? ' "DSH 没在运行——插件只有 DSH 开着才有意义" ; $warn++ }

# 3. 版本闸门
$known = Join-Path $here '已验证版本.txt'
if ((Test-Path $known) -and $dshVer) {
    $expect = (Get-Content $known -Raw -Encoding UTF8).Trim()
    if ($dshVer -eq $expect) { Add-Line 'OK ' "版本与验证过的一致（$dshVer）" }
    else { Add-Line '?? ' "版本不一致：验证过的是 $expect，现在是 $dshVer。大版本变化后语音那条可能失效" ; $warn++ }
}

# 4. 配置里有没有登记我们
$profRoot = Join-Path $env:USERPROFILE '.dsh\profiles'
$prof = Join-Path $profRoot 'desktop'
if (-not (Test-Path (Join-Path $prof 'package.json'))) {
    $cand = Get-ChildItem $profRoot -Directory -ErrorAction SilentlyContinue | Where-Object { Test-Path (Join-Path $_.FullName 'package.json') } | Select-Object -First 1
    if ($cand) { $prof = $cand.FullName }
}
$pluginSrc = Join-Path $here 'plugin'
$wantLink = $pluginSrc.TrimEnd('\').Replace('\', '/')

$pkgPath = Join-Path $prof 'package.json'
if (Test-Path $pkgPath) {
    try {
        $json = Get-Content $pkgPath -Raw -Encoding UTF8 | ConvertFrom-Json
        $dep = $null
        if ($json.dependencies -and $json.dependencies.PSObject.Properties['@local/deep-conversation']) {
            $dep = $json.dependencies.'@local/deep-conversation'
        }
        if ($dep -eq "link:$wantLink") { Add-Line 'OK ' "已登记依赖（$prof）：$dep" }
        elseif ($dep) { Add-Line '?? ' "依赖指向的不是当前文件夹：$dep（应为 link:$wantLink）——双击 Deep Conversation 深度沟通.exe 会自动修" ; $warn++ }
        else { Add-Line '!! ' "配置里没有登记：$pkgPath（插件没装上）" ; $bad++ }

        if ($json.dsh -and $json.dsh.profile -and (@($json.dsh.profile.bundles) -contains '@local/deep-conversation')) {
            Add-Line 'OK ' "bundles 里已启用"
        } else {
            Add-Line '!! ' "bundles 里没有 @local/deep-conversation（插件不会被加载）"
            $bad++
        }
    } catch {
        Add-Line '!! ' "配置读不出来：$pkgPath —— $($_.Exception.Message)"
        $bad++
    }
} else {
    Add-Line '!! ' "找不到 DSH 配置：$pkgPath"
    $bad++
}

# 5. 插件文件在不在（真身就在本文件夹）
$client = Join-Path $pluginSrc 'client.js'
if (Test-Path $client) {
    $len = (Get-Item $client).Length
    $hash = 'N/A'
    try { $hash = (Get-FileHash $client -Algorithm SHA256).Hash.Substring(0, 8) }
    catch {
        try {
            $sha = [System.Security.Cryptography.SHA256]::Create()
            $fs = [System.IO.File]::OpenRead($client)
            $bytes = $sha.ComputeHash($fs)
            $fs.Close(); $sha.Dispose()
            $hex = -join ($bytes | ForEach-Object { $_.ToString('x2') })
            $hash = $hex.Substring(0, 8).ToUpper()
        } catch { $hash = 'N/A' }
    }
    Add-Line 'OK ' "插件文件在：$client（$len 字节，指纹 $hash）"
} else {
    Add-Line '!! ' "插件文件不见了：$client —— 客户端文件夹是不是被拆散了？重新解压一份"
    $bad++
}

# 6. 链接指得对不对
$link = Join-Path $prof 'node_modules\@local\deep-conversation'
if (Test-Path $link) {
    $item = Get-Item $link -Force
    $t = $null
    if ($item.LinkType -and $item.Target) { $t = @($item.Target)[0] }
    if ($t -and ($t.TrimEnd('\') -ieq $pluginSrc.TrimEnd('\'))) {
        Add-Line 'OK ' "链接有效：$link -> $t"
    } else {
        Add-Line '?? ' "链接指向别处：$t（应为 $pluginSrc）——双击 Deep Conversation 深度沟通.exe 会自动修" ; $warn++
    }
} else {
    Add-Line '!! ' "没有链接：$link（插件加载不到）"
    $bad++
}

# 7. 面板在不在跑
$panel = Get-Process | Where-Object { $_.ProcessName -like '*深度沟通*' -or $_.ProcessName -like 'Deep Conversation*' } | Select-Object -First 1
if ($panel) { Add-Line 'OK ' "面板在运行（PID $($panel.Id)）" }
else { Add-Line '?? ' "面板没在运行——字幕条不会出现，语音和截图键也不响应" ; $warn++ }

# 8. 本地桥通不通
try {
    $r = Invoke-WebRequest 'http://127.0.0.1:49321/hold' -UseBasicParsing -TimeoutSec 3
    Add-Line 'OK ' "本地桥通：$($r.Content)"
} catch {
    Add-Line '?? ' "本地桥连不上：$($_.Exception.Message)（面板没开，或被别的程序占了 49321）" ; $warn++
}

Add-Line '' ''
if ($bad -gt 0) { $verdict = "有 $bad 项必须修，$warn 项提醒。" ; Write-Host "结论：$verdict" -ForegroundColor Red }
elseif ($warn -gt 0) { $verdict = "没有硬伤，$warn 项提醒。" ; Write-Host "结论：$verdict" -ForegroundColor Yellow }
else { $verdict = '一切正常。' ; Write-Host "结论：$verdict" -ForegroundColor Green }

$out = Join-Path $here 'Diagnose result 诊断结果.txt'
$head = @(
    '深度沟通 诊断结果',
    ('时间：' + (Get-Date -Format 'yyyy-MM-dd HH:mm:ss')),
    ('计算机：' + $env:COMPUTERNAME + '  用户：' + $env:USERNAME),
    ('客户端目录：' + $here),
    ('结论：' + $verdict),
    ''
)
[System.IO.File]::WriteAllLines($out, ($head + $report), (New-Object System.Text.UTF8Encoding($true)))
Write-Host ""
Write-Host "结果已写入：$out（发回给作者即可）" -ForegroundColor Cyan
