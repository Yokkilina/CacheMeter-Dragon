$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
Add-Type -AssemblyName System.Drawing
$src=[Drawing.Bitmap]::FromFile((Resolve-Path avatar.png).Path)
$sizes=16,20,24,32,40,48,64,96,128,256
$bw=[IO.BinaryWriter]::new([IO.File]::Create("$PSScriptRoot\dragon.ico"))
$bw.Write([uint16]0);$bw.Write([uint16]1);$bw.Write([uint16]$sizes.Count)
$offset=6+16*$sizes.Count
$data=[Collections.Generic.List[byte[]]]::new()
foreach($n in $sizes){
 $bmp=[Drawing.Bitmap]::new($n,$n)
 $g=[Drawing.Graphics]::FromImage($bmp)
 $g.InterpolationMode='HighQualityBicubic'
 $g.PixelOffsetMode='HighQuality'
 $g.DrawImage($src,0,0,$n,$n)
 $g.Dispose()
 $ms=[IO.MemoryStream]::new()
 $bmp.Save($ms,[Drawing.Imaging.ImageFormat]::Png)
 $data.Add($ms.ToArray())
 $bw.Write([byte]($n%256));$bw.Write([byte]($n%256));$bw.Write([uint16]0)
 $bw.Write([uint16]1);$bw.Write([uint16]32);$bw.Write([int]$ms.Length);$bw.Write([int]$offset)
 $offset+=$ms.Length
 $ms.Dispose();$bmp.Dispose()
}
foreach($bytes in $data){$bw.Write($bytes)}
$bw.Dispose();$src.Dispose()
