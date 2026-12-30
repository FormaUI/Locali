<#
.SYNOPSIS
Runs the fast gate: checks the documents' links, builds the solution, runs its tests, and checks its formatting. With
-Full, runs the full gate, which also lints the sibling Forma, runs the examples, packs the tool and verifies the package as a
consumer receives it. Each step says how long it took.

.PARAMETER Part
The parts it runs, the fast gate's unless named: Documents, that every link and anchor the repository's documents give
resolves, and Code, the build, the tests and the format check. Each other part runs where named. Lint, which runs with
-Full too, runs the tool over the sibling Forma's Forma.slnx, which lints clean, so anything it reports there is a false
positive. Examples, which runs with -Full too, builds each example under examples against Forma's packages packed from
the sibling checkout, holds its application to the answers its README shows, and holds Locali's report over it, and over
each of its missteps, to the report its locali folder expects. Package, which runs with -Full too, packs the tool into
artifacts/packages, checks the package against src/Forma.Locali/package-files.txt and its symbol package against the .pdb
files listed there, installs it from a local feed into a folder of its own under .sandbox/tmp, and runs it over a sample
project, clean and with a diagnostic. Release holds a release to the Forma release it records: forma-targets.json's last
line must name Locali's version and list each package at its version in the release manifest of the Forma release it
names, and forma-commit.txt must name the commit of Forma's tag for that release.

.PARAMETER Clean
Removes every build output first, and the temporary folders runs left in .sandbox/tmp, so the build starts from
nothing.

.PARAMETER Full
Runs the Lint, Examples and Package parts with the parts named, Package last.

.PARAMETER Linux
Runs the code part, and the Lint, Examples and Package parts where named or with -Full, in a Linux container of the
.NET SDK the sibling Forma's global.json pins, on a copy of both checkouts as their working trees hold them, with CI's
runner's processors. The copy builds from nothing each run. The run fails where it needs more memory, or writes more
disk, than the budgets the README states. The Documents and Release parts run on the machine.

.PARAMETER PackageProperties
The MSBuild arguments the Package part gives the tool's pack, such as those Dev-Workflows' Write-PackageVersionFile
returns, which pack it at the version CI's comparison pass decided. They name files on the machine, so -Linux refuses
them.

.EXAMPLE
./build.ps1 -Part Documents

.EXAMPLE
./build.ps1 -Part Release

.EXAMPLE
./build.ps1 -Part Lint

.EXAMPLE
./build.ps1 -Part Examples

.EXAMPLE
./build.ps1 -Part Package

.EXAMPLE
./build.ps1 -Clean

.EXAMPLE
./build.ps1 -Full

.EXAMPLE
./build.ps1 -Part Code -Full

.EXAMPLE
./build.ps1 -Linux -Full

