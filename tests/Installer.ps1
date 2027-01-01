$ErrorActionPreference='Stop'
$test=(Resolve-Path "$PSScriptRoot\..\dist\RdDesktop-test.exe").Path
$app=Join-Path $env:LOCALAPPDATA 'Programs\Raymondaix\RdDesktop-Test'
$unreg='HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\GridDesk-Test'
$run='HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
$link=[Environment]::GetFolderPath('Programs')+'\Rd桌面整理-Test.lnk'
$unlink=[Environment]::GetFolderPath('Programs')+'\卸载 Rd桌面整理-Test.lnk'
$desktopLink=[Environment]::GetFolderPath('DesktopDirectory')+'\Rd桌面整理-Test.lnk'
function Get-TestValue { (Get-ItemProperty -LiteralPath $run).'GridDesk-Test' }
function Assert-Result($ok,$desc) { if(!$ok){ throw "FAIL $desc" }; Write-Output "PASS $desc" }
function Install-TestBuild($argsToUse) {
    $p=Start-Process -FilePath $test -ArgumentList $argsToUse -WindowStyle Hidden -PassThru -Wait
    Assert-Result ($p.ExitCode -eq 0) "install $argsToUse / exit $($p.ExitCode)"
}
$original=(Get-ItemProperty -LiteralPath $run).GridDesk
foreach($path in $app,$unreg,$link,$unlink,$desktopLink){if(Test-Path -LiteralPath $path){throw "Test location taken $path"}}
if($null -ne (Get-TestValue)){throw "Existing test startup"}
try {
    Install-TestBuild '/S /AUTOSTART=1'
    Assert-Result ((Get-FileHash -LiteralPath "$app\Rd桌面整理.exe").Hash -eq (Get-FileHash -LiteralPath "$PSScriptRoot\..\Rd桌面整理.exe").Hash) "payload SHA256"
    Assert-Result ((Get-ItemProperty -LiteralPath $unreg).DisplayVersion -eq '1.4.3' -and (Get-ItemProperty -LiteralPath $unreg).InstallLocation -eq $app) 'version and location'
    Assert-Result ((Test-Path -LiteralPath $link) -and (Test-Path -LiteralPath $unlink) -and !(Test-Path -LiteralPath $desktopLink)) 'Start menu and desktop default'
    $cmd='"'+$app+'\Rd桌面整理.exe" --startup'
    Assert-Result ((Get-TestValue) -eq $cmd) 'startup enabled'
    Install-TestBuild '/S'
    Assert-Result ((Get-TestValue) -eq $cmd) 'upgrade remembers startup'
    Install-TestBuild '/S /AUTOSTART=0'
    Assert-Result ($null -eq (Get-TestValue)) 'startup disabled'
    Install-TestBuild '/S /AUTOSTART=1'
    Assert-Result ((Get-TestValue) -eq $cmd) 'startup enabled again'
    'safe' | Set-Content -LiteralPath "$app\rd-test-sentinel.txt"
} finally {
    if((Test-Path -LiteralPath "$app\Uninstall.exe") -and ((Get-ItemProperty -LiteralPath $unreg).InstallLocation -eq $app)){
        $p=Start-Process -FilePath "$app\Uninstall.exe" -ArgumentList '/S' -PassThru -WindowStyle Hidden -Wait
        Assert-Result ($p.ExitCode -eq 0) "uninstaller / exit $($p.ExitCode)"
        Start-Sleep -Milliseconds 700
    }
}
Assert-Result ((Get-Content -LiteralPath "$app\rd-test-sentinel.txt") -eq 'safe') 'unrelated file preserved'
Remove-Item -LiteralPath "$app\rd-test-sentinel.txt"
foreach($path in "$app\Rd桌面整理.exe","$app\Uninstall.exe",$unreg,$link,$unlink,$desktopLink){Assert-Result (!(Test-Path -LiteralPath $path)) "removed $path"}
Assert-Result ($null -eq (Get-TestValue) -and (Get-ItemProperty -LiteralPath $run).GridDesk -eq $original) 'startup cleaned and portable edition untouched'
if(!(Get-ChildItem -LiteralPath $app -Force)){[IO.Directory]::Delete($app,$false)}
