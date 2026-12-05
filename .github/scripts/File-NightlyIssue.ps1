#!/usr/bin/env pwsh
#Requires -Version 7

<#
.SYNOPSIS
Files each job a nightly run failed as an issue labeled nightly, or comments on the issue open for that job.

.PARAMETER Results
The run's jobs and their results, as the JSON of GitHub's needs context gives them.

.PARAMETER Commit
The dev commit the run checked; empty where the run failed before it read one.

.PARAMETER Run
The run's address.

.EXAMPLE
./File-NightlyIssue.ps1 -Results $env:RESULTS -Commit $env:COMMIT -Run $env:RUN
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)] [string] $Results,
    [AllowEmptyString()] [string] $Commit = '',
    [Parameter(Mandatory)] [string] $Run
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

# The gate job only gathers the others' results, so it's the failure itself only where no other job failed.
$jobs = $Results | ConvertFrom-Json -AsHashtable
$failed = @($jobs.Keys | Where-Object { $_ -cne 'gate' -and $jobs[$_].result -notin 'success', 'skipped' } | Sort-Object)
if ($failed.Count -eq 0) {
    $failed = @('gate')
}

gh label create nightly --description 'A failure of the nightly run on dev' --color B60205 --force | Out-Null
if ($LASTEXITCODE -ne 0) {
    throw 'Creating the nightly label failed.'
}

$open = @(gh issue list --label nightly --state open --limit 200 --json 'number,title' | ConvertFrom-Json)
if ($LASTEXITCODE -ne 0) {
    throw 'Listing the open nightly issues failed.'
}

foreach ($job in $failed) {
    $title = "The nightly run's $job job fails on dev"
    $body = "The nightly run $Run failed its $job job on dev$(if ($Commit) { " at $Commit" })."
    $issue = $open | Where-Object { $_.title -ceq $title } | Select-Object -First 1
    if ($issue) {
        gh issue comment $issue.number --body $body | Out-Null
        $filed = "commented on #$($issue.number)"
    }
    else {
        gh issue create --title $title --label nightly --body $body | Out-Null
        $filed = 'opened an issue'
    }

    if ($LASTEXITCODE -ne 0) {
        throw "Filing the $job job's failure failed."
    }

    Write-Host "The $job job failed; $filed."
}
