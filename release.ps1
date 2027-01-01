# Builds the installer and the portable ZIP into Artifacts\. Needs the .NET SDK and Inno Setup 6.
$ErrorActionPreference = 'Stop'

$root = $PSScriptRoot
$project = Join-Path $root 'ED-MCN.csproj'
$output = Join-Path $root 'Artifacts'
$app = Join-Path $output 'ED-MCN'

$version = ([xml](Get-Content $project -Raw)).SelectSingleNode('//Version').InnerText

# Commit the version button along with the version.
& (Join-Path $root 'readme-buttons.ps1') -Version $version

$iscc = "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe", "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe" |
    Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $iscc) { throw 'Inno Setup 6 not found: winget install JRSoftware.InnoSetup' }

if (Test-Path $output) { Remove-Item $output -Recurse -Force }

# A plain folder, not a single file: that one unpacks itself into a temporary folder at launch.
dotnet publish $project -c Release -r win-x64 --self-contained true -p:DebugType=none -o $app
if ($LASTEXITCODE) { throw 'dotnet publish failed' }
Copy-Item (Join-Path $root 'LICENSE') (Join-Path $app 'LICENSE.txt')

# No version in the file names: the README links to releases/latest/download/<name>.
Compress-Archive $app (Join-Path $output 'ED-MCN-portable.zip')

& $iscc /Qp "/DAppVersion=$version" "/DSourceDir=$app" "/DOutputDir=$output" (Join-Path $root 'Installer\ED-MCN.iss')
if ($LASTEXITCODE) { throw 'Inno Setup failed' }

Get-ChildItem $output -File | ForEach-Object {
    '{0}  {1:N1} MB  SHA256 {2}' -f $_.Name, ($_.Length / 1MB), (Get-FileHash $_.FullName).Hash
}
