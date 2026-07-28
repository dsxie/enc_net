# Kettle SM4 Decryptor - copy Chinese-named files
#
# This script locates its own directory via $PSScriptRoot so the
# bat wrapper does not have to pass -Src / -Dst (PowerShell -File
# arg parsing from cmd sometimes concatenates adjacent args).
# The file MUST be saved as UTF-8 with BOM so PowerShell parses
# the Chinese filenames correctly.

$DstDir = Join-Path $PSScriptRoot 'KettleSM4Decryptor_Delivery'
if (-not (Test-Path -LiteralPath $DstDir)) {
    Write-Host ('[ERROR] delivery dir missing: ' + $DstDir)
    exit 1
}

$files = @(
    'Kettle集成示例.ktr',
    '实施手册.md'
)

$failed = 0
foreach ($name in $files) {
    $from = Join-Path $PSScriptRoot $name
    $to   = Join-Path $DstDir      $name
    if (Test-Path -LiteralPath $from) {
        Copy-Item -LiteralPath $from -Destination $to -Force
        Write-Host ('  copied: ' + $name)
    } else {
        Write-Host ('  MISSING: ' + $from)
        $failed++
    }
}

if ($failed -gt 0) { exit 1 } else { exit 0 }
