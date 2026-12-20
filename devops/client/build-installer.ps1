[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [ValidatePattern('^[0-9]+\.[0-9]+\.[0-9]+$')]
    [string] $Version,

    [string] $Iscc,

    [string] $OutputDirectory = (Join-Path $PSScriptRoot '..\..\artifacts\smartdocs-desktop')
)

$ErrorActionPreference = 'Stop'
if (-not $Iscc) {
    # Per-user installs (winget --scope user, /CURRENTUSER) land under LOCALAPPDATA, not Program Files.
    $candidates = @(
        (Get-Command ISCC.exe -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1).Source
        foreach ($key in 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\Inno Setup 6_is1',
            'HKLM:\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\Inno Setup 6_is1',
            'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\Inno Setup 6_is1') {
            $location = (Get-ItemProperty -LiteralPath $key -ErrorAction SilentlyContinue).InstallLocation
            if ($location) { Join-Path $location 'ISCC.exe' }
        }
        "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe"
        "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe"
        "$env:ProgramFiles\Inno Setup 6\ISCC.exe"
    )
    $Iscc = $candidates | Where-Object { $_ -and (Test-Path -LiteralPath $_ -PathType Leaf) } | Select-Object -First 1
}
if (-not $Iscc -or -not (Test-Path -LiteralPath $Iscc -PathType Leaf)) {
    throw 'Inno Setup 6 is required. Install it with "winget install --id JRSoftware.InnoSetup --exact --scope user", or pass -Iscc with the path to ISCC.exe.'
}
Write-Host "Using Inno Setup compiler: $Iscc"

$project = Join-Path $PSScriptRoot '..\..\src\Diginsight.SmartDocs.Web\Diginsight.SmartDocs.Web.csproj'
$output = [IO.Path]::GetFullPath($OutputDirectory)
$stage = [IO.Directory]::CreateTempSubdirectory('smartdocs-installer-').FullName
try {
    $payload = Join-Path $stage 'payload'
    dotnet publish $project -c Release -r win-x64 --self-contained true `
        -p:RestoreLockedMode=true -p:SmartDocsDesktopPublish=true -p:CompressionEnabled=false `
        "-p:Version=$Version" --artifacts-path (Join-Path $stage 'build') -o $payload
    if ($LASTEXITCODE -ne 0) { throw 'SmartDocs Desktop publish failed.' }
    if (-not (Test-Path -LiteralPath (Join-Path $payload 'wwwroot\_framework\blazor.web.js'))) {
        throw 'The packaged SmartDocs web assets are missing.'
    }

    New-Item -ItemType Directory -Force -Path $output | Out-Null
    & $Iscc "/DDesktopVersion=$Version" "/DDesktopPayload=$payload" "/DDesktopOutput=$output" `
        (Join-Path $PSScriptRoot 'smartdocs-desktop.iss')
    if ($LASTEXITCODE -ne 0) { throw 'SmartDocs Desktop installer compilation failed.' }
}
finally {
    Remove-Item -LiteralPath $stage -Recurse -Force
}
