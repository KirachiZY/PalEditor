#Requires -Version 7.0
<#
.SYNOPSIS
从一次成功同步产生的原版缓存中筛选启动表。只写全新的目录，不触碰已有 Seed 或用户编辑。
.EXAMPLE
./tools/New-Seed.ps1 -RuntimeDirectory C:\PalTest -MappingsFile C:\Dump\Mappings.usmap -Destination .\artifacts\Seed
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$RuntimeDirectory,
    [Parameter(Mandatory)][string]$MappingsFile,
    [Parameter(Mandatory)][string]$Destination
)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$reference = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..\PalEditor\Seed\en')).Path
$cache = (Resolve-Path -LiteralPath (Join-Path $RuntimeDirectory 'Asset\en')).Path
$mapping = Get-Item -LiteralPath $MappingsFile
if ($mapping.PSIsContainer -or $mapping.Extension -ne '.usmap' -or $mapping.Length -eq 0) {
    throw 'Select a nonempty .usmap from the matching game version.'
}
$target = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Destination)
if (Test-Path -LiteralPath $target) { throw "Choose a new, empty destination. Already exists: $target" }

# 现有文件名仅作为同结构版本的白名单。若增加启动依赖，须先按 ModuleAssets 调整白名单。
$headers = @(Get-ChildItem -LiteralPath $reference -File -Recurse -Filter '*.uasset')
if ($headers.Count -eq 0) { throw "Missing baseline in $reference" }
$copies = foreach ($header in $headers) {
    $key = [IO.Path]::GetRelativePath($reference, $header.FullName)
    foreach ($ext in '.uasset', '.uexp') {
        $relative = [IO.Path]::ChangeExtension($key, $ext)
        $file = Get-Item -LiteralPath (Join-Path $cache $relative)
        if ($file.Length -eq 0) { throw "Empty asset: $relative" }
        [pscustomobject]@{ Source = $file.FullName; Relative = Join-Path 'en' $relative }
    }
}
$copies += [pscustomobject]@{ Source = $mapping.FullName; Relative = 'Mappings.usmap' }
[void][IO.Directory]::CreateDirectory($target)
foreach ($item in $copies) {
    $outFile = Join-Path $target $item.Relative
    [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($outFile))
    [IO.File]::Copy($item.Source, $outFile, $false)
    if ((Get-FileHash -LiteralPath $item.Source).Hash -ne (Get-FileHash -LiteralPath $outFile).Hash) {
        throw "Copy verification failed: $outFile"
    }
}
Write-Output "Verified $($headers.Count) asset pairs and one mapping in $target"
