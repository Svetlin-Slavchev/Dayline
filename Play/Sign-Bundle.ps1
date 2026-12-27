# Run from the repository root in PowerShell, after building Release.
[CmdletBinding()]
param(
    [string]$JavaHome = $env:JAVA_HOME,
    [string]$BundleTool = 'C:\Program Files\dotnet\packs\Microsoft.Android.Sdk.Windows\37.2.31\tools\bundletool.jar'
)
$ErrorActionPreference = 'Stop'
if (!$JavaHome) { $JavaHome = 'C:\Program Files\Android\openjdk\jdk-21.0.13.1' }
$bundle = 'Mobile/obj/Release/net11.0-android/android/bin/com.tiriron.dayline.aab'
$target = 'Play/MyDay-1.0.0-1.aab'
if (!(Test-Path -LiteralPath $bundle)) { throw "Missing $bundle" }
$secure = Import-Clixml .signing/upload.xml
try {
    $env:NOTEBOOK_UPLOAD_PASS = [Net.NetworkCredential]::new('', $secure).Password
    & "$JavaHome/bin/jarsigner.exe" -keystore .signing/upload.p12 -storetype PKCS12 -storepass:env NOTEBOOK_UPLOAD_PASS -signedjar $target $bundle notebook-upload
    if ($LASTEXITCODE) { throw 'Signing failed' }
    & "$JavaHome/bin/jarsigner.exe" -verify -strict -keystore .signing/upload.p12 -storetype PKCS12 -storepass:env NOTEBOOK_UPLOAD_PASS $target notebook-upload
    if ($LASTEXITCODE) { throw 'Signature verification failed' }
} finally {
    Remove-Item Env:NOTEBOOK_UPLOAD_PASS -ErrorAction SilentlyContinue
}
& "$JavaHome/bin/java.exe" -jar $BundleTool validate "--bundle=$target"
if ($LASTEXITCODE) { throw 'Bundle validation failed' }
Get-FileHash $target

