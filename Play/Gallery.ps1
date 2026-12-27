param([ValidatePattern('^emulator-\d+$')][string]$Serial='emulator-5554',
[string]$Adb='C:\Program Files (x86)\Android\android-sdk\platform-tools\adb.exe')
$ErrorActionPreference='Stop'
$pkg='com.tiriron.dayline.gallery'
function Invoke-DeviceCommand {
    $out=& $Adb -s $Serial @args
    if($LASTEXITCODE){throw "adb $args failed: $out"}
    $out
}
if((Invoke-DeviceCommand shell getprop ro.kernel.qemu) -ne '1'){throw 'Start the Android emulator first.'}
$size=(Invoke-DeviceCommand shell wm size) -join ' '
$restore='reset'
if($size -match 'Override size: (\d+x\d+)'){$restore=$Matches[1]}
$root=Join-Path $PSScriptRoot ('screenshots/'+(Get-Date -Format yyyyMMdd-HHmmss))
Invoke-DeviceCommand install -r (Join-Path $PSScriptRoot 'Gallery.apk')
$component=Invoke-DeviceCommand shell cmd package resolve-activity --brief $pkg | Select-Object -Last 1
if(!$component.StartsWith("$pkg/")){throw 'Missing demo activity'}
try {
    Invoke-DeviceCommand shell wm size 1080x1920
    foreach($lang in 'bg','en'){
        $dir=Join-Path $root $lang
        New-Item -ItemType Directory -Force $dir | Out-Null
        foreach($scene in '01-week','02-editor','03-time','04-alarm'){
            Invoke-DeviceCommand shell am force-stop $pkg
            Invoke-DeviceCommand shell am start -W -n $component --es lang $lang --es scene $scene
            Start-Sleep -Seconds 4
            $expected=if($scene -eq '04-alarm'){'AlarmActivity'}else{'MainActivity'}
            $focus=Invoke-DeviceCommand shell dumpsys window windows | Select-String 'mCurrentFocus='
            if("$focus" -notmatch "com\.tiriron\.dayline\.gallery/.*$expected"){throw "Unexpected screen: $focus"}
            $tmp="/data/local/tmp/gallery-$([guid]::NewGuid()).png"
            $file=Join-Path $dir "$scene.png"
            Invoke-DeviceCommand shell screencap -p $tmp
            Invoke-DeviceCommand pull $tmp $file
            Invoke-DeviceCommand shell rm $tmp
            $bytes=[IO.File]::ReadAllBytes($file)
            if([BitConverter]::ToString($bytes,16,8) -ne '00-00-04-38-00-00-07-80'){throw "Expected portrait 1080x1920: $file"}
        }
    }
} finally {
    Invoke-DeviceCommand shell wm size $restore
    Invoke-DeviceCommand shell am force-stop $pkg
}
Write-Output $root
