$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    Add-Type -AssemblyName System.Drawing
    $sheet = [System.Drawing.Bitmap]::new((Join-Path $PWD 'assets/sekret.png'))
    # Encode the original pet's face as the multi-resolution tray icon.
    $icon = [IO.BinaryWriter]::new([IO.File]::Create((Join-Path $PWD 'Sekret.ico')))
    $sizes = @(16,20,24,32,40,48,64,96,128)
    $block = [Collections.Generic.List[byte[]]]::new()
    $icon.Write([uint16]0)
    $icon.Write([uint16]1)
    $icon.Write([uint16]$sizes.Count)
    $offset = 6 + 16 * $sizes.Count
    foreach ($s in $sizes) {
        $bmp = [Drawing.Bitmap]::new($s,$s)
        $g = [Drawing.Graphics]::FromImage($bmp)
        $g.InterpolationMode = 'HighQualityBicubic'
        $g.PixelOffsetMode = 'HighQuality'
        $g.DrawImage($sheet,[Drawing.Rectangle]::new(0,0,$s,$s),73,3,106,106,[Drawing.GraphicsUnit]::Pixel)
        $mem = [IO.MemoryStream]::new()
        $bmp.Save($mem,[Drawing.Imaging.ImageFormat]::Png)
        $block.Add($mem.ToArray())
        $icon.Write([byte]$s)
        $icon.Write([byte]$s)
        $icon.Write([uint16]0)
        $icon.Write([uint16]1)
        $icon.Write([uint16]32)
        $icon.Write([int32]$mem.Length)
        $icon.Write([int32]$offset)
        $offset += $mem.Length
        $mem.Dispose()
        $g.Dispose()
        $bmp.Dispose()
    }
    foreach ($png in $block) { $icon.Write($png) }
    $icon.Dispose()
    $sheet.Dispose()
    $compiler = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
    & $compiler /nologo /codepage:65001 /target:winexe /platform:x64 /optimize+ /win32icon:Sekret.ico /resource:assets\sekret.png,sekret.png /out:Sekret.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.IO.Compression.dll /r:System.Xml.dll src\*.cs
    if ($LASTEXITCODE -ne 0) {throw "csc $LASTEXITCODE"}
} finally { Pop-Location }
