#requires -Version 5.1
<#
.SYNOPSIS
    Builds and runs the legacy Blackjack_managed_cpp (C++/CLI) project.

.DESCRIPTION
    The C++/CLI project targets .NET Framework 4.8 (Win32/x86) and cannot reference
    net8.0 projects, so this script:

      1. Locates a Visual Studio installation with the v143 C++ toolset (vswhere)
         and enters its dev shell (sets up the MSBuild/vcvars environment).
      2. Builds nac.CardImage for netstandard2.0 (the target framework the C++
         project can consume) and stages the System.Drawing.Common net461
         type-forwarding facade next to it. The facade makes the C++/CLI compiler
         and the runtime bind System.Drawing types to the .NET Framework's own
         System.Drawing.dll instead of the package's netstandard2.0 implementation.
      3. Rebuilds Blackjack_managed_cpp.vcxproj (Debug|Win32) with MSBuild.
      4. Copies the runtime dependency closure into the output directory:
         the Svg.Skia/SkiaSharp/HarfBuzzSharp chain, System.Memory & friends,
         and the win-x86 native libSkiaSharp.dll / libHarfBuzzSharp.dll
         (a vcxproj build does not resolve NuGet packages on its own).
      5. Launches the exe (unless -NoRun is given).

.EXAMPLE
    .\build_run_managed_cpp.ps1          # build + run
    .\build_run_managed_cpp.ps1 -NoRun   # build only
#>
[CmdletBinding()]
param(
    [switch]$NoRun
)

$ErrorActionPreference = 'Stop'
$repo = $PSScriptRoot
$startLocation = Get-Location

function Write-Step([string]$message) {
    Write-Host "`n=== $message ===" -ForegroundColor Cyan
}

# ---------------------------------------------------------------------------
# 1. Locate Visual Studio with the C++ toolset and enter its dev shell
# ---------------------------------------------------------------------------
Write-Step 'Locating Visual Studio'
$vswhere = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
if (-not (Test-Path $vswhere)) { throw "vswhere.exe not found at $vswhere" }

$vsPaths = & $vswhere -all -products * `
    -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 `
    -property installationPath

# Prefer VS 2022 (v143 is its native toolset), fall back to any other VS.
$vs = $vsPaths | Where-Object { $_ -match '\\2022\\' } | Select-Object -First 1
if (-not $vs) { $vs = $vsPaths | Select-Object -First 1 }
if (-not $vs) { throw 'No Visual Studio installation with the C++ toolset was found.' }
Write-Host "Using: $vs"

