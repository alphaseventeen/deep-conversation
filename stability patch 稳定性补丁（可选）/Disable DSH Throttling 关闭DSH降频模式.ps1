param([switch]$NoRestart)

$ErrorActionPreference = 'Stop'
$flags = '--disable-background-timer-throttling --disable-renderer-backgrounding --disable-backgrounding-occluded-windows'
$exeName = 'DeepSeek Harness.exe'

function Say($text, $color = 'Gray') { Write-Host $text -ForegroundColor $color }

Write-Host ''
Say '深度沟通 · DSH 不降频模式' 'White'
Write-Host ''

# 找 DSH 的 exe：先看正在跑的进程，再看快捷方式，最后看常见安装位置
$exe = $null
$all = Get-CimInstance Win32_Process -Filter "Name = '$exeName'" -ErrorAction SilentlyContinue
$p = $all | Where-Object { $_.CommandLine -notlike '*--type=*' -and $_.CommandLine -notlike '*.js*' } | Select-Object -First 1
if ($p -and $p.ExecutablePath) { $exe = $p.ExecutablePath }
if (-not $exe) {
  $lnk = Get-ChildItem "$env:PUBLIC\Desktop", "$env:USERPROFILE\Desktop", "$env:APPDATA\Microsoft\Windows\Start Menu\Programs", "$env:APPDATA\Microsoft\Internet Explorer\Quick Launch\User Pinned\TaskBar", "$env:ProgramData\Microsoft\Windows\Start Menu\Programs" -Filter '*.lnk' -Recurse -ErrorAction SilentlyContinue |
    Where-Object { $_.BaseName -like '*DeepSeek*' -or $_.BaseName -like '*Harness*' } | Select-Object -First 1
  if ($lnk) {
    $sh0 = New-Object -ComObject WScript.Shell
    $t = $sh0.CreateShortcut($lnk.FullName).TargetPath
    if ($t -and (Test-Path $t)) { $exe = $t }
  }
}
if (-not $exe) {
  foreach ($c in @('D:\deepseek\DeepSeek Harness.exe', "$env:LOCALAPPDATA\Programs\DeepSeek Harness\DeepSeek Harness.exe")) {
    if (Test-Path $c) { $exe = $c; break }
  }
}
if (-not $exe -or -not (Test-Path $exe)) {
  Say '没找到 DeepSeek Harness.exe。先启动一次 DSH，再运行本脚本。' 'Red'
  Read-Host '按回车退出' | Out-Null
  exit 1
}

# 给桌面 / 开始菜单里指向它的快捷方式补上参数
$sh = New-Object -ComObject WScript.Shell
$changed = 0
$found = 0
$dirs = @("$env:USERPROFILE\Desktop", "$env:PUBLIC\Desktop", "$env:APPDATA\Microsoft\Windows\Start Menu\Programs", "$env:APPDATA\Microsoft\Internet Explorer\Quick Launch\User Pinned\TaskBar", "$env:ProgramData\Microsoft\Windows\Start Menu\Programs")
foreach ($d in $dirs) {
  if (-not (Test-Path $d)) { continue }
  foreach ($lnkFile in Get-ChildItem $d -Filter '*.lnk' -Recurse -ErrorAction SilentlyContinue) {
    try {
      $s = $sh.CreateShortcut($lnkFile.FullName)
      if ($s.TargetPath -ne $exe) { continue }
      $found++
      if ($s.Arguments -like '*--disable-background-timer-throttling*') { continue }
      $s.Arguments = (($s.Arguments + ' ' + $flags).Trim())
      $s.Save()
      $changed++
      Say ("  已改  " + $lnkFile.Name) 'Green'
    } catch { }
  }
}
Say ("快捷方式 找到 {0} 个，改动 {1} 个" -f $found, $changed)

if ($NoRestart) { exit 0 }

$mains = @(Get-CimInstance Win32_Process -Filter "Name = '$exeName'" -ErrorAction SilentlyContinue |
  Where-Object { $_.CommandLine -notlike '*--type=*' -and $_.CommandLine -notlike '*.js*' })

if ($mains.Count -gt 0) {
  Say '正在关闭 DSH（含子进程）...'
  foreach ($m in $mains) {
    & taskkill /PID $m.ProcessId /T /F 2>&1 | Out-Null
  }
  for ($i = 0; $i -lt 24; $i++) {
    Start-Sleep -Milliseconds 500
    $left = @(Get-CimInstance Win32_Process -Filter "Name = '$exeName'" -ErrorAction SilentlyContinue |
      Where-Object { $_.CommandLine -notlike '*--type=*' -and $_.CommandLine -notlike '*.js*' })
    if ($left.Count -eq 0) { break }
  }
  if ($left.Count -gt 0) {
    Say '没能关掉正在运行的 DSH（可能权限不够）。请右键用管理员身份运行本脚本。' 'Red'
    Write-Host ''
    Read-Host '按回车关闭' | Out-Null
    exit 1
  }
} else {
  Say '正在启动 DSH...'
}
Start-Process -FilePath $exe -ArgumentList $flags
Start-Sleep -Seconds 3

$main = $null
for ($i = 0; $i -lt 20; $i++) {
  Start-Sleep -Milliseconds 500
  $main = Get-CimInstance Win32_Process -Filter "Name = '$exeName'" -ErrorAction SilentlyContinue |
    Where-Object { $_.CommandLine -notlike '*--type=*' -and $_.CommandLine -notlike '*.js*' } |
    Select-Object -First 1
  if ($main) { break }
}
if ($main -and $main.CommandLine -like '*--disable-background-timer-throttling*') {
  Say '完成。DSH 已按不降频方式运行。' 'Green'
} else {
  Say '参数没带上，可能是被别的启动器接管了。请用桌面快捷方式手动打开一次。' 'Red'
}

Write-Host ''
Read-Host '按回车关闭' | Out-Null
