Add-Type -AssemblyName System.Drawing

$ErrorActionPreference='Stop'
function Invoke-GalleryCli {
  $raw=& $cli @args --timeout 60 --json
  if($LASTEXITCODE){throw ($raw -join ' ')}
  $raw | ConvertFrom-Json
}
function Get-GalleryTabs { Invoke-GalleryCli inspect --where 'Name == "ControlsGalleryTabs"' }
function Save-GalleryFrame([string]$name, [int]$width=1541, [int]$height=1126, [double]$scale=1) {
  Start-Sleep -Milliseconds 460
  $shot=Invoke-GalleryCli screenshot
  if ($shot.width -ne 2560 -or $shot.height -ne 1600) { throw 'Recalibrate for this resolution.' }
  $image = [Drawing.Bitmap]::FromFile($shot.path)
  try {
    $crop = $image.Clone([Drawing.Rectangle]::new(59,89,[int]($width*$scale),[int]($height*$scale)),[Drawing.Imaging.PixelFormat]::Format24bppRgb)
    try {
      if ($crop.GetPixel(900,5).ToArgb() -ne [Drawing.Color]::FromArgb(30,31,34).ToArgb()) {
        throw 'Window not visible at expected position. Check the full CLI screenshot.'
      }
      if ($scale -eq 1) {
        $crop.Save("$stage/$name.png",[Drawing.Imaging.ImageFormat]::Png)
      } else {
        # The two gutters must show the theme canvas, never native scrollbar tracks.
        $canvas = if ($name.StartsWith('alternative-')) { 'ff1e2126' } else { 'ff1e2022' }
        if ($crop.GetPixel($crop.Width-7,130).Name -ne $canvas -or $crop.GetPixel(26,$crop.Height-7).Name -ne $canvas) {
          throw "Unexpected outer scrollbars or overlay in $name. Inspect $($shot.path)"
        }
        $frame = [Drawing.Bitmap]::new($crop,$width,$height)
        try { $frame.Save("$stage/$name.png",[Drawing.Imaging.ImageFormat]::Png) }
        finally { $frame.Dispose() }
      }
    } finally { $crop.Dispose() }
  } finally { $image.Dispose() }
  "$name ${width}x$height"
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
