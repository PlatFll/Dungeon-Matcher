# Local Windows release helper. No network or store operations.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidateSet('Sign','Verify','TestApk')][string]$Action,
    [Parameter(Mandatory)][string]$AndroidTools,
    [Parameter(Mandatory)][string]$InputFile,
    [Parameter(Mandatory)][string]$Version,
    [Parameter(Mandatory)][int]$VersionCode,
    [string]$OutputFile
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
Add-Type -AssemblyName System.Security
Add-Type -AssemblyName System.IO.Compression.FileSystem
$expectedId = 'com.smallholdgames.dungeonmatcher'
$alias = 'dungeonmatcher-upload'
# Public certificate fingerprint. Update only after a deliberate upload-key reset.
$pin = '840B158E6D98FEBD377EDF16EC2C74E86F35D010F46B27A6F4F2D3F416DBAD2B'
$jdk = Join-Path $AndroidTools 'OpenJDK\bin'
$java = Join-Path $jdk 'java.exe'
$bundletool = (Get-ChildItem -LiteralPath "$AndroidTools\Tools" -Filter 'bundletool-all-*.jar' | Sort-Object Name -Descending | Select-Object -First 1).FullName
$inputPath = (Get-Item -LiteralPath $InputFile).FullName
if ($VersionCode -lt 1 -or $VersionCode -gt 2100000000 -or $Version -notmatch '^\d+\.\d+\.\d+$') { throw 'Invalid release version or version code.' }

function Get-ReleaseHash([string]$file) {
    # Unity's child process may not expose the PowerShell Utility module.
    $hash = [Security.Cryptography.SHA256]::Create()
    $stream = [IO.File]::OpenRead($file)
    try { return [BitConverter]::ToString($hash.ComputeHash($stream)).Replace('-','') }
    finally { $stream.Dispose(); $hash.Dispose() }
}

function Test-PlayManifest([string]$file) {
    [xml]$doc = & $java -jar $bundletool dump manifest "--bundle=$file" --module=base
    if ($LASTEXITCODE) { throw 'Could not read the bundle manifest.' }
    $root = $doc.DocumentElement
    $ns = 'http://schemas.android.com/apk/res/android'
    $app = $root.SelectSingleNode('application')
    $sdk = $root.SelectSingleNode('uses-sdk')
    if ($root.GetAttribute('package') -cne $expectedId -or
        $root.GetAttribute('versionName',$ns) -cne $Version -or
        $root.GetAttribute('versionCode',$ns) -ne "$VersionCode" -or
        $app.GetAttribute('debuggable',$ns) -eq 'true' -or $app.GetAttribute('testOnly',$ns) -eq 'true' -or
        [int]$sdk.GetAttribute('targetSdkVersion',$ns) -lt 36) { throw 'Wrong app identity, version, target SDK or development flags.' }
    & $java -jar $bundletool validate "--bundle=$file" | Out-Null
    if ($LASTEXITCODE) { throw 'Android bundle validation failed.' }
    $config = & $java -jar $bundletool dump config "--bundle=$file"
    if ($LASTEXITCODE -or ($config -join '') -notmatch 'PAGE_ALIGNMENT_16K') { throw 'Missing 16 KB bundle alignment request.' }
}

function Test-PlaySignature([string]$file) {
    # Use a temporary PUBLIC certificate trust store. Verification needs no private key.
    $pem = (& "$jdk\keytool.exe" -printcert -rfc -jarfile $file) -join [Environment]::NewLine
    $certs = [regex]::Matches($pem, '(?s)-----BEGIN CERTIFICATE-----(.*?)-----END CERTIFICATE-----')
    if ($LASTEXITCODE -or $certs.Count -ne 1) { throw 'Expected exactly one public upload certificate.' }
    $sha = [Security.Cryptography.SHA256]::Create()
    try { $digest = $sha.ComputeHash([Convert]::FromBase64String($certs[0].Groups[1].Value)) } finally { $sha.Dispose() }
    if ([BitConverter]::ToString($digest).Replace('-','') -ne $pin) { throw 'Wrong upload certificate.' }
    $trust = Join-Path ([IO.Path]::GetTempPath()) ([guid]::NewGuid().ToString('N') + '.jks')
    try {
        $certs[0].Value | & "$jdk\keytool.exe" -importcert -noprompt -alias $alias -keystore $trust -storetype JKS -storepass public-only
        if ($LASTEXITCODE) { throw 'Failed to pin the public certificate.' }
        & "$jdk\jarsigner.exe" -verify -strict -keystore $trust -storetype JKS -storepass public-only $file $alias
        if ($LASTEXITCODE) { throw 'The signature did not cover the entire bundle or was invalid.' }
    } finally {
        if (Test-Path -LiteralPath $trust) { Remove-Item -LiteralPath $trust }
    }
}

