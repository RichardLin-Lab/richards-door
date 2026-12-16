param([Parameter(Mandatory=$true)][string]$Destination,[switch]$Public)
$ErrorActionPreference='Stop'
[void](New-Item -Path $Destination -ItemType Directory -Force)
$tracks=@{sling='ignite';nether='spell';rick='bubble';twin='twin';castle='castle';iris='iris';zipper='zipper';shards='shards';sea='sea'}
foreach($key in $tracks.Keys){
    Copy-Item -LiteralPath "$PSScriptRoot\sounds\$($tracks[$key]).wav" -Destination "$Destination\$key.wav" -Force
}
Copy-Item -LiteralPath "$PSScriptRoot\sounds\来源.txt" -Destination $Destination -Force
