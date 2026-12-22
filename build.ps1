param(
    [string]$AssetsFrom
)

$ErrorActionPreference = 'Stop'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (!(Test-Path -LiteralPath $compiler -PathType Leaf)) {
    throw 'The 64-bit .NET Framework C# compiler was not found.'
}

if ($AssetsFrom) {
    $sourceFolder = (Resolve-Path -LiteralPath $AssetsFrom).ProviderPath
    $files = @(
        'assets/NaiLong.ico',
        'assets/selected/desk-runtime.bgra',
        'assets/selected/desk-variants.bgra',
        'assets/selected/dance.frames',
        'assets/selected/dance.wav',
        'assets/selected/glasses-dance.csv',
        'assets/selected/glasses-seated.csv',
        'assets/selected/glasses-rim.png',
        'assets/selected/key-contacts.csv'
    )
    foreach ($relative in $files) {
        if (!(Test-Path -LiteralPath (Join-Path $sourceFolder $relative) -PathType Leaf)) {
            throw "Missing portable asset: $relative"
        }
    }
    if ($sourceFolder -ne $PSScriptRoot) {
        New-Item -ItemType Directory -Path (Join-Path $PSScriptRoot 'assets/selected') -Force | Out-Null
        foreach ($relative in $files) {
            Copy-Item -LiteralPath (Join-Path $sourceFolder $relative) -Destination (Join-Path $PSScriptRoot $relative) -Force
        }
    }
}

$program = Join-Path $PSScriptRoot 'NaiLongDesktopPet.exe'
$icon = Join-Path $PSScriptRoot 'assets/NaiLong.ico'
$source = (Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'src') -File -Filter '*.cs').FullName
$arguments = @('/nologo', '/unsafe', '/target:winexe', '/platform:x86', '/optimize+', '/codepage:65001',
    '/r:System.dll', '/r:System.Core.dll', '/r:System.Drawing.dll', '/r:System.Windows.Forms.dll', "/out:$program")
if (Test-Path -LiteralPath $icon -PathType Leaf) { $arguments += "/win32icon:$icon" }
& $compiler @arguments @source
if ($LASTEXITCODE -ne 0) { throw 'Compilation failed.' }
Get-Item -LiteralPath $program
