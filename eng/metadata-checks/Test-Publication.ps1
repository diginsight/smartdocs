$ErrorActionPreference = 'Stop'
$directory = Join-Path ([IO.Path]::GetTempPath()) ('publication-check-' + [Guid]::NewGuid().ToString('N'))
[void](New-Item $directory -ItemType Directory)
$global:PublicationCliFixture = @{ Body = $null; ETag = 0; LoseRace = $false; Current = $false }
$script:assertions = 0

# Exercise the publication protocol without credentials or a cloud write. The Blob-backed reader
# integration is separate; this boundary models the CLI's exit code and conditional-write contract.
function az {
    $arguments = @($args)
    function Value([string]$name) { $position = [array]::IndexOf($arguments, $name); if ($position -ge 0) { $arguments[$position + 1] } }
    $global:LASTEXITCODE = 0
    switch ($arguments[2]) {
        'list' {
            if ((Value '--prefix') -ne '.smartdocs/' -or (Value '--num-results') -ne 1) { throw 'Expected a current-layout check.' }
            if ($global:PublicationCliFixture.Current) { '1' } else { '0' }
        }
        'exists' { if ($global:PublicationCliFixture.Body) { 'true' } else { 'false' } }
        'download' {
            [IO.File]::WriteAllText((Value '--file'), $global:PublicationCliFixture.Body)
            @{ properties = @{ etag = "$($global:PublicationCliFixture.ETag)" } } | ConvertTo-Json -Compress
        }
        'upload' {
            if ($global:PublicationCliFixture.LoseRace -or
                ((Value '--if-match') -and (Value '--if-match') -ne "$($global:PublicationCliFixture.ETag)") -or
                ((Value '--if-none-match') -and $global:PublicationCliFixture.Body)) {
                $global:LASTEXITCODE = 1
                return
            }
            $global:PublicationCliFixture.Body = [IO.File]::ReadAllText((Value '--file'))
            $global:PublicationCliFixture.ETag++
        }
        default { throw "Unexpected CLI operation $($arguments[2])" }
    }
}
function Check([bool]$condition, [string]$message) {
    if (-not $condition) { throw $message }
    $script:assertions++
}
function MustFail([scriptblock]$action, [string]$message) {
    $failed = $false
    try { & $action } catch { $failed = $true }
    Check $failed $message
}

$scriptPath = Join-Path $PSScriptRoot '..\Publish-ContentRevision.ps1'
$state = Join-Path $directory 'state.json'
$common = @{ Account = 'fixture'; Container = 'fixture'; Publisher = 'run-one'; StateFile = $state }
try {
    $global:PublicationCliFixture.Current = $true
    MustFail { & $scriptPath @common -Phase Begin } 'Legacy publication must not start over a current marker or remaining immutable data.'
    Check ($global:PublicationCliFixture.ETag -eq 0) 'The legacy writer must not create a competing marker.'
    $global:PublicationCliFixture.Current = $false
    foreach ($body in '{"schema":2,"revision":"new","state":"ready"}', '{"schema":2,"schema":1,"revision":"new","state":"ready"}',
        '{"schema":1,"renderRevision":"new","revision":"old","state":"ready"}') {
        $global:PublicationCliFixture.Body = $body
        MustFail { & $scriptPath @common -Phase Begin } 'Legacy publication must refuse newer or ambiguous markers.'
        Check ($global:PublicationCliFixture.ETag -eq 0) 'A refused marker must not be changed.'
    }
    $global:PublicationCliFixture.Body = $null
    & $scriptPath @common -Phase Begin -Paths @('article.md')
    $first = $global:PublicationCliFixture.Body | ConvertFrom-Json
    Check ($first.state -eq 'publishing' -and $first.paths[0] -eq 'article.md') 'Begin must block reads before upload.'
    MustFail { & $scriptPath -Phase Begin -Account fixture -Container fixture -Publisher other-run -StateFile $state } 'Another publisher must not overwrite an unfinished run.'
    & $scriptPath @common -Phase Begin -Paths @('other.md')
    $retry = $global:PublicationCliFixture.Body | ConvertFrom-Json
    Check ($retry.paths.Count -eq 0 -and $retry.revision -ne $first.revision) 'Retry must recover unknown partial writes with a full invalidation.'
    & $scriptPath @common -Phase Complete
    $ready = $global:PublicationCliFixture.Body | ConvertFrom-Json
    Check ($ready.state -eq 'ready' -and $ready.revision -eq $retry.revision) 'Complete must commit the same publication.'
    & $scriptPath @common -Phase Begin -Paths @('metadata.yml')
    $next = $global:PublicationCliFixture.Body | ConvertFrom-Json
    Check ($next.previousRevision -eq $ready.revision -and $next.paths[0] -eq 'metadata.yml') 'Next publication must name its predecessor and changed paths.'
    $global:PublicationCliFixture.LoseRace = $true
    MustFail { & $scriptPath @common -Phase Complete } 'A failed conditional write must fail the publication.'
    Check (($global:PublicationCliFixture.Body | ConvertFrom-Json).state -eq 'publishing') 'Failure must not mark content ready.'
    $global:PublicationCliFixture.LoseRace = $false
    & $scriptPath @common -Phase Complete
    MustFail { & $scriptPath @common -Phase Complete } 'A stale completion cannot commit a different state.'
    "PASS: $script:assertions publication protocol assertions."
}
finally {
    Remove-Item -LiteralPath $state -Force -ErrorAction SilentlyContinue
    Remove-Item -LiteralPath $directory -Force
    Remove-Item Function:\az
    Remove-Variable PublicationCliFixture -Scope Global
}
