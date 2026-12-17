$ErrorActionPreference = 'Stop'
$OutputEncoding = [System.Text.UTF8Encoding]::new($false)
[Console]::OutputEncoding = [System.Text.UTF8Encoding]::new($false)

Write-Host "Deep Conversation 深度沟通 - Uninstall 卸载" -ForegroundColor Cyan
Write-Host ""

# 新旧两个包名都清，避免旧版本装过的机器留下孤儿登记
$names = @('@local/deep-conversation', '@local/deep-conversation-ch', '@local/deep-conversation-en', '@local/hold-talk')
$links = @('deep-conversation', 'deep-conversation-ch', 'deep-conversation-en', 'hold-talk')

$profRoot = Join-Path $env:USERPROFILE '.dsh\profiles'
if (-not (Test-Path $profRoot)) { Write-Host "这台机器上没有 DSH，无需卸载。"; exit 0 }

Get-ChildItem $profRoot -Directory | ForEach-Object {
    $pkgPath = Join-Path $_.FullName 'package.json'
    if (-not (Test-Path $pkgPath)) { return }
    $json = Get-Content $pkgPath -Raw -Encoding UTF8 | ConvertFrom-Json
    $dirty = $false
    foreach ($n in $names) {
        if ($json.dependencies -and $json.dependencies.PSObject.Properties.Name -contains $n) {
            $json.dependencies.PSObject.Properties.Remove($n); $dirty = $true
        }
        if ($json.dsh -and $json.dsh.profile -and $json.dsh.profile.bundles) {
            $b = @($json.dsh.profile.bundles) | Where-Object { $_ -ne $n }
            if (@($json.dsh.profile.bundles).Count -ne $b.Count) {
                $json.dsh.profile.bundles = $b; $dirty = $true
            }
        }
    }
    if ($dirty) {
        Copy-Item $pkgPath "$pkgPath.bak-remove-deep-conversation-$(Get-Date -Format 'yyyyMMdd-HHmmss')" -Force
        [System.IO.File]::WriteAllText($pkgPath, ($json | ConvertTo-Json -Depth 20), (New-Object System.Text.UTF8Encoding($false)))
        Write-Host "已从配置移除：$pkgPath"
    }
    # 只删链接本身，绝不能递归删——它指向的是客户端里的 plugin，递归会把真身一起删掉
    foreach ($l in $links) {
        $nmPath = Join-Path $_.FullName "node_modules\@local\$l"
        if (Test-Path $nmPath) {
            [System.IO.Directory]::Delete($nmPath, $false)
            Write-Host "已删除链接：$nmPath"
        }
    }
}

# 旧版本曾经往这里拷过一份副本，有就顺手清掉（新版不再用这个位置）
$legacy = Join-Path $env:LOCALAPPDATA 'DeepTalk\hold-talk'
if (Test-Path $legacy) {
    Remove-Item $legacy -Recurse -Force
    Write-Host "已清理旧版副本：$legacy"
    $legacyParent = Split-Path $legacy -Parent
    if ((Test-Path $legacyParent) -and -not (Get-ChildItem $legacyParent -Force)) { Remove-Item $legacyParent -Force }
}

Write-Host ""
Write-Host "Uninstalled. Restart DSH to take effect. 卸载完成，重启 DSH 后生效。" -ForegroundColor Green
Write-Host "（客户端文件夹本身没动，plugin\ 还在；再双击主程序会自动接回去 / the client folder is untouched, just run the app again.）"
