# Use HubGallery.cs as the disposable bridge fixture instead of UiGallery.cs.
param([Parameter(Mandatory)][string]$Cli, [Parameter(Mandatory)][string]$OutputDirectory)
. "$PSScriptRoot/common.ps1"
$stage = (New-Item -ItemType Directory -Force $OutputDirectory).FullName
# The 1600-high game uses 1600/1080 pixels per UI unit. The references use 4/3.
$scale = (1600/1080)/(4/3)
foreach ($theme in 'alternative','vanilla') {
    $result = Invoke-GalleryCli ui-gallery --confirm
    if ($result.theme -ne $theme) { throw "Expected $theme. Start with a fresh gallery bridge." }
    Start-Sleep -Milliseconds 900
    Save-GalleryFrame "$theme-interface" 1067 746 $scale
    Click-Gallery 'Weapons Control'
    Save-GalleryFrame "$theme-debug" 1067 560 $scale
    Click-Gallery 'Damage Model'
    Save-GalleryFrame "$theme-damage" 1130 560 $scale
    Click-Gallery 'Special Effects'
    Save-GalleryFrame "$theme-effects" 1067 629 $scale
    $panel = Invoke-GalleryCli ui-gallery --confirm
    if ($panel.theme -ne 'status') { throw 'Expected status view' }
    Save-GalleryFrame "$theme-status" 1067 629 $scale
}