$devShell = Join-Path $vs 'Common7\Tools\Microsoft.VisualStudio.DevShell.dll'
if (-not (Test-Path $devShell)) { throw "DevShell module not found at $devShell" }
Import-Module $devShell
Enter-VsDevShell -VsInstallPath $vs -SkipAutomaticLocation `
    -DevCmdArguments '-arch=x64 -host_arch=x64' | Out-Null
Set-Location $startLocation

# ---------------------------------------------------------------------------
# 2. Build nac.CardImage (netstandard2.0) and stage the System.Drawing facade
# ---------------------------------------------------------------------------
Write-Step 'Building nac.CardImage (netstandard2.0)'
dotnet build (Join-Path $repo 'nac.CardImage\nac.CardImage.csproj') -c Debug -v m --nologo
if ($LASTEXITCODE -ne 0) { throw 'nac.CardImage build failed.' }

$cardBin = Join-Path $repo 'nac.CardImage\bin\Debug\netstandard2.0'
$facadeSrc = Join-Path $env:USERPROFILE '.nuget\packages\system.drawing.common\4.7.0\lib\net461\System.Drawing.Common.dll'
if (-not (Test-Path $facadeSrc)) {
    throw "System.Drawing.Common 4.7.0 not found in the NuGet cache ($facadeSrc). Run 'dotnet restore' first."
}
Copy-Item $facadeSrc (Join-Path $cardBin 'System.Drawing.Common.dll') -Force

# ---------------------------------------------------------------------------
# 2b. Build the shared game libraries (netstandard2.0). These hold the card
#     types and the blackjack rules engine that the C++/CLI UI now consumes,
#     so its game logic is just calls into them. They have no external
#     dependencies (pure BCL), so there is nothing extra to stage here.
# ---------------------------------------------------------------------------
Write-Step 'Building nac.CardGame + nac.CardGame.Blackjack (netstandard2.0)'
dotnet build (Join-Path $repo 'nac.CardGame\nac.CardGame.csproj') -c Debug -v m --nologo
if ($LASTEXITCODE -ne 0) { throw 'nac.CardGame build failed.' }
dotnet build (Join-Path $repo 'nac.CardGame.Blackjack\nac.CardGame.Blackjack.csproj') -c Debug -v m --nologo
if ($LASTEXITCODE -ne 0) { throw 'nac.CardGame.Blackjack build failed.' }

# ---------------------------------------------------------------------------
# 3. Build the C++/CLI project (Debug|Win32)
# ---------------------------------------------------------------------------
Write-Step 'Building Blackjack_managed_cpp (Debug|Win32)'
$outDir = Join-Path $repo 'Blackjack_managed_cpp\Debug'
msbuild (Join-Path $repo 'Blackjack_managed_cpp\Blackjack_managed_cpp.vcxproj') `
    /t:Rebuild /p:Configuration=Debug /p:Platform=Win32 /v:m /nologo
if ($LASTEXITCODE -ne 0) { throw 'Blackjack_managed_cpp build failed.' }

$exe = Join-Path $outDir 'Blackjack_managed_cpp.exe'
if (-not (Test-Path $exe)) { throw "Build reported success but $exe was not found." }

# ---------------------------------------------------------------------------
# 4. Copy the runtime dependency closure next to the exe
#    (vcxproj builds do not resolve NuGet packages; everything below is needed
#     at runtime by nac.CardImage -> Svg.Skia -> SkiaSharp -> natives.)
# ---------------------------------------------------------------------------
Write-Step 'Copying runtime dependencies'

function Copy-Dependency {
    param(
        [string]$PackageId,
        [string]$Version,
        [string]$RelativePath,   # path under the package folder (lib\... or runtimes\...)
        [string]$Destination
    )
    $packageDir = Join-Path $env:USERPROFILE ".nuget\packages\$($PackageId.ToLowerInvariant())\$Version"
    $src = if ($RelativePath) { Join-Path $packageDir $RelativePath } else { $null }
    if (-not $src -or -not (Test-Path $src)) {
        # Fall back to searching the package folder for the file name.
        $leaf = if ($RelativePath) { Split-Path $RelativePath -Leaf } else { "$PackageId.dll" }
        if (-not (Test-Path $packageDir)) {
            throw "Package '$PackageId $Version' is not in the NuGet cache. Restore/build nac.CardImage first."
        }
        $found = Get-ChildItem $packageDir -Recurse -Filter $leaf -ErrorAction SilentlyContinue |
                 Select-Object -First 1
        if (-not $found) { throw "'$leaf' not found inside package '$PackageId $Version'." }
        $src = $found.FullName
    }
    Copy-Item $src $Destination -Force
    Write-Host ("  {0}" -f (Split-Path $Destination -Leaf))
}

