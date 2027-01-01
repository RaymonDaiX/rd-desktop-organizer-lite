$ErrorActionPreference="Stop"
$project=Join-Path $PSScriptRoot 'src\GridDesk.csproj'
$output=Join-Path $PSScriptRoot 'src\bin\bundle'
dotnet publish $project -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=None -o $output --nologo
if ($LASTEXITCODE -ne 0) { throw 'Publish failed' }
Copy-Item -LiteralPath (Join-Path $output 'RD-Grid.exe') -Destination (Join-Path $PSScriptRoot 'RD-Grid.exe') -Force
Get-Item -LiteralPath (Join-Path $PSScriptRoot 'RD-Grid.exe') | Select-Object FullName,Length,LastWriteTime
