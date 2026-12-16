# Compile an isolated desktop harness, without platform tools or scrcpy-server.
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
$dir=Join-Path $root 'build-native'
$out=Join-Path $root 'build-studio\offline-ui'
$fixture=Join-Path $out 'fixture'
[void](New-Item -ItemType Directory -Force -Path $fixture)
$fx="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
$refs=@('System.Xaml.dll','System.IO.Compression.dll','System.Windows.Forms.dll','System.Core.dll','System.dll','WPF\WindowsBase.dll','WPF\PresentationCore.dll','WPF\PresentationFramework.dll') | ForEach-Object {"/reference:$fx\$_"}
Push-Location $PSScriptRoot
try{
 & "$fx\csc.exe" /nologo /target:exe "/out:$fixture\adb.exe" FakeAdb.cs
 if ($LASTEXITCODE){throw 'fixture build failed'}
 & "$fx\csc.exe" /nologo /target:winexe /resource:assets\doors.bin,doors.bin /main:FixtureEntry "/out:$out\DesktopFixture.exe" /resource:Main.xaml,Main.xaml @refs Studio.cs StudioLook.cs Settings.cs StudioDesign.cs DoorType.cs PortalHost.cs PortalArt.cs Trail.cs DoorKit.cs Transit.cs PortalFX.cs GameArt.cs PortalEntry.cs PortalReel.cs PortalShinobi.cs PortalCinema.cs PortalAudio.cs LiveLens.cs LockHint.cs ControlStatus.cs Bridge.cs ..\app\data\PhoneDrop.cs DesktopFixture.cs
 if($LASTEXITCODE){throw "desktop harness build failed"}
}finally{Pop-Location}
Push-Location $dir
try{
 Get-ChildItem ..\build-studio\core -Filter '*.dll'|Where-Object Name -NotLike 'Adb*'|ForEach-Object {Copy-Item -LiteralPath $_.FullName -Destination $fixture -Force}
 $files=Get-ChildItem ..\app\src -Recurse -Filter '*.c' | Where-Object FullName -NotMatch '\\unix\\|vaapi|v4l2|videotoolbox'
 $objects=$files | ForEach-Object {"obj/"+$_.Directory.Name+"_"+$_.BaseName+".o"} | Where-Object {$_ -notmatch 'src_(main|input_manager)\.o'}
 $libs=Get-ChildItem 'obj' -Filter '*.a'|ForEach-Object FullName
 & '.\llvm-mingw-20261202-ucrt-x86_64\bin\x86_64-w64-mingw32-clang.exe' -std=gnu11 -DNDEBUG -D_GNU_SOURCE -D_WIN32_WINNT=0x0600 -DWINVER=0x0600 -O2 '-I.' '-I../app/src' '-ISDL-release-3.4.22/include' '-Iffmpeg-9.1' ../studio/desktop-input-test.c -o "$fixture\yingzhou-screen.exe" @objects @libs -lws2_32 -lshell32 -lgdi32
 if($LASTEXITCODE){throw "desktop input harness build failed"}
 if(Test-Path "$fixture\scrcpy-server"){throw "unexpected server"}
 "Fixture compiled. No Android runtime included."
}finally{Pop-Location}