function Write-SignedBundle([string]$source, [string]$target) {
    $dir = Join-Path $env:USERPROFILE 'SmallHold Games\Signing\Dungeon Matcher'
    $store = Join-Path $dir 'DungeonMatcher-Upload.keystore'
    $zip = [IO.Compression.ZipFile]::OpenRead($source)
    try {
        if ($zip.Entries.FullName -match '^META-INF/[^/]+\.(SF|RSA|DSA|EC)$') { throw 'Refusing to co-sign an existing signature.' }
    } finally { $zip.Dispose() }
    $start = New-Object Diagnostics.ProcessStartInfo
    $start.FileName = Join-Path $jdk 'jarsigner.exe'
    $start.UseShellExecute = $false
    $start.CreateNoWindow = $true
    $start.RedirectStandardInput = $true
    $start.Arguments = "-keystore ""$store"" -storetype PKCS12 -storepass:env DM_UPLOAD -sigalg SHA256withRSA -digestalg SHA-256 -signedjar ""$target"" ""$source"" $alias"
    $secret = [Security.Cryptography.ProtectedData]::Unprotect([IO.File]::ReadAllBytes("$dir\Upload.dpapi"),$null,[Security.Cryptography.DataProtectionScope]::CurrentUser)
    try {
        $start.EnvironmentVariables['DM_UPLOAD'] = [Text.Encoding]::UTF8.GetString($secret)
        $proc = [Diagnostics.Process]::Start($start)
    } finally {
        $start.EnvironmentVariables.Remove('DM_UPLOAD')
        [Array]::Clear($secret,0,$secret.Length)
    }
    try {
        $proc.StandardInput.Close()
        $proc.WaitForExit()
        if ($proc.ExitCode) { throw "Upload signing failed with exit code $($proc.ExitCode)." }
    } finally { $proc.Dispose() }
}

if ($Action -eq 'TestApk') {
    $buildTools = (Get-ChildItem -LiteralPath "$AndroidTools\SDK\build-tools" -Directory | Where-Object Name -match '^\d+\.\d+\.\d+$' | Sort-Object { [version]$_.Name } -Descending | Select-Object -First 1).FullName
    $badging = & "$buildTools\aapt2.exe" dump badging $inputPath
    $prefix = "package: name='$expectedId.playtest' versionCode='$VersionCode' versionName='$Version'"
    if ($LASTEXITCODE -or !$badging[0].StartsWith($prefix) -or $badging -match '^application-debuggable' -or $badging -notcontains "application-label:'Dungeon Matcher Test'") { throw 'Wrong test APK settings.' }
    & "$buildTools\zipalign.exe" -c -P 16 4 $inputPath
    if ($LASTEXITCODE) { throw 'APK alignment check failed.' }
    $identity = & $java -jar "$buildTools\lib\apksigner.jar" verify --print-certs $inputPath
    if ($LASTEXITCODE -or !($identity -match '^Signer #1 certificate DN: .*CN=Android Debug')) { throw 'Expected a verified local debug certificate.' }
} elseif ($Action -eq 'Sign') {
    if (!$OutputFile -or (Test-Path -LiteralPath $OutputFile)) { throw 'Choose a fresh output path.' }
    $temp = Join-Path (Split-Path -Parent $OutputFile) ([guid]::NewGuid().ToString('N') + '.aab')
    try {
        Test-PlayManifest $inputPath
        Write-SignedBundle $inputPath $temp
        Test-PlaySignature $temp
        Test-PlayManifest $temp
        $checksum = Get-ReleaseHash $temp
        [IO.File]::Move($temp,$OutputFile)
    } finally {
        if (Test-Path -LiteralPath $temp) { Remove-Item -LiteralPath $temp }
    }
} else {
    Test-PlaySignature $inputPath
    Test-PlayManifest $inputPath
}
if ($Action -ne 'Sign') { $checksum = Get-ReleaseHash $inputPath }
Write-Output "DM_VERIFIED $Action $Version ($VersionCode) SHA256 $checksum"
