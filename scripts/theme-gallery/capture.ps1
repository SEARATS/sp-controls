# Requires the temporary theme-gallery bridge and an unobstructed encyclopedia.
param([Parameter(Mandatory)][string]$Cli)
$ErrorActionPreference = 'Stop'
$stage = Join-Path $PSScriptRoot '../../preview/captures'
New-Item -ItemType Directory -Force $stage | Out-Null
. "$PSScriptRoot/common.ps1"

foreach ($theme in 'vanilla','alternative') {
  $result=Invoke-GalleryCli ui-gallery --confirm
  if ($result.theme -ne $theme) { throw "Expected $theme. Start with a fresh gallery bridge." }
  Start-Sleep -Milliseconds 600
  Save-GalleryTabs $theme
  Select-SampleTab 'Settings'
  if ($theme -eq 'alternative') { Click-Gallery 'Show all settings' }
  else { Click-Gallery 'Advanced' }
  Save-GalleryFrame "$theme-advanced"
  Select-SampleTab 'Native controls'
  Click-Gallery 'Show popup'
  Save-GalleryFrame "$theme-popup"
  Click-Gallery 'Show popup'
}