.EXAMPLE
./build.ps1 -Part Code, Lint -Linux
#>
[CmdletBinding()]
param(
    [ValidateSet('Documents', 'Code', 'Lint', 'Release', 'Examples', 'Package')] [string[]] $Part = @('Documents', 'Code'),
    [switch] $Clean,
    [switch] $Full,
    [switch] $Linux,
    [string[]] $PackageProperties = @()
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

# The .NET CLI reports its use to Microsoft unless told not to, and a gate connects to nothing but nuget.org. Every
# process the run starts takes the setting, and a session that runs the script in its own process keeps it afterwards.
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'

if ($Full) {
    $Part = @($Part) + @(@('Lint', 'Examples', 'Package') | Where-Object { $Part -notcontains $_ })
}

if ($PackageProperties.Count -gt 0) {
    if ($Part -notcontains 'Package') {
        throw '-PackageProperties are for the tool''s pack, so -Part names Package, or -Full runs it.'
    }
    if ($Linux) {
        throw '-PackageProperties name files on the machine, which the Linux container can''t read.'
    }
}

$root = $PSScriptRoot
$solution = Join-Path $root 'Forma.Locali.slnx'
$tests = @('tests/Forma.Locali.Engine.Tests', 'tests/Forma.Locali.Tests') | ForEach-Object { Join-Path $root $_ }
$artifacts = Join-Path $root 'artifacts'
$temporaryFolder = Join-Path $root '.sandbox/tmp'

# Each step says how long it took once the next one starts, or once the gate ends.
$stepClock = [System.Diagnostics.Stopwatch]::new()
$script:stepTitle = $null

function Complete-GateStep {
    if ($script:stepTitle) {
        Write-Host ('{0} took {1:N1} s' -f $script:stepTitle, $stepClock.Elapsed.TotalSeconds)
        $script:stepTitle = $null
    }
}

function Start-GateStep([string] $Title) {
    Complete-GateStep
    Write-Host $Title
    $script:stepTitle = $Title
    $stepClock.Restart()
}

if ($Part -contains 'Documents') {
    # The documents' check of the Dev-Workflows release Locali follows, from the machine's checkout of its tag, which CI
    # runs as its documents action: the links and the documentation standard. The package ships the README, which links
    # into the repository at the release being made, the version the tool's project declares.
    Start-GateStep 'Checking the documents'
    $documentCheck = Join-Path $HOME '.dev-workflows/v1.0.0-rc.11/actions/documents/Test-Document.ps1'
    if (-not (Test-Path -LiteralPath $documentCheck)) {
        throw "The documents' check of Dev-Workflows v1.0.0-rc.11 isn't on the machine; clone it: git clone --quiet --depth 1 --branch v1.0.0-rc.11 https://github.com/AlonSoft-net/Dev-Workflows ~/.dev-workflows/v1.0.0-rc.11"
    }

    $release = "v$(([xml] (Get-Content -Raw -LiteralPath (Join-Path $root 'src/Forma.Locali/Forma.Locali.csproj'))).SelectSingleNode('//PropertyGroup/Version').InnerText)"

    # The check sets an exit code only where it fails.
    $global:LASTEXITCODE = 0
    & $documentCheck -Root $root -Repository 'FormaUI/Locali' -Release $release -PinnedPath 'README.md' -Exclude '.git', '.sandbox', 'artifacts', 'bin', 'obj'
    if ($LASTEXITCODE -ne 0) {
        throw 'The documents fail the documents'' check.'
    }
}

if ($Part -contains 'Release') {
    # A release is built against the Forma release it records: forma-targets.json's last line pairs Locali's version with
    # Forma's and the versions of the packages Locali bundles, and forma-commit.txt names the commit Forma's tag of that
    # version names.
    Start-GateStep 'Holding the release to the Forma release it records'
    $localiVersion = "$(dotnet msbuild (Join-Path $root 'src/Forma.Locali/Forma.Locali.csproj') -getProperty:Version)".Trim()
    if ($LASTEXITCODE -ne 0) {
        throw 'Locali''s version couldn''t be read from its project.'
    }

    $recorded = @((Get-Content -Raw -LiteralPath (Join-Path $root 'forma-targets.json') | ConvertFrom-Json).releases) | Select-Object -Last 1
    if (-not $recorded -or $recorded.locali -cne $localiVersion) {
        throw "forma-targets.json's last line names no Forma release for Locali $localiVersion; add { ""locali"": ""$localiVersion"", ""forma"": ""<Forma's version>"", ""packages"": { ""<package id>"": ""<its version in Forma's release manifest>"" } }."
    }

    # An annotated tag lists its own object, then the commit it tags, peeled.
    $tag = "v$($recorded.forma)"
    $refs = @(git ls-remote --tags https://github.com/FormaUI/Forma.git "refs/tags/$tag" "refs/tags/$tag^{}")
    if ($LASTEXITCODE -ne 0) {
        throw 'Forma''s tags couldn''t be read from GitHub.'
    }
    $tagged = @($refs | Where-Object { $_ -like '*^{}' }) + @($refs) | Select-Object -First 1
    if (-not $tagged) {
        throw "Forma has no tag $tag, so forma-targets.json names no Forma release for Locali $localiVersion."
    }

    $taggedCommit = ($tagged -split '\s+')[0]
    $pinnedCommit = (Get-Content -LiteralPath (Join-Path $root 'forma-commit.txt') -TotalCount 1).Trim()
    if ($pinnedCommit -ne $taggedCommit) {
        throw "Forma's $tag tags $taggedCommit, and forma-commit.txt names $pinnedCommit; move it to $taggedCommit."
    }

    # The line lists each package Locali bundles at the version Forma's release published or carried it forward at, as the
    # release's manifest lists it, which the digests attached beside it check.
    $releaseFiles = "https://github.com/FormaUI/Forma/releases/download/$tag"
    $client = [System.Net.Http.HttpClient]::new()
    try {
        $manifestBytes = $client.GetByteArrayAsync("$releaseFiles/release-manifest.json").GetAwaiter().GetResult()
        $digests = [System.Text.Encoding]::UTF8.GetString($client.GetByteArrayAsync("$releaseFiles/SHA256SUMS").GetAwaiter().GetResult())
    }
    catch {
        throw "The release manifest of Forma's $tag couldn't be read from GitHub: $($_.Exception.InnerException.Message ?? $_.Exception.Message)"
    }
    finally {
        $client.Dispose()
    }

    $digest = [Convert]::ToHexString([System.Security.Cryptography.SHA256]::HashData($manifestBytes)).ToLowerInvariant()
    $listed = @($digests -split '\r?\n' | Where-Object { $_ -cmatch '^[0-9a-f]{64}  release-manifest\.json$' })
    if ($listed.Count -ne 1 -or $listed[0].Substring(0, 64) -cne $digest) {
        throw "The release manifest attached to Forma's $tag doesn't match its digest."
    }

    # An engine test holds the line to the packages Locali bundles, so here each is held to the manifest.
    $published = ([System.Text.Encoding]::UTF8.GetString($manifestBytes) | ConvertFrom-Json).packages
    $differences = @(foreach ($package in $recorded.packages.PSObject.Properties) {
        $listing = $published.PSObject.Properties[$package.Name]
        $version = if ($listing) { $listing.Value } else { $null }
        if ($version -cne $package.Value) {
            "$($package.Name) is $($package.Value) there and $(if ($version) { $version } else { 'absent' }) in the manifest"
        }
    })
    if ($differences.Count -gt 0) {
        throw "forma-targets.json's last line disagrees with Forma's $tag release manifest: $($differences -join '; ')."
    }
}

if ($Linux) {
    # The budgets the README states: CI's runner's processors, and the memory and the disk a run may take, where the code
    # part alone is the fast gate's and a part of the full gate beyond it restores Forma's packages or packs them.
    $processors = 4
    $memoryBudget = 4GB
    $diskBudget = if ($Part | Where-Object { $_ -in 'Lint', 'Examples', 'Package' }) { 3GB } else { 1GB }

    if ($Part -notcontains 'Code') {
        throw '-Linux runs the code part in a container, so -Part names Code.'
    }

    Start-GateStep 'Running the code in a Linux container'
    docker version --format '{{.Server.Version}}' *> $null
    if ($LASTEXITCODE -ne 0) {
        throw 'The Linux tier runs in Docker, whose engine isn''t running; start Docker Desktop.'
    }

    $forma = Join-Path (Split-Path $root -Parent) 'formaui-net'
    $sdk = (Get-Content -Raw -LiteralPath (Join-Path $forma 'global.json') | ConvertFrom-Json).sdk.version
    $containerParts = (@('Code') + @($Part | Where-Object { $_ -in 'Lint', 'Examples', 'Package' })) -join ','

    # Git on the machine lists each checkout's tracked files, and its untracked ones it doesn't ignore, since a linked
    # worktree's .git names its repository by a path of the machine, which the container can't follow.
    function Write-CheckoutList([string] $Checkout, [string] $List) {
        $start = [System.Diagnostics.ProcessStartInfo]::new('git')
        foreach ($argument in '-C', $Checkout, 'ls-files', '-z', '--cached', '--others', '--exclude-standard') {
            $start.ArgumentList.Add($argument)
        }
        $start.RedirectStandardOutput = $true
        $start.UseShellExecute = $false
        $lister = [System.Diagnostics.Process]::Start($start)
        $file = [System.IO.File]::Create($List)
        try {
            $lister.StandardOutput.BaseStream.CopyTo($file)
        }
        finally {
            $file.Dispose()
        }
        $lister.WaitForExit()
        if ($lister.ExitCode -ne 0) {
            throw "git couldn't list the files of $Checkout, with exit code $($lister.ExitCode)."
        }
        if ((Get-Item -LiteralPath $List).Length -eq 0) {
            throw "git listed no file in $Checkout."
        }
    }

    # The container copies the files each list names, and exits with 5 where it can't, before anything runs. It builds the
    # copy in a package cache of its own, as CI does, running the gate through -Command, which reads the parts as a list
    # where -File passes them as one string, and fails where the copy holds no build.ps1. Whether the parts passed or not,
    # it then says what the run took, and a measurement that fails leaves the outcome as it was. It exits with 4 where the
    # kernel stopped one of its processes for want of memory, since the step that process ran fails without saying why,
    # and with 3 where the run wrote more than the disk budget.
    $run = "linux-tier-$([guid]::NewGuid().ToString('N'))"
    $script = Join-Path $temporaryFolder "$run.sh"
    $lists = @('locali', 'forma') | ForEach-Object { Join-Path $temporaryFolder "$run.$_" }
    New-Item -ItemType Directory -Force -Path $temporaryFolder | Out-Null
    try {
        Write-CheckoutList $root $lists[0]
        Write-CheckoutList $forma $lists[1]
        $gate = "`$ErrorActionPreference = `"Stop`"; ./build.ps1 -Part $containerParts; exit `$LASTEXITCODE"
        $scriptLines = @(
            'set -uo pipefail'
            'copy() { mkdir -p "$3" && (cd "$1" && tar --null --ignore-failed-read -T "$2" -cf -) | tar -xf - -C "$3"; }'
            "copy /mnt/locali /mnt/locali/.sandbox/tmp/$run.locali /work/Forma.Locali || exit 5"
            "copy /mnt/formaui-net /mnt/locali/.sandbox/tmp/$run.forma /work/formaui-net || exit 5"
            'cd /work/Forma.Locali || exit 5'
            'status=0'
            "pwsh -NoProfile -Command '$gate' || status=`$?"
            'disk=$(du -sbc /work /root/.nuget/packages /tmp 2>/dev/null | tail -n 1 | cut -f 1)'
            'memory=$(cat /sys/fs/cgroup/memory.peak)'
            'stopped=$(awk ''$1 == "oom_kill" { print $2 }'' /sys/fs/cgroup/memory.events)'
            'echo "The run took $((disk / 1048576)) MB of disk and at most $((memory / 1048576)) MB of memory, its page cache included."'
            'if [ "$stopped" -gt 0 ]; then exit 4; fi'
            "if [ `"`$disk`" -gt $diskBudget ]; then exit 3; fi"
            'exit $status'
        )
        Set-Content -LiteralPath $script -NoNewline -Value (($scriptLines -join "`n") + "`n")

        docker run --rm --name "locali-linux-$([guid]::NewGuid().ToString('N'))" --cpus $processors --memory $memoryBudget --memory-swap $memoryBudget `
            --volume "${root}:/mnt/locali:ro" --volume "${forma}:/mnt/formaui-net:ro" `
            "mcr.microsoft.com/dotnet/sdk:$sdk" bash "/mnt/locali/.sandbox/tmp/$run.sh"
        $status = $LASTEXITCODE
    }
    finally {
        @($script) + $lists | Where-Object { Test-Path -LiteralPath $_ } | ForEach-Object { Remove-Item -LiteralPath $_ -Force }
    }

    if ($status -eq 5) {
        throw "The Linux container couldn't copy the checkouts it builds, as the message above says."
    }
    if ($status -eq 4 -or $status -eq 137) {
        throw "The run needed more than the $($memoryBudget / 1MB) MB of memory its budget allows, and the kernel stopped a process of it."
    }
    if ($status -eq 3) {
        throw "The run wrote more than the $($diskBudget / 1MB) MB of disk its budget allows."
    }
    if ($status -ne 0) {
        throw "The parts $containerParts failed in the Linux container, with $status."
    }

    Complete-GateStep
    return
}

if ($Part -contains 'Code') {
    if ($Clean) {
        # Every bin and obj under the projects goes, with what dotnet clean alone leaves behind: the packed artifacts and
        # the folders runs left in .sandbox/tmp.
        Start-GateStep 'Cleaning'
        Get-ChildItem (Join-Path $root 'src'), (Join-Path $root 'tests') -Directory -Recurse -Include 'bin', 'obj' | Remove-Item -Recurse -Force
        foreach ($folder in $artifacts, $temporaryFolder) {
            if (Test-Path $folder) {
                Remove-Item $folder -Recurse -Force
            }
        }
    }

    Start-GateStep 'Building'
    dotnet build $solution -nologo
    if ($LASTEXITCODE -ne 0) {
        throw 'dotnet build failed.'
    }

    foreach ($project in $tests) {
        Start-GateStep "Testing $(Split-Path $project -Leaf)"
        dotnet test $project --no-build -nologo
        if ($LASTEXITCODE -ne 0) {
            throw "dotnet test failed for $(Split-Path $project -Leaf)."
        }
    }

    Start-GateStep 'Checking formatting'
    dotnet format $solution --verify-no-changes
    if ($LASTEXITCODE -ne 0) {
        throw 'dotnet format found changes to make; run: dotnet format Forma.Locali.slnx'
    }
}

if ($Part -contains 'Lint') {
    # The sibling Forma lints clean, so anything the tool reports there is a false positive. The run builds the tool where
    # the Code part didn't.
    Start-GateStep 'Linting Forma'
    $formaSolution = Join-Path (Split-Path $root -Parent) 'formaui-net/Forma.slnx'
    dotnet restore $formaSolution -nologo -v:q
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet restore failed for $formaSolution."
    }

    dotnet run --project (Join-Path $root 'src/Forma.Locali') -- --path $formaSolution --exclude '*/Fixtures/*'
    if ($LASTEXITCODE -ne 0) {
        throw "Locali's run over $formaSolution, which lints clean, failed with exit code $LASTEXITCODE."
    }
}

if ($Part -contains 'Examples') {
    $forma = Join-Path (Split-Path $root -Parent) 'formaui-net'
    $locali = Join-Path $root 'src/Forma.Locali'
    $examplesArtifacts = Join-Path $artifacts 'examples'
    $formaFeed = Join-Path $examplesArtifacts 'feed'
    $examples = @(Get-ChildItem -LiteralPath (Join-Path $root 'examples') -Directory | Sort-Object Name)

    # Each report that isn't the one expected, so one run says every example and misstep whose report differs.
    $reportFailures = [System.Collections.Generic.List[string]]::new()

    # The values in the ordinal order of the keys the script block gives, and of their places where two keys are equal, so a
    # list sorts alike under every culture and on every platform.
    function Get-OrdinalOrder([object[]] $Values, [scriptblock] $Key = { $_ }) {
        if ($null -eq $Values -or $Values.Count -eq 0) {
            return
        }

        $pairs = [System.Collections.Generic.List[object]]::new()
        foreach ($value in $Values) {
            $pairs.Add([pscustomobject] @{ Key = [string] ($value | ForEach-Object $Key); Index = $pairs.Count; Value = $value })
        }

        $pairs.Sort([Comparison[object]] {
                param($left, $right)
                $order = [string]::CompareOrdinal($left.Key, $right.Key)
                if ($order -ne 0) { $order } else { $left.Index.CompareTo($right.Index) }
            })
        $pairs | ForEach-Object Value
    }

    # Where a diagnostic or an unchecked lookup is, as one key, which an expected report and Locali's are put in order by.
    $position = { '{0}|{1:D6}|{2:D6}|{3}' -f $_.path, $_.line, $_.column, $_.code }

    # A diagnostic's place and the names it carries, so two at one place sort alike in an expected report and Locali's.
    $diagnosticOrder = { '{0}|{1}' -f ($_ | ForEach-Object $position), (@($_.PSObject.Properties['names'] | ForEach-Object { $_.Value }) -join '|') }
    $lookupPosition = { '{0}|{1:D6}|{2:D6}' -f $_.path, $_.line, $_.column }

    # Windows reads no path past 259 characters without long paths enabled, while a restore writes deeper, so a build in
    # a deep checkout fails with MSB3106 on an assembly it can't read. Where a copy's pack or build fails, the longest path
    # to an assembly, a .props or a .targets file of the copy past that length fails the run in its place, naming it.
    $fileSystem = if ($IsWindows) { Get-ItemProperty -LiteralPath 'HKLM:\SYSTEM\CurrentControlSet\Control\FileSystem' }
    $pathLimit = if ($IsWindows -and -not ($fileSystem.PSObject.Properties['LongPathsEnabled'] -and $fileSystem.LongPathsEnabled -eq 1)) { 259 }

    function Assert-ExamplePathLength([string] $Folder, [string] $Label) {
        if (-not $pathLimit) {
            return
        }

        $longest = ''
        foreach ($file in Get-ChildItem -LiteralPath $Folder -Recurse -File -Force -Include '*.dll', '*.props', '*.targets') {
            if ($file.FullName.Length -gt $longest.Length) {
                $longest = $file.FullName
            }
        }

        if ($longest.Length -gt $pathLimit) {
            throw "The $Label's copy holds a path of $($longest.Length) characters, past the $pathLimit Windows reads without long paths enabled, so its build can't read it: $longest. Run the gate from a checkout whose path is at least $($longest.Length - $pathLimit) characters shorter."
        }
    }

    # A folder's tree, without the folders named, and with a package folder copied whole.
    function Copy-ExampleTree([string] $From, [string] $To, [string[]] $Excluded) {
        New-Item -ItemType Directory -Force -Path $To | Out-Null
        foreach ($item in Get-ChildItem -LiteralPath $From -Force) {
            if (-not $item.PSIsContainer) {
                Copy-Item -LiteralPath $item.FullName -Destination $To
            }
            elseif ($item.Name -in $Excluded) {
                continue
            }
            elseif ($item.Name -in 'packages', '.nuget') {
                Copy-Item -LiteralPath $item.FullName -Destination $To -Recurse
            }
            else {
                Copy-ExampleTree $item.FullName (Join-Path $To $item.Name) $Excluded
            }
        }
    }

    # What Locali's report says that an example's expected report holds it to, with paths relative to the example's
    # folder. Each diagnostic keeps its message, which the values its expected one names are looked for in.
    function Get-ExampleReport([string] $Path, [string] $Copy) {
        $report = Get-Content -Raw -LiteralPath $Path | ConvertFrom-Json
        $relative = { param([string] $File) [IO.Path]::GetRelativePath($Copy, $File).Replace('\', '/') }
        $readings = @($report.formats | ForEach-Object { $_.readings })
        [pscustomobject] [ordered] @{
            diagnostics = @($report.diagnostics | ForEach-Object {
                    [pscustomobject] [ordered] @{
                        code = $_.code; severity = $_.severity; path = & $relative $_.path; line = $_.line; column = $_.column
                        names = @(); message = $_.message
                    }
                })
            coverage = [pscustomobject] [ordered] @{
                lookups = $report.coverage.lookups
                fullyChecked = $report.coverage.fullyChecked
                partiallyChecked = $report.coverage.partiallyChecked
                unchecked = $report.coverage.unchecked
                uncheckedLookups = @($report.coverage.uncheckedLookups | ForEach-Object {
                        [pscustomobject] [ordered] @{ path = & $relative $_.path; line = $_.line; column = $_.column; reasons = @($_.reasons) }
                    })
            }
            readFiles = @($readings | ForEach-Object { $_.readFiles } | ForEach-Object { & $relative $_ })
            unreadFiles = @($readings | ForEach-Object { $_.unreadFiles } | ForEach-Object { & $relative $_.path })
            unreadCode = @($report.projectsWithUnreadCode | ForEach-Object { & $relative $_ })
        }
    }

    # A report's JSON in one order, which an expected report and Locali's compare in.
    function ConvertTo-ExampleReportJson($Report) {
        [ordered] @{
            diagnostics = @(Get-OrdinalOrder $Report.diagnostics $diagnosticOrder | ForEach-Object {
                    [ordered] @{
                        code = $_.code; severity = $_.severity; path = $_.path; line = $_.line; column = $_.column
                        names = @($_.PSObject.Properties['names'] | ForEach-Object { $_.Value })
                    }
                })
            coverage = [ordered] @{
                lookups = $Report.coverage.lookups
                fullyChecked = $Report.coverage.fullyChecked
                partiallyChecked = $Report.coverage.partiallyChecked
                unchecked = $Report.coverage.unchecked
                uncheckedLookups = @(Get-OrdinalOrder $Report.coverage.uncheckedLookups $lookupPosition | ForEach-Object {
                        [ordered] @{ path = $_.path; line = $_.line; column = $_.column; reasons = @($_.reasons) }
                    })
            }
            readFiles = @(Get-OrdinalOrder @($Report.readFiles | Select-Object -Unique))
            unreadFiles = @(Get-OrdinalOrder @($Report.unreadFiles | Select-Object -Unique))
            unreadCode = @(Get-OrdinalOrder $Report.unreadCode)
        } | ConvertTo-Json -Depth 8
    }

    # Runs the built Locali over an example's copy, and holds its report to the expected one: each field exactly, and each
    # diagnostic's message to the values the expected one names.
    function Test-ExampleReport([string] $Label, [string] $Copy, [string] $Expected) {
        if (-not (Test-Path -LiteralPath $Expected)) {
            $reportFailures.Add("The $Label example has no expected report at $Expected.")
            return
        }

        $reportPath = Join-Path $examplesArtifacts "$Label.report.json"
        $exampleSolution = @(Get-ChildItem -LiteralPath $Copy -Filter '*.slnx')[0].FullName
        $output = dotnet run --project $locali --no-build -- --path $exampleSolution --severity warning --report $reportPath 2>&1 | Out-String
        if ($LASTEXITCODE -notin 0, 1 -or -not (Test-Path -LiteralPath $reportPath)) {
            throw "Locali exited $LASTEXITCODE over the $Label example without a report: $output"
        }

        # A diagnostic takes the names of the first expected one left at the same place whose names its message names each.
        $actual = Get-ExampleReport $reportPath $Copy
        $wanted = Get-Content -Raw -LiteralPath $Expected | ConvertFrom-Json
        $reported = @(Get-OrdinalOrder $actual.diagnostics $position)
        $unpaired = [System.Collections.Generic.List[object]]::new([object[]] @(Get-OrdinalOrder $wanted.diagnostics $diagnosticOrder))
        foreach ($diagnostic in $reported) {
            $place = $diagnostic | ForEach-Object $position
            foreach ($candidate in $unpaired) {
                $names = @($candidate.PSObject.Properties['names'] | ForEach-Object { $_.Value })
                if (($candidate | ForEach-Object $position) -ceq $place -and @($names | Where-Object { -not $diagnostic.message.Contains("'$_'") }).Count -eq 0) {
                    $diagnostic.names = $names
                    [void] $unpaired.Remove($candidate)
                    break
                }
            }
        }

        # The lines that differ go in the message, since a run in a container or in CI keeps no file it writes.
        $actualJson = ConvertTo-ExampleReportJson $actual
        $wantedJson = ConvertTo-ExampleReportJson $wanted
        if ($actualJson -cne $wantedJson) {
            $actualPath = Join-Path $examplesArtifacts "$Label.actual.json"
            Set-Content -LiteralPath $actualPath -Value $actualJson
            $messages = @($reported | ForEach-Object { "  $($_.code) $($_.path)($($_.line),$($_.column)): $($_.message)" })
            $differences = @(Compare-Object ($wantedJson -split "`r?`n") ($actualJson -split "`r?`n") -CaseSensitive |
                    ForEach-Object { "  $(if ($_.SideIndicator -eq '=>') { '+' } else { '-' }) $($_.InputObject.Trim())" })
            $reportFailures.Add("Locali's report over the $Label example isn't the one $Expected expects; it's $actualPath, whose diagnostics say:`n$($messages -join "`n")`nIts lines that differ, + where Locali's report has them and - where the expected one does:`n$($differences -join "`n")")
        }
    }

    # The assembly a project of an example's copy builds to.
    function Get-ExampleAssembly([string] $Name, [string] $Project) {
        $assembly = "$(dotnet msbuild $Project -getProperty:TargetPath)".Trim()
        if ($LASTEXITCODE -ne 0) {
            throw "dotnet msbuild couldn't read where the $Name example's $(Split-Path $Project -Leaf) builds to: $assembly"
        }

        $assembly
    }

    # Runs an example's applications, and holds each answer its README shows to the one the application gives: a web
    # application's to each request shown as `GET /path`, and a console application's to each command shown as
    # `dotnet run --project <project> -- <arguments>`.
    function Test-ExampleAnswer([string] $Name, [string] $Example, [string] $Copy) {
        $readme = (Get-Content -Raw -LiteralPath (Join-Path $Example 'README.md')).Replace("`r`n", "`n")
        $requests = @([regex]::Matches($readme, '`GET (?<path>/[^`\s]*)`[^\n]*\n\n```text\n(?<answer>.*?)\n```', 'Singleline'))
        $runs = @([regex]::Matches($readme, '`dotnet run --project (?<project>[^`\s]+)(?: -- (?<arguments>[^`]*))?`[^\n]*\n\n```text\n(?<answer>.*?)\n```', 'Singleline'))
        if ($requests.Count + $runs.Count -eq 0) {
            throw "The $Name example's README shows no answer, where the gate runs its applications against the answers its README shows."
        }

        foreach ($run in $runs) {
            $command = "dotnet run --project $($run.Groups['project'].Value) -- $($run.Groups['arguments'].Value)".TrimEnd(' ', '-')
            $assembly = Get-ExampleAssembly $Name (Join-Path $Copy $run.Groups['project'].Value)
            $start = [System.Diagnostics.ProcessStartInfo]::new('dotnet')
            $start.ArgumentList.Add($assembly)
            foreach ($argument in @($run.Groups['arguments'].Value -split ' ' | Where-Object { $_ })) {
                $start.ArgumentList.Add($argument)
            }

            $start.WorkingDirectory = Split-Path $assembly
            $start.RedirectStandardOutput = $true
            $start.RedirectStandardError = $true
            $start.StandardOutputEncoding = [System.Text.Encoding]::UTF8
            $start.StandardErrorEncoding = [System.Text.Encoding]::UTF8
            $application = [System.Diagnostics.Process]::Start($start)
            try {
                $output = $application.StandardOutput.ReadToEndAsync()
                $errors = $application.StandardError.ReadToEndAsync()
                if (-not $application.WaitForExit(60000)) {
                    throw "The $Name example's application didn't exit within a minute of $command."
                }

                if ($application.ExitCode -ne 0) {
                    throw "The $Name example's application exited with $($application.ExitCode) on ${command}:`n$($errors.Result)"
                }

                $given = $output.Result.Replace("`r`n", "`n").TrimEnd()
                $shown = $run.Groups['answer'].Value.TrimEnd()
                if ($given -cne $shown) {
                    throw "The $Name example's application answered $command with:`n$given`nwhere its README shows:`n$shown"
                }
            }
            finally {
                if (-not $application.HasExited) {
                    $application.Kill($true)
                    $application.WaitForExit()
                }

                $application.Dispose()
            }
        }

        if ($requests.Count -eq 0) {
            return
        }

        $applications = @(Get-ChildItem -LiteralPath (Join-Path $Copy 'src') -Recurse -Filter '*.csproj' |
                Where-Object { (Get-Content -Raw -LiteralPath $_.FullName) -match 'Sdk="Microsoft\.NET\.Sdk\.Web"' })
        if ($applications.Count -ne 1) {
            throw "The $Name example has $($applications.Count) web application(s), where the gate runs one against the requests its README shows."
        }

        $assembly = Get-ExampleAssembly $Name $applications[0].FullName

        # The application listens on a port the system picks, and writes which once it's listening.
        $log = Join-Path $examplesArtifacts "$Name.application.log"
        $application = Start-Process dotnet -ArgumentList "`"$assembly`"", '--urls', 'http://127.0.0.1:0' -WorkingDirectory (Split-Path $assembly) `
            -RedirectStandardOutput $log -RedirectStandardError "$log.errors" -NoNewWindow -PassThru
        # The process's handle, taken while it runs, keeps its exit code once it has exited.
        $null = $application.Handle
        try {
            $clock = [System.Diagnostics.Stopwatch]::StartNew()
            $address = $null
            while (-not $address) {
                if ($application.HasExited) {
                    throw "The $Name example's application exited with $($application.ExitCode) before it listened; $log and $log.errors hold what it wrote."
                }

                if ($clock.Elapsed.TotalSeconds -gt 60) {
                    throw "The $Name example's application didn't listen within a minute; $log and $log.errors hold what it wrote."
                }

                $written = if (Test-Path -LiteralPath $log) { Get-Content -Raw -LiteralPath $log }
                if ($written -match 'Now listening on: (?<address>http://\S+)') {
                    $address = $Matches['address']
                }
                else {
                    Start-Sleep -Milliseconds 250
                }
            }

            foreach ($answer in $requests) {
                $request = $answer.Groups['path'].Value
                $given = (Invoke-WebRequest "$address$request" -TimeoutSec 30).Content.Replace("`r`n", "`n").TrimEnd()
                $shown = $answer.Groups['answer'].Value.TrimEnd()
                if ($given -cne $shown) {
                    throw "The $Name example's application answered GET $request with:`n$given`nwhere its README shows:`n$shown"
                }
            }
        }
        finally {
            if (-not $application.HasExited) {
                $application.Kill($true)
                $application.WaitForExit()
            }
        }
    }

    if ($Part -notcontains 'Code') {
        Start-GateStep 'Building Locali'
        dotnet build $locali -nologo -v:q
        if ($LASTEXITCODE -ne 0) {
            throw 'dotnet build failed for Locali.'
        }
    }

    # Forma's packages the examples take, each packed from the sibling checkout with each package it depends on, which a
    # project referencing another packs as one. The packing builds under artifacts, so the checkout keeps no output of it.
    Start-GateStep 'Packing Forma''s packages from the sibling checkout'
    foreach ($folder in @(Get-ChildItem -LiteralPath $examplesArtifacts -ErrorAction Ignore | Where-Object Name -ne 'forma')) {
        Remove-Item -LiteralPath $folder.FullName -Recurse -Force
    }

    $formaProjects = @{}
    # A solution writes its paths with backslashes, which Linux reads as part of a name.
    foreach ($written in ([xml] (Get-Content -Raw -LiteralPath (Join-Path $forma 'Forma.slnx'))).SelectNodes('//Project/@Path') | ForEach-Object Value) {
        $path = $written.Replace('\', '/')
        $formaProjects[[IO.Path]::GetFileNameWithoutExtension($path)] = [IO.Path]::GetFullPath((Join-Path $forma $path))
    }

    $pending = [System.Collections.Generic.Queue[string]]::new()
    foreach ($example in $examples) {
        foreach ($id in ([xml] (Get-Content -Raw -LiteralPath (Join-Path $example.FullName 'Directory.Packages.props'))).SelectNodes('//PackageVersion/@Include') | ForEach-Object Value) {
            if ($id -like 'formaui-net.*') {
                $project = $formaProjects['Forma.' + $id.Substring('formaui-net.'.Length)]
                if (-not $project) {
                    throw "No project of Forma.slnx packs $id, which the $($example.Name) example takes."
                }

                $pending.Enqueue($project)
            }
        }
    }

    $packed = [System.Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
    while ($pending.Count -gt 0) {
        $project = $pending.Dequeue()
        if ($packed.Add($project)) {
            # The feed only gives the examples packages to build against and publishes nothing, so no pack of it validates.
            dotnet pack $project -c Release -nologo -v:q --artifacts-path (Join-Path $examplesArtifacts 'forma') -o $formaFeed -p:EnablePackageValidation=false
            if ($LASTEXITCODE -ne 0) {
                throw "dotnet pack failed for $project."
            }

            foreach ($reference in ([xml] (Get-Content -Raw -LiteralPath $project)).SelectNodes('//ProjectReference/@Include') | ForEach-Object Value) {
                $pending.Enqueue([IO.Path]::GetFullPath((Join-Path (Split-Path $project) $reference.Replace('\', '/'))))
            }
        }
    }

    # The examples take Forma's packages at one version, so each package the feed holds carries it.
    $formaVersion = "$(dotnet msbuild @($packed)[0] -getProperty:Version)".Trim()
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet msbuild couldn't read the version of $(@($packed)[0]): $formaVersion"
    }

    $otherVersions = @(Get-ChildItem -LiteralPath $formaFeed -Filter '*.nupkg' | Where-Object { -not $_.Name.EndsWith(".$formaVersion.nupkg", [StringComparison]::Ordinal) })
    if ($otherVersions.Count -gt 0) {
        throw "The examples take Forma's packages at $formaVersion, and $($otherVersions.Name -join ', ') carry another version."
    }

    foreach ($example in $examples) {
        # The example as a reader gets it, taking Forma's packages from the feed at the checkout's version, with its format
        # packed into its own package folder as its README says.
        Start-GateStep "Building the $($example.Name) example"
        $copy = Join-Path $examplesArtifacts $example.Name
        Copy-ExampleTree $example.FullName $copy 'bin', 'obj', 'packages', '.nuget', 'locali'

        $configPath = Join-Path $copy 'nuget.config'
        [xml] $config = Get-Content -Raw -LiteralPath $configPath
        $source = $config.CreateElement('add')
        $source.SetAttribute('key', 'forma')
        $source.SetAttribute('value', $formaFeed)
        [void] $config.configuration.packageSources.AppendChild($source)
        $mapping = $config.CreateElement('packageSource')
        $mapping.SetAttribute('key', 'forma')
        $pattern = $config.CreateElement('package')
        $pattern.SetAttribute('pattern', 'formaui-net.*')
        [void] $mapping.AppendChild($pattern)
        [void] $config.configuration.packageSourceMapping.AppendChild($mapping)
        $config.Save($configPath)

        $versionsPath = Join-Path $copy 'Directory.Packages.props'
        [xml] $versions = Get-Content -Raw -LiteralPath $versionsPath
        $versions.SelectSingleNode('//PropertyGroup/FormaVersion').InnerText = $formaVersion
        $versions.Save($versionsPath)

        $exampleSolution = @(Get-ChildItem -LiteralPath $copy -Filter '*.slnx')[0].FullName
        Push-Location $copy
        try {
            foreach ($format in @(Get-ChildItem -LiteralPath (Join-Path $copy 'src') -Recurse -Filter '*.*proj' |
                        Where-Object { (Get-Content -Raw -LiteralPath $_.FullName) -match '<LocaleFileFormat\s' })) {
                dotnet pack $format.FullName -c Release -nologo -v:q -o (Join-Path $copy 'packages')
                if ($LASTEXITCODE -ne 0) {
                    Assert-ExamplePathLength $copy "$($example.Name) example"
                    throw "dotnet pack failed for the $($example.Name) example's $($format.Name)."
                }
            }

            dotnet build $exampleSolution -nologo -v:q
            if ($LASTEXITCODE -ne 0) {
                Assert-ExamplePathLength $copy "$($example.Name) example"
                throw "dotnet build failed for the $($example.Name) example."
            }

            $listing = @(dotnet nuget locals global-packages --list | Select-String -Pattern '^global-packages:\s*(.+)$')
            $examplePackages = if ($LASTEXITCODE -eq 0 -and $listing.Count -eq 1) { $listing[0].Matches[0].Groups[1].Value.Trim() }
            if (-not $examplePackages -or -not (Test-Path -LiteralPath $examplePackages)) {
                throw "The $($example.Name) example's package folder couldn't be found: '$examplePackages'."
            }
        }
        finally {
            Pop-Location
        }

        Start-GateStep "Running the $($example.Name) example's application"
        Test-ExampleAnswer $example.Name $example.FullName $copy

        Start-GateStep "Linting the $($example.Name) example"
        Test-ExampleReport $example.Name $copy (Join-Path $example.FullName 'locali/expected.json')

        # Each misstep starts from the built copy without its build, with the files the misstep changes in place and the
        # ones its expected report lists under remove deleted. It restores into the example's package folder, which holds
        # every package it takes, so its packages sit no deeper than the example's: Windows reads no path past 259
        # characters without long paths enabled, and the build Locali runs leaves out a reference it can't read.
        foreach ($misstep in @(Get-ChildItem -LiteralPath (Join-Path $example.FullName 'locali/missteps') -Directory | Sort-Object Name)) {
            $label = "$($example.Name)-$($misstep.Name)"
            Start-GateStep "Linting the $($example.Name) example's misstep $($misstep.Name)"
            $misstepCopy = Join-Path $examplesArtifacts $label
            Copy-ExampleTree $copy $misstepCopy 'bin', 'obj', '.nuget'

            $expected = Join-Path $misstep.FullName 'expected.json'
            # Linux takes a folder whose name starts with a dot, such as .locales, for a hidden one.
            foreach ($file in Get-ChildItem -LiteralPath $misstep.FullName -Recurse -File -Force | Where-Object FullName -ne $expected) {
                $target = Join-Path $misstepCopy ([IO.Path]::GetRelativePath($misstep.FullName, $file.FullName))
                New-Item -ItemType Directory -Force -Path (Split-Path $target) | Out-Null
                Copy-Item -LiteralPath $file.FullName -Destination $target -Force
            }

            $removed = if (Test-Path -LiteralPath $expected) { (Get-Content -Raw -LiteralPath $expected | ConvertFrom-Json).PSObject.Properties['remove'] }
            if ($removed) {
                foreach ($file in @($removed.Value)) {
                    Remove-Item -LiteralPath (Join-Path $misstepCopy $file) -Recurse -Force
                }
            }

            Push-Location $misstepCopy
            try {
                dotnet restore (Join-Path $misstepCopy (Split-Path $exampleSolution -Leaf)) --packages $examplePackages -nologo -v:q
                if ($LASTEXITCODE -ne 0) {
                    throw "dotnet restore failed for the $label misstep."
                }
            }
            finally {
                Pop-Location
            }

            Test-ExampleReport $label $misstepCopy $expected
        }
    }

    if ($reportFailures.Count -gt 0) {
        throw "Locali's reports over $($reportFailures.Count) example(s) or misstep(s) aren't the ones expected:`n`n$($reportFailures -join "`n`n")"
    }
}

if ($Part -notcontains 'Package') {
    Complete-GateStep

    # Each part held its commands to their exit codes, and a run of Locali over a misstep it reports left its exit code of 1
    # as the last one, which would otherwise be the script's.
    exit 0
}

$tool = Join-Path $root 'src/Forma.Locali/Forma.Locali.csproj'
$inventory = Join-Path $root 'src/Forma.Locali/package-files.txt'
$packages = Join-Path $artifacts 'packages'

[xml] $toolProject = Get-Content $tool
$id = $toolProject.SelectSingleNode('//PropertyGroup/PackageId').InnerText
$version = $toolProject.SelectSingleNode('//PropertyGroup/Version').InnerText

Start-GateStep "Packing $id $version"
if (Test-Path $packages) {
    Remove-Item $packages -Recurse -Force
}
dotnet pack $tool -c Release -o $packages -nologo @PackageProperties
if ($LASTEXITCODE -ne 0) {
    throw 'dotnet pack failed.'
}

# The versions file packs the tool at the version the comparison pass decided, which is the declared one, since every
# release publishes the tool. Any other is the version of the release it carried the tool forward from.
$packed = @(Get-ChildItem -LiteralPath $packages -Filter "$id.*.nupkg" | ForEach-Object Name)
if ($PackageProperties.Count -gt 0 -and $packed -cnotcontains "$id.$version.nupkg") {
    throw "The pack wrote $($packed -join ', ') where Locali declares $version, so the comparison pass found the tool unchanged and carried it forward. Every release publishes the tool: end forma-targets.json with this release's line, which -Part Release checks."
}

# The files a package holds, leaving out its manifest and the parts of its container, which are NuGet's own.
function Get-PackageFile([string] $Path) {
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $archive = [System.IO.Compression.ZipFile]::OpenRead($Path)
    try {
        @($archive.Entries |
            Where-Object { $_.Name -and $_.FullName -notmatch '^(_rels/|package/|\[Content_Types\]\.xml$)' -and $_.FullName -notlike '*.nuspec' } |
            ForEach-Object FullName)
    }
    finally {
        $archive.Dispose()
    }
}

Start-GateStep 'Checking the package against its inventory'
$listed = @(Get-Content $inventory | Where-Object { $_ -and -not $_.StartsWith('#') })
$held = Get-PackageFile (Join-Path $packages "$id.$version.nupkg")
$missing = @($listed | Where-Object { $_ -cnotin $held })
$unlisted = @($held | Where-Object { $_ -cnotin $listed })
if ($missing.Count -gt 0 -or $unlisted.Count -gt 0) {
    throw "The package doesn't match $inventory. Missing from the package: $($missing -join ', '). Held but not listed: $($unlisted -join ', ')."
}

$symbols = Get-PackageFile (Join-Path $packages "$id.$version.snupkg")
$listedSymbols = @($listed | Where-Object { $_ -like '*.pdb' })
if (@($symbols | Where-Object { $_ -cnotin $listedSymbols }).Count -gt 0 -or @($listedSymbols | Where-Object { $_ -cnotin $symbols }).Count -gt 0) {
    throw "The symbol package holds $($symbols -join ', '), where $inventory lists $($listedSymbols -join ', ')."
}

# A folder under .sandbox/tmp with build files MSBuild and the compiler read before the checkout's, a feed of the packages
# just packed, and a package cache and a CLI home of its own, whose local-tool cache records where each installed tool
# lives, so the tool run is the one packed and nothing of the checkout's or the machine's reaches it.
Start-GateStep 'Installing the package into a consumer of its own and running it'
$consumer = Join-Path $temporaryFolder "locali-package-$([guid]::NewGuid().ToString('N'))"
$sample = Join-Path $consumer 'Sample'
$previousPackages = $env:NUGET_PACKAGES
$previousCliHome = $env:DOTNET_CLI_HOME
$previousAddToolsToPath = $env:DOTNET_ADD_GLOBAL_TOOLS_TO_PATH
$previousGenerateCertificate = $env:DOTNET_GENERATE_ASPNET_CERTIFICATE
New-Item -ItemType Directory -Path $sample | Out-Null
Set-Content -Path (Join-Path $consumer 'Directory.Build.props') -Value '<Project />'
Set-Content -Path (Join-Path $consumer 'Directory.Build.targets') -Value '<Project />'
Set-Content -Path (Join-Path $consumer '.editorconfig') -Value 'root = true'

try {
    $env:NUGET_PACKAGES = Join-Path $consumer 'packages'
    $env:DOTNET_CLI_HOME = $consumer
    # The SDK's first run in a new CLI home would add its tools folder to the user's PATH and make the HTTPS development
    # certificate, both outside the folder and kept once it's removed, so neither runs.
    $env:DOTNET_ADD_GLOBAL_TOOLS_TO_PATH = 'false'
    $env:DOTNET_GENERATE_ASPNET_CERTIFICATE = 'false'
    Set-Content -Path (Join-Path $consumer 'nuget.config') -Value @"
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <packageSources>
    <clear />
    <add key="release" value="$packages" />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
</configuration>
"@
    Set-Content -Path (Join-Path $sample 'Sample.csproj') -Value @'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
  </PropertyGroup>
</Project>
'@
    Set-Content -Path (Join-Path $sample 'Widget.cs') -Value 'namespace Sample; public sealed class Widget;'

    Push-Location $consumer
    try {
        dotnet new tool-manifest | Out-Null
        dotnet tool install $id --version $version | Out-Null
        if ($LASTEXITCODE -ne 0) {
            throw "Installing $id $version from $packages failed."
        }

        $output = dotnet tool run locali --path (Join-Path $sample 'Sample.csproj') 2>&1 | Out-String
        if ($LASTEXITCODE -ne 0) {
            throw "The installed tool exited $LASTEXITCODE over a clean sample, where it exits 0: $output"
        }

        # A culture-named file without its $localization entry is the one a localization file must carry.
        New-Item -ItemType Directory -Path (Join-Path $sample '.locales') | Out-Null
        Set-Content -Path (Join-Path $sample '.locales/he.json') -Value '{ "Today": "Today" }'

        $output = dotnet tool run locali --path (Join-Path $sample 'Sample.csproj') 2>&1 | Out-String
        if ($LASTEXITCODE -ne 1 -or $output -notmatch 'LOC0101') {
            throw "The installed tool exited $LASTEXITCODE over a sample with a file lacking `$localization, where it exits 1 reporting LOC0101: $output"
        }
    }
    finally {
        Pop-Location
    }
}
finally {
    $env:NUGET_PACKAGES = $previousPackages
    $env:DOTNET_CLI_HOME = $previousCliHome
    $env:DOTNET_ADD_GLOBAL_TOOLS_TO_PATH = $previousAddToolsToPath
    $env:DOTNET_GENERATE_ASPNET_CERTIFICATE = $previousGenerateCertificate
    Remove-Item $consumer -Recurse -Force -ErrorAction SilentlyContinue
}

Complete-GateStep
Write-Host "Verified $id $version"

# The sample's run with a diagnostic left its exit code of 1 as the last one, which would otherwise be the script's.
exit 0
