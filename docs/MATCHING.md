# Matching and input rules

## Inputs

Text input splits on CRLF, LF, CR and tabs, including trailing and consecutive separators. Excel column pastes use the same parser; multiple tab-separated columns are flattened in input order. Programmatic collections contain one term per string; embedded tabs/newlines there are literal. Null strings are empty entries.

Trim leading/trailing whitespace only; preserve interior whitespace, punctuation, leading zeros and original text. "044  L" remains different from "044 L". Terms are never numbers. Empty inputs remain in Inputs, but are not matchers. Duplicate entries reference the zero-based index of their first occurrence and are excluded from unique valid terms. Literal modes deduplicate with configured case/accent semantics. Regex/wildcard terms retain case-sensitive syntax identity (even with case-insensitive matching), so `\d` and `\D` remain distinct.

Default accent normalization decomposes Unicode (FormD), removes nonspacing marks, and recomposes (FormC). It is not transliteration (e.g. ø is not converted to o). Literal matching uses ordinal comparison with optional case sensitivity. Regex uses culture-invariant regex case rules. With normalization enabled, regex/wildcard patterns AND candidate names are normalized; use NormalizeAccents=false when regex must target combining marks literally.

## Modes

| Mode | Candidate and semantics |
|---|---|
| Contains | Literal substring anywhere in the full name, including extension |
| Exact | Entire name; files exclude the final extension by default. ExactIncludesExtension=true includes it. Directory names never lose dotted suffixes |
| StartsWith | Literal prefix of full name |
| EndsWith | Literal suffix of full name, including extension |
| ProductCode | Literal occurrence with an allowed separator or string boundary immediately before AND after the entire term |
| Wildcard | Entire full name; `*` = zero or more characters; `?` = one regex character; everything else is literal. No shell character classes or path globbing |
| Regex | .NET expression applied to full name; unanchored unless the user provides anchors. Singleline and CultureInvariant enabled; finite timeout |

Regex timeout defaults to 100 ms per comparison; accepted range is (0, 10 seconds]. Invalid expressions reject the request before scanning. A timeout disables that term, records an error and lets other terms continue. Regex and wildcard matchers are prepared once. Wildcards use the native NonBacktracking regex engine.

## Formal ProductCode boundaries

Let p be the normalized term, n the normalized full name and [i,j) an exact literal occurrence of p in n. A match exists iff `(i == 0 OR n[i-1] is a separator) AND (j == n.Length OR n[j] is a separator)`.

Recognized separators: Unicode whitespace (`char.IsWhiteSpace`) and exactly these ASCII characters: `- _ . ( ) [ ] { } + , ;`. There is no inference from arbitrary punctuation, digit/letter transitions or naming conventions. `@`, `#`, apostrophes and additional letters/digits are not separators. The term itself is literal, including spaces and punctuation. Search may find a code anywhere, for example `[044]` or `draft_044.png`; it does not require a perfect leading-code filename convention.

| Term | Name | Match |
|---|---|---|
| 044 | 044 - Produto.png | yes |
| 044 | 1044 - Produto.png | no |
| 044 L | 044 L - Releitura.ai | yes |
| 044 L | 044 I - Junino.ai | no |
| 044 L | 044 LA - Produto.ai | no |
| 1294 | 1294 A - Remendo.ai | yes |
| 1294 A | 1294 B - Remendo.ai | no |
| 1294 | 12940 - Produto.ai | no |

A base code may match variants (`1294` matches `1294 A`); a variant term must match literally. ProductCode searches full names, so an extension separated by a dot can also match a term. Use extension filters and appropriate terms when that distinction matters.

## Filters and reparse policy

Defaults: recursive, files only, case-insensitive, accent normalization on, hidden entries excluded. Hidden directories are pruned together with their descendants. The explicitly selected source is searched even if hidden. Extensions accept `png` or `.png`, match final extensions case-insensitively, and apply only to files; an empty filter allows extensionless files. Wildcards and paths are invalid extension filters.

Directory reparse points (junctions, symlinks, mount points and some cloud/virtualized directories) can appear as directory results but are never descended into. A reparse source root is rejected: choose its physical target explicitly. File reparse points may appear as file results, with null size/mtime; their targets/contents are never opened. This prevents common loops but may omit OneDrive Files On-Demand subtrees and virtualized/synchronized locations. NotFound refers only to the selected, traversable scope. No option to follow reparse directories is exposed in v0.1.0.
