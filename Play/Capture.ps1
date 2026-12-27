[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidateSet('en','bg')][string]$Language,
    [Parameter(Mandatory)][ValidateSet('01-week','02-editor','03-time','04-alarm')][string]$Screen,
    [string]$Serial = 'emulator-5554',
    [string]$Adb = 'C:\Program Files (x86)\Android\android-sdk\platform-tools\adb.exe'
)
$ErrorActionPreference = 'Stop'
if ($Serial -notmatch '^emulator-[0-9]+$') { throw 'Use an Android emulator.' }
$focus = & $Adb -s $Serial shell dumpsys window windows | Select-String 'mCurrentFocus='
if ("$focus" -notmatch 'com\.tiriron\.dayline/') { throw 'Open My Day on the emulator first.' }
$dest = Join-Path $PSScriptRoot "screenshots/$Language"
New-Item -ItemType Directory -Force $dest | Out-Null
$file = Join-Path $dest "$Screen.png"
if (Test-Path $file) { throw 'Capture already exists. Rename it before retaking.' }
$job = New-Object Diagnostics.Process
$job.StartInfo.FileName = $Adb
$job.StartInfo.Arguments = "-s $Serial exec-out screencap -p"
$job.StartInfo.UseShellExecute = $false
$job.StartInfo.RedirectStandardOutput = $true
$job.StartInfo.CreateNoWindow = $true
[void]$job.Start()
$buffer = New-Object IO.MemoryStream
$job.StandardOutput.BaseStream.CopyTo($buffer)
$job.WaitForExit()
$bytes = $buffer.ToArray()
if ($job.ExitCode -or $bytes.Length -lt 24 -or [BitConverter]::ToString($bytes,0,8) -ne '89-50-4E-47-0D-0A-1A-0A') { throw 'Invalid PNG' }
[IO.File]::WriteAllBytes($file,$bytes)
Write-Output $file
