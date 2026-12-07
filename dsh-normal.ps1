param([switch]$NoRestart)

$ErrorActionPreference = 'Stop'
$exeName = 'DeepSeek Harness.exe'
$drop = @('--disable-background-timer-throttling', '--disable-renderer-backgrounding', '--disable-backgrounding-occluded-windows')

function Say($text, $color = 'Gray') { Write-Host $text -ForegroundColor $color }

Write-Host ''
Say 'Deep Conversation - DSH normal mode' 'White'
Write-Host ''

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
  Say 'DeepSeek Harness.exe not found. Start DSH once, then run this script again.' 'Red'
  Read-Host 'Press Enter to exit' | Out-Null
  exit 1
}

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
      if ($s.Arguments -notlike '*--disable-background-timer-throttling*') { continue }
      $keep = ($s.Arguments -split '\s+') | Where-Object { $_ -and ($drop -notcontains $_) }
      $s.Arguments = ($keep -join ' ').Trim()
      $s.Save()
      $changed++
      Say ("  updated  " + $lnkFile.Name) 'Green'
    } catch { }
  }
}
Say ("Shortcuts found {0}, updated {1}" -f $found, $changed)

if ($NoRestart) { exit 0 }

if ($p) {
  Say 'Restarting DSH...'
  Stop-Process -Id $p.ProcessId -Force -ErrorAction SilentlyContinue
  Start-Sleep -Seconds 4
} else {
  Say 'Starting DSH...'
}
Start-Process -FilePath $exe
Start-Sleep -Seconds 3

$now = @(Get-CimInstance Win32_Process -Filter "Name = '$exeName'" -ErrorAction SilentlyContinue | Where-Object { $_.CommandLine -like '*--disable-background-timer-throttling*' })
if ($now.Count -gt 0) {
  Say 'Flags are still there - DSH may have been started by another launcher. Use the desktop shortcut.' 'Red'
} else {
  Say 'Done. DSH is back to normal startup.' 'Green'
}
Write-Host ''
Read-Host 'Press Enter to close' | Out-Null