$managed = @(
    @{ Id = 'nac.CardImage';                    Ver = $null; Rel = $null }  # handled below
    @{ Id = 'System.Drawing.Common';            Ver = '4.7.0'; Rel = 'lib\net461\System.Drawing.Common.dll' }
    @{ Id = 'Svg.Skia';                         Ver = '5.2.5'; Rel = 'lib\netstandard2.0\Svg.Skia.dll' }
    @{ Id = 'Svg.Animation';                    Ver = '5.2.5'; Rel = 'lib\netstandard2.0\Svg.Animation.dll' }
    @{ Id = 'Svg.Custom';                       Ver = '5.2.5'; Rel = 'lib\netstandard2.0\Svg.Custom.dll' }
    @{ Id = 'Svg.Model';                        Ver = '5.2.5'; Rel = 'lib\netstandard2.0\Svg.Model.dll' }
    @{ Id = 'Svg.SceneGraph';                   Ver = '5.2.5'; Rel = 'lib\netstandard2.0\Svg.SceneGraph.dll' }
    @{ Id = 'ShimSkiaSharp';                    Ver = '5.2.5'; Rel = 'lib\netstandard2.0\ShimSkiaSharp.dll' }
    @{ Id = 'ExCSS';                            Ver = '4.3.2'; Rel = 'lib\net48\ExCSS.dll' }  # SVG/CSS parser used by Svg.Custom
    @{ Id = 'SkiaSharp';                        Ver = '4.151.1'; Rel = 'lib\netstandard2.0\SkiaSharp.dll' }
    @{ Id = 'HarfBuzzSharp';                    Ver = '14.4.0'; Rel = 'lib\netstandard2.0\HarfBuzzSharp.dll' }
    @{ Id = 'System.Memory';                    Ver = '4.6.3'; Rel = 'lib\netstandard2.0\System.Memory.dll' }
    @{ Id = 'System.Buffers';                   Ver = '4.6.1'; Rel = 'lib\netstandard2.0\System.Buffers.dll' }
    @{ Id = 'System.Numerics.Vectors';          Ver = '4.6.1'; Rel = 'lib\netstandard2.0\System.Numerics.Vectors.dll' }
    @{ Id = 'System.Runtime.CompilerServices.Unsafe'; Ver = '6.1.2'; Rel = 'lib\netstandard2.0\System.Runtime.CompilerServices.Unsafe.dll' }
)

foreach ($dep in $managed) {
    if ($dep.Id -eq 'nac.CardImage') {
        Copy-Item (Join-Path $cardBin 'nac.CardImage.dll') $outDir -Force
        Write-Host '  nac.CardImage.dll'
        continue
    }
    Copy-Dependency -PackageId $dep.Id -Version $dep.Ver -RelativePath $dep.Rel -Destination (Join-Path $outDir "$($dep.Id).dll")
}

# Shared game libraries (built netstandard2.0 class libs, not NuGet packages).
# The C++/CLI UI calls into these for all card/game logic.
Copy-Item (Join-Path $repo 'nac.CardGame\bin\Debug\netstandard2.0\nac.CardGame.dll') $outDir -Force
Write-Host '  nac.CardGame.dll'
Copy-Item (Join-Path $repo 'nac.CardGame.Blackjack\bin\Debug\netstandard2.0\nac.CardGame.Blackjack.dll') $outDir -Force
Write-Host '  nac.CardGame.Blackjack.dll'

# win-x86 natives (the C++ app is a 32-bit process)
Copy-Dependency -PackageId 'SkiaSharp.NativeAssets.Win32'      -Version '4.151.1' -RelativePath 'runtimes\win-x86\native\libSkiaSharp.dll'     -Destination (Join-Path $outDir 'libSkiaSharp.dll')
Copy-Dependency -PackageId 'HarfBuzzSharp.NativeAssets.Win32'  -Version '14.4.0'  -RelativePath 'runtimes\win-x86\native\libHarfBuzzSharp.dll'  -Destination (Join-Path $outDir 'libHarfBuzzSharp.dll')

# ---------------------------------------------------------------------------
# 5. Run
# ---------------------------------------------------------------------------
if ($NoRun) {
    Write-Host "`nBuild complete (not launched): $exe" -ForegroundColor Green
    return
}

Write-Step 'Launching'
Write-Host "  $exe"
Start-Process $exe -WorkingDirectory $outDir
Write-Host 'Launched.' -ForegroundColor Green