# Requires the temporary theme-gallery bridge and an unobstructed encyclopedia.
param([Parameter(Mandatory)][string]$Cli)
$ErrorActionPreference = 'Stop'
$stage = Join-Path $PSScriptRoot '../../preview/captures'
New-Item -ItemType Directory -Force $stage | Out-Null
Add-Type -AssemblyName System.Drawing

$ErrorActionPreference='Stop'
function Invoke-GalleryCli {
  $raw=& $cli @args --timeout 60 --json
  if($LASTEXITCODE){throw ($raw -join ' ')}
  $raw | ConvertFrom-Json
}
function Get-GalleryTabs { Invoke-GalleryCli inspect --where 'Name == "ControlsGalleryTabs"' }
function Save-GalleryFrame([string]$name) {
  Start-Sleep -Milliseconds 460
  $shot=Invoke-GalleryCli screenshot
  if ($shot.width -ne 2560 -or $shot.height -ne 1600) { throw 'Recalibrate for this resolution.' }
  $image = [Drawing.Bitmap]::FromFile($shot.path)
  try {
    $crop = $image.Clone([Drawing.Rectangle]::new(59,89,1541,1126),[Drawing.Imaging.PixelFormat]::Format24bppRgb)
    try {
      if ($crop.GetPixel(900,5).ToArgb() -ne [Drawing.Color]::FromArgb(30,31,34).ToArgb()) {
        throw 'Window not visible at expected position. Check the full CLI screenshot.'
      }
      $crop.Save("$stage/$name.png",[Drawing.Imaging.ImageFormat]::Png)
    } finally { $crop.Dispose() }
  } finally { $image.Dispose() }
  "$name $($shot.width)x$($shot.height)"
}

function Save-GalleryTabs([string]$theme) {
  $info=Get-GalleryTabs
  if($info.results.Count -ne 1){throw "Missing gallery"}
  foreach($tab in $info.results[0].options){
    $ui=Get-GalleryTabs
    $null=Invoke-GalleryCli select --snapshot $ui.snapshot --id $ui.results[0].id --index $tab.index
    $slug=($tab.text.ToLowerInvariant() -replace '[^a-z0-9]+','-')
    Save-GalleryFrame "$theme-$slug"
  }
}


function Select-SampleTab([string]$title) {
 $ui=Get-GalleryTabs
 $option=$ui.results[0].options | Where-Object text -eq $title
 $null=Invoke-GalleryCli select --snapshot $ui.snapshot --id $ui.results[0].id --index $option.index
}
function Click-Gallery([string]$label) {
 $ui=Invoke-GalleryCli inspect --where ('Enabled && Text == "'+$label+'"')
 $button=@($ui.results | Where-Object {$_.type -in 'Button','ToggleButton'})
 if($button.Count -ne 1){throw "Expected one $label button"}
 $null=Invoke-GalleryCli click --snapshot $ui.snapshot --id $button[0].id
}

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
