[CmdletBinding(SupportsShouldProcess)]
param(
    [ValidatePattern('^[0-9]+\.[0-9]+\.[0-9]+$')]
    [string] $Version,

    [bool] $Interactive = $true,

    [string] $OutputDirectory = (Join-Path $PSScriptRoot '..\..\artifacts\smartdocs-desktop')
)

$ErrorActionPreference = 'Stop'
$output = [IO.Path]::GetFullPath($OutputDirectory)
if (-not (Test-Path -LiteralPath $output -PathType Container)) {
    throw "Installer output directory does not exist: $output"
}

if ($Version) {
    $installer = Get-Item -LiteralPath (Join-Path $output "SmartDocs-Desktop-$Version-win-x64-Setup.exe") -ErrorAction Stop
} else {
    $installer = Get-ChildItem -LiteralPath $output -Filter 'SmartDocs-Desktop-*-win-x64-Setup.exe' -File |
        Where-Object { $_.Name -match '^SmartDocs-Desktop-(\d+\.\d+\.\d+)-win-x64-Setup\.exe$' } |
        Sort-Object { [version]($_.Name -replace '^SmartDocs-Desktop-(\d+\.\d+\.\d+)-win-x64-Setup\.exe$', '$1') } -Descending |
        Select-Object -First 1
    if (-not $installer) {
        throw "No SmartDocs Desktop installer was found in $output"
    }
}

$mode = if ($Interactive) { 'interactive' } else { 'silent' }
if ($PSCmdlet.ShouldProcess($installer.FullName, "Run $mode installer")) {
    $start = @{ FilePath = $installer.FullName; Wait = $true; PassThru = $true }
    if (-not $Interactive) {
        $start.ArgumentList = @('/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART')
    }
    $process = Start-Process @start
    if ($process.ExitCode -ne 0) {
        throw "SmartDocs Desktop installer exited with code $($process.ExitCode)."
    }
}
