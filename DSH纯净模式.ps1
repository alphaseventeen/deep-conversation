param([switch]$NoRestart)

$ErrorActionPreference = 'Stop'
$exeName = 'DeepSeek Harness.exe'

function Say($text, $color = 'Gray') { Write-Host $text -ForegroundColor $color }

Write-Host ''
Say '深度沟通 · DSH 常规模式' 'White'
Write-Host ''

$exe = $null
$p = Get-CimInstance Win32_Process -Filter "Name = '$exeName'" -ErrorAction SilentlyContinue | Select-Object -First 1
if ($p -and $p.ExecutablePath) { $exe = $p.ExecutablePath }
if (-not $exe) {
  $lnk = Get-ChildItem "$env:USERPROFILE\Desktop", "$env:APPDATA\Microsoft\Windows\Start Menu\Programs" -Filter '*.lnk' -Recurse -ErrorAction SilentlyContinue |
    Where-Object { $_.BaseName -like '*DeepSeek*' -or $_.BaseName -like '*Harness*' } | Select-Object -First 1
  if ($lnk) {
    $sh0 = New-Object -ComObject WScript.Shell
    $t = $sh0.CreateShortcut($lnk.FullName).TargetPath
    if ($t -and (Test-Path $t)) { $exe = $t }
  }
}
if (-not $exe -or -not (Test-Path $exe)) {
  Say '没找到 DeepSeek Harness.exe。先启动一次 DSH，再运行本脚本。' 'Red'
  Read-Host '按回车退出' | Out-Null
  exit 1
}

$sh = New-Object -ComObject WScript.Shell
$changed = 0
$found = 0
$dirs = @("$env:USERPROFILE\Desktop", "$env:PUBLIC\Desktop", "$env:APPDATA\Microsoft\Windows\Start Menu\Programs", "$env:ProgramData\Microsoft\Windows\Start Menu\Programs")
foreach ($d in $dirs) {
  if (-not (Test-Path $d)) { continue }
  foreach ($lnkFile in Get-ChildItem $d -Filter '*.lnk' -Recurse -ErrorAction SilentlyContinue) {
    try {
      $s = $sh.CreateShortcut($lnkFile.FullName)
      if ($s.TargetPath -ne $exe) { continue }
      $found++
      if ($s.Arguments -notlike '*--disable-background-timer-throttling*') { continue }
      $keep = ($s.Arguments -split '\s+') | Where-Object {
        $_ -and $_ -ne '--disable-background-timer-throttling' -and $_ -ne '--disable-renderer-backgrounding' -and $_ -ne '--disable-backgrounding-occluded-windows'
      }
      $s.Arguments = ($keep -join ' ').Trim()
      $s.Save()
      $changed++
      Say ("  已改  " + $lnkFile.Name) 'Green'
    } catch { }
  }
}
Say ("快捷方式 找到 {0} 个，改动 {1} 个" -f $found, $changed)

if ($NoRestart) { exit 0 }

if ($p) {
  Say '正在重启 DSH...'
  Stop-Process -Id $p.ProcessId -Force -ErrorAction SilentlyContinue
  Start-Sleep -Seconds 2
} else {
  Say '正在启动 DSH...'
}
Start-Process -FilePath $exe
Start-Sleep -Seconds 3

$now = Get-CimInstance Win32_Process -Filter "Name = '$exeName'" -ErrorAction SilentlyContinue | Select-Object -First 1
if ($now -and $now.CommandLine -like '*--disable-background-timer-throttling*') {
  Say '参数还在，可能是从别的启动器打开的。请改用桌面快捷方式。' 'Red'
} else {
  Say '完成。DSH 已恢复常规启动。' 'Green'
}
Write-Host ''
Read-Host '按回车关闭' | Out-Null
