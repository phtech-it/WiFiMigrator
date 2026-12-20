# Compila WWMT in dist\ e crea lo zip da distribuire nella cartella superiore.
$ErrorActionPreference = 'Stop'

$project = Join-Path $PSScriptRoot 'WiFiManager.csproj'
$dist    = Join-Path $PSScriptRoot 'dist'
$exe     = Join-Path $dist 'WiFiMigrator.exe'

# 2.0.0 -> "20", 2.1.3 -> "213"
$v    = [version]([xml](Get-Content $project -Raw)).SelectSingleNode('//Version').InnerText
$name = 'wwmt-{0}{1}{2}' -f $v.Major, $v.Minor, $(if ($v.Build -gt 0) { $v.Build })
$zip  = Join-Path (Split-Path $PSScriptRoot -Parent) "$name.zip"

if (Test-Path $dist) { Remove-Item $dist -Recurse -Force }   # fallisce se l'app e' aperta
dotnet publish $project -c Release -o $dist --nologo -v q
if ($LASTEXITCODE -ne 0) { throw 'Compilazione non riuscita.' }

# Lo zip contiene una cartella con dentro il solo exe
$stage = Join-Path ([IO.Path]::GetTempPath()) ([guid]::NewGuid())
try {
    $folder = New-Item -ItemType Directory -Path (Join-Path $stage $name)
    Copy-Item $exe $folder
    Compress-Archive -Path $folder -DestinationPath $zip -Force
}
finally { if (Test-Path $stage) { Remove-Item $stage -Recurse -Force } }

Write-Host "Creati:`n  $exe`n  $zip" -ForegroundColor Green
