[CmdletBinding()]
param([switch]$SceneryOnly)
$ErrorActionPreference='Stop'
$menuProject=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$menuRoot=Join-Path $menuProject 'ArtSource/MenuUI'
$menuLibre=Join-Path $env:USERPROFILE 'Downloads/libresprite-development-windows-x86_64/libresprite.exe'
$menuTemp=Join-Path $menuProject '.utmp/MenuUI'
New-Item -ItemType Directory -Force -Path $menuTemp,(Join-Path $menuRoot 'native') | Out-Null
function Export-MenuScenery {
    foreach ($name in 'Logo','HallTall','AlcoveSurround') {
        $shop = $name -eq 'AlcoveSurround'
        $sourceFolder = if ($shop) { 'ArtSource/MouseMerchant/Native' } else { 'ArtSource/MenuUI/native' }
        $resourceFolder = if ($shop) { 'MerchantStall' } else { 'GlobalMenu' }
        $source = Join-Path $menuProject "$sourceFolder/$name.aseprite"
        $export = Join-Path $menuTemp "$name-$([guid]::NewGuid()).png"
        $job = Start-Process $menuLibre -ArgumentList ('-b "{0}" --save-as "{1}"' -f $source,$export) -WindowStyle Hidden -Wait -PassThru
        if ($job.ExitCode -ne 0 -or !(Test-Path -LiteralPath $export)) { throw "Unable to export $name" }
        if (!$shop) { Copy-Item -LiteralPath $export -Destination (Join-Path $menuRoot "native/$name.png") -Force }
        Copy-Item -LiteralPath $export -Destination (Join-Path $menuProject "Assets/_Game/Resources/UI/$resourceFolder/$name.png") -Force
        Remove-Item -LiteralPath $export
    }
}
if ($SceneryOnly) { Export-MenuScenery; return }
$menuScript=(Get-Content -LiteralPath (Join-Path $menuRoot 'BuildNative.js') -Raw).Replace('__ART_ROOT__',$menuRoot.Replace('\','/')+'/').Replace('__PROJECT_ROOT__',$menuProject.Replace('\','/')+'/')
$menuFile=Join-Path $menuTemp 'BuildNative.js'
[IO.File]::WriteAllText($menuFile,$menuScript)
$menuJob=Start-Process -FilePath $menuLibre -ArgumentList @('--script',('"{0}"' -f $menuFile)) -WindowStyle Hidden -PassThru
$menuJob.WaitForExit();$menuJob.Refresh();if($menuJob.ExitCode -ne 0){throw "LibreSprite build exit $($menuJob.ExitCode)"}
& (Join-Path $PSScriptRoot 'Normalize-FinalizedSourceLayers.ps1') -SourceRoot (Join-Path $menuRoot 'native')
$menuExports=Get-ChildItem -LiteralPath (Join-Path $menuRoot 'native') -Filter '*.aseprite' | Where-Object { $_.BaseName -notin 'HallTall','Logo' }
$menuScript=''
foreach($menuAsset in $menuExports){$menuPath=$menuAsset.FullName.Replace('\','/');$menuPng=[IO.Path]::ChangeExtension($menuPath,'.png');$menuScript+="app.open('$menuPath');app.activeSprite.saveAs('$menuPng',false);app.activeDocument.close();`n"}
$menuScript+='app.command.Exit();'
[IO.File]::WriteAllText($menuFile,$menuScript)
$menuJob=Start-Process -FilePath $menuLibre -ArgumentList @('--script',('"{0}"' -f $menuFile)) -WindowStyle Hidden -PassThru
$menuJob.WaitForExit();$menuJob.Refresh();if($menuJob.ExitCode -ne 0){throw "LibreSprite export exit $($menuJob.ExitCode)"}
Write-Output "LibreSprite authored and exported $($menuExports.Count) native assets."
# The user-approved extraction workflow supersedes the original simple frames.
& (Join-Path $PSScriptRoot 'Build-MenuFrames.ps1')
# Preserve Ali's saved LibreSprite room after the historical hall constructor.
# Its unchanged layered document and exact exports remain in AliEditedBackground;
# never regenerate or restore an older composition over the approved user edit.
foreach($menuExtension in @('.aseprite','.png')){
    Copy-Item -LiteralPath (Join-Path $menuRoot ('AliEditedBackground/native/Hall'+$menuExtension)) -Destination (Join-Path $menuRoot ('native/Hall'+$menuExtension)) -Force
}
Export-MenuScenery
