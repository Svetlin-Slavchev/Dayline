[CmdletBinding()]
param([string]$JavaHome = $env:JAVA_HOME)
$ErrorActionPreference = 'Stop'
if (!$JavaHome) { $JavaHome = 'C:\Program Files\Android\openjdk\jdk-21.0.13.1' }
$path = Read-Host 'Absolute path for a NEW .p12 backup outside this project'
if (![IO.Path]::IsPathRooted($path) -or [IO.Path]::GetFullPath($path).StartsWith((Split-Path $PSScriptRoot),[StringComparison]::OrdinalIgnoreCase) -or (Test-Path -LiteralPath $path) -or $path -notlike '*.p12') { throw 'Choose a new .p12 path outside this project' }
$source = Import-Clixml (Join-Path $PSScriptRoot '../.signing/upload.xml')
$backup = Read-Host 'New backup password from your password manager (minimum 20 characters)' -AsSecureString
if ($backup.Length -lt 20) { throw 'Password too short' }
try {
    $env:NOTEBOOK_UPLOAD_PASS = [Net.NetworkCredential]::new('', $source).Password
    $env:NOTEBOOK_BACKUP_PASS = [Net.NetworkCredential]::new('', $backup).Password
    & "$JavaHome/bin/keytool.exe" -importkeystore -srckeystore (Join-Path $PSScriptRoot '../.signing/upload.p12') -srcstorepass:env NOTEBOOK_UPLOAD_PASS -srcalias notebook-upload -destkeystore $path -deststoretype PKCS12 -deststorepass:env NOTEBOOK_BACKUP_PASS -destkeypass:env NOTEBOOK_BACKUP_PASS
    if ($LASTEXITCODE) { throw 'Backup failed' }
    & "$JavaHome/bin/keytool.exe" -list -keystore $path -storepass:env NOTEBOOK_BACKUP_PASS -alias notebook-upload
    if ($LASTEXITCODE) { throw 'Verification failed' }
} finally {
    Remove-Item Env:NOTEBOOK_UPLOAD_PASS,Env:NOTEBOOK_BACKUP_PASS -ErrorAction SilentlyContinue
}
