# Counts the public projects of other people that are built on UIFramework, for the README's badge.
#
#   tools\count-community.ps1            # writes .github\badges\community.json when the number changed
#   tools\count-community.ps1 -List      # writes nothing, names what it counts
#
# A repository counts when its README links to aaskjer/UIFramework-Streamer.bot or it carries the topic
# "uiframework-streamerbot". The owner's own repositories and forks do not. Needs gh, signed in or with GH_TOKEN.
# .github/workflows/community.yml runs it once a week.
param([switch] $List)

$ErrorActionPreference = 'Stop'
$repo = 'aaskjer/UIFramework-Streamer.bot'
$own = 'aaskjer', 'aaskereijAI'
$file = Join-Path (Split-Path -Parent $PSScriptRoot) '.github\badges\community.json'.Replace('\', [IO.Path]::DirectorySeparatorChar)

function Search([string] $query) {
    # One JSON object per page, one page per line; GitHub gives 1000 results at most.
    $pages = gh api --paginate -X GET search/repositories -f "q=$query" -f per_page=100 --jq '{incomplete: .incomplete_results, items: [.items[] | {name: .full_name, owner: .owner.login, fork: .fork}]} | tojson'
    if ($LASTEXITCODE) { throw "The search for '$query' failed." }
    foreach ($page in $pages) {
        $page = $page | ConvertFrom-Json
        if ($page.incomplete) { throw "GitHub's answer for '$query' is incomplete; the number stays as it is." }
        $page.items
    }
}

$linked = @(Search "$repo in:readme")
# The owner's projects link to UIFramework too. Without a single one of them the search itself is broken, and a 0
# would be wrong.
if (-not ($linked | Where-Object { $own -contains $_.owner })) { throw "The search does not even find the owner's own projects; the number stays as it is." }

$names = @()
foreach ($found in $linked | Where-Object { $own -notcontains $_.owner -and -not $_.fork }) {
    # The search matches words, not the link: the README decides.
    $readme = gh api "repos/$($found.name)/readme" -H 'Accept: application/vnd.github.raw+json'
    if ($LASTEXITCODE) { throw "The README of $($found.name) could not be read." }
    if (($readme -join "`n") -match [regex]::Escape($repo)) { $names += $found.name }
}
$names += Search 'topic:uiframework-streamerbot' | Where-Object { $own -notcontains $_.owner -and -not $_.fork } | ForEach-Object { $_.name }
$names = @($names | Sort-Object -Unique)

"$($names.Count) community extensions"
$names | ForEach-Object { "  $_" }
if ($List) { return }

$json = "{`n  `"schemaVersion`": 1,`n  `"label`": `"community extensions`",`n  `"message`": `"$($names.Count)`",`n  `"color`": `"teal`"`n}`n"
if ((Test-Path $file) -and [IO.File]::ReadAllText($file).Replace("`r`n", "`n") -eq $json) { 'The badge says so already.'; return }
[IO.File]::WriteAllText($file, $json, (New-Object Text.UTF8Encoding $false))
"Written: $file"
