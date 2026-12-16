$ErrorActionPreference='Stop'
$dir=Join-Path (Split-Path $PSScriptRoot) 'build-native'
New-Item -ItemType Directory -Force -Path $dir | Out-Null
@(
@{n="compiler.zip";url="https://github.com/mstorsjo/llvm-mingw/releases/download/20261202/llvm-mingw-20261202-ucrt-x86_64.zip";hash="89853ceeae5863c9e69b13576d0da910b586aff5b250a3a4c2951cd71b497158"},
@{n="sdl.tar.gz";url="https://github.com/libsdl-org/SDL/archive/refs/tags/release-3.4.22.tar.gz";hash="57f2e10625fcc9190e3393d1c28dc9162e86c72414c50fff679d3e3c3519c349"},
@{n="ffmpeg.tar.xz";url="https://ffmpeg.org/releases/ffmpeg-9.1.tar.xz";hash="1a4d394ae63d190a526cd052eb4415c156b5c5e2df37efab41a7de0b8fde2433"},
@{n="usb.tar.gz";url="https://github.com/libusb/libusb/archive/refs/tags/v1.0.30.tar.gz";hash="2ae28adb0bb9558c86135c4e1c11b320b0805461e207a64a6e520a114094bf07"}
) | ForEach-Object -Parallel {
 $ErrorActionPreference="Stop";Set-Location $using:dir
 if(!(Test-Path -LiteralPath $_.n) -or (Get-FileHash -LiteralPath $_.n).Hash -ne $_.hash){curl.exe -fsSL --retry 2 --max-time 160 -o $_.n $_.url}
 if((Get-FileHash -LiteralPath $_.n).Hash -ne $_.hash){throw ("Broken "+$_.n)}
 "Verified "+$_.n
 $archive=$_.n;switch ($archive) {
 "compiler.zip" {tar.exe -xf $archive}
 "usb.tar.gz" {tar.exe -xf $archive libusb-1.0.30/libusb/libusb.h}
 "sdl.tar.gz" {tar.exe -xf $archive SDL-release-3.4.22/include}
 "ffmpeg.tar.xz" {tar.exe -xf $archive "ffmpeg-9.1/lib*/*.h"}
 }
 if($LASTEXITCODE){throw "Extraction failed"}
 "Ready "+$_.n
}
