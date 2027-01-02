param(
    [switch]$SkipDocFx,
    [switch]$SkipSnippetBuild,
    [switch]$NoBuild
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$RepoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$DocsRoot = Join-Path $RepoRoot 'docs'
$ArtifactsRoot = Join-Path $RepoRoot 'artifacts/docs'
$ManifestPath = Join-Path $ArtifactsRoot 'validation-manifest.json'
$McpSliceRoot = Join-Path $ArtifactsRoot 'mcp-reference'
$SnippetRoot = Join-Path $ArtifactsRoot 'snippets'

function ConvertTo-RepoPath([string]$Path) {
    $full = [System.IO.Path]::GetFullPath($Path)
    $root = [System.IO.Path]::GetFullPath($RepoRoot)
    $rootWithSeparator = $root.TrimEnd([System.IO.Path]::DirectorySeparatorChar, [System.IO.Path]::AltDirectorySeparatorChar) + [System.IO.Path]::DirectorySeparatorChar
    if (-not ($full.Equals($root, [System.StringComparison]::OrdinalIgnoreCase) -or $full.StartsWith($rootWithSeparator, [System.StringComparison]::OrdinalIgnoreCase))) {
        throw "Path escapes repository root: $Path"
    }

    return $full.Substring($root.Length).TrimStart([System.IO.Path]::DirectorySeparatorChar, [System.IO.Path]::AltDirectorySeparatorChar).Replace('\', '/')
}

function Add-Failure([System.Collections.Generic.List[string]]$Failures, [string]$Message) {
    $Failures.Add($Message) | Out-Null
}

function Get-FrontMatter([string]$Path) {
    $text = Get-Content -LiteralPath $Path -Raw
    # An empty file returns $null from Get-Content -Raw and would throw on StartsWith.
    if ([string]::IsNullOrEmpty($text)) { $text = '' }
    $metadata = @{}
    if (-not $text.StartsWith("---`n") -and -not $text.StartsWith("---`r`n")) {
        return [pscustomobject]@{ Metadata = $metadata; Body = $text; HasFrontMatter = $false }
    }

    $match = [regex]::Match($text, '(?s)\A---\r?\n(.*?)\r?\n---\r?\n?')
    if (-not $match.Success) {
        return [pscustomobject]@{ Metadata = $metadata; Body = $text; HasFrontMatter = $false }
    }

    foreach ($line in ($match.Groups[1].Value -split "\r?\n")) {
        if ($line -match '^\s*([A-Za-z][A-Za-z0-9_-]*)\s*:\s*(.*?)\s*$') {
            $value = $Matches[2].Trim()
            if (($value.StartsWith('"') -and $value.EndsWith('"')) -or ($value.StartsWith("'") -and $value.EndsWith("'"))) {
                $value = $value.Substring(1, $value.Length - 2)
            }

            $metadata[$Matches[1]] = $value
        }
    }

    $body = $text.Substring($match.Length)
    [pscustomobject]@{ Metadata = $metadata; Body = $body; HasFrontMatter = $true }
}

function Get-ContentFiles {
    Get-ChildItem -Path $DocsRoot -Recurse -File -Filter '*.md' |
        Where-Object {
            $rel = ConvertTo-RepoPath $_.FullName
            foreach ($prefix in @('docs/tutorials/', 'docs/how-to/', 'docs/reference/', 'docs/concepts/', 'docs/diagnostics/HFC', 'docs/migrations/')) {
                if ($rel.StartsWith($prefix, [System.StringComparison]::Ordinal)) { return $true }
            }

            return $rel -in @('docs/index.md', 'docs/fluent-ui-v5-contingency.md', 'docs/release-incident-response.md')
        } |
        ForEach-Object { $_.FullName }
}

function Normalize-Identity([string]$Value) {
    $normalized = $Value.Normalize([System.Text.NormalizationForm]::FormC).ToLowerInvariant()
    $normalized = [System.Uri]::UnescapeDataString($normalized)
    $normalized = $normalized.Trim().TrimEnd('/')
    $normalized = $normalized -replace '[\\/_\-\.\s]+', ''
    return $normalized
}

function Get-FileHashHex([string]$Path) {
    if (-not (Test-Path -LiteralPath $Path)) { return $null }
    $text = Get-Content -LiteralPath $Path -Raw
    $normalized = $text -replace "`r`n", "`n"
    $normalized = $normalized -replace "`r", "`n"
    $bytes = [System.Text.Encoding]::UTF8.GetBytes($normalized)
    $hash = [System.Security.Cryptography.SHA256]::HashData($bytes)
    [System.Convert]::ToHexString($hash).ToLowerInvariant()
}

function Test-UnsafeText([string]$Text) {
    if ($Text -match 'C:\\Users\\|/home/[^/\s]+|/Users/[^/\s]+') { return 'absolute-private-path' }
    if ($Text -match 'tenant[_-]?id\s*[:=]\s*["'']?[0-9a-fA-F-]{16,}') { return 'tenant-id' }
    if ($Text -match '(?i)(api[_-]?key|token|secret|password)\s*[:=]\s*["''][^"'']{6,}') { return 'secret-like-value' }
    if ($Text -match "`e\[[0-9;]*[A-Za-z]") { return 'terminal-control-sequence' }
    return $null
}

function Resolve-DiagnosticPagePath($Diagnostic, [System.Collections.Generic.List[string]]$Failures) {
    $id = [string]$Diagnostic.id
    $slug = ([string]$Diagnostic.docsSlug).Replace('\', '/').Trim()
    if ([string]::IsNullOrWhiteSpace($slug)) {
        Add-Failure $Failures "Diagnostic $id has an empty docsSlug."
        return $null
    }

    if ([System.IO.Path]::IsPathRooted($slug) -or $slug.Contains('..') -or $slug -notmatch '^diagnostics/HFC[0-9A-Za-z_-]+$') {
        Add-Failure $Failures "Diagnostic $id has unsafe docsSlug '$slug'. Expected diagnostics/HFCxxxx."
        return $null
    }

    $expectedSlug = "diagnostics/$id"
    if ($slug -ne $expectedSlug) {
        Add-Failure $Failures "Diagnostic $id docsSlug '$slug' must match '$expectedSlug'."
        return $null
    }

    $full = [System.IO.Path]::GetFullPath((Join-Path $DocsRoot "$slug.md"))
    $diagnosticsRoot = [System.IO.Path]::GetFullPath((Join-Path $DocsRoot 'diagnostics'))
    $diagnosticsRootWithSeparator = $diagnosticsRoot.TrimEnd([System.IO.Path]::DirectorySeparatorChar, [System.IO.Path]::AltDirectorySeparatorChar) + [System.IO.Path]::DirectorySeparatorChar
    if (-not $full.StartsWith($diagnosticsRootWithSeparator, [System.StringComparison]::OrdinalIgnoreCase)) {
        Add-Failure $Failures "Diagnostic $id docsSlug '$slug' escapes docs/diagnostics."
        return $null
    }

    return $full
}

function Assert-DiagnosticCompleteness([string]$Page, [string]$DiagnosticId, [System.Collections.Generic.List[string]]$Failures) {
    $text = Get-Content -LiteralPath $Page -Raw
    $rel = ConvertTo-RepoPath $Page
    foreach ($section in @('## Problem', '## Common Causes', '## How To Fix', '## Example', '## Suppression Guidance', '## Migration/Deprecation', '## Related Diagnostics')) {
        if (-not $text.Contains($section)) {
            Add-Failure $Failures "$rel is missing diagnostic section '$section'."
        }
    }

    foreach ($placeholder in @(
        'The framework detected a condition represented by',
        'Expected: Follow the FrontComposer diagnostic contract.',
        'Fix: See https://hexalith.github.io/FrontComposer/diagnostics/',
        'auto-synthesized-placeholder-pending-authoring')) {
        if ($text.Contains($placeholder)) {
            Add-Failure $Failures "$rel still contains placeholder diagnostic prose for $DiagnosticId."
            break
        }
    }
}

function Assert-MigrationCompleteness([string]$Path, [System.Collections.Generic.List[string]]$Failures) {
    $rel = ConvertTo-RepoPath $Path
    $text = Get-Content -LiteralPath $Path -Raw
    foreach ($heading in @('## Affected Versions', '## Why This Changed', '## Old Code', '## New Code', '## Analyzer And Code Fix', '## Skill Corpus Evidence')) {
        if (-not $text.Contains($heading)) {
            Add-Failure $Failures "$rel migration guide is missing section '$heading'."
        }
    }

    if ($text -match '(?i)\bstub\b|pending authoring') {
        Add-Failure $Failures "$rel migration guide still contains stub or pending-authoring language."
    }

    if ($text -notmatch '(?ms)## Old Code.*?```csharp' -or $text -notmatch '(?ms)## New Code.*?```csharp') {
        Add-Failure $Failures "$rel migration guide must include old and new C# examples."
    }
}

function Get-MigrationCatalogEdges([string]$CatalogPath, [System.Collections.Generic.List[string]]$Failures) {
    # Tokenize string/character literals and comments before locating the private Edges initializer. This prevents
    # comments, string contents, or other new(...) initializers from becoming executable edges.
    $tokens = [System.Collections.Generic.List[string]]::new()
    $literals = [System.Collections.Generic.List[string]]::new()
    $source = Get-Content -LiteralPath $CatalogPath -Raw
    foreach ($token in [regex]::Matches($source, '(?s)/\*.*?\*/|//[^\r\n]*|(?<raw>"{3,})(?!").*?\k<raw>(?!")|@"(?:""|[^"])*"|"(?:\\.|[^"\\])*"|''(?:\\.|[^''\\\r\n])*''|[A-Za-z_]\w*|\S')) {
        $value = $token.Value
        if ($value.StartsWith('//') -or $value.StartsWith('/*')) { continue }
        if ($value.StartsWith('"') -or $value.StartsWith('@"') -or $value.StartsWith("'")) {
            # The colon cannot be part of a source identifier; lexed punctuation is space-separated.
            # Character literals are consumed so unrelated quotes cannot corrupt string tokens, and they
            # are not catalog tuples unless the plain-string check below accepts them.
            $tokens.Add('__literal:' + $literals.Count)
            $literals.Add($value)
        }
        else { $tokens.Add($value) }
    }

    $tokenText = $tokens -join ' '
    if ($tokenText -match '# (?:if|elif|else|endif)\b') {
        Add-Failure $Failures 'src/Hexalith.FrontComposer.Cli/MigrationCatalog.cs conditional catalog syntax is unsupported.'
        return
    }
    $initializers = [regex]::Matches($tokenText, 'private static readonly MigrationEdge \[ \] Edges = BuildEdges \( \[ (?<body>.*?) \] \) ;')
    if ($initializers.Count -ne 1) {
        Add-Failure $Failures 'src/Hexalith.FrontComposer.Cli/MigrationCatalog.cs must contain one recognizable private Edges initializer.'
        return
    }

    $body = $initializers[0].Groups['body'].Value
    $entryPattern = 'new \( (?<from>__literal:\d+) , (?<to>__literal:\d+) , (?<path>__literal:\d+) \)\s*,?'
    $remaining = [regex]::Replace($body, $entryPattern, '').Trim()
    if ($remaining.Length -gt 0) {
        Add-Failure $Failures 'src/Hexalith.FrontComposer.Cli/MigrationCatalog.cs Edges initializer has unsupported tuple syntax.'
        return
    }

    foreach ($entry in [regex]::Matches($body, $entryPattern)) {
        $values = @()
        foreach ($field in @('from', 'to', 'path')) {
            $literal = $literals[[int]$entry.Groups[$field].Value.Substring('__literal:'.Length)]
            if ($literal -notmatch '^"[^"\\\r\n]*"$') {
                Add-Failure $Failures 'src/Hexalith.FrontComposer.Cli/MigrationCatalog.cs Edges tuples require plain string literals.'
                return
            }
            $values += $literal.Substring(1, $literal.Length - 2)
        }
        [pscustomobject]@{ From = $values[0]; To = $values[1]; Path = $values[2] }
    }
}

function Assert-MigrationParity([string]$MigrationsRoot, [string]$CatalogPath, [System.Collections.Generic.List[string]]$Failures) {
    $catalog = @(Get-MigrationCatalogEdges $CatalogPath $Failures)
    $seenEdges = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::Ordinal)
    foreach ($edge in $catalog) {
        if (-not $seenEdges.Add($edge.From + '->' + $edge.To)) {
            Add-Failure $Failures "src/Hexalith.FrontComposer.Cli/MigrationCatalog.cs duplicate executable edge $($edge.From)->$($edge.To)."
        }
        if ($edge.Path -cnotmatch '^docs/migrations/[^/\\]+\.md$' -or $edge.Path.Contains('..')) {
            Add-Failure $Failures 'src/Hexalith.FrontComposer.Cli/MigrationCatalog.cs executable guide path must be under docs/migrations.'
        }
    }

    $guides = [System.Collections.Generic.Dictionary[string,object]]::new([System.StringComparer]::Ordinal)
    [string[]]$guidePaths = @(Get-ChildItem -LiteralPath $MigrationsRoot -Filter '*.md' -File | ForEach-Object { $_.FullName })
    [array]::Sort($guidePaths, [System.StringComparer]::Ordinal)
    foreach ($guidePath in $guidePaths) {
        $guide = Get-Item -LiteralPath $guidePath
        if ($guide.Name -eq 'index.md') { continue }
        $path = 'docs/migrations/' + $guide.Name
        $front = (Get-FrontMatter $guide.FullName).Metadata
        $mode = [string]$front['migrationMode']
        if ($front.Keys -cnotcontains 'migrationMode' -or $mode -cnotin @('cli-supported', 'manual-only')) {
            Add-Failure $Failures "$path migrationMode must be cli-supported or manual-only using the canonical migrationMode key."
        }
        foreach ($versionField in @('fromVersion', 'toVersion')) {
            if ([string]$front[$versionField] -cnotmatch '^(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)(?:-(?:0|[1-9][0-9]*|[0-9]*[A-Za-z-][0-9A-Za-z-]*)(?:\.(?:0|[1-9][0-9]*|[0-9]*[A-Za-z-][0-9A-Za-z-]*))*)?(?:\+[0-9A-Za-z-]+(?:\.[0-9A-Za-z-]+)*)?$') {
                Add-Failure $Failures "$path $versionField must be an exact semantic version."
            }
        }
        $guides[$path] = [pscustomobject]@{ From = [string]$front['fromVersion']; To = [string]$front['toVersion']; Mode = $mode }
        $matches = @($catalog | Where-Object { $_.From -ceq $front['fromVersion'] -and $_.To -ceq $front['toVersion'] -and $_.Path -ceq $path })
        if ($mode -ceq 'cli-supported' -and $matches.Count -ne 1) {
            Add-Failure $Failures "$path cli-supported guide must match exactly one complete catalog tuple."
        }
        if ($mode -ceq 'manual-only' -and $seenEdges.Contains([string]$front['fromVersion'] + '->' + [string]$front['toVersion'])) {
            Add-Failure $Failures "$path manual-only guide falsely classifies an executable catalog tuple."
        }
    }
    foreach ($edge in $catalog) {
        if (-not $guides.ContainsKey($edge.Path)) {
            Add-Failure $Failures "src/Hexalith.FrontComposer.Cli/MigrationCatalog.cs executable edge $($edge.From)->$($edge.To) is missing catalog guidance."
        }
        elseif ($guides[$edge.Path].From -cne $edge.From -or $guides[$edge.Path].To -cne $edge.To -or $guides[$edge.Path].Mode -cne 'cli-supported') {
            Add-Failure $Failures "$($edge.Path) must match catalog versions and cli-supported classification."
        }
    }

    $indexPath = Join-Path $MigrationsRoot 'index.md'
    if (-not (Test-Path -LiteralPath $indexPath)) {
        Add-Failure $Failures 'docs/migrations/index.md is missing.'
        return
    }
    $index = [regex]::Replace((Get-FrontMatter $indexPath).Body, '(?s)<!--.*?(?:-->|\z)', '')
    $indexed = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::Ordinal)
    $fenceCharacter = $null
    $fenceLength = 0
    foreach ($line in ($index -split '\r?\n')) {
        if ($null -ne $fenceCharacter) {
            if ($line -match ('^ {0,3}' + [regex]::Escape($fenceCharacter) + '{' + $fenceLength + ',}\s*$')) {
                $fenceCharacter = $null
            }
            continue
        }
        if ($line -match '^ {0,3}(?<fence>`{3,}|~{3,})') {
            $fenceCharacter = $Matches['fence'].Substring(0, 1)
            $fenceLength = $Matches['fence'].Length
            continue
        }
        if ($line -cmatch '^\|\s*fromVersion\s*\|\s*toVersion\s*\|\s*migrationMode\s*\|\s*Guide\s*\|\s*$' -or
            $line -match '^\|(?:\s*:?-{3,}:?\s*\|){4}\s*$') { continue }
        if ($line -notmatch '^\|') {
            if ($line -match '\[[^\]]+\]\((?:\./|\.\./migrations/)?[^/\\:#?()]+\.md(?:[?#][^)]*)?\)') {
                Add-Failure $Failures 'docs/migrations/index.md guide links must declare versions and migrationMode in a classified row.'
            }
            continue
        }
        $row = [regex]::Match($line, '^\|\s*(?<from>[^|]+?)\s*\|\s*(?<to>[^|]+?)\s*\|\s*(?<mode>[^|]+?)\s*\|\s*\[[^\]]+\]\((?<link>[^)]+)\)\s*\|\s*$')
        if (-not $row.Success) {
            Add-Failure $Failures 'docs/migrations/index.md has a malformed classified migration row.'
            continue
        }
        $link = $row.Groups['link'].Value
        if ($link -cnotmatch '^[^/\\:#?]+\.md$' -or $link.Contains('..')) {
            Add-Failure $Failures 'docs/migrations/index.md has an unsafe or stale guide link.'
            continue
        }
        $path = 'docs/migrations/' + $link
        if (-not $indexed.Add($path)) {
            Add-Failure $Failures "docs/migrations/index.md has duplicate guide link $path."
        }
        if (-not $guides.ContainsKey($path)) {
            Add-Failure $Failures "docs/migrations/index.md has stale guide link $path."
            continue
        }
        $guide = $guides[$path]
        if ($row.Groups['mode'].Value -cnotin @('cli-supported', 'manual-only')) {
            Add-Failure $Failures "docs/migrations/index.md $path migrationMode must be cli-supported or manual-only."
        }
        if ($row.Groups['from'].Value -cne $guide.From -or $row.Groups['to'].Value -cne $guide.To -or $row.Groups['mode'].Value -cne $guide.Mode) {
            Add-Failure $Failures "docs/migrations/index.md $path versions or migrationMode do not match guide metadata."
        }
    }
    [string[]]$paths = @($guides.Keys)
    [array]::Sort($paths, [System.StringComparer]::Ordinal)
    foreach ($path in $paths) {
        if (-not $indexed.Contains($path)) {
            Add-Failure $Failures "docs/migrations/index.md is missing guide link $path."
        }
    }
}

function Invoke-FluentCatalogGit([string]$Root, [string[]]$Arguments) {
    # Do not surface Git's stderr: missing objects/repositories can contain private machine paths.
    try {
        $start = [System.Diagnostics.ProcessStartInfo]::new('git')
        $start.WorkingDirectory = $Root
        foreach ($argument in $Arguments) { $start.ArgumentList.Add($argument) }
        $start.RedirectStandardOutput = $true
        $start.RedirectStandardError = $true
        $start.UseShellExecute = $false
        $process = [System.Diagnostics.Process]::Start($start)
        try {
            $output = $process.StandardOutput.ReadToEndAsync()
            $errorOutput = $process.StandardError.ReadToEndAsync()
            $process.WaitForExit()
            $null = $errorOutput.GetAwaiter().GetResult()
            return [pscustomobject]@{ ExitCode = $process.ExitCode; Output = $output.GetAwaiter().GetResult() }
        }
        finally { $process.Dispose() }
    }
    catch { return [pscustomobject]@{ ExitCode = -1; Output = '' } }
}

function Get-FluentCatalogVersions([string]$Root, [System.Collections.Generic.List[string]]$Failures) {
    $authority = 'references/Hexalith.Builds/Props/Directory.Packages.props'
    $repository = Invoke-FluentCatalogGit $Root @('rev-parse', '--show-toplevel')
    if ($repository.ExitCode -ne 0 -or $repository.Output.Trim().Replace('\', '/') -cne [System.IO.Path]::GetFullPath($Root).Replace('\', '/')) {
        Add-Failure $Failures 'references/Hexalith.Builds: root HEAD Git authority is unavailable.'
        return
    }
    $selection = Invoke-FluentCatalogGit $Root @('ls-tree', 'HEAD', '--', 'references/Hexalith.Builds')
    $gitlink = [regex]::Match($selection.Output, '\A160000 commit (?<sha>[0-9a-f]{40}|[0-9a-f]{64})\treferences/Hexalith\.Builds\r?\n?\z')
    if ($selection.ExitCode -ne 0 -or -not $gitlink.Success) {
        Add-Failure $Failures 'references/Hexalith.Builds: root HEAD must select exactly one Builds gitlink.'
        return
    }
    $buildsRoot = Join-Path $Root 'references/Hexalith.Builds'
    $buildsRepository = Invoke-FluentCatalogGit $buildsRoot @('rev-parse', '--show-toplevel')
    if ($buildsRepository.ExitCode -ne 0 -or $buildsRepository.Output.Trim().Replace('\', '/') -cne [System.IO.Path]::GetFullPath($buildsRoot).Replace('\', '/')) {
        Add-Failure $Failures "${authority}: selected catalog Git object is unavailable."
        return
    }
    $catalog = Invoke-FluentCatalogGit $buildsRoot @('show', ($gitlink.Groups['sha'].Value + ':Props/Directory.Packages.props'))
    if ($catalog.ExitCode -ne 0) {
        Add-Failure $Failures "${authority}: selected catalog Git object is unavailable."
        return
    }
    try {
        $settings = [System.Xml.XmlReaderSettings]::new()
        $settings.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
        $settings.XmlResolver = $null
        $reader = [System.Xml.XmlReader]::Create([System.IO.StringReader]::new($catalog.Output), $settings)
        try {
            $xml = [System.Xml.XmlDocument]::new()
            $xml.XmlResolver = $null
            $xml.Load($reader)
        }
        finally { $reader.Dispose() }
    }
    catch {
        Add-Failure $Failures "${authority}: selected catalog must be valid XML without a DTD."
        return
    }
    $packageEntries = @($xml.SelectNodes('//*[local-name()="PackageVersion"]'))
    foreach ($entry in $packageEntries) {
        foreach ($attribute in @('Include', 'Update', 'Remove')) {
            $target = $entry.GetAttribute($attribute)
            if ($target -and $target -cnotmatch '^[A-Za-z0-9_.-]+$') {
                # An item expression or glob may update the Fluent entries despite naming neither package literally.
                Add-Failure $Failures "${authority}: selected catalog contains an unresolved PackageVersion target."
                return
            }
        }
    }
    $versions = [System.Collections.Generic.Dictionary[string,string]]::new([System.StringComparer]::Ordinal)
    foreach ($package in @('Microsoft.FluentUI.AspNetCore.Components', 'Microsoft.FluentUI.AspNetCore.Components.Icons')) {
        $entries = @($packageEntries | Where-Object {
            $_.GetAttribute('Include').Equals($package, [System.StringComparison]::OrdinalIgnoreCase) -or
            $_.GetAttribute('Update').Equals($package, [System.StringComparison]::OrdinalIgnoreCase) -or
            $_.GetAttribute('Remove').Equals($package, [System.StringComparison]::OrdinalIgnoreCase)
        })
        if ($entries.Count -ne 1) {
            Add-Failure $Failures "${authority}: selected catalog must contain exactly one literal PackageVersion for $package."
            continue
        }
        $entry = $entries[0]
        $version = $entry.GetAttribute('Version')
        # MSBuild attribute names are case-insensitive. System.Xml HasAttribute and @Condition are not.
        $hasControllingAttribute = $false
        foreach ($attribute in $entry.Attributes) {
            if ($attribute.LocalName.Equals('Update', [System.StringComparison]::OrdinalIgnoreCase) -or
                $attribute.LocalName.Equals('Remove', [System.StringComparison]::OrdinalIgnoreCase) -or
                $attribute.LocalName.Equals('Exclude', [System.StringComparison]::OrdinalIgnoreCase)) {
                $hasControllingAttribute = $true
            }
        }
        $conditional = $false
        for ($node = $entry; -not $conditional -and $null -ne $node -and $node.NodeType -eq [System.Xml.XmlNodeType]::Element; $node = $node.ParentNode) {
            foreach ($attribute in $node.Attributes) {
                if ($attribute.LocalName.Equals('Condition', [System.StringComparison]::OrdinalIgnoreCase)) { $conditional = $true }
            }
        }
        # No MSBuild evaluation or checkout fallback: exclusions and conditional/property/range/floating versions are unresolved authority.
        if ($entry.GetAttribute('Include') -cne $package -or $hasControllingAttribute -or $conditional -or $entry.HasChildNodes -or
            $entry.ParentNode.LocalName -cne 'ItemGroup' -or $entry.ParentNode.ParentNode.LocalName -cne 'Project' -or
            $version -cnotmatch '^(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)(?:-(?:0|[1-9][0-9]*|[0-9]*[A-Za-z-][0-9A-Za-z-]*)(?:\.(?:0|[1-9][0-9]*|[0-9]*[A-Za-z-][0-9A-Za-z-]*))*)?(?:\+[0-9A-Za-z-]+(?:\.[0-9A-Za-z-]+)*)?$') {
            Add-Failure $Failures "${authority}: selected catalog requires an unconditional literal version without Exclude for $package."
            continue
        }
        $versions.Add($package, $version)
    }
    return ,$versions
}

function Assert-FluentContingencyParity([string]$Root, [System.Collections.Generic.List[string]]$Failures) {
    $versions = Get-FluentCatalogVersions $Root $Failures
    $relative = 'docs/fluent-ui-v5-contingency.md'
    $page = Join-Path $Root $relative
    if (-not (Test-Path -LiteralPath $page -PathType Leaf)) {
        Add-Failure $Failures "${relative}: missing contingency page."
        return
    }
    # Comments, fenced examples and raw HTML pre blocks do not publish an identity table.
    $body = [regex]::Replace((Get-FrontMatter $page).Body, '(?s)<!--.*?(?:-->|\z)', '')
    $lines = [System.Collections.Generic.List[string]]::new()
    $fenceCharacter = $null
    $fenceLength = 0
    $preBlock = $false
    foreach ($line in ($body -split '\r?\n')) {
        if ($null -ne $fenceCharacter) {
            if ($line -match ('^ {0,3}' + [regex]::Escape($fenceCharacter) + '{' + $fenceLength + ',}\s*$')) { $fenceCharacter = $null }
            continue
        }
        if ($preBlock) {
            if ($line -match '(?i)</pre\s*>') { $preBlock = $false }
            continue
        }
        if ($line -match '^ {0,3}(?<fence>`{3,}|~{3,})') {
            $fenceCharacter = $Matches['fence'].Substring(0, 1)
            $fenceLength = $Matches['fence'].Length
            continue
        }
        if ($line -match '(?i)^ {0,3}<pre(?:\s|>)') {
            $preBlock = $line -notmatch '(?i)</pre\s*>'
            continue
        }
        $lines.Add($line)
    }
    $published = $lines -join "`n"
    $tables = [regex]::Matches($published, '(?m)^\| Package ID \| Selected version \|\n\| --- \| --- \|\n(?<rows>(?:\|[^\n]+\|\n?)+)')
    if ($tables.Count -ne 1) {
        Add-Failure $Failures "${relative}: must publish exactly one Package ID / Selected version table."
    }
    foreach ($package in @('Microsoft.FluentUI.AspNetCore.Components', 'Microsoft.FluentUI.AspNetCore.Components.Icons')) {
        $rowPattern = '(?m)^\|\s*`?' + [regex]::Escape($package) + '`?\s*\|(?<version>[^|]*)\|\s*$'
        $rows = [regex]::Matches($published, $rowPattern)
        if ($tables.Count -ne 1 -or $rows.Count -ne 1 -or [regex]::Matches($tables[0].Groups['rows'].Value, $rowPattern).Count -ne 1) {
            Add-Failure $Failures "${relative}: must publish exactly one identity table row for $package."
        }
        elseif ($null -ne $versions -and $versions.ContainsKey($package) -and $rows[0].Groups['version'].Value.Trim().Trim('`') -cne $versions[$package]) {
            Add-Failure $Failures "${relative}: version for $package must match the root HEAD-selected catalog."
        }
    }
}

function Import-DocFxAssembly([string]$Name, [string]$Root = $null) {
    if ([string]::IsNullOrWhiteSpace($Root)) { $Root = $RepoRoot }
    $package = [System.IO.Path]::GetFileNameWithoutExtension($Name)
    $lock = Get-Content -LiteralPath (Join-Path $Root 'eng/docfx/packages.lock.json') -Raw | ConvertFrom-Json
    $version = $lock.dependencies.'net11.0'.$package.resolved
    if ($version -cnotmatch '^[0-9]+\.[0-9]+\.[0-9]+$') { throw 'Unresolved DocFX dependency version.' }
    $packageRoot = $env:NUGET_PACKAGES
    if ([string]::IsNullOrWhiteSpace($packageRoot)) {
        $location = Invoke-Process 'dotnet' @('nuget', 'locals', 'global-packages', '--list', '--force-english-output') $Root
        $packageRoot = [regex]::Match($location, '(?m)^global-packages: (.+?)\r?$').Groups[1].Value
    }
    if ([string]::IsNullOrWhiteSpace($packageRoot)) { throw 'DocFX package cache is unavailable.' }
    $packageRoot = [System.IO.Path]::GetFullPath($packageRoot, $Root)
    $lib = Join-Path $packageRoot "$($package.ToLowerInvariant())/$version/lib"
    $assemblies = @(Get-ChildItem -LiteralPath $lib -Filter $Name -Recurse -File -ErrorAction Stop |
        Where-Object { $_.Directory.Name -match '^net[0-9]+\.[0-9]+$' -and [version]$_.Directory.Name.Substring(3) -le [System.Environment]::Version } |
        Sort-Object { [version]$_.Directory.Name.Substring(3) } -Descending)
    if ($assemblies.Count -eq 0) { throw "Pinned DocFX assembly $Name is unavailable." }
    [System.Reflection.Assembly]::LoadFrom($assemblies[0].FullName) | Out-Null
}

function Test-DocFxExclusion([string]$Page, [array]$Patterns, [string]$Root = $null) {
    # Reuse the pinned DocFX matcher: **/ includes zero directories, unlike PowerShell -like.
    try {
        # Glob initializes its matcher through Common, now in a separate NuGet package.
        Import-DocFxAssembly 'Docfx.Common.dll' $Root
        Import-DocFxAssembly 'Docfx.Glob.dll' $Root
    }
    catch {
        # Never expose a runner/cache path or the loader's raw exception in publication diagnostics.
        throw [System.InvalidOperationException]::new('Pinned DocFX glob matcher is unavailable; run dotnet restore Hexalith.FrontComposer.slnx before documentation validation (including -SkipDocFx).')
    }
    foreach ($pattern in $Patterns) {
        $matcher = [Docfx.Glob.GlobMatcher]::new([string]$pattern, [Docfx.Glob.GlobMatcher]::DefaultOptions)
        if ($matcher.Match($Page)) { return $true }
    }
    return $false
}

function Assert-FluentContingencyPublication([System.Collections.Generic.List[string]]$Failures) {
    $page = 'fluent-ui-v5-contingency.md'
    $tocPath = Join-Path $DocsRoot 'toc.yml'
    $toc = if (Test-Path -LiteralPath $tocPath -PathType Leaf) { Get-Content -LiteralPath $tocPath -Raw } else { '' }
    $howTo = [regex]::Match($toc, '(?ms)^- name: How-to\r?\n(?<section>.*?)(?=^- name:|\z)').Groups['section'].Value
    $items = [regex]::Match($howTo, '(?ms)^  items:[ \t]*\r?\n(?<items>.*?)(?=^  (?!- )[^\s#]|\z)').Groups['items'].Value
    $linked = $false
    foreach ($item in [regex]::Matches($items, '(?ms)^  - name:[ \t]+[^\r\n|>]+\r?\n(?<item>.*?)(?=^  - |\z)')) {
        if ([regex]::IsMatch($item.Groups['item'].Value, '(?m)^    href: ' + [regex]::Escape($page) + '[ \t]*\r?$')) { $linked = $true }
    }
    if (-not $linked) {
        Add-Failure $Failures 'docs/toc.yml: missing Fluent contingency page under How-to.'
    }
    try {
        $config = Get-Content -LiteralPath (Join-Path $DocsRoot 'docfx.json') -Raw | ConvertFrom-Json -AsHashtable
        $entries = @($config.build.content | Where-Object {
            $_ -is [System.Collections.IDictionary] -and
            $_.ContainsKey('files') -and
            @($_.files | Where-Object { $_ -is [string] -and $_ -ceq $page }).Count -eq 1 -and
            (-not $_.ContainsKey('src') -or ($_.src -is [string] -and $_.src -ceq '.')) -and
            (-not $_.ContainsKey('dest') -or ($_.dest -is [string] -and $_.dest -ceq '.')) -and
            (-not $_.ContainsKey('exclude') -or -not (Test-DocFxExclusion $page @($_.exclude) $RepoRoot))
        })
        if ($entries.Count -ne 1) { throw 'Missing publication mapping.' }
    }
    catch {
        $prerequisite = 'Pinned DocFX glob matcher is unavailable; run dotnet restore Hexalith.FrontComposer.slnx before documentation validation (including -SkipDocFx).'
        if ($_.Exception.Message -ceq $prerequisite) { Add-Failure $Failures $prerequisite }
        else { Add-Failure $Failures 'docs/docfx.json: must publish the Fluent contingency page at its documentation path.' }
    }
}

function Assert-ReleaseIncidentRunbookPublication([System.Collections.Generic.List[string]]$Failures) {
    $page = 'release-incident-response.md'
    if (-not (Test-Path -LiteralPath (Join-Path $DocsRoot $page) -PathType Leaf)) {
        Add-Failure $Failures 'docs/release-incident-response.md: missing release incident runbook page.'
    }
    Assert-ReleaseIncidentRunbookNavigation $page $Failures
    try {
        $config = Get-Content -LiteralPath (Join-Path $DocsRoot 'docfx.json') -Raw | ConvertFrom-Json -AsHashtable
        $entries = @($config.build.content | Where-Object {
            $_ -is [System.Collections.IDictionary] -and
            $_.ContainsKey('files') -and
            @($_.files | Where-Object { $_ -is [string] -and $_ -ceq $page }).Count -eq 1 -and
            (-not $_.ContainsKey('src') -or ($_.src -is [string] -and $_.src -ceq '.')) -and
            (-not $_.ContainsKey('dest') -or ($_.dest -is [string] -and $_.dest -ceq '.')) -and
            (-not $_.ContainsKey('exclude') -or -not (Test-DocFxExclusion $page @($_.exclude) $RepoRoot))
        })
        if ($entries.Count -ne 1) { throw 'Missing publication mapping.' }
    }
    catch {
        $prerequisite = 'Pinned DocFX glob matcher is unavailable; run dotnet restore Hexalith.FrontComposer.slnx before documentation validation (including -SkipDocFx).'
        if ($_.Exception.Message -ceq $prerequisite) {
            if (-not $Failures.Contains($prerequisite)) { Add-Failure $Failures $prerequisite }
        }
        else { Add-Failure $Failures 'docs/docfx.json: must publish the release incident runbook page at its documentation path.' }
    }
}

function Parse-TocScalar([string]$Raw) {
    $value = $Raw.Trim()
    if ([string]::IsNullOrEmpty($value) -or $value.StartsWith('#')) {
        return [pscustomobject]@{ IsScalar = $false; IsBlockScalar = $false; IsEmpty = $true; Value = $null }
    }
    if ($value -cmatch '^[|>][+-]?[1-9]?[+-]?(?:[ \t]+#.*)?$') {
        return [pscustomobject]@{ IsScalar = $false; IsBlockScalar = $true; IsEmpty = $false; Value = $null }
    }
    if ($value.StartsWith('"')) {
        if ($value -cnotmatch '^"((?:[^"\\]|\\.)*)"(?:[ \t]+#.*)?$') {
            throw 'Malformed double-quoted YAML scalar.'
        }
        $unescaped = [regex]::Replace($Matches[1], '\\(.)', { param($m)
            switch ($m.Groups[1].Value) {
                'n' { "`n" }
                'r' { "`r" }
                't' { "`t" }
                '"' { '"' }
                '\' { '\' }
                default { $m.Groups[1].Value }
            }
        })
        return [pscustomobject]@{ IsScalar = $true; IsBlockScalar = $false; IsEmpty = $false; Value = $unescaped }
    }
    if ($value.StartsWith("'")) {
        if ($value -cnotmatch "^'((?:[^']|'')*)'(?:[ \t]+#.*)?$") {
            throw 'Malformed single-quoted YAML scalar.'
        }
        return [pscustomobject]@{ IsScalar = $true; IsBlockScalar = $false; IsEmpty = $false; Value = $Matches[1].Replace("''", "'") }
    }
    if ($value.StartsWith('[')) {
        if ($value -cnotmatch '^\[.*\](?:[ \t]+#.*)?$') { throw 'Malformed flow sequence.' }
        return [pscustomobject]@{ IsScalar = $false; IsBlockScalar = $false; IsEmpty = $false; Value = $null }
    }
    if ($value.StartsWith('{')) {
        if ($value -cnotmatch '^\{.*\}(?:[ \t]+#.*)?$') { throw 'Malformed flow mapping.' }
        return [pscustomobject]@{ IsScalar = $false; IsBlockScalar = $false; IsEmpty = $false; Value = $null }
    }
    $plain = ($value -replace '[ \t]+#.*$', '').TrimEnd()
    if ($plain -cmatch '^[&*!@`?%,]' -or $plain -cmatch ':(?:[ \t]|$)') {
        throw 'Malformed plain YAML scalar.'
    }
    if ($plain -cin @('~', 'null', 'Null', 'NULL')) {
        return [pscustomobject]@{ IsScalar = $false; IsBlockScalar = $false; IsEmpty = $true; Value = $null }
    }
    return [pscustomobject]@{ IsScalar = $true; IsBlockScalar = $false; IsEmpty = $false; Value = $plain }
}

function Test-TocHasReleaseIncidentRunbook([string]$TocPath, [string]$Page) {
    $text = [System.IO.File]::ReadAllText($TocPath, [System.Text.Encoding]::UTF8)
    $lines = $text -split "\r?\n"
    $sections = [System.Collections.Generic.List[object]]::new()
    $currentSection = $null
    $currentItem = $null
    $blockScalarIndent = -1
    $pendingValueIndent = -1

    $newSection = {
        @{
            Keys = @{}
            Name = $null
            NameIsScalar = $false
            PropIndent = -1
            InItems = $false
            ItemsKeyIndent = -1
            ChildDashIndent = -1
            Items = [System.Collections.Generic.List[object]]::new()
        }
    }
    $newItem = {
        @{
            Keys = @{}
            Name = $null
            NameIsScalar = $false
            Href = $null
            HrefIsScalar = $false
            PropIndent = -1
            InNestedItems = $false
            NestedItemsIndent = -1
        }
    }
    $applyKey = {
        param($Target, [string]$Key, [string]$RawValue, [int]$LineIndent, [int]$KeyCol, [bool]$IsSection)
        if ($Target.Keys.ContainsKey($Key)) {
            throw "Duplicate YAML key '$Key'."
        }
        $Target.Keys[$Key] = $true
        $parsed = Parse-TocScalar $RawValue
        if ($parsed.IsBlockScalar) {
            return [pscustomobject]@{ Action = 'block'; Indent = $LineIndent }
        }
        if ($Key -ceq 'items') {
            if ($parsed.IsEmpty) {
                return [pscustomobject]@{ Action = 'items'; Indent = $KeyCol }
            }
            return [pscustomobject]@{ Action = 'none'; Indent = -1 }
        }
        if ($Key -ceq 'name' -and $parsed.IsScalar) {
            $Target.Name = $parsed.Value
            $Target.NameIsScalar = $true
        }
        elseif (-not $IsSection -and $Key -ceq 'href' -and $parsed.IsScalar) {
            $Target.Href = $parsed.Value
            $Target.HrefIsScalar = $true
        }
        if ($parsed.IsEmpty) {
            return [pscustomobject]@{ Action = 'pending'; Indent = $KeyCol }
        }
        return [pscustomobject]@{ Action = 'none'; Indent = -1 }
    }

    foreach ($line in $lines) {
        if ($blockScalarIndent -ge 0) {
            if ($line -cmatch '^[ \t]*$') { continue }
            if ($line -cmatch '^ *\t') { throw 'Tab indentation is invalid in YAML.' }
            $indent = ($line -replace '^([ ]*).*', '$1').Length
            if ($indent -gt $blockScalarIndent) { continue }
            $blockScalarIndent = -1
        }

        if ($line -cmatch '^[ \t]*(?:#.*)?$') { continue }
        if ($line -cmatch '^ *\t') { throw 'Tab indentation is invalid in YAML.' }

        $indent = ($line -replace '^([ ]*).*', '$1').Length
        $content = $line.Substring($indent)

        if ($indent -eq 0 -and ($content -cmatch '^---(?:[ \t]+#.*)?$' -or $content -cmatch '^\.\.\.(?:[ \t]+#.*)?$')) {
            continue
        }

        if ($pendingValueIndent -ge 0) {
            if ($indent -gt $pendingValueIndent -or ($indent -eq $pendingValueIndent -and $content -cmatch '^-(?:[ \t]|$)')) {
                continue
            }
            $pendingValueIndent = -1
        }

        if ($indent -eq 0) {
            if ($content -cnotmatch '^-(?:[ \t]+(.*)|[ \t]*)$') {
                throw 'Expected top-level sequence entry.'
            }
            $afterDash = if ($Matches.ContainsKey(1)) { $Matches[1] } else { '' }
            $currentItem = $null
            $currentSection = & $newSection
            $sections.Add($currentSection) | Out-Null
            if (-not [string]::IsNullOrWhiteSpace($afterDash) -and -not $afterDash.TrimStart().StartsWith('#')) {
                if ($afterDash -cnotmatch '^([A-Za-z_][A-Za-z0-9_-]*)[ \t]*:(?:[ \t]+(.*)|[ \t]*)$') {
                    throw 'Malformed top-level mapping entry.'
                }
                $key = $Matches[1]
                $val = if ($Matches.ContainsKey(2)) { $Matches[2] } else { '' }
                $keyCol = ($line -replace '^(-[ ]*).*', '$1').Length
                $currentSection.PropIndent = $keyCol
                $res = & $applyKey $currentSection $key $val 0 $keyCol $true
                if ($res.Action -ceq 'block') { $blockScalarIndent = $res.Indent }
                elseif ($res.Action -ceq 'items') { $currentSection.InItems = $true; $currentSection.ItemsKeyIndent = $res.Indent }
                elseif ($res.Action -ceq 'pending') { $pendingValueIndent = $res.Indent }
            }
            continue
        }

        if ($null -eq $currentSection) {
            throw 'Unexpected indentation before top-level item.'
        }

        if ($null -ne $currentItem -and $currentItem.InNestedItems) {
            if ($indent -gt $currentItem.NestedItemsIndent -or
                ($indent -eq $currentItem.NestedItemsIndent -and $content -cmatch '^-(?:[ \t]|$)')) {
                continue
            }
            $currentItem.InNestedItems = $false
        }

        if ($currentSection.InItems) {
            if ($content -cmatch '^-(?:[ \t]+(.*)|[ \t]*)$') {
                if ($indent -lt $currentSection.ItemsKeyIndent) {
                    throw 'Malformed indentation in section items.'
                }
                if ($currentSection.ChildDashIndent -eq -1) {
                    $currentSection.ChildDashIndent = $indent
                }
                elseif ($indent -ne $currentSection.ChildDashIndent) {
                    throw 'Inconsistent item indentation in section.'
                }
                $afterDash = if ($Matches.ContainsKey(1)) { $Matches[1] } else { '' }
                $currentItem = & $newItem
                $currentSection.Items.Add($currentItem) | Out-Null
                if (-not [string]::IsNullOrWhiteSpace($afterDash) -and -not $afterDash.TrimStart().StartsWith('#')) {
                    if ($afterDash -cnotmatch '^([A-Za-z_][A-Za-z0-9_-]*)[ \t]*:(?:[ \t]+(.*)|[ \t]*)$') {
                        throw 'Malformed item mapping entry.'
                    }
                    $key = $Matches[1]
                    $val = if ($Matches.ContainsKey(2)) { $Matches[2] } else { '' }
                    $keyCol = ($line -replace '^([ ]*-[ ]*).*', '$1').Length
                    $currentItem.PropIndent = $keyCol
                    $res = & $applyKey $currentItem $key $val $indent $keyCol $false
                    if ($res.Action -ceq 'block') { $blockScalarIndent = $res.Indent }
                    elseif ($res.Action -ceq 'items') { $currentItem.InNestedItems = $true; $currentItem.NestedItemsIndent = $res.Indent }
                    elseif ($res.Action -ceq 'pending') { $pendingValueIndent = $res.Indent }
                }
                continue
            }

            if ($null -ne $currentItem -and $indent -gt $currentSection.ChildDashIndent) {
                if ($currentItem.PropIndent -eq -1) {
                    $currentItem.PropIndent = $indent
                }
                elseif ($indent -ne $currentItem.PropIndent) {
                    throw 'Malformed item property indentation.'
                }
                if ($content -cnotmatch '^([A-Za-z_][A-Za-z0-9_-]*)[ \t]*:(?:[ \t]+(.*)|[ \t]*)$') {
                    throw 'Malformed item property.'
                }
                $key = $Matches[1]
                $val = if ($Matches.ContainsKey(2)) { $Matches[2] } else { '' }
                $res = & $applyKey $currentItem $key $val $indent $indent $false
                if ($res.Action -ceq 'block') { $blockScalarIndent = $res.Indent }
                elseif ($res.Action -ceq 'items') { $currentItem.InNestedItems = $true; $currentItem.NestedItemsIndent = $res.Indent }
                elseif ($res.Action -ceq 'pending') { $pendingValueIndent = $res.Indent }
                continue
            }

            if ($indent -eq $currentSection.PropIndent) {
                $currentSection.InItems = $false
                $currentItem = $null
            }
            else {
                throw 'Malformed indentation in section items.'
            }
        }

        if ($currentSection.PropIndent -eq -1) {
            $currentSection.PropIndent = $indent
        }
        elseif ($indent -ne $currentSection.PropIndent) {
            throw 'Malformed section property indentation.'
        }
        if ($content -cnotmatch '^([A-Za-z_][A-Za-z0-9_-]*)[ \t]*:(?:[ \t]+(.*)|[ \t]*)$') {
            throw 'Malformed section property.'
        }
        $key = $Matches[1]
        $val = if ($Matches.ContainsKey(2)) { $Matches[2] } else { '' }
        $res = & $applyKey $currentSection $key $val $indent $indent $true
        if ($res.Action -ceq 'block') { $blockScalarIndent = $res.Indent }
        elseif ($res.Action -ceq 'items') { $currentSection.InItems = $true; $currentSection.ItemsKeyIndent = $res.Indent }
        elseif ($res.Action -ceq 'pending') { $pendingValueIndent = $res.Indent }
    }

    foreach ($section in $sections) {
        if (-not $section.NameIsScalar -or $section.Name -cne 'How-to') { continue }
        foreach ($item in $section.Items) {
            if ($item.NameIsScalar -and -not [string]::IsNullOrWhiteSpace($item.Name) -and
                $item.HrefIsScalar -and $item.Href -ceq $Page) {
                return $true
            }
        }
    }
    return $false
}

function Remove-HiddenHtmlElements([string]$Text) {
    $openPattern = [regex]::new('(?is)<(?<tag>[A-Za-z][A-Za-z0-9-]*)(?<attrs>(?:\s+(?:[^>"''/]|"[^"]*"|''[^'']*'')*)?)\s*(?<self>/?)>')
    $attrPattern = [regex]::new('(?is)\s+([A-Za-z_:][A-Za-z0-9_.:-]*)(?:\s*=\s*(?:"[^"]*"|''[^'']*''|[^\s"''=<>`]+))?')
    $pos = 0
    $sb = [System.Text.StringBuilder]::new($Text.Length)
    while ($pos -lt $Text.Length) {
        $match = $openPattern.Match($Text, $pos)
        if (-not $match.Success) {
            $sb.Append($Text, $pos, $Text.Length - $pos) | Out-Null
            break
        }
        $tag = $match.Groups['tag'].Value
        $attrs = $match.Groups['attrs'].Value
        $isHidden = $tag.Equals('template', [System.StringComparison]::OrdinalIgnoreCase) -or
            $tag.Equals('noscript', [System.StringComparison]::OrdinalIgnoreCase)
        if (-not $isHidden -and -not [string]::IsNullOrEmpty($attrs)) {
            foreach ($attr in $attrPattern.Matches($attrs)) {
                if ($attr.Groups[1].Value.Equals('hidden', [System.StringComparison]::OrdinalIgnoreCase)) {
                    $isHidden = $true
                    break
                }
            }
        }
        if (-not $isHidden) {
            $nextPos = $match.Index + $match.Length
            $sb.Append($Text, $pos, $nextPos - $pos) | Out-Null
            $pos = $nextPos
            continue
        }
        $sb.Append($Text, $pos, $match.Index - $pos) | Out-Null
        if ($match.Groups['self'].Value -eq '/') {
            $pos = $match.Index + $match.Length
            continue
        }
        $escapedTag = [regex]::Escape($tag)
        $tagScan = [regex]::new('(?is)<(?<close>/?)' + $escapedTag + '(?=\s|/|>)(?:[^>"''/]|"[^"]*"|''[^'']*''|/(?!>))*(?<self>/?)>')
        $depth = 1
        $scanPos = $match.Index + $match.Length
        while ($depth -gt 0 -and $scanPos -lt $Text.Length) {
            $nextTag = $tagScan.Match($Text, $scanPos)
            if (-not $nextTag.Success) {
                $scanPos = $Text.Length
                break
            }
            if ($nextTag.Groups['close'].Value -eq '/') { $depth-- }
            elseif ($nextTag.Groups['self'].Value -ne '/') { $depth++ }
            $scanPos = $nextTag.Index + $nextTag.Length
        }
        $pos = $scanPos
    }
    return $sb.ToString()
}

function Test-HowToIndexHasReleaseIncidentLink([string]$Body, [string]$Page) {
    $normalized = ($Body -replace "`r`n", "`n") -replace "`r", "`n"
    $strippedLines = [System.Collections.Generic.List[string]]::new()
    $fenceChar = $null
    $fenceLen = 0
    foreach ($line in ($normalized -split "`n")) {
        if ($null -eq $fenceChar) {
            if ($line -cmatch '^[ ]{0,3}(`{3,}|~{3,})(.*)$') {
                $candidate = $Matches[1]
                $info = $Matches[2]
                if ($candidate[0] -eq '~' -or -not $info.Contains('`')) {
                    $fenceChar = $candidate[0]
                    $fenceLen = $candidate.Length
                    continue
                }
            }
            $strippedLines.Add($line) | Out-Null
        }
        else {
            if ($line -cmatch ('^[ ]{0,3}' + [regex]::Escape([string]$fenceChar) + "{$fenceLen,}[ \t]*$")) {
                $fenceChar = $null
                $fenceLen = 0
            }
        }
    }

    $text = $strippedLines -join "`n"
    $text = [regex]::Replace($text, '(?s)(?<!`)(`+)(?!`)(.+?)(?<!`)\1(?!`)', '')
    $text = [regex]::Replace($text, '(?s)<!--.*?-->', '')
    $text = Remove-HiddenHtmlElements $text

    $expectedTarget = "../$Page"
    $refDefs = @{}
    $refDefPattern = [regex]::new('(?m)^[ ]{0,3}\[(?<label>(?:[^\[\]\\]|\\.)+)\]:[ \t]*(?:\n[ \t]*)?(?:<(?<angle>[^>\r\n]+)>|(?<bare>[^\s<>]+))(?:[ \t]+(?:"[^"\r\n]*"|''[^''\r\n]*''|\([^\)\r\n]*\)))?[ \t]*$')
    foreach ($m in $refDefPattern.Matches($text)) {
        $refKey = ([regex]::Replace($m.Groups['label'].Value.Trim(), '\s+', ' ')).ToLowerInvariant()
        if (-not [string]::IsNullOrEmpty($refKey) -and -not $refDefs.ContainsKey($refKey)) {
            $rawUrl = if ($m.Groups['angle'].Success) { $m.Groups['angle'].Value } else { $m.Groups['bare'].Value }
            $refDefs[$refKey] = $rawUrl.Trim()
        }
    }
    $textWithoutDefs = $refDefPattern.Replace($text, '')

    $hasVisibleText = {
        param([string]$Label)
        $plain = [regex]::Replace($Label, '(?s)<[^>]+>', '')
        return -not [string]::IsNullOrWhiteSpace($plain)
    }
    $matchesTarget = {
        param([string]$Url)
        return ($Url.Trim() -csplit '[?#]', 2)[0] -ceq $expectedTarget
    }

    $inlinePattern = [regex]::new('(?<!\!)\[(?<label>(?:[^\[\]\\]|\\.)*)\]\([ \t]*(?:<(?<angle>[^>\r\n]+)>|(?<bare>[^\s\)]+))(?:[ \t]+(?:"[^"\r\n]*"|''[^''\r\n]*''|\([^\)\r\n]*\)))?[ \t]*\)')
    foreach ($m in $inlinePattern.Matches($textWithoutDefs)) {
        $url = if ($m.Groups['angle'].Success) { $m.Groups['angle'].Value } else { $m.Groups['bare'].Value }
        if ((& $hasVisibleText $m.Groups['label'].Value) -and (& $matchesTarget $url)) {
            return $true
        }
    }

    $fullRefPattern = [regex]::new('(?<!\!)\[(?<label>(?:[^\[\]\\]|\\.)*)\]\[(?<ref>(?:[^\[\]\\]|\\.)*)\]')
    foreach ($m in $fullRefPattern.Matches($textWithoutDefs)) {
        $label = $m.Groups['label'].Value
        $rawRef = if ([string]::IsNullOrEmpty($m.Groups['ref'].Value)) { $label } else { $m.Groups['ref'].Value }
        $refKey = ([regex]::Replace($rawRef.Trim(), '\s+', ' ')).ToLowerInvariant()
        if ($refDefs.ContainsKey($refKey) -and (& $hasVisibleText $label) -and (& $matchesTarget $refDefs[$refKey])) {
            return $true
        }
    }

    $shortcutRefPattern = [regex]::new('(?<!\!)\[(?<label>(?:[^\[\]\\]|\\.)*)\](?!\s*[\[\(:])')
    foreach ($m in $shortcutRefPattern.Matches($textWithoutDefs)) {
        $label = $m.Groups['label'].Value
        $refKey = ([regex]::Replace($label.Trim(), '\s+', ' ')).ToLowerInvariant()
        if ($refDefs.ContainsKey($refKey) -and (& $hasVisibleText $label) -and (& $matchesTarget $refDefs[$refKey])) {
            return $true
        }
    }

    return $false
}

function Assert-ReleaseIncidentRunbookNavigation([string]$Page, [System.Collections.Generic.List[string]]$Failures) {
    $tocPath = Join-Path $DocsRoot 'toc.yml'
    $tocLinked = $false
    $tocParseFailed = $false
    try {
        if (Test-Path -LiteralPath $tocPath -PathType Leaf) {
            $tocLinked = Test-TocHasReleaseIncidentRunbook $tocPath $Page
        }
    }
    catch {
        # YAML parser errors can include source text and local paths.
        Add-Failure $Failures 'docs/toc.yml: unable to parse release incident runbook navigation.'
        $tocParseFailed = $true
    }
    if (-not $tocParseFailed -and -not $tocLinked) {
        Add-Failure $Failures 'docs/toc.yml: missing release incident runbook page under How-to.'
    }

    $indexPath = Join-Path $DocsRoot 'how-to/index.md'
    $indexLinked = $false
    $indexReadFailed = $false
    try {
        if (Test-Path -LiteralPath $indexPath -PathType Leaf) {
            $indexLinked = Test-HowToIndexHasReleaseIncidentLink (Get-FrontMatter $indexPath).Body $Page
        }
    }
    catch {
        Add-Failure $Failures 'docs/how-to/index.md: unable to read release incident runbook link.'
        $indexReadFailed = $true
    }
    if (-not $indexReadFailed -and -not $indexLinked) {
        Add-Failure $Failures "docs/how-to/index.md: missing link to ../$Page."
    }
}

function Get-ComponentSection([string]$Text, [string]$Heading) {
    $start = $Text.IndexOf($Heading, [System.StringComparison]::Ordinal)
    if ($start -lt 0) { return '' }
    $remaining = $Text.Substring($start + $Heading.Length)
    $level = ([regex]::Match($Heading, '^#+')).Length
    $end = [regex]::Match($remaining, "(?m)^#{1,$level} ")
    if ($end.Success) { return $remaining.Substring(0, $end.Index) }
    return $remaining
}

function Get-ComponentNames([array]$Sources) {
    $componentTypes = @{}
    foreach ($name in @('ComponentBase', 'IComponent', 'FluxorComponent', 'LayoutComponentBase', 'ErrorBoundaryBase', 'ErrorBoundary')) { $componentTypes[$name] = $true }
    $components = @{}
    $declarations = @{}
    foreach ($source in $Sources) {
        if ($source.Name.EndsWith('.razor')) {
            $name = $source.Name.Split('.')[0]
            $components[$name] = $true
            $componentTypes[$name] = $true
            continue
        }
        $text = Get-Content -LiteralPath $source.FullName -Raw
        foreach ($declaration in [regex]::Matches($text, '(?m)^\s*(?:(?:public|internal|private|protected|abstract|sealed|partial|static|new)\s+)*(?<kind>class|interface)\s+(?<name>\w+)(?:<[^>{}]+>)?\s*(?:\([^{};]*\))?\s*(?::\s*(?<bases>[^{;]+))?[{;]')) {
            $bases = [regex]::Replace($declaration.Groups['bases'].Value, '(?s)\bwhere\b.*', '')
            while ($bases -match '<[^<>]*>') { $bases = [regex]::Replace($bases, '<[^<>]*>', '') }
            $name = $declaration.Groups['name'].Value
            $inheritedTypes = @($bases.Split(',') | Where-Object { -not [string]::IsNullOrWhiteSpace($_) } | ForEach-Object { $_.Trim().Split('.')[-1] })
            if ($declarations.ContainsKey($name)) { $inheritedTypes = @($declarations[$name].Bases) + $inheritedTypes }
            $declarations[$name] = @{
                IsClass = $declaration.Groups['kind'].Value -eq 'class'
                Bases = $inheritedTypes
            }
        }
    }
    do {
        $changed = $false
        foreach ($name in @($declarations.Keys)) {
            $declaration = $declarations[$name]
            if (-not $componentTypes.ContainsKey($name) -and @($declaration.Bases | Where-Object { $componentTypes.ContainsKey($_) }).Count -gt 0) {
                $componentTypes[$name] = $true
                $changed = $true
            }
            if ($declaration.IsClass -and $componentTypes.ContainsKey($name)) { $components[$name] = $true }
        }
    } while ($changed)
    return @($components.Keys | Sort-Object)
}

function Assert-ComponentDocumentation([System.Collections.Generic.List[string]]$Failures) {
    $inventoryPath = '_bmad-output/project-docs/component-inventory.md'
    $statusPath = '_bmad-output/contracts/fc-doc-component-documentation-2026-06-03.md'
    $inventory = (Get-Content -LiteralPath (Join-Path $RepoRoot $inventoryPath) -Raw) -split '## H. Current component documentation classifications' | Select-Object -Last 1
    $status = Get-Content -LiteralPath (Join-Path $RepoRoot $statusPath) -Raw
    $index = [regex]::Replace((Get-Content -LiteralPath (Join-Path $DocsRoot 'reference/components/index.md') -Raw), '<!--.*?(?:-->|\z)', '', [System.Text.RegularExpressions.RegexOptions]::Singleline)
    $toc = Get-Content -LiteralPath (Join-Path $DocsRoot 'toc.yml') -Raw
    $rows = @{}
    foreach ($row in [regex]::Matches($inventory, '(?m)^\| `(?<name>\w+)` \| (?<classification>[^|]+) \| `(?<page>docs/reference/components/[^`]+)` \|')) {
        $rows[$row.Groups['name'].Value] = @{ Classification = $row.Groups['classification'].Value.Trim(); Page = $row.Groups['page'].Value }
    }
    $componentRoot = Join-Path $RepoRoot 'src/Hexalith.FrontComposer.Shell/Components'
    $sources = @(Get-ChildItem -LiteralPath $componentRoot -Recurse -File | Where-Object { $_.Name.EndsWith('.cs') -or $_.Name.EndsWith('.razor') } | Sort-Object FullName)
    $names = @(Get-ComponentNames $sources)
    $contractSources = @($sources) + @(Get-ChildItem -LiteralPath (Join-Path $RepoRoot 'src/Hexalith.FrontComposer.Contracts') -Filter '*.cs' -Recurse -File | Where-Object { $_.FullName -notmatch '[/\\](bin|obj)[/\\]' }) +
        @(Get-ChildItem -LiteralPath (Join-Path $RepoRoot 'src/Hexalith.FrontComposer.Contracts.UI/Rendering') -Filter '*Context.cs' -File) +
        @(Get-Item -LiteralPath (Join-Path $RepoRoot 'src/Hexalith.FrontComposer.Shell/State/ProjectionConnection/ProjectionConnectionStatus.cs'))
    $contracts = @{}
    foreach ($source in $contractSources) {
        $text = Get-Content -LiteralPath $source.FullName -Raw
        foreach ($contract in [regex]::Matches($text, 'public (?:sealed )?class (?<name>\w+Context)(?:<|\s)|public enum (?<name>\w+State|ProjectionConnectionStatus)\b')) { $contracts[$contract.Groups['name'].Value] = $text }
    }
    $requiredContracts = @{}
    foreach ($name in $names) {
        if (-not $rows.ContainsKey($name) -or $rows[$name].Classification -notin @('adopter', 'infrastructure')) {
            Add-Failure $Failures "${inventoryPath}: unclassified component $name."
            continue
        }
        $row = $rows[$name]
        $path = Join-Path $RepoRoot $row.Page
        if (-not (Test-Path -LiteralPath $path)) {
            Add-Failure $Failures "$($row.Page): missing classified component page."
            continue
        }
        $page = Get-Content -LiteralPath $path -Raw
        if (-not $requiredContracts.ContainsKey($row.Page)) { $requiredContracts[$row.Page] = @{} }
        $sourceText = (@($sources | Where-Object { $_.Name.Split('.')[0] -eq $name } | ForEach-Object { Get-Content -LiteralPath $_.FullName -Raw }) -join "`n")
        foreach ($contract in $contracts.Keys) {
            if ([regex]::IsMatch($sourceText, '\b' + [regex]::Escape($contract) + '\b')) { $requiredContracts[$row.Page][$contract] = $true }
        }
        $parameters = Get-ComponentSection $page '## Parameters / slots'
        $typed = Get-ComponentSection $parameters ('### `' + $name + '`')
        if ($row.Classification -eq 'infrastructure' -and [string]::IsNullOrEmpty($typed)) { continue }
        if (-not [string]::IsNullOrEmpty($typed)) { $parameters = $typed }
        $actual = @{}
        if ([regex]::IsMatch($sourceText, '(?m)^@inherits\s+(?:Microsoft\.AspNetCore\.Components\.)?LayoutComponentBase\b')) { $actual['Body'] = 'RenderFragment?' }
        foreach ($parameter in [regex]::Matches($sourceText, '\[(?:global::)?(?:Microsoft\.AspNetCore\.Components\.)?Parameter(?:Attribute)?\b[^\]]*\](?:\s*\[[^\]]*\])*\s*public\s+(?<type>[^\r\n{]+?)\s+(?<name>\w+)\s*\{')) {
            $actual[$parameter.Groups['name'].Value] = $parameter.Groups['type'].Value.Trim()
        }
        foreach ($parameterName in @($actual.Keys | Sort-Object)) {
            $parameterType = $actual[$parameterName]
            $docRows = @($parameters -split "\r?\n" | Where-Object { $_.StartsWith('|') -and ($_ -split '\|')[1].Contains('`' + $parameterName + '`') })
            $documentedNames = @()
            $documentedTypes = @()
            if ($docRows.Count -gt 0) {
                $documentedNames = @([regex]::Matches(($docRows[0] -split '\|')[1], '`(\w+)`') | ForEach-Object { $_.Groups[1].Value })
                $documentedTypes = @([regex]::Matches(($docRows[0] -split '\|')[2], '`([^`]+)`') | ForEach-Object { $_.Groups[1].Value })
            }
            $parameterIndex = [array]::IndexOf($documentedNames, $parameterName)
            if ($parameterIndex -lt 0 -or $documentedNames.Count -ne $documentedTypes.Count -or $documentedTypes[$parameterIndex] -cne $parameterType) {
                Add-Failure $Failures "$($row.Page): $name.$parameterName missing or stale parameter/type."
            }
        }
        foreach ($parameter in [regex]::Matches($parameters, '(?m)^\| (?<names>[^|]+) \| (?<types>[^|]+) \|')) {
            foreach ($identifier in [regex]::Matches($parameter.Groups['names'].Value, '`(\w+)`')) {
                if (-not $actual.ContainsKey($identifier.Groups[1].Value)) {
                    Add-Failure $Failures "$($row.Page): $name has stale parameter $($identifier.Groups[1].Value)."
                }
            }
        }
    }
    foreach ($stale in @($rows.Keys | Where-Object { $names -notcontains $_ } | Sort-Object)) {
        Add-Failure $Failures "${inventoryPath}: stale component classification $stale."
    }
    foreach ($file in Get-ChildItem -LiteralPath (Join-Path $DocsRoot 'reference/components') -Filter '*.md' -File | Where-Object { $_.Name -ne 'index.md' } | Sort-Object Name) {
        $rel = ConvertTo-RepoPath $file.FullName
        $page = Get-Content -LiteralPath $file.FullName -Raw
        if (-not [regex]::IsMatch($index, '\[[^\]\r\n]+\]\(' + [regex]::Escape($file.Name) + '\)')) { Add-Failure $Failures "docs/reference/components/index.md: missing page $($file.Name)." }
        if (-not [regex]::IsMatch($toc, '(?m)^[ \t]*(?:-[ \t]+)?href:[ \t]+reference/components/' + [regex]::Escape($file.Name) + '[ \t]*(?:#.*)?\r?$')) { Add-Failure $Failures "docs/toc.yml: missing page $($file.Name)." }
        if (-not $status.Contains('`' + $rel + '` | authored')) { Add-Failure $Failures "${statusPath}: missing current authored status for $($file.Name)." }
        foreach ($section in @('Overview', 'Usage', 'Parameters / slots', 'Layout (FC-LYT)', 'Accessibility (FC-A11Y)', 'Localization (FC-L10N)', 'Related')) {
            if (-not $page.Contains('## ' + $section)) { Add-Failure $Failures "${rel}: missing FC-DOC section $section." }
        }
        if ($requiredContracts.ContainsKey($rel)) {
            foreach ($required in @($requiredContracts[$rel].Keys | Sort-Object)) {
                if (-not [regex]::IsMatch($page, '(?m)^### `' + [regex]::Escape($required) + '`\r?$')) { Add-Failure $Failures "${rel}: missing source-referenced contract section $required." }
            }
        }
        foreach ($heading in [regex]::Matches($page, '(?m)^### `(?<name>\w+Context)`')) {
            $name = $heading.Groups['name'].Value
            if (-not $contracts.ContainsKey($name)) { Add-Failure $Failures "${rel}: unresolved context $name."; continue }
            $source = $contracts[$name]
            $documented = Get-ComponentSection $page ('### `' + $name + '`')
            $expected = @{}
            foreach ($property in [regex]::Matches($source, 'public (?<type>[^\r\n]+?) (?<name>\w+) (?:\{\s*get;\s*(?:(?:(?:private|protected|internal)\s+)*(?:set|init);\s*)?\}|=>[^\r\n]+;)')) {
                $propertyName = $property.Groups['name'].Value
                $expected[$propertyName] = $true
                $docRows = @($documented -split "\r?\n" | Where-Object { $_.StartsWith('| `' + $propertyName + '` |') })
                if ($docRows.Count -eq 0 -or -not (($docRows[0] -split '\|')[2].Contains('`' + $property.Groups['type'].Value + '`'))) {
                    Add-Failure $Failures "${rel}: $name.$propertyName missing or stale context property/type."
                }
            }
            foreach ($property in [regex]::Matches($documented, '(?m)^\| `(\w+)` \|')) {
                if (-not $expected.ContainsKey($property.Groups[1].Value)) { Add-Failure $Failures "${rel}: $name has stale context property $($property.Groups[1].Value)." }
            }
        }
        foreach ($heading in [regex]::Matches($page, '(?m)^### `(?<name>\w+State|ProjectionConnectionStatus)`')) {
            $name = $heading.Groups['name'].Value
            if ($rows.ContainsKey($name)) { continue }
            if (-not $contracts.ContainsKey($name)) { Add-Failure $Failures "${rel}: unresolved state vocabulary $name."; continue }
            $stateSource = $contracts[$name]
            $expected = @([regex]::Matches($stateSource, '(?m)^    (\w+)(?=[\t ]*(?:=|,|\r?$))') | ForEach-Object { $_.Groups[1].Value } | Sort-Object)
            $actualStates = @([regex]::Matches((Get-ComponentSection $page ('### `' + $name + '`')), '(?m)^\| `(\w+)` \|') | ForEach-Object { $_.Groups[1].Value } | Sort-Object)
            if (($expected -join ',') -cne ($actualStates -join ',')) { Add-Failure $Failures "${rel}: $name state vocabulary differs from source." }
        }
    }
}

function Get-ApiItemsMissingSummaries {
    $missing = New-Object System.Collections.Generic.List[string]
    $apiRoot = Join-Path $DocsRoot 'reference/api'
    if (-not (Test-Path -LiteralPath $apiRoot)) {
        return $missing
    }

    foreach ($file in Get-ChildItem -Path $apiRoot -Filter '*.yml' -File) {
        $text = Get-Content -LiteralPath $file.FullName -Raw
        $items = [regex]::Matches($text, '(?ms)^- uid:\s*(?<uid>.+?)\r?\n(?<body>.*?)(?=^- uid:|\z)')
        foreach ($item in $items) {
            $uid = $item.Groups['uid'].Value.Trim()
            $body = $item.Groups['body'].Value
            $isPublicType = $uid.StartsWith('Hexalith.FrontComposer', [System.StringComparison]::Ordinal) -and
                $body -match '(?m)^\s+commentId:\s*T:' -and
                $body -match '(?m)^\s+type:\s*(Class|Struct|Interface|Enum|Delegate)\s*$'
            if (-not $isPublicType) {
                continue
            }

            $hasSummary = $body -match '(?m)^\s+summary:\s*(>-|\|-|\S+)' -and $body -notmatch '(?m)^\s+summary:\s*\[\]\s*$'
            if (-not $hasSummary) {
                $missing.Add($uid) | Out-Null
            }
        }
    }

    return $missing
}

function Assert-ApiSummaryBaseline([System.Collections.Generic.List[string]]$Failures) {
    $baselinePath = Join-Path $DocsRoot 'validation/api-summary-baseline.txt'
    if (-not (Test-Path -LiteralPath $baselinePath)) {
        Add-Failure $Failures 'docs/validation/api-summary-baseline.txt is missing.'
        return
    }

    $expected = @(Get-Content -LiteralPath $baselinePath | Where-Object { -not [string]::IsNullOrWhiteSpace($_) -and -not $_.StartsWith('#') } | Sort-Object -Unique)
    $actual = @(Get-ApiItemsMissingSummaries | Sort-Object -Unique)
    $expectedSet = @{}
    foreach ($uid in $expected) { $expectedSet[$uid] = $true }
    $actualSet = @{}
    foreach ($uid in $actual) { $actualSet[$uid] = $true }

    foreach ($uid in $actual) {
        if (-not $expectedSet.ContainsKey($uid)) {
            Add-Failure $Failures "API reference item '$uid' is missing a summary and is not in docs/validation/api-summary-baseline.txt."
        }
    }

    foreach ($uid in $expected) {
        if (-not $actualSet.ContainsKey($uid)) {
            Add-Failure $Failures "API summary baseline contains resolved or missing UID '$uid'; update docs/validation/api-summary-baseline.txt."
        }
    }
}

function Assert-Markers([string]$Path, [string]$Body, $Metadata, [System.Collections.Generic.List[string]]$Failures) {
    $rel = ConvertTo-RepoPath $Path
    $known = @(
        'hfc:narrative:start',
        'hfc:narrative:end',
        'hfc:reference:start',
        'hfc:reference:end',
        'story-9-5:narrative-start',
        'story-9-5:narrative-end',
        'story-9-5:metadata-start',
        'story-9-5:metadata-end'
    )

    $matches = [regex]::Matches($Body, '<!--\s*([^>]+?)\s*-->')
    $stack = New-Object System.Collections.Generic.Stack[string]
    $referenceRegions = New-Object System.Collections.Generic.List[string]
    foreach ($match in $matches) {
        $name = $match.Groups[1].Value.Trim()
        if ($name.StartsWith('hfc:') -or $name.StartsWith('story-9-5:')) {
            if ($known -notcontains $name) {
                Add-Failure $Failures "$rel unknown marker '$name'."
                continue
            }

            if ($name.EndsWith(':start') -or $name.EndsWith('-start')) {
                if ($stack.Count -gt 0) {
                    Add-Failure $Failures "$rel nested marker '$name' inside '$($stack.Peek())'."
                }

                $stack.Push($name)
            }
            elseif ($name.EndsWith(':end') -or $name.EndsWith('-end')) {
                if ($stack.Count -eq 0) {
                    Add-Failure $Failures "$rel unmatched marker '$name'."
                    continue
                }

                $start = $stack.Pop()
                $expected = if ($start.EndsWith(':start', [System.StringComparison]::Ordinal)) {
                    $start.Substring(0, $start.Length - 6) + ':end'
                }
                else {
                    $start.Substring(0, $start.Length - 6) + '-end'
                }
                if ($expected -ne $name) {
                    Add-Failure $Failures "$rel marker '$start' closed by '$name'."
                }
            }
        }
    }

    if ($stack.Count -gt 0) {
        Add-Failure $Failures "$rel marker '$($stack.Peek())' was not closed."
    }

    $requiresReference = ($Metadata.ContainsKey('mcpReference') -and $Metadata['mcpReference'] -eq 'true') -or $Body.Contains('hfc:reference:start')
    if ($requiresReference) {
        $regions = [regex]::Matches($Body, '(?s)<!--\s*hfc:reference:start\s*-->(.*?)<!--\s*hfc:reference:end\s*-->')
        if ($regions.Count -eq 0) {
            Add-Failure $Failures "$rel is marked as MCP/reference content but has no hfc:reference region."
        }

        foreach ($region in $regions) {
            $content = $region.Groups[1].Value.Trim()
            if ([string]::IsNullOrWhiteSpace($content)) {
                Add-Failure $Failures "$rel has an empty hfc:reference region."
            }
            else {
                $referenceRegions.Add($content) | Out-Null
            }
        }
    }

    return $referenceRegions
}

function Write-McpSlices([array]$Slices) {
    if (Test-Path -LiteralPath $McpSliceRoot) { Remove-Item -LiteralPath $McpSliceRoot -Recurse -Force }
    New-Item -ItemType Directory -Force -Path $McpSliceRoot | Out-Null
    $outputs = New-Object System.Collections.Generic.List[object]
    $seenOutputNames = @{}
    foreach ($slice in $Slices) {
        $source = $slice.Source
        $name = ($slice.Uid -replace '[^A-Za-z0-9_.-]', '-')
        if ([string]::IsNullOrWhiteSpace($name) -or $name -in @('.', '..')) {
            throw "MCP slice from $(ConvertTo-RepoPath $source) has unsafe generated name '$name'."
        }

        $key = $name.ToLowerInvariant()
        if ($seenOutputNames.ContainsKey($key)) {
            throw "MCP slice output collision for '$name.md' between $(ConvertTo-RepoPath $source) and $($seenOutputNames[$key])."
        }

        $seenOutputNames[$key] = ConvertTo-RepoPath $source
        $target = Join-Path $McpSliceRoot "$name.md"
        Set-Content -LiteralPath $target -Value $slice.Content -NoNewline
        $outputs.Add([ordered]@{
            source = ConvertTo-RepoPath $source
            output = ConvertTo-RepoPath $target
            sourceHash = Get-FileHashHex $source
            outputHash = Get-FileHashHex $target
        }) | Out-Null
    }

    return $outputs
}

function Invoke-Process([string]$FileName, [string[]]$Arguments, [string]$WorkingDirectory) {
    $psi = [System.Diagnostics.ProcessStartInfo]::new()
    $psi.FileName = $FileName
    foreach ($arg in $Arguments) { $psi.ArgumentList.Add($arg) }
    $psi.WorkingDirectory = $WorkingDirectory
    $psi.RedirectStandardOutput = $true
    $psi.RedirectStandardError = $true
    $process = [System.Diagnostics.Process]::Start($psi)
    $stdoutTask = $process.StandardOutput.ReadToEndAsync()
    $stderrTask = $process.StandardError.ReadToEndAsync()
    $process.WaitForExit()
    $stdout = $stdoutTask.GetAwaiter().GetResult()
    $stderr = $stderrTask.GetAwaiter().GetResult()
    if ($process.ExitCode -ne 0) {
        throw "Command failed ($FileName $($Arguments -join ' '))`n$stdout`n$stderr"
    }

    return ($stdout + $stderr)
}

function Build-DocsSite([string]$RepoRoot, [System.Collections.Generic.List[string]]$Failures, [string]$DocfxHost) {
    $siteRoot = Join-Path $RepoRoot 'docs/_site'
    $runbook = 'release-incident-response.html'
    $tocJson = 'toc.json'
    $navigation = [ordered]@{
        'toc.html' = "//div[@id='toc']/ul/li[a[normalize-space(.)='How-to']]/ul/li/a[@href][normalize-space(.)!='']"
        'how-to/index.html' = "//article[@data-uid]//a[@href][normalize-space(.)!='']"
    }
    # A page or navigation file left over from an earlier build must not satisfy the publication check.
    foreach ($relative in @($runbook, $tocJson) + @($navigation.Keys)) {
        $path = Join-Path $siteRoot $relative
        if (Test-Path -LiteralPath $path -PathType Leaf) { Remove-Item -LiteralPath $path -Force }
    }

    Invoke-Process 'dotnet' @($docfxHost, 'build', 'docs/docfx.json') $RepoRoot | Out-Null
    $runbookPath = Join-Path $siteRoot $runbook
    if (-not (Test-Path -LiteralPath $runbookPath -PathType Leaf) -or (Get-Item -LiteralPath $runbookPath).Length -le 0) {
        Add-Failure $Failures "docs/_site/$runbook was not generated."
    }

    # Resolve links as if the site were deployed under a repository subdirectory.
    $siteUri = [uri]'https://docs.invalid/FrontComposer/'
    $target = [uri]::new($siteUri, $runbook)
    $tocJsonPath = Join-Path $siteRoot $tocJson
    if (-not (Test-Path -LiteralPath $tocJsonPath -PathType Leaf)) {
        Add-Failure $Failures "docs/_site/$tocJson was not generated."
    }
    else {
        $tocJsonLinked = $false
        $tocJsonParseFailed = $false
        try {
            $tocData = [System.IO.File]::ReadAllText($tocJsonPath, [System.Text.Encoding]::UTF8) | ConvertFrom-Json -AsHashtable
            $tocSource = [uri]::new($siteUri, $tocJson)
            if ($tocData -is [System.Collections.IDictionary] -and $tocData.ContainsKey('items') -and $tocData['items'] -is [System.Collections.IList]) {
                foreach ($section in $tocData['items']) {
                    if ($section -isnot [System.Collections.IDictionary] -or
                        -not $section.ContainsKey('name') -or $section['name'] -isnot [string] -or $section['name'] -cne 'How-to' -or
                        -not $section.ContainsKey('items') -or $section['items'] -isnot [System.Collections.IList]) {
                        continue
                    }
                    foreach ($entry in $section['items']) {
                        if ($entry -isnot [System.Collections.IDictionary] -or
                            -not $entry.ContainsKey('name') -or $entry['name'] -isnot [string] -or [string]::IsNullOrWhiteSpace($entry['name']) -or
                            -not $entry.ContainsKey('href') -or $entry['href'] -isnot [string]) {
                            continue
                        }
                        $url = $null
                        if ([uri]::TryCreate($tocSource, $entry['href'], [ref]$url) -and $url.GetLeftPart([UriPartial]::Path) -ceq $target.AbsoluteUri) {
                            $tocJsonLinked = $true
                            break
                        }
                    }
                    if ($tocJsonLinked) { break }
                }
            }
        }
        catch {
            Add-Failure $Failures "docs/_site/$tocJson could not be parsed."
            $tocJsonParseFailed = $true
        }
        if (-not $tocJsonParseFailed -and -not $tocJsonLinked) {
            Add-Failure $Failures "docs/_site/$tocJson is missing a link to $runbook."
        }
    }

    try {
        Import-DocFxAssembly 'HtmlAgilityPack.dll' $RepoRoot
    }
    catch {
        Add-Failure $Failures 'Pinned DocFX HTML parser is unavailable; run dotnet restore Hexalith.FrontComposer.slnx.'
        return
    }
    foreach ($relative in $navigation.Keys) {
        $path = Join-Path $siteRoot $relative
        if (-not (Test-Path -LiteralPath $path -PathType Leaf)) {
            Add-Failure $Failures "docs/_site/$relative was not generated."
            continue
        }

        $html = [HtmlAgilityPack.HtmlDocument]::new()
        $html.Load($path, [System.Text.Encoding]::UTF8)
        $source = [uri]::new($siteUri, $relative)
        $linked = $false
        $visible = '[not(ancestor-or-self::*[@hidden or self::template or self::noscript])]'
        $anchors = $html.DocumentNode.SelectNodes($navigation[$relative] + $visible)
        if ($null -ne $anchors) {
            foreach ($anchor in $anchors) {
                $href = [System.Net.WebUtility]::HtmlDecode($anchor.GetAttributeValue('href', ''))
                $url = $null
                if ([uri]::TryCreate($source, $href, [ref]$url) -and $url.GetLeftPart([UriPartial]::Path) -ceq $target.AbsoluteUri) {
                    $linked = $true
                    break
                }
            }
        }
        if (-not $linked) { Add-Failure $Failures "docs/_site/$relative is missing a link to $runbook." }
    }
}

function Prepare-DocFxReferences {
    # Resolve package/project dependencies from the pinned SDK/catalog. DocFx resolves each
    # assembly's framework itself; a netstandard input can select an older installed runtime
    # than a net10 input. Adding SDK facades or one runtime's assemblies to every input mixes
    # core libraries and makes Roslyn lose predefined types such as System.Object.
    $config = Get-Content -LiteralPath (Join-Path $DocsRoot 'docfx.json') -Raw | ConvertFrom-Json
    $inputs = New-Object System.Collections.Generic.List[object]
    foreach ($metadata in $config.metadata) {
        foreach ($source in $metadata.src) {
            $sourceRoot = [System.IO.Path]::GetFullPath((Join-Path $DocsRoot $source.src))
            foreach ($file in $source.files) {
                $normalized = $file.Replace('\', '/')
                if ($normalized -notmatch '^(?<project>.+)/bin/(?<configuration>[^/]+)/(?<framework>[^/]+)/(?<assembly>[^/]+)\.dll$') {
                    throw "Cannot resolve DocFx assembly references for input '$file'."
                }
                $inputs.Add([pscustomobject]@{
                    Index = $inputs.Count
                    Project = Join-Path $sourceRoot "$($Matches.project)/$($Matches.assembly).csproj"
                    Configuration = $Matches.configuration
                    Framework = $Matches.framework
                }) | Out-Null
            }
        }
    }

    $repoRootValue = $RepoRoot
    $resolvedBatches = @($inputs | ForEach-Object -ThrottleLimit 4 -Parallel {
        $item = $_
        $start = [System.Diagnostics.ProcessStartInfo]::new('dotnet')
        $start.WorkingDirectory = $using:repoRootValue
        $start.RedirectStandardOutput = $true
        $start.RedirectStandardError = $true
        $start.UseShellExecute = $false
        foreach ($arg in @(
            'msbuild', $item.Project, '-target:ResolveReferences', '-getItem:ReferencePath',
            "-property:Configuration=$($item.Configuration)", "-property:TargetFramework=$($item.Framework)",
            '-property:BuildProjectReferences=false', '-maxcpucount:1', '-nodeReuse:false'
        )) {
            $start.ArgumentList.Add($arg) | Out-Null
        }
        $proc = [System.Diagnostics.Process]::Start($start)
        $stdoutTask = $proc.StandardOutput.ReadToEndAsync()
        $stderrTask = $proc.StandardError.ReadToEndAsync()
        $proc.WaitForExit()
        $stdout = $stdoutTask.GetAwaiter().GetResult()
        $stderr = $stderrTask.GetAwaiter().GetResult()
        if ($proc.ExitCode -ne 0) {
            throw "Command failed ($($proc.ExitCode)): dotnet msbuild $($item.Project)`n$stdout`n$stderr"
        }
        [pscustomobject]@{
            Index = $item.Index
            Resolved = ($stdout | ConvertFrom-Json)
        }
    } | Sort-Object Index)

    $references = @{}
    foreach ($batch in $resolvedBatches) {
        foreach ($reference in $batch.Resolved.Items.ReferencePath) {
            $frameworkReference = $reference.PSObject.Properties['FrameworkReferenceName']
            $packageId = $reference.PSObject.Properties['NuGetPackageId']
            if (($frameworkReference -and -not [string]::IsNullOrWhiteSpace($frameworkReference.Value)) -or
                ($packageId -and $packageId.Value -eq 'NETStandard.Library')) {
                continue
            }
            $path = [string]$reference.Identity
            $identity = [System.Reflection.AssemblyName]::GetAssemblyName($path)
            $name = [System.IO.Path]::GetFileName($path)
            if (-not $references.ContainsKey($name) -or $identity.Version -gt $references[$name].Identity.Version) {
                $references[$name] = @{ Path = $path; Identity = $identity }
            }
        }
    }
    if ($references.Count -eq 0) {
        throw 'DocFx reference resolution did not produce package or project references.'
    }
    $referenceRoot = Join-Path $ArtifactsRoot 'api-references'
    if (Test-Path -LiteralPath $referenceRoot) { Remove-Item -LiteralPath $referenceRoot -Recurse -Force }
    New-Item -ItemType Directory -Path $referenceRoot -Force | Out-Null
    foreach ($name in ($references.Keys | Sort-Object)) {
        Copy-Item -LiteralPath $references[$name].Path -Destination (Join-Path $referenceRoot $name)
    }
}

function Test-Snippets([array]$ContentFiles, [System.Collections.Generic.List[string]]$Failures) {
    if ($SkipSnippetBuild) { return @() }

    if (Test-Path -LiteralPath $SnippetRoot) { Remove-Item -LiteralPath $SnippetRoot -Recurse -Force }
    New-Item -ItemType Directory -Force -Path $SnippetRoot | Out-Null
    $jobs = New-Object System.Collections.Generic.List[object]
    $index = 0

    $requiredReleaseLibs = @(
        'src/Hexalith.FrontComposer.Contracts/bin/Release/net11.0/Hexalith.FrontComposer.Contracts.dll',
        'src/Hexalith.FrontComposer.Contracts.UI/bin/Release/net11.0/Hexalith.FrontComposer.Contracts.UI.dll',
        'src/Hexalith.FrontComposer.Shell/bin/Release/net11.0/Hexalith.FrontComposer.Shell.dll',
        'src/Hexalith.FrontComposer.Testing/bin/Release/net11.0/Hexalith.FrontComposer.Testing.dll'
    )

    foreach ($file in $ContentFiles) {
        $text = Get-Content -LiteralPath $file -Raw
        $rel = ConvertTo-RepoPath $file
        $fences = [regex]::Matches($text, '(?ms)^```csharp(?<attrs>[^\r\n]*)\r?\n(?<code>.*?)^```')
        foreach ($fence in $fences) {
            $attrs = $fence.Groups['attrs'].Value.Trim()
            $code = $fence.Groups['code'].Value
            if ($attrs -match '\bno-compile\b') {
                if ($attrs -notmatch '\breason=') {
                    Add-Failure $Failures "$rel has no-compile csharp snippet without a reason."
                }
            }
            elseif ($attrs -match '\bcompile\b') {
                $index++
                $dir = Join-Path $SnippetRoot ("snippet-{0:D3}" -f $index)
                New-Item -ItemType Directory -Force -Path $dir | Out-Null
                $snippetFile = Join-Path $dir 'Snippet.cs'
                Set-Content -LiteralPath $snippetFile -Value $code
                $jobs.Add([pscustomobject]@{
                    Source = $rel
                    Snippet = $index
                    Directory = $dir
                    SnippetFile = $snippetFile
                }) | Out-Null
            }
            else {
                Add-Failure $Failures "$rel has csharp snippet without compile or no-compile reason."
            }

            $unsafe = Test-UnsafeText $code
            if ($unsafe) {
                Add-Failure $Failures "$rel snippet rejected for $unsafe."
            }
        }
    }

    if ($jobs.Count -eq 0) { return @() }

    if ($NoBuild) {
        $missingLibs = @($requiredReleaseLibs | Where-Object { -not (Test-Path -LiteralPath (Join-Path $RepoRoot $_) -PathType Leaf) })
        if ($missingLibs.Count -gt 0) {
            throw "Required Release snippet reference assemblies are missing while -NoBuild was requested: $($missingLibs -join ', ')"
        }
    }
    elseif ($SkipDocFx) {
        # When -SkipDocFx skips the solution build above, always refresh the referenced Release
        # libraries once so parallel snippet workers never compile against stale DLLs on disk.
        foreach ($libProj in @(
            'src/Hexalith.FrontComposer.Contracts/Hexalith.FrontComposer.Contracts.csproj',
            'src/Hexalith.FrontComposer.Contracts.UI/Hexalith.FrontComposer.Contracts.UI.csproj',
            'src/Hexalith.FrontComposer.Shell/Hexalith.FrontComposer.Shell.csproj',
            'src/Hexalith.FrontComposer.Testing/Hexalith.FrontComposer.Testing.csproj'
        )) {
            Invoke-Process 'dotnet' @('build', $libProj, '--configuration', 'Release', '--nologo', '-v:minimal') $RepoRoot | Out-Null
        }
    }
    else {
        $missingLibs = @($requiredReleaseLibs | Where-Object { -not (Test-Path -LiteralPath (Join-Path $RepoRoot $_) -PathType Leaf) })
        if ($missingLibs.Count -gt 0) {
            throw "Required Release snippet reference assemblies were not produced by the solution build: $($missingLibs -join ', ')"
        }
    }

    $workersRoot = Join-Path $SnippetRoot '_workers'
    New-Item -ItemType Directory -Force -Path $workersRoot | Out-Null
    $workerCount = [Math]::Min(4, $jobs.Count)
    $buckets = for ($w = 0; $w -lt $workerCount; $w++) {
        [pscustomobject]@{
            WorkerDir = Join-Path $workersRoot ("worker-{0}" -f $w)
            Jobs = [System.Collections.Generic.List[object]]::new()
        }
    }
    for ($i = 0; $i -lt $jobs.Count; $i++) {
        $buckets[$i % $workerCount].Jobs.Add($jobs[$i]) | Out-Null
    }

    $contractsProj = Join-Path $RepoRoot 'src/Hexalith.FrontComposer.Contracts/Hexalith.FrontComposer.Contracts.csproj'
    $shellProj = Join-Path $RepoRoot 'src/Hexalith.FrontComposer.Shell/Hexalith.FrontComposer.Shell.csproj'
    $testingProj = Join-Path $RepoRoot 'src/Hexalith.FrontComposer.Testing/Hexalith.FrontComposer.Testing.csproj'
    $workerCsproj = @"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net11.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <IsPackable>false</IsPackable>
    <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
    <EnableDefaultCompileItems>false</EnableDefaultCompileItems>
  </PropertyGroup>
  <ItemGroup>
    <Compile Include="`$(SnippetSourceFile)" Condition="'`$(SnippetSourceFile)' != ''" />
  </ItemGroup>
  <ItemGroup>
    <ProjectReference Include="$contractsProj" />
    <ProjectReference Include="$shellProj" />
    <ProjectReference Include="$testingProj" />
  </ItemGroup>
  <ItemGroup>
    <FrameworkReference Include="Microsoft.AspNetCore.App" />
  </ItemGroup>
</Project>
"@

    try {
        $outcomes = @($buckets | ForEach-Object -ThrottleLimit 4 -Parallel {
            $bucket = $_
            New-Item -ItemType Directory -Force -Path $bucket.WorkerDir | Out-Null
            Set-Content -LiteralPath (Join-Path $bucket.WorkerDir 'Snippet.csproj') -Value $using:workerCsproj

            $runDotnet = {
                param([string[]]$Arguments)
                $start = [System.Diagnostics.ProcessStartInfo]::new('dotnet')
                $start.WorkingDirectory = $bucket.WorkerDir
                $start.RedirectStandardOutput = $true
                $start.RedirectStandardError = $true
                $start.UseShellExecute = $false
                foreach ($arg in $Arguments) {
                    $start.ArgumentList.Add($arg) | Out-Null
                }
                $proc = [System.Diagnostics.Process]::Start($start)
                $stdoutTask = $proc.StandardOutput.ReadToEndAsync()
                $stderrTask = $proc.StandardError.ReadToEndAsync()
                $proc.WaitForExit()
                $stdout = $stdoutTask.GetAwaiter().GetResult()
                $stderr = $stderrTask.GetAwaiter().GetResult()
                [pscustomobject]@{
                    ExitCode = $proc.ExitCode
                    Output = ($stdout + "`n" + $stderr).Trim()
                }
            }

            # Avoid writing to referenced src/*/obj/ caches across parallel snippet workers
            # or concurrent CI builds (Contracts netstandard2.0, Shell StaticWebAssets cache).
            $restore = & $runDotnet @('restore', 'Snippet.csproj', '--nologo', '-v:minimal', '-p:Configuration=Release', '-p:RestoreRecursive=false')
            foreach ($job in $bucket.Jobs) {
                if ($restore.ExitCode -ne 0) {
                    [pscustomobject]@{
                        Source = $job.Source
                        Snippet = $job.Snippet
                        ExitCode = $restore.ExitCode
                        Output = $restore.Output
                    }
                    continue
                }
                $build = & $runDotnet @(
                    'build', 'Snippet.csproj', '--configuration', 'Release', '--no-restore', '--no-incremental',
                    '--nologo', '-v:minimal', '-p:BuildProjectReferences=false',
                    '-p:StaticWebAssetsCacheDefineStaticWebAssetsEnabled=false',
                    "-p:SnippetSourceFile=$($job.SnippetFile)"
                )
                [pscustomobject]@{
                    Source = $job.Source
                    Snippet = $job.Snippet
                    ExitCode = $build.ExitCode
                    Output = $build.Output
                }
            }
        } | Sort-Object Snippet)
    }
    finally {
        if (Test-Path -LiteralPath $workersRoot) {
            Remove-Item -LiteralPath $workersRoot -Recurse -Force -ErrorAction SilentlyContinue
        }
    }

    $results = New-Object System.Collections.Generic.List[object]
    foreach ($outcome in $outcomes) {
        if ($outcome.ExitCode -eq 0) {
            $results.Add([ordered]@{ source = $outcome.Source; snippet = $outcome.Snippet; result = 'passed' }) | Out-Null
        }
        else {
            Add-Failure $Failures "$($outcome.Source) compile snippet $($outcome.Snippet) failed: Command failed ($($outcome.ExitCode)): dotnet build Snippet.csproj`n$($outcome.Output)"
        }
    }

    return $results
}

New-Item -ItemType Directory -Force -Path $ArtifactsRoot | Out-Null
$docfxHost = Join-Path $RepoRoot 'eng/docfx/bin/Release/net11.0/FrontComposer.Docfx.dll'
if (-not $SkipDocFx) {
    if ($NoBuild) {
        if (-not (Test-Path -LiteralPath $docfxHost -PathType Leaf)) {
            throw "DocFX host binary is missing at '$docfxHost' while -NoBuild was requested."
        }
    }
    else {
        Invoke-Process 'dotnet' @('build', 'Hexalith.FrontComposer.slnx', '--configuration', 'Release') $RepoRoot | Out-Null
    }
}

$failures = New-Object System.Collections.Generic.List[string]
$contentFiles = @(Get-ContentFiles | Sort-Object -Unique)

$requiredFrontMatter = @('title', 'description', 'genre', 'audience', 'ownerStory', 'status', 'reviewed')
$allowedGenres = @('tutorial', 'how-to', 'reference', 'concept')
$allowedAudiences = @('adopter', 'framework-contributor', 'agent', 'operator')
$uids = @{}
$slugs = @{}
$mcpSlices = New-Object System.Collections.Generic.List[object]

foreach ($file in $contentFiles) {
    $rel = ConvertTo-RepoPath $file
    $parsed = Get-FrontMatter $file
    if (-not $parsed.HasFrontMatter) {
        Add-Failure $failures "$rel is missing YAML front matter."
        continue
    }

    foreach ($field in $requiredFrontMatter) {
        if (-not $parsed.Metadata.Contains($field) -or [string]::IsNullOrWhiteSpace([string]$parsed.Metadata[$field])) {
            Add-Failure $failures "$rel is missing required front matter '$field'."
        }
    }

    if (-not ($parsed.Metadata.Contains('uid') -or $parsed.Metadata.Contains('slug'))) {
        Add-Failure $failures "$rel must declare a stable uid or slug."
    }

    if ($parsed.Metadata.Contains('genre') -and $allowedGenres -notcontains $parsed.Metadata['genre']) {
        Add-Failure $failures "$rel has invalid genre '$($parsed.Metadata['genre'])'."
    }

    if ($parsed.Metadata.Contains('audience') -and $allowedAudiences -notcontains $parsed.Metadata['audience']) {
        Add-Failure $failures "$rel has invalid audience '$($parsed.Metadata['audience'])'."
    }

    if ($parsed.Metadata.Contains('status') -and $parsed.Metadata['status'] -eq 'placeholder') {
        foreach ($field in @('placeholderReason', 'deferredOwner', 'expiresAfterStory')) {
            if (-not $parsed.Metadata.Contains($field)) {
                Add-Failure $failures "$rel placeholder is missing '$field'."
            }
        }
    }

    foreach ($key in @('uid', 'slug')) {
        if ($parsed.Metadata.Contains($key)) {
            $canonical = Normalize-Identity ([string]$parsed.Metadata[$key])
            $map = if ($key -eq 'uid') { $uids } else { $slugs }
            if ($map.ContainsKey($canonical)) {
                Add-Failure $failures "$rel $key collides with $($map[$canonical]) after canonicalization."
            }
            else {
                $map[$canonical] = $rel
            }
        }
    }

    $unsafeBody = Test-UnsafeText $parsed.Body
    if ($unsafeBody) {
        Add-Failure $failures "$rel body rejected for $unsafeBody."
    }

    $regions = @(Assert-Markers $file $parsed.Body $parsed.Metadata $failures)
    if ($regions.Count -gt 0) {
        $mcpSlices.Add([ordered]@{
            Source = $file
            Uid = if ($parsed.Metadata.Contains('uid')) { $parsed.Metadata['uid'] } else { [System.IO.Path]::GetFileNameWithoutExtension($file) }
            Content = ($regions -join "`n`n")
        }) | Out-Null
    }
}

$toc = Join-Path $DocsRoot 'toc.yml'
if (-not (Test-Path -LiteralPath $toc)) {
    Add-Failure $failures 'docs/toc.yml is missing.'
}
else {
    $tocLines = @(Get-Content -LiteralPath $toc)
    $topLevelNames = @()
    foreach ($line in $tocLines) {
        if ($line -match '^- name:\s*(.+?)\s*$') {
            $topLevelNames += $Matches[1]
        }
    }

    $expectedTopLevelNames = @('Tutorials', 'How-to', 'Reference', 'Concepts')
    if ($topLevelNames.Count -ne $expectedTopLevelNames.Count) {
        Add-Failure $failures "docs/toc.yml must have exactly four top-level Diataxis entries: $($expectedTopLevelNames -join ', ')."
    }

    for ($i = 0; $i -lt $expectedTopLevelNames.Count -and $i -lt $topLevelNames.Count; $i++) {
        if ($topLevelNames[$i] -ne $expectedTopLevelNames[$i]) {
            Add-Failure $failures "docs/toc.yml top-level entry $($i + 1) must be '$($expectedTopLevelNames[$i])', got '$($topLevelNames[$i])'."
        }
    }
}

Assert-FluentContingencyParity $RepoRoot $failures
Assert-FluentContingencyPublication $failures
Assert-ReleaseIncidentRunbookPublication $failures
Assert-ComponentDocumentation $failures

$registryPath = Join-Path $DocsRoot 'diagnostics/diagnostic-registry.json'
if (-not (Test-Path -LiteralPath $registryPath)) {
    Add-Failure $failures 'docs/diagnostics/diagnostic-registry.json is missing.'
}
else {
    $registry = Get-Content -LiteralPath $registryPath -Raw | ConvertFrom-Json
    foreach ($policy in @('messageTemplatePolicy', 'docsStubProsePolicy')) {
        if ($registry.PSObject.Properties.Name -contains $policy -and [string]$registry.PSObject.Properties[$policy].Value -match 'placeholder|pending-authoring') {
            Add-Failure $failures "docs/diagnostics/diagnostic-registry.json $policy still describes placeholder diagnostic authoring."
        }
    }

    foreach ($diagnostic in $registry.diagnostics) {
        if ($diagnostic.lifecycle -in @('active', 'reserved', 'deprecated')) {
            $page = Resolve-DiagnosticPagePath $diagnostic $failures
            if ($null -eq $page) {
                continue
            }

            if (-not (Test-Path -LiteralPath $page)) {
                Add-Failure $failures "Diagnostic $($diagnostic.id) is missing page $($diagnostic.docsSlug).md."
                continue
            }

            Assert-DiagnosticCompleteness $page $diagnostic.id $failures
        }
    }
}

$tocText = if (Test-Path -LiteralPath $toc) { Get-Content -LiteralPath $toc -Raw } else { $null }
foreach ($migration in Get-ChildItem -Path (Join-Path $DocsRoot 'migrations') -Filter '*.md' -File) {
    if ($migration.Name -eq 'index.md') { continue }
    if ($null -ne $tocText -and -not [regex]::IsMatch($tocText, '(?m)^[ \t]*(?:-[ \t]+)?href:[ \t]+migrations/' + [regex]::Escape($migration.Name) + '[ \t]*(?:#.*)?\r?$')) {
        Add-Failure $failures "docs/toc.yml: missing migration guide $($migration.Name)."
    }
    $front = (Get-FrontMatter $migration.FullName).Metadata
    foreach ($field in @('fromVersion', 'toVersion', 'diagnosticId', 'ownerStory', 'skillCorpusImpact', 'codeFixAvailable', 'migrationMode')) {
        if (-not $front.Contains($field)) {
            Add-Failure $failures "$(ConvertTo-RepoPath $migration.FullName) migration guide is missing '$field'."
        }
    }

    Assert-MigrationCompleteness $migration.FullName $failures
}

Assert-MigrationParity (Join-Path $DocsRoot 'migrations') (Join-Path $RepoRoot 'src/Hexalith.FrontComposer.Cli/MigrationCatalog.cs') $failures

$submodules = @()
$gitmodules = Join-Path $RepoRoot '.gitmodules'
if (Test-Path -LiteralPath $gitmodules) {
    $moduleText = Get-Content -LiteralPath $gitmodules -Raw
    foreach ($match in [regex]::Matches($moduleText, '(?m)^\s*path\s*=\s*(.+?)\s*$')) {
        $submodules += $match.Groups[1].Value.Trim().Replace('\', '/')
    }
}

foreach ($file in $contentFiles) {
    $rel = ConvertTo-RepoPath $file
    foreach ($submodule in $submodules) {
        if ($rel.StartsWith("$submodule/", [System.StringComparison]::Ordinal)) {
            Add-Failure $failures "$rel is inside root submodule $submodule and cannot be a docs input."
        }
    }
}

$snippetResults = @(Test-Snippets $contentFiles $failures)
$mcpOutputs = @(Write-McpSlices $mcpSlices)

$docfxOutput = $null
if (-not $SkipDocFx) {
    Prepare-DocFxReferences
    $apiMetadataRoot = Join-Path $DocsRoot 'reference/api'
    $apiMetadataBackup = Join-Path ([System.IO.Path]::GetTempPath()) "frontcomposer-docfx-api-$([Guid]::NewGuid().ToString('N'))"
    New-Item -ItemType Directory -Path $apiMetadataBackup | Out-Null
    try {
        Get-ChildItem -Path $apiMetadataRoot -Filter '*.yml' -File -ErrorAction SilentlyContinue |
            Copy-Item -Destination $apiMetadataBackup -Force
        $apiManifestPath = Join-Path $apiMetadataRoot '.manifest'
        if (Test-Path -LiteralPath $apiManifestPath) {
            Copy-Item -LiteralPath $apiManifestPath -Destination $apiMetadataBackup -Force
        }

        Get-ChildItem -Path $apiMetadataRoot -Filter '*.yml' -File -ErrorAction SilentlyContinue |
            Remove-Item -Force
        Remove-Item -LiteralPath $apiManifestPath -Force -ErrorAction SilentlyContinue
        Invoke-Process 'dotnet' @($docfxHost, 'metadata', 'docs/docfx.json') $RepoRoot | Out-Null
    }
    catch {
        Get-ChildItem -Path $apiMetadataRoot -Filter '*.yml' -File -ErrorAction SilentlyContinue |
            Remove-Item -Force
        Remove-Item -LiteralPath (Join-Path $apiMetadataRoot '.manifest') -Force -ErrorAction SilentlyContinue
        Get-ChildItem -Path $apiMetadataBackup -File -ErrorAction SilentlyContinue |
            Copy-Item -Destination $apiMetadataRoot -Force
        throw
    }
    finally {
        Remove-Item -LiteralPath $apiMetadataBackup -Recurse -Force -ErrorAction SilentlyContinue
    }

    Assert-ApiSummaryBaseline $failures
    Build-DocsSite $RepoRoot $failures $docfxHost
    $docfxOutput = 'docs/_site'
}

$producerInputs = @(
    @{ story = '8-5-skill-corpus-and-build-time-agent-support'; path = 'docs/skills/frontcomposer/index.md' },
    @{ story = '9-1-build-time-drift-detection'; path = 'docs/diagnostics/samples/registry-drift-report.json' },
    @{ story = '9-2-cli-inspection-and-migration-tools'; path = 'docs/migrations/9.1-to-9.2.md' },
    @{ story = '9-3-ide-parity-and-developer-experience'; path = 'docs/ide-parity-matrix.md' },
    @{ story = '9-4-diagnostic-id-system-and-deprecation-policy'; path = 'docs/diagnostics/diagnostic-registry.json' }
)

$expectedProducerFingerprintPath = Join-Path $DocsRoot 'validation/producer-fingerprints.json'
$expectedProducerFingerprints = @{}
if (-not (Test-Path -LiteralPath $expectedProducerFingerprintPath)) {
    Add-Failure $failures 'docs/validation/producer-fingerprints.json is missing.'
}
else {
    $expectedProducerData = Get-Content -LiteralPath $expectedProducerFingerprintPath -Raw | ConvertFrom-Json
    foreach ($expected in $expectedProducerData.producers) {
        $expectedProducerFingerprints[[string]$expected.path] = [pscustomobject]@{
            story = [string]$expected.story
            sha256 = [string]$expected.sha256
        }
    }
}

$producerFingerprints = @()
foreach ($input in $producerInputs) {
    $full = Join-Path $RepoRoot $input.path
    $actualHash = Get-FileHashHex $full
    $producerFingerprints += [ordered]@{
        story = $input.story
        path = $input.path
        exists = Test-Path -LiteralPath $full
        sha256 = $actualHash
        placeholderAllowed = $false
    }

    if (-not (Test-Path -LiteralPath $full)) {
        Add-Failure $failures "Producer artifact missing for $($input.story): $($input.path)."
    }
    elseif (-not $expectedProducerFingerprints.ContainsKey($input.path)) {
        Add-Failure $failures "Producer fingerprint baseline missing for $($input.story): $($input.path)."
    }
    else {
        $expected = $expectedProducerFingerprints[$input.path]
        if ($expected.story -ne $input.story) {
            Add-Failure $failures "Producer fingerprint baseline story mismatch for $($input.path): expected $($input.story), got $($expected.story)."
        }

        if ($expected.sha256 -ne $actualHash) {
            Add-Failure $failures "Producer artifact stale for $($input.story): $($input.path). Expected $($expected.sha256), actual $actualHash."
        }
    }
}

$toolVersions = [ordered]@{
    dotnet = (Invoke-Process 'dotnet' @('--version') $RepoRoot).Trim()
    docfx = if ($SkipDocFx) { 'skipped' } else { (Invoke-Process 'dotnet' @($docfxHost, '--version') $RepoRoot).Trim() }
}

$manifest = [ordered]@{
    schemaVersion = '1.0'
    generatedAt = '2026-05-10T00:00:00Z'
    validationCommand = 'pwsh ./eng/validate-docs.ps1'
    toolVersions = $toolVersions
    inputRoots = @('docs/index.md', 'docs/fluent-ui-v5-contingency.md', 'docs/release-incident-response.md', 'docs/tutorials', 'docs/how-to', 'docs/reference', 'docs/concepts', 'docs/diagnostics', 'docs/migrations', 'docs/validation/producer-fingerprints.json', 'docs/validation/api-summary-baseline.txt')
    producerFingerprints = $producerFingerprints
    generatedOutputRoots = @($docfxOutput, 'artifacts/docs/mcp-reference', 'artifacts/docs/snippets', $(if (-not $SkipDocFx) { 'artifacts/docs/api-references' })) | Where-Object { $_ }
    mcpReferenceSlices = $mcpOutputs
    snippetResults = $snippetResults
    acceptedPlaceholders = @()
    blockingFailures = $failures
}

$json = $manifest | ConvertTo-Json -Depth 20
Set-Content -LiteralPath $ManifestPath -Value $json

if ($failures.Count -gt 0) {
    $message = "Docs validation failed with $($failures.Count) issue(s):`n - " + ($failures -join "`n - ")
    [Console]::Error.WriteLine($message)
    exit 1
}

Write-Host "Docs validation passed. Evidence manifest: $(ConvertTo-RepoPath $ManifestPath)"
