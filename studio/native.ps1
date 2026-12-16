$ErrorActionPreference='Stop'
$dir=Join-Path (Split-Path $PSScriptRoot) 'build-native'
Set-Location -LiteralPath $dir
$ll='.\llvm-mingw-20261202-ucrt-x86_64\bin'
$core='..\build-studio\core'
New-Item -ItemType Directory -Force -Path libusb-1.0,obj | Out-Null
Copy-Item libusb-1.0.30\libusb\libusb.h libusb-1.0 -Force
@"
#pragma once
#define SCRCPY_VERSION "5.1"
#define PREFIX "."
#define HAVE_STRDUP
#define HAVE_ASPRINTF
#define HAVE_VASPRINTF
#define PORTABLE
#define HAVE_USB
#define HAVE_D3D11VA
#define DEFAULT_LOCAL_PORT_RANGE_FIRST 27183
#define DEFAULT_LOCAL_PORT_RANGE_LAST 27199
#define YINGZHOU_STUDIO
"@ | Set-Content config.h -Encoding ascii
"#define AV_HAVE_BIGENDIAN 0","#define AV_HAVE_FAST_UNALIGNED 1" | Set-Content ffmpeg-9.1/libavutil/avconfig.h -Encoding ascii
$libs=@()
foreach($dll in Get-ChildItem $core -Filter '*.dll' | Where-Object Name -NotLike 'Adb*'){
 $lib="obj/"+$dll.BaseName+".a"
 $libs+=$lib
 if(!(Test-Path -LiteralPath $lib)){
 $exports=& "$ll\llvm-readobj.exe" --coff-exports $dll.FullName | ForEach-Object {if($_ -match '^\s+Name: (.+)'){$Matches[1]}}
 @("LIBRARY "+$dll.Name;"EXPORTS";$exports) | Set-Content obj/current.def -Encoding ascii
 & "$ll\llvm-dlltool.exe" -m i386:x86-64 -d obj/current.def -l $lib
 if($LASTEXITCODE){throw $dll.Name}
 }
}
$files=Get-ChildItem ..\app\src -Recurse -Filter '*.c' | Where-Object FullName -NotMatch '\\unix\\|vaapi|v4l2|videotoolbox'
$portalStamp=(Get-Item ../app/src/portal_window.h,../app/src/portal_motion.h,../app/src/portal_warp.h,../app/src/portal_swirl.h | Sort-Object LastWriteTime -Descending | Select-Object -First 1).LastWriteTime
$files | ForEach-Object -ThrottleLimit 8 -Parallel {
 Set-Location -LiteralPath $using:dir
 $srcRoot=Split-Path $using:dir
 $ll=$using:ll;$o="obj/"+$_.Directory.Name+"_"+$_.BaseName+".o";$file=$_.FullName
 if(!(Test-Path $o) -or (Get-Item $o).LastWriteTime -lt $_.LastWriteTime -or ($_.Name -eq "screen.c" -and (Get-Item $o).LastWriteTime -lt $using:portalStamp)){
 & "$ll\x86_64-w64-mingw32-clang.exe" -std=gnu11 -DNDEBUG -D_GNU_SOURCE -D_WIN32_WINNT=0x0600 -DWINVER=0x0600 -O2 '-I.' '-I../app/src' '-ISDL-release-3.4.22/include' '-Iffmpeg-9.1' "-ffile-prefix-map=$srcRoot=." -c $file -o $o 2> "$o.log"
 if($LASTEXITCODE){Get-Content "$o.log" -TotalCount 25;throw "Native compile failed: $file"}
 }
}
$missing=$files | Where-Object {!(Test-Path ("obj/"+$_.Directory.Name+"_"+$_.BaseName+".o"))}
if($missing){throw ("Native object files missing: "+$missing.Count)}
$objects=$files | ForEach-Object {"obj/"+$_.Directory.Name+"_"+$_.BaseName+".o"}
& "$ll\x86_64-w64-mingw32-clang.exe" -s -o "$core\yingzhou-screen.exe" @objects @libs -lws2_32 -lshell32 -lgdi32
if($LASTEXITCODE){throw 'Link error'}
& "$core\yingzhou-screen.exe" --version
$forTest=$objects | Where-Object {$_ -notmatch 'src_(main|input_manager)\.o'}
& "$ll\x86_64-w64-mingw32-clang.exe" -std=gnu11 -DNDEBUG -D_GNU_SOURCE -D_WIN32_WINNT=0x0600 -DWINVER=0x0600 -O2 '-I.' '-I../app/src' '-ISDL-release-3.4.22/include' '-Iffmpeg-9.1' ../studio/native-test.c -o "$core\check-native.exe" @forTest @libs -lws2_32 -lshell32 -lgdi32
if($LASTEXITCODE){throw 'Test build failed'}
try{
 $env:YZ_DROP_TAG='test:'
 $output=& "$core\check-native.exe" | Where-Object {$_}
 if($LASTEXITCODE -or ($output -join '|') -ne 'YZ_KEYS BLUR|test:D:\图片 1.jpg|test:D:\视频.mp4|test:D:\应用.apk'){throw "Native check failed ($LASTEXITCODE) $output"}
 "Offline keyboard HID reports for main row, keypad and Enter down/up OK"
 "Keyboard-only mode, release, focus loss, clipboard and mouse blocking OK"
 "Native black frames, visible dark UI, 30 blocked input events, 120 queue cancellations and drag and drop OK"
}finally{Remove-Item Env:YZ_DROP_TAG -ErrorAction SilentlyContinue; Remove-Item -LiteralPath "$core\check-native.exe"}

