$ErrorActionPreference = "Stop"

$ProjectRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$SrcDir = Join-Path $ProjectRoot "src"
$AssetsDir = Join-Path $ProjectRoot "assets"
$OutDir = Join-Path $ProjectRoot "dist"
$LogoPath = Join-Path $AssetsDir "logo.png"
$ManifestPath = Join-Path $AssetsDir "app.manifest"
$IcoPath = Join-Path $AssetsDir "Sesle.ico"
$ExePath = Join-Path $OutDir "Sesle.exe"

if (-not (Test-Path $OutDir)) { New-Item -ItemType Directory -Path $OutDir | Out-Null }

$Csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$FwDir = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
$WpfDir = Join-Path $FwDir "WPF"

$Sources = @(
    (Join-Path $SrcDir "AssemblyInfo.cs"),
    (Join-Path $SrcDir "NativeMethods.cs"),
    (Join-Path $SrcDir "IconFactory.cs"),
    (Join-Path $SrcDir "Localization.cs"),
    (Join-Path $SrcDir "SettingsManager.cs"),
    (Join-Path $SrcDir "StartupTask.cs"),
    (Join-Path $SrcDir "AudioEngine.cs"),
    (Join-Path $SrcDir "TarusPalette.cs"),
    (Join-Path $SrcDir "TarusTrayMenuRenderer.cs"),
    (Join-Path $SrcDir "ThemeResources.cs"),
    (Join-Path $SrcDir "GlobalMouseHook.cs"),
    (Join-Path $SrcDir "OsdPopupWindow.cs"),
    (Join-Path $SrcDir "SesleAppWindow.cs"),
    (Join-Path $SrcDir "TrayFlyoutWindow.cs"),
    (Join-Path $SrcDir "LocalCommands.cs"),
    (Join-Path $SrcDir "LocalPipe.cs"),
    (Join-Path $SrcDir "Program.cs")
)

$Refs = @(
    "/r:$WpfDir\PresentationCore.dll",
    "/r:$WpfDir\PresentationFramework.dll",
    "/r:$WpfDir\WindowsBase.dll",
    "/r:$FwDir\System.Xaml.dll",
    "/r:$FwDir\System.Drawing.dll",
    "/r:$FwDir\System.Windows.Forms.dll",
    "/r:$FwDir\System.Web.Extensions.dll"
)

$CommonArgs = @(
    "/nologo",
    "/target:winexe",
    "/platform:x64",
    "/optimize+",
    "/win32manifest:$ManifestPath",
    "/resource:$LogoPath,Sesle.logo.png",
    "/out:$ExePath"
) + $Refs

Write-Host "[1/3] Compiling initial Sesle binary..."
& $Csc @CommonArgs @Sources
if ($LASTEXITCODE -ne 0) { throw "Initial compilation failed with exit code $LASTEXITCODE" }

Write-Host "[2/3] Generating multi-size Sesle.ico..."
& $ExePath --generate-icon $IcoPath
if ($LASTEXITCODE -ne 0) { throw "Icon generation failed with exit code $LASTEXITCODE" }

Write-Host "[3/3] Embedding icon into final Sesle.exe..."
$FinalArgs = $CommonArgs + @("/win32icon:$IcoPath")
& $Csc @FinalArgs @Sources
if ($LASTEXITCODE -ne 0) { throw "Final compilation failed with exit code $LASTEXITCODE" }

$RootDist = Join-Path (Split-Path -Parent $ProjectRoot) "dist"
if (-not (Test-Path $RootDist)) { New-Item -ItemType Directory -Path $RootDist | Out-Null }
Copy-Item -Force $ExePath (Join-Path $RootDist "Sesle.exe")
Write-Host "Build succeeded: $ExePath"
