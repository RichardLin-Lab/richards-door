param([switch]$SideBySide,[switch]$Public)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
$src=Join-Path $root 'build-studio'
$baseRelease=Join-Path $src 'public\Richard的门'
$dest=$baseRelease
if($SideBySide){
    $heading=Get-Content -LiteralPath "$PSScriptRoot\使用说明.txt" -First 1
    if($heading -notmatch '^Richard的门 (\d+\.\d+\.\d+) '){throw 'Release version missing'}
    $dest=Join-Path $baseRelease "releases\$($Matches[1])"
}
if(Test-Path -LiteralPath $dest){throw 'Choose a clean build directory. An existing release will not be overwritten.'}
$engine=Join-Path $dest 'core'
if(!(Test-Path -LiteralPath "$src\Richard.Lens.dll")){throw 'Build the black hole renderer with studio/build.ps1 first'}
if(!(Test-Path -LiteralPath "$src\core\YingZhou.Portal.exe")){throw 'Build the portal renderer with studio/build.ps1 first'}
# Verify the local client, Android guard and absence of test code before replacing any files.
Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive=[IO.Compression.ZipFile]::OpenRead("$src\core\scrcpy-server")
try {
    $stream=$archive.GetEntry('classes.dex').Open()
    $reader=[IO.StreamReader]::new($stream,[Text.Encoding]::ASCII)
    try {$dex=$reader.ReadToEnd()} finally {$reader.Dispose()}
    if(!$dex.Contains('Lcom/genymobile/scrcpy/control/InputGate;') -or !$dex.Contains('YZ_GUARD ') -or !$dex.Contains('YZ_KEYS ON') -or !$dex.Contains('YZ_KEYS DELIVERED') -or $dex.Contains('Lcom/genymobile/scrcpy/control/GuardCheck;')){
       throw 'Build the guarded Android service with studio/android.ps1 before packaging'
    }
}finally{$archive.Dispose()}
$native=[IO.File]::ReadAllBytes("$src\core\yingzhou-screen.exe")
if(![Text.Encoding]::Unicode.GetString($native).Contains('TomDoor.FrameGrip.1')){throw 'Rebuild the native frame grip with studio/native.ps1'}
if(![Text.Encoding]::Unicode.GetString($native).Contains('Relay.Fast.v1')){throw 'Rebuild the native motion layer with studio/native.ps1'}
$client=[Text.Encoding]::ASCII.GetString($native)
if(!$client.Contains("YZ_PORTAL_V2") -or !$client.Contains("YZ_FRAME VISIBLE") -or !$client.Contains("YZ_CONTROL PAUSED") -or !$client.Contains("YZ_REFRESH_VIDEO") -or !$client.Contains("YZ_KEYS RECHECK") -or !$client.Contains("YZ_KEYS REJOIN") -or !$client.Contains("YZ_KEYS BLUR") -or $client.Contains("YZ_KEYS REQUEST")){throw 'Rebuild with studio/native.ps1 first'}
if(Get-Process -Name 'Richard的门','yingzhou-screen' -ErrorAction SilentlyContinue | Where-Object {$_.Path -in "$dest\Richard的门.exe","$engine\yingzhou-screen.exe"}){throw 'Please close the current release before packaging.'}
[void](New-Item -Path $engine -ItemType Directory -Force)
Copy-Item -LiteralPath "$src\Richard的门.exe","$src\Richard.Lens.dll","$PSScriptRoot\使用说明.txt","$PSScriptRoot\工坊说明.md" -Destination $dest -Force
Get-ChildItem -LiteralPath "$src\core" -File | Where-Object {$_.Name -in 'adb.exe','yingzhou-screen.exe','YingZhou.Portal.exe','scrcpy-server','LICENSE.txt' -or $_.Extension -in '.png','.dll'} | ForEach-Object {Copy-Item -LiteralPath $_.FullName -Destination $engine -Force}
[void](New-Item -Path "$engine\sounds" -ItemType Directory -Force)
& "$PSScriptRoot\sounds.ps1" -Destination "$engine\sounds" -Public
[void](New-Item -ItemType Directory -Force -Path "$dest\assets")
$assets=@('SmileySans-Oblique.ttf','SmileySans-LICENSE.txt','event-horizon.png','萤火海.door','DoorStudio.html') + (0..10 | ForEach-Object { if($_ -lt 10){"scene$_.png"}; "mark$_.png"; "mark$_.ico" })
foreach($asset in $assets){
    $sourcePath="$PSScriptRoot\assets\$asset"
    $assetPath="$dest\assets\$asset"
    # The font cache can keep an unchanged TTF memory mapped between builds.
    if(!(Test-Path -LiteralPath $assetPath) -or (Get-FileHash -LiteralPath $sourcePath).Hash -ne (Get-FileHash -LiteralPath $assetPath).Hash){
        Copy-Item -LiteralPath $sourcePath -Destination $assetPath -Force
    }
}
& "$engine\yingzhou-screen.exe" --version
if ($LASTEXITCODE){throw "Missing dependencies"}
Get-ChildItem -Path "$root\examples\*.door" -File | Copy-Item -Destination "$dest\assets" -Force
Copy-Item -LiteralPath "$root\THIRD_PARTY_NOTICES.md" -Destination $dest -Force
if(Test-Path "$root\licenses"){Copy-Item -LiteralPath "$root\licenses" -Destination $dest -Recurse -Force}
$published=Get-ChildItem -LiteralPath $dest -Recurse -File | Where-Object {$_.Name -ne 'SHA256.txt'} | Sort-Object FullName
Get-FileHash -LiteralPath $published.FullName | ForEach-Object { $_.Hash+"  "+[IO.Path]::GetRelativePath($dest,$_.Path) } | Set-Content "$dest\SHA256.txt" -Encoding utf8
