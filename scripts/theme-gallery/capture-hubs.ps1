# Use HubGallery.cs as the disposable bridge fixture instead of UiGallery.cs.
param([Parameter(Mandatory)][string]$Cli, [Parameter(Mandatory)][string]$OutputDirectory)
. "$PSScriptRoot/common.ps1"
$stage = (New-Item -ItemType Directory -Force $OutputDirectory).FullName
foreach ($theme in 'vanilla','alternative') {
    $result = Invoke-GalleryCli ui-gallery --confirm
    if ($result.theme -ne $theme) { throw "Expected $theme. Start with a fresh gallery bridge." }
    Start-Sleep -Milliseconds 900
    Save-GalleryFrame "$theme-interface"
    Click-Gallery 'Weapons Control'
    Save-GalleryFrame "$theme-debug"
    Click-Gallery 'Damage Model'
    Save-GalleryFrame "$theme-damage"
    Click-Gallery 'Special Effects'
    Save-GalleryFrame "$theme-effects"
    Click-Gallery 'Mod status'
    Save-GalleryFrame "$theme-status"
}
