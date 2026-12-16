param([switch]$Preview,[switch]$Motion,[switch]$Test,[switch]$CleanPreview,[switch]$Soundboard,[switch]$Cues,[switch]$Public)
$ErrorActionPreference='Stop'
$bin=Join-Path (Split-Path $PSScriptRoot) 'build-studio'
[void](New-Item -Path $bin -ItemType Directory -Force)
foreach($dir in @("$bin\sounds","$bin\core\sounds")){
    & "$PSScriptRoot\sounds.ps1" -Destination $dir -Public:$Public
}
$fx="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
$refs=@('System.Xaml.dll','System.IO.Compression.dll','System.Windows.Forms.dll','System.Core.dll','System.dll','WPF\WindowsBase.dll','WPF\PresentationCore.dll','WPF\PresentationFramework.dll')|ForEach-Object{"/reference:$fx\$_"}
Push-Location $PSScriptRoot
try{
    if($Test){
        $native=Join-Path (Split-Path $PSScriptRoot) 'build-native'
        & "$native\llvm-mingw-20261202-ucrt-x86_64\bin\x86_64-w64-mingw32-clang.exe" -std=gnu11 -O2 "-I$native\SDL-release-3.4.22\include" portal-probe.c "$native\obj\SDL3.a" -lgdi32 -o "$bin\core\portal-probe.exe"
        if($LASTEXITCODE){throw 'native fixture compile failed'}
        & "$fx\csc.exe" /nologo /target:exe /resource:assets\doors.bin,doors.bin /optimize+ /main:PortalCheck "/out:$bin\PortalCheck.exe" @refs DoorType.cs PortalArt.cs Trail.cs DoorKit.cs PortalFX.cs GameArt.cs PortalEntry.cs PortalReel.cs PortalShinobi.cs PortalCinema.cs PortalAudio.cs PortalHost.cs PortalCheck.cs
        if($LASTEXITCODE){throw 'test compile failed'}
        Set-Location -LiteralPath $bin
        & .\PortalCheck.exe
        if($LASTEXITCODE){throw 'portal tests failed'}
    }elseif($Preview -or $Motion -or $CleanPreview -or $Soundboard -or $Cues){
        & "$fx\csc.exe" /nologo /target:exe /resource:assets\doors.bin,doors.bin /optimize+ /main:PortalDemo "/out:$bin\PortalDemo.exe" @refs DoorType.cs PortalArt.cs Trail.cs DoorKit.cs PortalFX.cs GameArt.cs PortalEntry.cs PortalReel.cs PortalShinobi.cs PortalCinema.cs PortalAudio.cs PortalHost.cs PortalDemo.cs
        if($LASTEXITCODE){throw 'preview compile failed'}
        Set-Location -LiteralPath $bin
        if($Cues){& .\PortalDemo.exe cues}elseif($Soundboard){& .\PortalDemo.exe soundboard}elseif($CleanPreview){& .\PortalDemo.exe clean}elseif($Motion){& .\PortalDemo.exe motion}else{& .\PortalDemo.exe}
        if($LASTEXITCODE){throw 'render failed'}
    }else{
        & "$fx\csc.exe" /nologo /target:winexe /resource:assets\doors.bin,doors.bin /optimize+ /main:PortalHost "/out:$bin\YingZhou.Portal.exe" @refs DoorType.cs PortalArt.cs Trail.cs DoorKit.cs PortalFX.cs GameArt.cs PortalEntry.cs PortalReel.cs PortalShinobi.cs PortalCinema.cs PortalAudio.cs PortalHost.cs
        if($LASTEXITCODE){throw 'portal compile failed'}
    }
}finally{Pop-Location}
