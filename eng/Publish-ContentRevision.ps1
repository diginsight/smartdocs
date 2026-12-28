[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidateSet('Begin', 'Complete')][string]$Phase,
    [Parameter(Mandatory)][string]$Account,
    [Parameter(Mandatory)][string]$Container,
    [Parameter(Mandatory)][string]$Publisher,
    [Parameter(Mandatory)][string]$StateFile,
    [string[]]$Paths = @()
)

$ErrorActionPreference = 'Stop'
$blob = '_smartdocs/revision.json'
$common = @('--account-name', $Account, '--container-name', $Container, '--auth-mode', 'login', '--only-show-errors')
$temp = [IO.Path]::GetTempFileName()
try {
    # Also refuse a migrated container whose current pointer is missing but its release trees remain.
    $current = az storage blob list @common --prefix '.smartdocs/' --num-results 1 --query 'length(@)' -o tsv
    if ($LASTEXITCODE -ne 0 -or "$current" -ne '0') {
        throw 'Cannot establish a legacy-only container. The current publisher owns the .smartdocs/ namespace.'
    }
    $exists = az storage blob exists @common --name $blob --query exists -o tsv
    if ($LASTEXITCODE -ne 0 -or $exists -notin 'true', 'false') { throw 'Could not check the durable publication marker.' }
    $old = $null
    $etag = $null
    if ($exists -eq 'true') {
        # Download properties and bytes from the same observation; using a separate HEAD here
        # could pair an old body with a newer ETag and overwrite another publisher.
        $download = az storage blob download @common --name $blob --file $temp --overwrite true -o json
        if ($LASTEXITCODE -ne 0) { throw 'Could not read the durable publication marker.' }
        $etag = ($download | ConvertFrom-Json).properties.etag
        if (-not $etag) { throw 'The downloaded marker has no ETag.' }
        $json = Get-Content $temp -Raw
        $document = [Text.Json.JsonDocument]::Parse($json, [Text.Json.JsonDocumentOptions]::new())
        try {
            $keys = [Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
            foreach ($property in $document.RootElement.EnumerateObject()) {
                if (-not $keys.Add($property.Name)) { throw 'Duplicate legacy publication property.' }
            }
        } finally { $document.Dispose() }
        $old = $json | ConvertFrom-Json
        if ($old.schema -isnot [long] -or $old.schema -ne 1 -or $null -ne $old.contentRevision -or
            $null -ne $old.renderRevision -or $null -ne $old.manifestSha256 -or $null -ne $old.previousManifestSha256) {
            throw 'Unsupported legacy publication schema.'
        }
        if ($old.state -notin @('ready', 'publishing') -or -not $old.revision) {
            throw 'Invalid publication marker; repair it before publishing.'
        }
    }

    if ($Phase -eq 'Begin') {
        if ($old.state -eq 'publishing' -and $old.publisher -ne $Publisher) {
            throw 'Another publication is incomplete. Resume that workflow run before starting a new one.'
        }
        $previous = if ($old.state -eq 'publishing') { $old.previousRevision } else { $old.revision }
        # A retry may have partially uploaded before it failed: its original change set is unknown.
        if ($old.state -eq 'publishing' -or $Paths.Count -gt 1000) { $Paths = @() }
        $value = @{
            schema = 1
            revision = [Guid]::NewGuid().ToString('N')
            previousRevision = $previous
            state = 'publishing'
            paths = @($Paths)
            publisher = $Publisher
        }
    }
    else {
        $started = Get-Content $StateFile -Raw | ConvertFrom-Json
        if ($old.state -ne 'publishing' -or $old.revision -ne $started.revision -or $old.publisher -ne $Publisher) {
            throw 'Publication ownership changed; refusing to commit.'
        }
        $value = $old
        $value.state = 'ready'
    }

    $value | ConvertTo-Json -Compress -Depth 5 | Set-Content $temp -Encoding utf8NoBOM
    $condition = if ($etag) { @('--if-match', $etag) } else { @('--if-none-match', '*') }
    az storage blob upload @common --name $blob --file $temp --overwrite true @condition -o none
    if ($LASTEXITCODE -ne 0) { throw 'Publication marker update failed or lost its conditional-write race.' }
    if ($Phase -eq 'Begin') { Copy-Item $temp $StateFile -Force }
    Write-Host "Durable publication marker: $($value.state)"
}
finally {
    Remove-Item -LiteralPath $temp -Force
}
