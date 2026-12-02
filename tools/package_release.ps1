$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSScriptRoot
$output = Join-Path $root 'src\ChineseLearningApp\bin\Debug\net8.0-windows10.0.19041.0'
$release = Join-Path $root 'release'
$folder = Join-Path $release 'Wenhai'
$zip = Join-Path $release 'Wenhai.zip'
$exe = Join-Path $output 'Wenhai.exe'

if (-not (Test-Path $exe)) {
    throw "Build output not found: $exe"
}

# Stage into a unique folder first: a failure here leaves the previous good
# release untouched.
$stage = Join-Path $release ("staging-" + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $stage -Force | Out-Null
Copy-Item -Path (Join-Path $output '*') -Destination $stage -Recurse -Force

Get-ChildItem -LiteralPath $stage -Recurse -Filter '*.pdb' | Remove-Item -Force

$stagedContent = Join-Path $stage 'Assets\Content\content.json'
if (-not (Test-Path $stagedContent)) {
    Remove-Item -LiteralPath $stage -Recurse -Force
    throw "Content file missing from staged build: $stagedContent"
}
$mp3 = @(Get-ChildItem -LiteralPath $stage -Recurse -Filter '*.mp3')
$content = Get-Content -LiteralPath $stagedContent -Raw -Encoding UTF8 | ConvertFrom-Json
$expected = 0
foreach ($level in $content.levels) {
    foreach ($unit in $level.units) {
        foreach ($lesson in $unit.lessons) {
            $expected += $lesson.lecture.Count + $lesson.vocabulary.Count + $lesson.sentences.Count
        }
    }
}
if ($mp3.Count -ne $expected) {
    Remove-Item -LiteralPath $stage -Recurse -Force
    throw "Expected $expected MP3 files in staged build, found $($mp3.Count)"
}

# Swap the validated staging folder into place.
if (Test-Path $folder) {
    $old = Join-Path $release ("previous-" + [guid]::NewGuid().ToString('N'))
    Move-Item -LiteralPath $folder -Destination $old
}
Move-Item -LiteralPath $stage -Destination $folder

# Build the zip at a unique path, then replace the published archive.
$zipTemp = Join-Path $release ("package-" + [guid]::NewGuid().ToString('N') + ".zip")
Compress-Archive -Path (Join-Path $folder '*') -DestinationPath $zipTemp -CompressionLevel Optimal
if (Test-Path $zip) {
    Remove-Item -LiteralPath $zip -Force
}
Move-Item -LiteralPath $zipTemp -Destination $zip

# Keep only the two most recent previous folders.
Get-ChildItem -LiteralPath $release -Directory -Filter 'previous-*' |
    Sort-Object CreationTimeUtc -Descending |
    Select-Object -Skip 2 |
    ForEach-Object { Remove-Item -LiteralPath $_.FullName -Recurse -Force -ErrorAction SilentlyContinue }

Write-Output "RELEASE_FOLDER=$folder"
Write-Output "RELEASE_ZIP=$zip"
Write-Output "MP3_COUNT=$($mp3.Count)"
Write-Output "ZIP_BYTES=$((Get-Item -LiteralPath $zip).Length)"