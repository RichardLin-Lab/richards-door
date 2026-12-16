param([switch]$Test,[switch]$Public)
$ErrorActionPreference='Stop'
Set-Location -LiteralPath $PSScriptRoot
$bin=Join-Path (Split-Path $PSScriptRoot) 'build-studio'
$core=Join-Path $bin 'core'
New-Item -ItemType Directory -Path $core -Force | Out-Null
[void](New-Item -ItemType Directory -Force -Path "$bin\assets")
$assets=@('SmileySans-Oblique.ttf','SmileySans-LICENSE.txt','event-horizon.png','萤火海.door','DoorStudio.html') + (0..10 | ForEach-Object { if($_ -lt 10){"scene$_.png"}; "mark$_.png"; "mark$_.ico" })
foreach($asset in $assets){
    $sourcePath="$PSScriptRoot\assets\$asset"
    $assetPath="$bin\assets\$asset"
    # The font cache can keep an unchanged TTF memory mapped between builds.
    if(!(Test-Path -LiteralPath $assetPath) -or (Get-FileHash -LiteralPath $sourcePath).Hash -ne (Get-FileHash -LiteralPath $assetPath).Hash){
        Copy-Item -LiteralPath $sourcePath -Destination $assetPath -Force
    }
}
$official=Join-Path $env:LOCALAPPDATA 'Programs\scrcpy-win64-v5.1'
if ((Get-FileHash -LiteralPath "$official\scrcpy-server").Hash -ne '7adb82c9634e015df3b34d7eef44a2a0fde4cd2a5d302a886e438e47f15c1739'){throw 'scrcpy-server v5.1 not found'}
foreach($f in Get-ChildItem -LiteralPath $official -File){
 if($f.Name -notin 'scrcpy-server','scrcpy.exe' -and $f.Extension -notin '.vbs','.bat' -and !(Test-Path -LiteralPath (Join-Path $core $f.Name))){Copy-Item -LiteralPath $f.FullName -Destination $core}
}
$clang=Join-Path (Split-Path $PSScriptRoot) 'build-native\llvm-mingw-20261202-ucrt-x86_64\bin\x86_64-w64-mingw32-clang.exe'
if(!(Test-Path -LiteralPath $clang)){throw 'Run studio/deps.ps1 before building the black hole renderer.'}
& $clang -std=c11 -O3 -Wall -Werror -shared -s -o "$bin\Richard.Lens.dll" Lens.c
if($LASTEXITCODE){throw 'Lens build failed'}
$fx="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
$refs=@('System.Xaml.dll','System.IO.Compression.dll','System.Windows.Forms.dll','System.Core.dll','System.dll','WPF\WindowsBase.dll','WPF\PresentationCore.dll','WPF\PresentationFramework.dll') | ForEach-Object {"/reference:$fx\$_"}
$name="Richard的门.exe"
$entry="Studio"
$inputFiles=@('Studio.cs','StudioLook.cs','Settings.cs','LiveLens.cs','StudioDesign.cs','DoorType.cs','PortalHost.cs','PortalArt.cs','Trail.cs','DoorKit.cs','Transit.cs','PortalFX.cs','GameArt.cs','PortalEntry.cs','PortalReel.cs','PortalShinobi.cs','PortalCinema.cs','PortalAudio.cs','LockHint.cs','ControlStatus.cs','Bridge.cs','..\app\data\PhoneDrop.cs')
if ($Test) {
 $inputFiles+=@('Test.cs','OverlayTest.cs');$optionsForTests=@('/debug:pdbonly','/define:LENS_FIXTURE','/optimize-');$name='Check.exe';$entry='Check'
 New-Item -ItemType Directory -Force -Path "$bin\fixtures" | Out-Null
 & "$fx\csc.exe" /nologo /target:exe "/out:$bin\fixtures\adb.exe" FakeAdb.cs
 if ($LASTEXITCODE){throw "fixture build failed"}
}
$options=@();if($Test){$options+=$optionsForTests}
if(Test-Path .\assets\mark10.ico){$options+='/win32icon:assets\mark10.ico'}
& "$fx\csc.exe" /nologo /optimize+ /resource:assets\doors.bin,doors.bin /target:winexe "/main:$entry" "/out:$bin\$name" /resource:Main.xaml,Main.xaml @options @refs @inputFiles
if($LASTEXITCODE){throw 'Build failed'}
if(!$Test){
    & "$PSScriptRoot\portal-build.ps1" -Public:$Public
    Copy-Item -LiteralPath "$bin\YingZhou.Portal.exe" -Destination $core -Force
}
Write-Output "$bin\$name"
