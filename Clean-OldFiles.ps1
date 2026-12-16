<#
 Removes files left over from the OLD project that are not part of this version.
 Run from the project folder (the one containing KycVerificationSystem.csproj):

   powershell -ExecutionPolicy Bypass -File .\Clean-OldFiles.ps1          # preview only
   powershell -ExecutionPolicy Bypass -File .\Clean-OldFiles.ps1 -Apply   # move them away

 Nothing is deleted: files are MOVED to ..\KycVerificationSystem_old_backup so you can restore them.
#>
param([switch]$Apply)
$root = $PSScriptRoot
$manifest = Get-Content (Join-Path $root 'manifest.txt') | Where-Object { $_ }
$set = New-Object 'System.Collections.Generic.HashSet[string]' ([StringComparer]::OrdinalIgnoreCase)
$manifest | ForEach-Object { [void]$set.Add($_) }
$skip = @('bin\','obj\','.vs\','wwwroot\lib\','App_Data\','.git\')
$ext  = @('.cs','.cshtml','.sql','.json','.config','.razor')
$extra = Get-ChildItem -Path $root -Recurse -File | ForEach-Object {
    $rel = $_.FullName.Substring($root.Length).TrimStart('\')
    $skipIt = $false
    foreach ($s in $skip) { if ($rel.StartsWith($s, [StringComparison]::OrdinalIgnoreCase)) { $skipIt = $true } }
    if (-not $skipIt -and $ext -contains $_.Extension.ToLower() -and -not $set.Contains($rel) -and $_.Name -ne 'Clean-OldFiles.ps1') { $rel }
}
if (-not $extra) { Write-Host 'No old files found. Project folder is clean.'; return }
Write-Host 'Files not belonging to this version:'
$extra | ForEach-Object { Write-Host "  $_" }
if (-not $Apply) { Write-Host "`nPreview only. Re-run with -Apply to move them to a backup folder."; return }
$backup = Join-Path (Split-Path $root -Parent) 'KycVerificationSystem_old_backup'
foreach ($rel in $extra) {
    $dest = Join-Path $backup $rel
    New-Item -ItemType Directory -Force -Path (Split-Path $dest -Parent) | Out-Null
    Move-Item -LiteralPath (Join-Path $root $rel) -Destination $dest -Force
}
Write-Host "`nMoved $($extra.Count) file(s) to $backup"
Write-Host 'Now in Visual Studio: Build > Clean Solution, then Build > Rebuild Solution.'
