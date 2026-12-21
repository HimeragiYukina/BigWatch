# Build with PowerShell 7 on Windows. Pass the BepInEx directory used by the game.
[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [string] $BepDir
)

$ErrorActionPreference = 'Stop'
$loader = (Get-Item -LiteralPath $BepDir).FullName
foreach ($relative in 'core/BepInEx.Unity.IL2CPP.dll', 'interop/Assembly-CSharp.dll') {
    if (-not (Test-Path -LiteralPath (Join-Path $loader $relative) -PathType Leaf)) {
        throw "Cannot find $relative. Start Big Walk once with BepInEx 6 IL2CPP and check -BepDir."
    }
}

$project = Join-Path $PSScriptRoot 'BigWatch.csproj'
$version = ([xml](Get-Content -LiteralPath $project -Raw)).Project.PropertyGroup.Version |
    Where-Object { $_ } | Select-Object -First 1
$dist = Join-Path $PSScriptRoot 'dist'
$build = Join-Path $dist 'build'
dotnet build $project -c Release "-p:BepDir=$loader" -o $build --nologo
if ($LASTEXITCODE -ne 0) { throw 'BigWatch build failed.' }

# Include only the plugin and its licence. The build directory contains game references.
$dll = Join-Path $build 'BigWatch.dll'
if ([Diagnostics.FileVersionInfo]::GetVersionInfo($dll).ProductVersion -ne $version) {
    throw 'The plugin version does not match the project.'
}
$path = Join-Path $dist "BigWatch-$version-win-x64.zip"
$temp = "$path.$([guid]::NewGuid()).tmp"
$zip = [IO.Compression.ZipFile]::Open($temp, [IO.Compression.ZipArchiveMode]::Create)
try {
    $prefix = 'BepInEx/plugins/BigWatch'
    [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $dll, "$prefix/BigWatch.dll")
    [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, (Join-Path $PSScriptRoot 'LICENSE'), "$prefix/LICENSE.txt")
} finally {
    $zip.Dispose()
}
[IO.File]::Move($temp, $path, $true)
Get-FileHash -LiteralPath $path -Algorithm SHA256
