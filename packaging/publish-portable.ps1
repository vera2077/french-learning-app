[CmdletBinding()]
param(
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Release',
    [string]$OutputPath = (Join-Path $PSScriptRoot '..\release\FrenchLearningApp-portable'),
    [string]$DotnetPath = 'dotnet'
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

function Resolve-RepoRoot {
    return [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
}

function Resolve-Dotnet {
    param([string]$Requested)
    $command = Get-Command $Requested -CommandType Application -ErrorAction SilentlyContinue
    if ($null -ne $command) { return $command.Source }
    $workspaceSdk = Join-Path (Resolve-RepoRoot) '..\.dotnet\dotnet.exe'
    if (Test-Path -LiteralPath $workspaceSdk) { return $workspaceSdk }
    throw 'The .NET SDK was not found. Install .NET 8 or pass -DotnetPath <dotnet.exe>.'
}

function Remove-ExistingOutput {
    param([string]$Path)
    if (Test-Path -LiteralPath $Path) {
        Remove-Item -LiteralPath $Path -Recurse -Force
    }
}

function Write-Utf8NoBom {
    param([string]$Path, [string]$Content)
    [System.IO.File]::WriteAllText($Path, $Content, [System.Text.UTF8Encoding]::new($false))
}

function Write-PackageChecksums {
    param([string]$RootPath)
    $lines = [System.Collections.Generic.List[string]]::new()
    $prefix = $RootPath.TrimEnd('\', '/') + [System.IO.Path]::DirectorySeparatorChar
    $files = Get-ChildItem -LiteralPath $RootPath -Recurse -File | Sort-Object FullName
    foreach ($file in $files) {
        $hash = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
        $relative = $file.FullName.Substring($prefix.Length).Replace('\', '/')
        $lines.Add("$hash  $relative")
    }
    $manifestPath = Join-Path $RootPath 'SHA256SUMS.txt'
    Write-Utf8NoBom -Path $manifestPath -Content (($lines -join "`n") + "`n")
    return $manifestPath
}

function Write-SidecarChecksum {
    param([string]$FilePath)
    $hash = (Get-FileHash -LiteralPath $FilePath -Algorithm SHA256).Hash.ToLowerInvariant()
    $name = [System.IO.Path]::GetFileName($FilePath)
    $sidecarPath = "$FilePath.sha256"
    Write-Utf8NoBom -Path $sidecarPath -Content ("$hash  $name`n")
    return $sidecarPath
}

$repoRoot = Resolve-RepoRoot
$dotnet = Resolve-Dotnet -Requested $DotnetPath
$project = Join-Path $repoRoot 'src\FrenchLearningApp\FrenchLearningApp.csproj'
$contentRoot = Join-Path $repoRoot 'content'
$staging = Join-Path $repoRoot 'release\.portable-staging'
$output = [System.IO.Path]::GetFullPath($OutputPath)
$zipPath = "$output.zip"
$sidecarPath = "$zipPath.sha256"

if (-not (Test-Path -LiteralPath $project)) { throw "Project not found: $project" }
if (-not (Test-Path -LiteralPath $contentRoot)) { throw "Content root not found: $contentRoot" }

Remove-ExistingOutput -Path $staging
Remove-ExistingOutput -Path $output
if (Test-Path -LiteralPath $zipPath) { Remove-Item -LiteralPath $zipPath -Force }
if (Test-Path -LiteralPath $sidecarPath) { Remove-Item -LiteralPath $sidecarPath -Force }
New-Item -ItemType Directory -Force -Path $staging | Out-Null

Write-Host "Publishing $project for win-x64 (self-contained, portable)..."
& $dotnet publish $project `
    --configuration $Configuration `
    --runtime win-x64 `
    --self-contained true `
    --output $staging `
    -p:PublishSingleFile=false `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:DebugType=None `
    -p:DebugSymbols=false `
    --nologo
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed with exit code $LASTEXITCODE" }

$publishedContent = Join-Path $staging 'content'
Remove-ExistingOutput -Path $publishedContent
Copy-Item -LiteralPath $contentRoot -Destination $publishedContent -Recurse

$notice = @'
FrenchLearningApp portable package
===================================
No installation or administrator rights are required. Run FrenchLearningApp.exe.
This self-contained package includes the .NET runtime and the complete A1-C1 lesson media. Lessons and practice work offline without an internet connection.
Learner data is stored separately under %LOCALAPPDATA%\FrenchLearningApp by default. Set FRENCH_LEARNING_DATA_DIR to use another learner-data directory.
Use Settings > Backup and Settings > Restore to preserve or move learner state. Local microphone recordings are excluded from JSON backups; deleting a recording from Speaking moves it to a retained .deleted-<UTC> folder instead of erasing it.
No account, internet connection, subscription, or daily streak is required.
'@
Write-Utf8NoBom -Path (Join-Path $staging 'LEARNER-DATA.txt') -Content $notice

$shortcutBat = Join-Path $repoRoot 'packaging\Create Desktop Shortcut.bat'
if (-not (Test-Path -LiteralPath $shortcutBat)) { throw "Shortcut helper not found: $shortcutBat" }
Copy-Item -LiteralPath $shortcutBat -Destination (Join-Path $staging 'Create Desktop Shortcut.bat')

Move-Item -LiteralPath $staging -Destination $output

# Emit the package-root checksum manifest once all package files are final, but
# before zipping, so the manifest is also shipped inside the archive.
$manifestPath = Write-PackageChecksums -RootPath $output
Write-Host "Package checksums: $manifestPath"

Compress-Archive -LiteralPath $output -DestinationPath $zipPath -CompressionLevel Optimal

# Emit the zip sidecar after the archive is final. Both sidecars live outside
# the content tree so the content fingerprint remains unchanged.
$finalSidecar = Write-SidecarChecksum -FilePath $zipPath
Write-Host "Zip checksum:      $finalSidecar"

Write-Host "Portable folder: $output"
Write-Host "Portable zip:    $zipPath"
exit 0
