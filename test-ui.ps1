$ErrorActionPreference='Stop'
dotnet build (Join-Path $PSScriptRoot 'src') -c Debug --nologo
if ($LASTEXITCODE -ne 0){throw 'Build failed'}
$output=Join-Path $PSScriptRoot 'tests\output'
New-Item -Path $output -ItemType Directory -Force | Out-Null
$exe=Join-Path $PSScriptRoot 'src\bin\Debug\net10.0-windows10.0.22621.0\GridDesk.exe'
$process=Start-Process -FilePath $exe -WorkingDirectory $output -ArgumentList '--preview' -PassThru -WindowStyle Hidden
if (!$process.WaitForExit(30000)) {throw 'Preview timed out'}
Get-Content (Join-Path $output 'ui-tests.txt')
if ($process.ExitCode -ne 0) {throw 'Preview failed'}
