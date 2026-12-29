param(
    [string]$Version = '1.0.0',
    [switch]$SkipPreviousReleaseDownload
)

$ErrorActionPreference = 'Stop'
$repositoryRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$projectPath = Join-Path $repositoryRoot 'GTFO_GUIEditor\GTFO_GUIEditor.csproj'
$publishPath = Join-Path $repositoryRoot 'publish'
$releasePath = Join-Path $repositoryRoot 'Releases'
$iconPath = Join-Path $repositoryRoot 'GTFO_GUIEditor\Assets\icon.ico'
$repositoryUrl = 'https://github.com/Boston54/gtfo-gui-editor'

if (-not (Get-Command vpk -ErrorAction SilentlyContinue)) {
    throw 'The Velopack CLI was not found. Install it with: dotnet tool install --global vpk --version 1.2.161'
}

dotnet publish $projectPath --configuration Release --runtime win-x64 --self-contained true `
    --output $publishPath -p:UseAppHost=true -p:Version=$Version
if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish failed with exit code $LASTEXITCODE."
}

if (-not $SkipPreviousReleaseDownload) {
    vpk download github --repoUrl $repositoryUrl --outputDir $releasePath
    if ($LASTEXITCODE -ne 0) {
        Write-Warning 'No previous release package was downloaded; the initial release will be packed without a delta base.'
    }
}

vpk pack --packId GTFOLevelEditor --packVersion $Version --packDir $publishPath `
    --mainExe GTFO_GUIEditor.exe --packTitle 'GTFO Level Editor' --icon $iconPath `
    --shortcuts Desktop,StartMenuRoot --outputDir $releasePath
if ($LASTEXITCODE -ne 0) {
    throw "vpk pack failed with exit code $LASTEXITCODE."
}

Write-Host "Installer and update packages are in $releasePath."