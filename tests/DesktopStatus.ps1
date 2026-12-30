if(-not ('GridDesk.DesktopIcons' -as [type])){
    $code=Get-Content -Raw -LiteralPath (Join-Path $PSScriptRoot '..\src\DesktopIcons.cs')
    Add-Type -TypeDefinition ("#nullable enable`n"+$code)
}
$handle=[GridDesk.DesktopIcons]::Find()
[PSCustomObject]@{DesktopList=$handle;Visible=[GridDesk.DesktopIcons]::Visible($handle);Startup=(Get-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run').GridDeskOpen;DataFolder=(Join-Path $env:LOCALAPPDATA 'GridDeskOpen')} | Format-List
