$ErrorActionPreference='Stop'
$bin = Join-Path (Split-Path $PSScriptRoot) 'build-studio'
$qa = Join-Path ([IO.Path]::GetTempPath()) ("richard-offline-"+[guid]::NewGuid().ToString('N'))
[void](New-Item -ItemType Directory -Path "$qa\core","$qa\fixtures")
foreach($name in 'assets','Richard.Lens.dll','Check.exe'){
    Copy-Item -LiteralPath "$bin\$name" -Destination $qa -Recurse
}
Copy-Item -LiteralPath "$bin\fixtures\adb.exe" -Destination "$qa\fixtures"
Copy-Item -LiteralPath "$bin\core\sounds" -Destination "$qa\core" -Recurse
$p=Start-Process -FilePath "$qa\Check.exe" -WindowStyle Hidden -WorkingDirectory $qa -ArgumentList 'offline' -Wait -PassThru
Get-Content -LiteralPath "$qa\check.log" -Tail 4
if($p.ExitCode -or !(Select-String -LiteralPath "$qa\check.log" -Pattern '^OK ' -Quiet)){throw 'Offline desktop check failed'}
Write-Output "Offline report and fixtures saved to $qa"
