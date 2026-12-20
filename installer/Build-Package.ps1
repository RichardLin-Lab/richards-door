#requires -Version 7.2
param([Parameter(Mandatory)][string]$DesktopBuild,[Parameter(Mandatory)][string]$Work)
$ErrorActionPreference='Stop'
$src=(Resolve-Path -LiteralPath $DesktopBuild).Path
$repo=Split-Path $PSScriptRoot
$Work=[IO.Path]::GetFullPath($Work)
if(Test-Path -LiteralPath $Work){throw 'Use a new build directory.'}
$null=New-Item -ItemType Directory -Path "$Work\data" -Force
$version='3.17.0'
$product='{DC20217B-36ED-40D1-8536-9FE1465E0FB9}'
$manifest=Join-Path $src 'SHA256.txt'
if((Get-FileHash -LiteralPath $manifest).Hash -ne '31158F8F3A3D11FC5B043B9C09A956462BCF89DADF191C8E7852B8FFC3C8BEA7'){throw 'Wrong manifest'}
if((Get-Item -LiteralPath "$src\Richard的门.exe").VersionInfo.ProductVersion -ne $version){throw 'Wrong version'}
$files=[ordered]@{}
foreach($line in Get-Content -LiteralPath $manifest -Encoding utf8){
    if($line -notmatch '^([a-f0-9]{64})  (.+)$'){throw 'Bad manifest'}
    $hash=$Matches[1]; $rel=$Matches[2]; $path=Join-Path $src $rel
    if((Get-FileHash -LiteralPath $path).Hash -ne $hash){throw "Mismatch in $rel"}
    if($rel -in '使用说明.txt','工坊说明.md'){continue}
    if($rel -notmatch '^(Richard的门\.exe|Richard\.Lens\.dll|assets\\[^\\]+|core\\(sounds\\)?[^\\]+)$' -or $rel -match '\.\.|\.ps1$|\.cs$|\.zip$'){throw "Unexpected file $rel"}
    $files[$rel]=$path
}
if($files.Count -ne 68 -or @($files.Keys | Where-Object {$_ -like '*.wav'}).Count -ne 13){throw 'Incomplete runtime'}
$intro=@'
Richard的门 3.17.0  ·  桌面版音效与致谢

本次安装沿用桌面版 12 扇门的 13 段音频。下文保留了原始素材记录，其中“本地版”“未收录进公开包”指此前的构建安排。本安装版包含这些录音。
程序代码的开源许可不覆盖第三方录音及影视、游戏素材。部分录音的公开分发许可尚未核实，本项目与原作方无隶属关系。如涉及你的作品，请通过项目页联系，核实后将及时下架或替换。
https://github.com/RichardLin-Lab/richards-door/issues

