# PowerShell 7. Android headers, AIDL compiler and D8 for the device-side service.
$ErrorActionPreference='Stop'
$dest=Join-Path (Split-Path $PSScriptRoot) 'build-android'
New-Item -ItemType Directory -Force -Path $dest | Out-Null
@(
 @{file="platform-37.2_r02.zip";sha="d52b3062af96f7c4dfdca5a479cd1db33ae83762";size=68094624;name="platform"},
 @{file="build-tools_r37_windows.zip";sha="e9c97e26b5b5678002e9d3fed632c841ae62d99f";size=61077164;name="tools"}
) | ForEach-Object -Parallel {
 $ErrorActionPreference='Stop'
 $item=$_
 $file=Join-Path $using:dest $item.file
 if(!(Test-Path -LiteralPath $file) -or (Get-FileHash -Algorithm SHA1 -LiteralPath $file).Hash -ne $item.sha){
    curl.exe --retry 2 -fLsS --max-time 160 -o $file ("https://dl.google.com/android/repository/"+$item.file)
    if($LASTEXITCODE){throw 'Android package download failed'}
 }
 if((Get-Item -LiteralPath $file).Length -ne $item.size -or (Get-FileHash -Algorithm SHA1 -LiteralPath $file).Hash -ne $item.sha){throw 'Android package checksum mismatch'}
 $output=Join-Path $using:dest $item.name
 New-Item -ItemType Directory -Force -Path $output | Out-Null
 tar.exe -C $output -xf $file
 if($LASTEXITCODE){throw 'Android package extraction failed'}
 Write-Output ("Verified: "+$item.file)
}
