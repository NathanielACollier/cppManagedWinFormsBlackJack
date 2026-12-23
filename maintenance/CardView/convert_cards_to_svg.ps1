# Batch convert all card BMPs to SVG using imagetracerjs
# This script:
# 1. Converts each BMP to 24-bit PNG (imagetracerjs can't handle 1bpp)
# 2. Traces the PNG to SVG
# 3. Cleans up temporary PNG files

$cardsDir = "C:\sc_git\dotnet\cppManagedWinFormsBlackJack\nac.CardImage\cards"
$nodecli = "$env:LOCALAPPDATA\nvs\default\node_modules\imagetracerjs\nodecli\nodecli.js"

Add-Type -AssemblyName System.Drawing

# Get all BMP files recursively
$bmpFiles = Get-ChildItem $cardsDir -Filter "*.bmp" -Recurse

Write-Host "Found $($bmpFiles.Count) BMP files to convert"
Write-Host ""

foreach ($bmpFile in $bmpFiles) {
    $bmpPath = $bmpFile.FullName
    $relativePath = $bmpFile.FullName.Substring($cardsDir.Length + 1)
    $svgPath = [System.IO.Path]::ChangeExtension($bmpPath, ".svg")
    $pngPath = [System.IO.Path]::ChangeExtension($bmpPath, "_temp.png")
    
    Write-Host "Converting: $relativePath"
    
    try {
        # Load BMP and convert to 24-bit PNG
        $bmp = [System.Drawing.Bitmap]::FromFile($bmpPath)
        $newBmp = New-Object System.Drawing.Bitmap($bmp.Width, $bmp.Height, [System.Drawing.Imaging.PixelFormat]::Format24bppRgb)
        $g = [System.Drawing.Graphics]::FromImage($newBmp)
        $g.DrawImage($bmp, 0, 0, $bmp.Width, $bmp.Height)
        $g.Dispose()
        $bmp.Dispose()
        $newBmp.Save($pngPath, [System.Drawing.Imaging.ImageFormat]::Png)
        $newBmp.Dispose()
        
        # Trace PNG to SVG (nodecli adds .svg to the output path)
        $result = & node $nodecli $pngPath $svgPath 2>&1
        
        # nodecli creates file with .png.svg extension (e.g., ace_club._temp.png.svg)
        # We need to find and rename it
        $tempPngBase = [System.IO.Path]::GetFileNameWithoutExtension($pngPath)
        $actualSvgPath = Join-Path (Split-Path $pngPath) "$tempPngBase.png.svg"
        
        if (Test-Path $actualSvgPath) {
            Move-Item $actualSvgPath $svgPath -Force
        }
        
        # Clean up temp PNG
        Remove-Item $pngPath -ErrorAction SilentlyContinue
        
        if (Test-Path $svgPath) {
            $svgSize = (Get-Item $svgPath).Length
            Write-Host "  -> SUCCESS: $svgPath ($svgSize bytes)"
        } else {
            Write-Host "  -> FAILED: SVG not created"
        }
    }
    catch {
        Write-Host "  -> ERROR: $_"
    }
}

Write-Host ""
Write-Host "Conversion complete!"