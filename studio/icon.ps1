$ErrorActionPreference='Stop'
$fx="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
$bin=Join-Path (Split-Path $PSScriptRoot) 'build-studio'
[void](New-Item $bin -ItemType Directory -Force)
& "$fx\csc.exe" /nologo /target:exe "/out:$bin\DoorIcons.exe" "/reference:$fx\WPF\WindowsBase.dll" "/reference:$fx\WPF\PresentationCore.dll" "/reference:$fx\WPF\PresentationFramework.dll" "/reference:$fx\System.Xaml.dll" "$PSScriptRoot\DoorIcons.cs"
if($LASTEXITCODE){throw 'icon tool build failed'}
& "$bin\DoorIcons.exe" "$PSScriptRoot\assets"
if($LASTEXITCODE){throw 'icon generation failed'}
