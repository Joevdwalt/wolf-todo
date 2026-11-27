$ErrorActionPreference = 'Stop'
Set-Location (Join-Path $PSScriptRoot '../..')
$failed = $false
foreach ($category in @{ adr='ADR'; rdr='RDR'; plans='PLAN'; spec='SPEC' }.GetEnumerator()) {
    $seen = @{}
    foreach ($file in Get-ChildItem "docs/$($category.Key)" -File -Filter '*.md') {
        if ($file.Name -ceq 'README.md') { continue }
        if ($file.Name -cnotmatch "^$($category.Value)([0-9]{4})-[a-z0-9]+(-[a-z0-9]+)*\.md$" -or $Matches[1] -eq '0000') {
            Write-Output "$($file.FullName) RDR0001 Expected $($category.Value)NNNN-lowercase-slug.md starting at 0001."
            $failed = $true
        } elseif ($seen.ContainsKey($Matches[1])) {
            Write-Output "$($file.FullName) RDR0001 Number also used by $($seen[$Matches[1]])."
            $failed = $true
        } else {
            $seen[$Matches[1]] = $file.Name
        }
    }
}
if (!(Test-Path global.json -PathType Leaf)) {
    Write-Output 'global.json RDR0004 Missing repository-wide configuration.'
    $failed = $true
} elseif ((Get-Content global.json -Raw | ConvertFrom-Json).test.runner -cne 'Microsoft.Testing.Platform') {
    Write-Output 'global.json RDR0003 Expected Microsoft.Testing.Platform as test.runner.'
    $failed = $true
}
$nested = git ls-files --cached --others --exclude-standard -- '*/global.json'
if ($LASTEXITCODE) { exit $LASTEXITCODE }
foreach ($path in $nested) {
    if (Test-Path -LiteralPath $path) {
        Write-Output "$path RDR0004 Keep global.json at the repository root."
        $failed = $true
    }
}
if ($failed) { exit 1 }
