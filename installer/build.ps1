param([string]$Compiler)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$nsi = Join-Path $PSScriptRoot 'RdDesk.nsi'
$exe = Join-Path $root 'Rd桌面整理.exe'
$dist = Join-Path $root 'dist'

if (-not (Test-Path -LiteralPath $nsi -PathType Leaf)) { throw "找不到脚本：$nsi" }
if (-not (Test-Path -LiteralPath $exe -PathType Leaf)) { throw "找不到主程序：$exe" }

$nsiText = Get-Content -LiteralPath $nsi -Raw
if ($nsiText -notmatch '!define\s+APP_VERSION\s+"([^"]+)"') { throw '无法从 RdDesk.nsi 读取 APP_VERSION' }
$scriptVersion = $Matches[1]
$exeInfo = (Get-Item -LiteralPath $exe).VersionInfo
$exeVersion = if ($exeInfo.ProductVersion) { $exeInfo.ProductVersion.Trim() } else { "$($exeInfo.FileVersion)".Trim() }
if ($exeVersion -notin @($scriptVersion, "$scriptVersion.0")) {
    throw "主程序版本 $exeVersion 与安装脚本版本 $scriptVersion 不一致"
}

if ($Compiler) {
    $item = Get-Item -LiteralPath $Compiler -ErrorAction SilentlyContinue
    if ($item -and $item.PSIsContainer) {
        $makensis = Join-Path $item.FullName 'makensis.exe'
        if (-not (Test-Path -LiteralPath $makensis -PathType Leaf)) { throw "找不到 NSIS 编译器：$Compiler" }
    } elseif ($item) {
        $makensis = $item.FullName
    } else {
        $cmd = Get-Command $Compiler -ErrorAction SilentlyContinue
        if (-not $cmd) { throw "找不到 NSIS 编译器：$Compiler" }
        $makensis = $cmd.Source
    }
} else {
    $makensis = Join-Path $root 'src\bin\distribution\nsis\makensis.exe'
    if (-not (Test-Path -LiteralPath $makensis -PathType Leaf)) {
        $cmd = Get-Command makensis.exe -ErrorAction SilentlyContinue
        if (-not $cmd) { throw '找不到 makensis.exe' }
        $makensis = $cmd.Source
    }
}

New-Item -ItemType Directory -Force -Path $dist | Out-Null

Push-Location -LiteralPath $PSScriptRoot
try {
    & $makensis '/V3' '/INPUTCHARSET' 'UTF8' $nsi
    if ($LASTEXITCODE -ne 0) { throw "NSIS 编译失败，退出码 $LASTEXITCODE" }
    $setup = Join-Path $dist "RdDesktop-$scriptVersion-x64-Setup.exe"
    if (-not (Test-Path -LiteralPath $setup -PathType Leaf)) { throw "找不到安装包：$setup" }
    $hash = (Get-FileHash -LiteralPath $setup -Algorithm SHA256).Hash.ToUpperInvariant()
    [System.IO.File]::WriteAllText("$setup.sha256", "$hash  $(Split-Path -Leaf $setup)", [System.Text.Encoding]::ASCII)
    Get-Item -LiteralPath $setup, "$setup.sha256" | Select-Object FullName, Length, LastWriteTime
} finally {
    Pop-Location
}