'@
$utf=[Text.UTF8Encoding]::new($true)
$nl=[Environment]::NewLine
[IO.File]::WriteAllText("$Work\credits.txt",$intro+$nl+[IO.File]::ReadAllText($files['core\sounds\来源.txt']),$utf)
$files['core\sounds\来源.txt']="$Work\credits.txt"
foreach($name in @('Apache-2.0.txt','FFmpeg\COPYING.GPLv2','FFmpeg\COPYING.GPLv3','FFmpeg\COPYING.LGPLv2.1','FFmpeg\COPYING.LGPLv3','FFmpeg\LICENSE.md','libusb\COPYING','SDL\LICENSE.txt')){
    $files["licenses\$name"]=Join-Path $repo "licenses\$name"
}
$notices=Get-Content "$repo\THIRD_PARTY_NOTICES.md" -Encoding utf8 | Where-Object {$_ -notmatch '^\| 声音|^所有作品名称'}
[IO.File]::WriteAllText("$Work\notices.txt",($notices -join $nl)+$nl+'音效及素材出处请在「设置 → 关于 → 音效来源」中查看。',$utf)
$files['licenses\第三方说明.txt']="$Work\notices.txt"
$help=[IO.File]::ReadAllText("$src\使用说明.txt").Replace('本文件夹为个人本地构建，未对外发布。','').Replace('此包仅供本地试听，未收录进公开包。','部分原声音频的公开分发许可未核实，详见「关于 → 音效来源」。').Replace('本地原声包','桌面版音效').Replace('安装完整本地包时多出','本安装版包含')
[IO.File]::WriteAllText("$Work\help.txt",$help,$utf)
$files['帮助\使用说明.txt']="$Work\help.txt"
$files['帮助\工坊说明.md']="$src\工坊说明.md"
$gb=[Text.Encoding]::GetEncoding(936,[Text.EncoderFallback]::ExceptionFallback,[Text.DecoderFallback]::ExceptionFallback)
$tables=[Collections.Generic.List[string]]::new()
function Write-Table([string]$Name,[string]$Columns,[string]$Types,[string]$Keys,[string[]]$Rows){
    $tables.Add($Name)
    $s=(@($Columns,$Types,"$Name|$Keys")+$Rows) -join $nl
    [IO.File]::WriteAllText("$Work\$Name.idt",$s.Replace('|',[char]9).Replace('~@~','|')+$nl,$gb)
}
$tables.Add('_ForceCodepage')
[IO.File]::WriteAllText("$Work\_ForceCodepage.idt",$nl+$nl+'936'+[char]9+'_ForceCodepage'+$nl,[Text.Encoding]::ASCII)
Write-Table Property 'Property|Value' 's72|l0' Property @(
    "ProductCode|$product",'ProductLanguage|2052','ProductName|Richard的门',"ProductVersion|$version",'Manufacturer|RichardLin-Lab',
    'UpgradeCode|{4BABAE19-6F0F-487E-9591-76EF69F44174}','ARPURLINFOABOUT|https://github.com/RichardLin-Lab/richards-door',
    'ARPNOMODIFY|1','ARPNOREPAIR|1','ARPPRODUCTICON|door.ico','INSTALLLEVEL|1','SecureCustomProperties|APPDIR;DESKTOPLINK'
)
Write-Table Icon 'Name|Data' 's72|v0' Name @()
$dirs=[ordered]@{''='APPDIR';'core'='Engine';'assets'='Art';'core\sounds'='Sound';'licenses'='Notices';'licenses\libusb'='USB';'licenses\SDL'='SDL';'licenses\FFmpeg'='FFmpeg';'帮助'='Help'}
$dirRows=@('TARGETDIR||SourceDir','DesktopFolder|TARGETDIR|.','LocalAppDataFolder|TARGETDIR|.','Programs|LocalAppDataFolder|Programs','APPDIR|Programs|RDOOR~1~@~Richard的门')
foreach($rel in $dirs.Keys){
    if(!$rel){continue}
    $name=Split-Path $rel -Leaf
    $parent=$dirs[[IO.Path]::GetDirectoryName($rel)]
    $dirRows+="$($dirs[$rel])|$parent|$name"
}
Write-Table Directory 'Directory|Directory_Parent|DefaultDir' 's72|S72|l255' Directory $dirRows
$rows=@();$components=@();$features=@();$i=0;$total=[long]0;$checks=@()
$ddf=@('.OPTION EXPLICIT','.Set Cabinet=on','.Set Compress=on','.Set CompressionType=MSZIP','.Set CabinetNameTemplate=payload.cab','.Set DiskDirectoryTemplate=.','.Set MaxDiskSize=0','.Set MaxCabinetSize=0','.Set FolderSizeThreshold=0')
foreach($entry in $files.GetEnumerator()){
    $i++; $id='F{0:000}' -f $i
    $name=[IO.Path]::GetFileName($entry.Key)
    $folder=$dirs[[IO.Path]::GetDirectoryName($entry.Key)]
    if(!$folder){throw $entry.Key}
    $ext=[IO.Path]::GetExtension($name).TrimStart('.')
    if($ext.Length -gt 3){$ext=$ext.Substring(0,3)}
    $short=$id
    if($ext){$short+='.'+$ext}
    $target=Join-Path "$Work\data" $id
    Copy-Item -LiteralPath $entry.Value -Destination $target
    $size=(Get-Item -LiteralPath $target).Length
    $total+=$size
    $ddf+="data\$id $id"
    $checks+=((Get-FileHash -LiteralPath $target).Hash+'  '+$entry.Key)
    $rows+="$id|C$id|$short~@~$name|$size|||512|$i"
    $cid=[Guid]::new([byte[]]([Security.Cryptography.SHA256]::HashData([Text.Encoding]::UTF8.GetBytes('RichardsDoor-Desktop-v1/'+$entry.Key))[0..15])).ToString('B').ToUpperInvariant()
    $components+="C$id|$cid|$folder|256||$id"
    $features+="App|C$id"
    if($name -eq 'Richard的门.exe'){$exe=$id}
}
[IO.File]::WriteAllLines("$Work\manifest.txt",$checks,[Text.UTF8Encoding]::new($false))
[IO.File]::WriteAllLines("$Work\payload.ddf",$ddf,[Text.Encoding]::ASCII)
Push-Location $Work
try{
    & "$env:SystemRoot\System32\makecab.exe" /F payload.ddf > cabinet.log
    if($LASTEXITCODE -or !(Test-Path '.\payload.cab')){throw 'makecab failed'}
}finally{Pop-Location}
$components+='DeskLink|{3DEF5013-D1EF-4747-A058-BF21897C406C}|DesktopFolder|260|DESKTOPLINK=1|DeskReg'
$features+='App|DeskLink'
Write-Table Feature 'Feature|Feature_Parent|Title|Description|Display|Level|Directory_|Attributes' 's38|S38|L64|L255|I2|i2|S72|i2' Feature @('App||Richard的门||1|1|APPDIR|0')
Write-Table FeatureComponents 'Feature_|Component_' 's38|s72' 'Feature_|Component_' $features
Write-Table Component 'Component|ComponentId|Directory_|Attributes|Condition|KeyPath' 's72|S38|s72|i2|S255|S72' Component $components
Write-Table File 'File|Component_|FileName|FileSize|Version|Language|Attributes|Sequence' 's72|s72|l255|i4|S72|S20|I2|i4' File $rows
Write-Table Registry 'Registry|Root|Key|Name|Value|Component_' 's72|i2|l255|L255|L0|s72' Registry @('DeskReg|1|Software\RichardLin-Lab\RichardsDoor\Setup|DesktopLink|[APPDIR]|DeskLink')
Write-Table Shortcut 'Shortcut|Directory_|Name|Component_|Target|Arguments|Description|Hotkey|Icon_|IconIndex|ShowCmd|WkDir' 's72|s72|l128|s72|s0|S255|L255|I2|S72|I2|I2|S72' Shortcut @("Launch|DesktopFolder|RDOOR~1~@~Richard的门|DeskLink|[#$exe]||Richard的门||door.ico|0|1|APPDIR")
Write-Table Media 'DiskId|LastSequence|DiskPrompt|Cabinet|VolumeLabel|Source' 'i2|i4|L64|S255|S32|S72' DiskId @("1|$i||#payload.cab||")
Write-Table InstallExecuteSequence 'Action|Condition|Sequence' 's72|S255|i2' Action @(
    'CostInitialize||800','FileCost||900','CostFinalize||1000','InstallValidate||1400','InstallInitialize||1500',
    'ProcessComponents||1600','UnpublishFeatures||1800','RemoveShortcuts||3200','RemoveRegistryValues||3300',
    'RemoveFiles||3500','RemoveFolders||3600','InstallFiles||4000','CreateShortcuts||4500','WriteRegistryValues||5000',
    'RegisterUser||6000','RegisterProduct||6100','PublishFeatures||6300','PublishProduct||6400','InstallFinalize||6600'
)
Add-Type -Path "$PSScriptRoot\Database.cs"
[PackageDb]::Create($Work,"$Work\app.msi",$tables.ToArray(),"$Work\payload.cab","$src\assets\mark10.ico")
$sha=(Get-FileHash "$Work\app.msi").Hash
[IO.File]::WriteAllText("$Work\BuildInfo.cs", "internal static class BuildInfo { public const long Size=$total; public const string Product=""$product""; public const string Release=""$version""; public const string Hash=""$sha""; }")
"Packaged $i files, $total bytes."

