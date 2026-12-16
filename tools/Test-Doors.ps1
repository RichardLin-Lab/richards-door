param([string[]]$Door)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
if((Get-FileHash -LiteralPath "$root\creator\index.html").Hash -ne (Get-FileHash -LiteralPath "$root\studio\assets\DoorStudio.html").Hash) {
    throw 'Sync the editor copy in studio/assets/DoorStudio.html'
}
if(!$Door) {
    $Door = @(Get-ChildItem -LiteralPath "$root\examples" -Filter '*.door' -File -Recurse | ForEach-Object FullName)
    if($Door.Count -lt 3){ throw 'Missing example doors' }
    $Door += "$root\studio\assets\萤火海.door"
}
$Door = @($Door | ForEach-Object { (Get-Item -LiteralPath $_).FullName })
$fx = "$env:windir\Microsoft.NET\Framework64\v4.0.30319"
$refs = @('System.Xaml.dll','System.IO.Compression.dll','System.Windows.Forms.dll','System.Core.dll','System.dll','WPF\WindowsBase.dll','WPF\PresentationCore.dll','WPF\PresentationFramework.dll') | ForEach-Object {"/reference:$fx\$_"}
$test = Join-Path ([IO.Path]::GetTempPath()) ("door-test-" + [guid]::NewGuid().ToString('N') + '.exe')
Push-Location -LiteralPath "$root\studio"
try {
    & "$fx\csc.exe" /nologo /target:exe /resource:assets\doors.bin,doors.bin /optimize+ /main:CheckDoors "/out:$test" @refs DoorType.cs PortalArt.cs Trail.cs DoorKit.cs PortalFX.cs GameArt.cs PortalEntry.cs PortalReel.cs PortalShinobi.cs PortalCinema.cs PortalAudio.cs PortalHost.cs "$PSScriptRoot\CheckDoors.cs"
    if($LASTEXITCODE){throw 'Door check failed to compile'}
    & $test @Door
    if($LASTEXITCODE){throw 'The app could not open one of the door files'}
} finally {
    Pop-Location
    if(Test-Path -LiteralPath $test){Remove-Item -LiteralPath $test -Force}
}
