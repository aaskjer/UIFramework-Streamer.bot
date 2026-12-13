# Writes C# without its comments: what a project carries of the settings action (stub\Stub.cs), the host block and
# the host reader. Their comments explain the framework; they stay here, in stub\ and in examples\DemoGame, and a
# project's scripts keep only the comments about the project itself.
#
#   tools\strip-comments.ps1 -File stub\Stub.cs -Out "C:\...\My Project\Settings.cs"
#       the settings action for a project; put GameActionName and GameActionId into the copy
#   tools\strip-comments.ps1 -File "C:\...\My Project\Settings.cs"       # in place
#   tools\strip-comments.ps1 -Text $code [-Keep '^// --- UIFramework']   # answers the text (update-host-block.ps1)
#
# A comment alone on its lines goes with its lines, a comment behind code goes with the blanks before it. Where a
# removed comment stood between two blank lines, or opened or closed a block, the blank line left over goes too.
# What stands inside a string stays as it is. -Keep names comments that stay: regular expressions, matched
# against each comment from its slashes on.
param(
    [string] $File,
    [string] $Out,
    [string] $Text,
    [string[]] $Keep = @()
)

$ErrorActionPreference = 'Stop'

function Remove-CsComments([string] $code, [string[]] $keep) {
    $crlf = $code.Contains("`r`n")
    $t = $code.Replace("`r`n", "`n")
    # Strings and character literals are matched too, so that a "//" inside one is not taken for a comment.
    $pattern = '(?s)(?<str>\$?@\$?"(?:[^"]|"")*"|\$?"(?:[^"\\\n]|\\.)*"|''(?:[^''\\\n]|\\.)+'')|(?<com>//[^\n]*|/\*.*?\*/)'
    $lines = $t.Split("`n")
    $starts = New-Object int[] $lines.Length
    $at = 0
    for ($i = 0; $i -lt $lines.Length; $i++) { $starts[$i] = $at; $at += $lines[$i].Length + 1 }
    $drop = New-Object bool[] $lines.Length                        # lines that are nothing but a comment
    $cuts = New-Object 'System.Collections.Generic.List[int[]]'    # line, from, to: a comment beside code
    foreach ($m in [regex]::Matches($t, $pattern)) {
        if (-not $m.Groups['com'].Success) { continue }
        $stays = $false
        foreach ($k in $keep) { if ($m.Value -match $k) { $stays = $true; break } }
        if ($stays) { continue }
        $first = [Array]::BinarySearch($starts, $m.Index); if ($first -lt 0) { $first = (-bnot $first) - 1 }
        $endAt = $m.Index + $m.Length
        $last = [Array]::BinarySearch($starts, $endAt - 1); if ($last -lt 0) { $last = (-bnot $last) - 1 }
        $before = $lines[$first].Substring(0, $m.Index - $starts[$first])
        $after = $lines[$last].Substring($endAt - $starts[$last])
        if ($before.Trim().Length -eq 0 -and $after.Trim().Length -eq 0) {
            for ($i = $first; $i -le $last; $i++) { $drop[$i] = $true }
        } elseif ($first -eq $last) {
            $from = $m.Index - $starts[$first]
            $to = $endAt - $starts[$first]
            if ($after.Trim().Length -eq 0) { $from = $before.TrimEnd().Length; $to = $lines[$first].Length }
            $cuts.Add(@($first, $from, $to))
        } else {
            throw "Line $($first + 1): a comment over several lines with code beside it. Put it on lines of its own."
        }
    }
    for ($c = $cuts.Count - 1; $c -ge 0; $c--) {
        $cut = $cuts[$c]
        $lines[$cut[0]] = $lines[$cut[0]].Remove($cut[1], $cut[2] - $cut[1])
    }
    $kept = New-Object 'System.Collections.Generic.List[string]'
    $i = 0
    while ($i -lt $lines.Length) {
        if (-not $drop[$i]) { $kept.Add($lines[$i]); $i++; continue }
        while ($i -lt $lines.Length -and $drop[$i]) { $i++ }
        $prev = if ($kept.Count -gt 0) { $kept[$kept.Count - 1] } else { $null }
        $opens = $prev -eq $null -or $prev.Trim().Length -eq 0 -or $prev.TrimEnd().EndsWith('{')
        if ($opens -and $i -lt $lines.Length - 1 -and $lines[$i].Trim().Length -eq 0) { $i++; continue }
        if ($prev -ne $null -and $prev.Trim().Length -eq 0 -and $i -lt $lines.Length -and $lines[$i].TrimStart().StartsWith('}')) { $kept.RemoveAt($kept.Count - 1) }
    }
    $result = $kept -join "`n"
    if ($crlf) { $result = $result.Replace("`n", "`r`n") }
    return $result
}

if (-not $File) { return (Remove-CsComments $Text $Keep) }

# Relative paths count from where PowerShell stands: [IO.File] counts from the folder the console was started in.
function Full([string] $path) { $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($path) }
$File = Full $File
$Out = if ($Out) { Full $Out } else { $File }
# A file that started with a byte-order mark keeps it.
$bytes = [IO.File]::ReadAllBytes($File)
$bom = $bytes.Length -ge 3 -and $bytes[0] -eq 0xEF -and $bytes[1] -eq 0xBB -and $bytes[2] -eq 0xBF
$code = [IO.File]::ReadAllText($File, [Text.Encoding]::UTF8)
$bare = Remove-CsComments $code $Keep
if ($Out -eq $File -and $bare -ceq $code) { Write-Host "  ok   $File carries no comments"; exit 0 }
[IO.File]::WriteAllText($Out, $bare, (New-Object Text.UTF8Encoding $bom))
Write-Host "  wrote $Out without comments"
exit 0
