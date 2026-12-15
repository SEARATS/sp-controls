param([Parameter(Mandatory)][string]$BrowserDirectory,
      [string]$ReferenceDirectory = (Join-Path $PSScriptRoot '../../preview/captures'))
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$src=@"
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
public static class DiffStats {
 static byte[] Pixels(Bitmap bmp){
  var data=bmp.LockBits(new Rectangle(0,0,bmp.Width,bmp.Height),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
  var pixels=new byte[data.Stride*bmp.Height];Marshal.Copy(data.Scan0,pixels,0,pixels.Length);bmp.UnlockBits(data);return pixels;
 }
 public static double[] Compare(string a,string b){
  using(var A=new Bitmap(a))using(var B=new Bitmap(b)){
   if(A.Size!=B.Size)throw new Exception(B.Size.ToString());
   var x=Pixels(A);var y=Pixels(B);long sum=0;int changed=0;
   for(int i=0;i<x.Length;i+=4){int d=0;for(int c=0;c<3;c++){var v=Math.Abs(x[i+c]-y[i+c]);d=Math.Max(v,d);sum+=v;}if(d>16)changed++;}
   return new double[]{Math.Round((double)sum/(x.Length/4*3),3),Math.Round(400.0*changed/x.Length,2)};
  }
 }
}
"@
Add-Type -TypeDefinition $src -ReferencedAssemblies @([Drawing.Bitmap].Assembly.Location,[Drawing.Rectangle].Assembly.Location,[System.Runtime.InteropServices.Marshal].Assembly.Location,"System.Runtime.InteropServices","System.Drawing","System.Private.Windows.Core","System.Private.Windows.GdiPlus")
$BrowserDirectory = (Resolve-Path $BrowserDirectory).Path
$results=foreach($f in Get-ChildItem "$ReferenceDirectory" -Filter *.png){
 $path="$BrowserDirectory/$($f.Name)"
 if(!(Test-Path $path)){throw "Missing $path"}
 $v=[DiffStats]::Compare($f.FullName,$path)
 [pscustomobject]@{view=$f.BaseName;mean=$v[0];over16=$v[1]}

}
if ($results.Count -ne 20) {throw "Expected 20 reference PNGs."}
$results
