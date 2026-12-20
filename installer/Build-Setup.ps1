#requires -Version 7.2
param([Parameter(Mandatory)][string]$Work,[string]$OutputDir)
$ErrorActionPreference='Stop'
$Work=(Resolve-Path -LiteralPath $Work).Path
if(!$OutputDir){$OutputDir=Join-Path $Work 'out'}
$null=New-Item -ItemType Directory -Force -Path $OutputDir
$out=Join-Path (Resolve-Path -LiteralPath $OutputDir).Path 'RichardsDoor-3.17.0-Setup-x64.exe'
$fx="$env:SystemRoot\Microsoft.NET\Framework64\v4.0.30319"
$refs=@('System.dll','System.Xaml.dll','System.Core.dll','System.Windows.Forms.dll','WPF\WindowsBase.dll','WPF\PresentationCore.dll','WPF\PresentationFramework.dll') | ForEach-Object {"/r:$fx\$_"}
$assets=Join-Path (Split-Path $PSScriptRoot) 'studio\assets'
$resources=@("/resource:$Work\app.msi,app.msi","/resource:$Work\credits.txt,credits.txt","/resource:$Work\manifest.txt,manifest.txt","/resource:$PSScriptRoot\Setup.xaml,Setup.xaml","/resource:$assets\event-horizon.png,hero.png","/resource:$assets\mark10.png,mark.png")
& "$fx\csc.exe" /nologo /target:winexe /platform:x64 /codepage:65001 /optimize+ /main:InstallEngine "/out:$out" "/win32icon:$assets\mark10.ico" @refs @resources "$Work\BuildInfo.cs" "$PSScriptRoot\Window.cs" "$PSScriptRoot\InstallEngine.cs"
if ($LASTEXITCODE) {throw 'Compilation failed'}
$verify=Start-Process -FilePath $out -ArgumentList '--verify-package' -Wait -PassThru -WindowStyle Hidden
if($verify.ExitCode){throw 'Damaged setup package'}
(Get-FileHash -LiteralPath $out).Hash
(Get-Item -LiteralPath $out).Length

