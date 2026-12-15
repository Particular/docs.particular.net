---
name: particular-docs-review
description: Reviews Particular Platform documentation for en-US language standards, style consistency, technical accuracy, and quality. Use when reviewing or editing Particular Platform documentation.
allowed-tools:
  - shell(dotnet tool restore)
  - shell(dotnet docstool:*)
  - shell(grep:*)
---

# Particular Documentation Review

Review docs for language accuracy, technical correctness, and consistency. Update `reviewed` field in frontmatter: `reviewed: 2026-06-01`

---

# Language Standards (en-US)

## Spelling

Use en-US American English. Common: -ize/yze (organize, realize, analyze), -or (color, behavior), -er (center, meter), -ence (defense, license), practice (both noun/verb). Corrections: colour→color, centre→center, organise→organize, licence→license, defence→defense, programme→program, practise→practice.

When correcting, explicitly state alignment with en-US American English.

---

## Grammar

Serial comma ("A, B, and C"). Collective nouns singular ("The team is"). Restrictive clauses use "that"; non-restrictive use "which" (with comma). Prefer active voice: "processes" not "are processed by".

---

## Dates and Time

Dates: Month Day, Year (January 15, 2025). Time: 12-hour with AM/PM. Write months fully.

---

## Numbers

Commas for thousands (1,000). Periods for decimals (3.14). Spell 0-10 as words. Numerals for 11+ and measurements (15 MB).

---

# Writing Principles

Write for experienced devs. Explain why before how. Start with overview. Define terms on first use. Concrete examples. One idea per paragraph. Sentences ~25 words max. Lists for 3+ items. Clear heading hierarchy.

## User Focus

Start with the reader's task or decision, not the implementation change.

- Keep details that help users configure, operate, or troubleshoot the feature; explain what they need to do and why
- Omit internal call sequences, caching, client lifetimes, and exception or logging mechanics unless they change user action or explain a documented symptom
- Preserve prerequisites, defaults, permissions, failure outcomes, and data-loss warnings when simplifying
- Keep behavior in one primary location and link from related pages rather than repeating the explanation

For example, explain when publishers create topics and when users must provision them; omit per-client existence-check caching.

## Versioned Product Documentation

Review from the reader's perspective for that version, not the transition that created the change.

- Present the recommended API/pattern as the way to use it for that version
- Avoid framing the recommended path as one more choice unless there are supported alternatives for new work
- Move migration details, obsolete APIs, and compatibility notes to upgrade guides when they help existing users move forward
- Use versioned partials or callout boxes for older-supported-version notes in library docs; product docs (ServiceControl, ServicePulse) state version differences inline and with a `chip:` line under setting headings, see `AGENTS.md` and [Chips](#chips)
- Upgrade guides follow the pattern in `AGENTS.md`: what changed, who must act, and before/after examples
- In library docs, each major has one view. Describe the latest minor of that major and name the version in the text for minor features ("In version 9.2 and later, ..."), including the earlier default when a minor changes one
- Content useful only while old minor is supported should not dominate newer major version pages
- Include history only when it helps current decisions
- For multi-version pages, scope guidance per version without forcing new users through legacy options
- **Configuration examples:** outdated config syntax is a critical issue even if still valid — update to current patterns

---

# Code Samples

Prefer snippets from `Snippets/{ComponentKey}/` referenced via `snippet:` key over inline blocks. Component keys in `components/component.yaml`. Inline only for very small examples.

Samples must:

- Compile or clearly state pseudo-code
- Use current APIs
- Include required imports
- Use clear variable names
- Explain non-obvious logic
- Avoid hardcoded configuration values
- Samples should define `LangVersion` to match the default language version of the lowest .NET target framework used in the solution
- Snippet projects should not define `LangVersion`
- Use exact package versions for prerelease packages; do not use wildcard prerelease versions such as `1.*-*`
- Add `prerelease.txt` to a versioned sample or snippet directory when its projects reference prerelease versions of that component's packages, and do not add it otherwise

---

# Includes

`include: KEY` references a shared markdown file. MUST find and review every include. Includes are rendered inline and shared — changes affect every page referencing them.

**To find:** search from document directory upward for `{key}.include.md`:
```bash
find . -name "{key}.include.md"
```

---

# Partials

`partial: KEY` inserts version-specific content. MUST find and review every partial. Convention: `{filePrefix}_{key}_{nugetAlias}_{version}.partial.md` (same dir as document, filePrefix = document filename without .md). Search for `{filePrefix}_{key}_*.partial.md` and review all versions. Check every partial's range against [Supported Versions](#supported-versions).

Partial and `#if-version` ranges must start at a major. A minor bound such as `[6.5,)` is a critical issue: overlapping partials (`[6,6.5)` and `[6.5,)`) both match the 6.x view and only one renders, and an `#if-version [6.5,)` block is hidden in the 6.x view. `docstool test` does not catch either case.

---

# Snippets

`snippet: KEY` references code from `Snippets/{ComponentKey}/`. MUST check all referenced snippets. Focus: verify snippet is relevant to surrounding docs and illustrates what text claims. If changed, apply full Code Review Checklist.

**To find:** note key after `snippet:`, get component from frontmatter `component:`, look up key in `components/components.yaml`, search `Snippets/{ComponentKey}/` for the marker type:

| File type | Open | Close |
|-----------|------|-------|
| C# (region) | `#region KEY` | `#endregion` |
| C# (comment) | `// startcode KEY` | `// endcode` |
| XML | `<!-- startcode KEY -->` | `<!-- endcode -->` |
| PowerShell | `# startcode KEY` | `# endcode` |
| SQL | `-- startcode KEY` | `-- endcode` |
| Plain text | `startcode KEY` | `endcode` |
| Docker / YAML | `# startcode KEY` | `# endcode` |

Specify marker type when locating snippet code.

---

# Supported Versions

Content that only applies to unsupported versions is obsolete, even if it is accurate for that version. MUST check every partial range, `#if-version` block, snippet version directory, and prose version qualifier (for example "In versions 4.3 and above") against the supported versions.

**Source:** `nservicebus/upgrades/supported-versions.json` lists the supported minors per NuGet package; `Mainstream` and `Extended` both count as supported. It is generated; never edit it. End dates are in `supported-versions-nservicebus.include.md` and `supported-versions-downstreams.include.md` in the same folder. `all-versions.include.md` also lists unsupported versions, so don't use it as the source.

**Map the page to a package** via its frontmatter `component:` in `components/nugetAlias.txt` (for example `Rabbit: NServiceBus.RabbitMQ`); partial file names use the same alias. Pages without `component:` have no version dropdown; check their version mentions against the package they name. For ServiceControl pages, `servicecontrol/upgrades/supported-versions.md` lists the supported versions. Only the latest ServicePulse version is supported (`servicepulse/support-policy.md`); report obsolete ServicePulse version content instead of removing it.

```bash
# Output can run into the next package; stop at this package's closing `]`
grep -A30 '"PackageId": "NServiceBus.RabbitMQ"' nservicebus/upgrades/supported-versions.json
grep -A12 '\[NServiceBus.RabbitMQ\]' nservicebus/upgrades/supported-versions-downstreams.include.md
```

Support is per minor and can skip a major. Only versions below the oldest supported major are retired; leave unsupported majors between supported ones (for example NServiceBus.RabbitMQ 9, between 8 and 10) unless asked.

**In the page under review:**

- Remove prose version qualifiers that every documented version already meets, and rewrite the sentence for the current reader
- Delete partials and `#if-version` blocks whose range only covers versions below the oldest supported major, even when a snippet directory for that version still exists. Also delete empty sibling partials for the same key, and remove the `partial:` line when no sibling with content remains
- Remove content that only helps readers migrate from, or interoperate with, a version below the oldest supported major, even when it sits in a partial whose range covers supported versions (for example the RabbitMQ v1 to v2 delay infrastructure migration). Check that the upgrade guide covers it first
- Before removing a heading, search for inbound links to its anchor (see Anchor Stability)

**Component-wide retirement:** a snippet directory for a version below the oldest supported major (for example `Snippets/Rabbit/Rabbit_6` when the oldest supported major is 7) keeps that version in the dropdown on every page for the component. Removing that version's partials and content from the page under review is part of the review. Deleting the snippet directory and cleaning up the other pages for the component is not: report it as a follow-up with the affected files, and do not do it inside a single-page review unless asked. Retiring a version (see commit `eb046ce1a6`, "Remove RabbitMQ 5.x docs") means:

- Delete its snippet and sample version directories, and remove the projects from the solution file
- Delete partials and `#if-version` blocks that only covered it, on every page of the component
- Widen or merge the remaining partials so their ranges cover all documented versions without overlapping

If a supported version's "Extended Until" date is within 30 days, report the date and ask whether to retire it now.

Upgrade guides under `nservicebus/upgrades/` and `transports/upgrades/` are exempt; they describe old versions on purpose. Report obsolete version content under Technical Updates.

---

# Terminology

One term per concept. Avoid synonyms that confuse. Use standard industry terms. Fix every occurrence in the page under review, its partials, and its includes. Report other pages that use a different form as a follow-up; do not edit them in a single-page review.

## Casing

- Use the canonical casing below for product and feature names in running text. It does not apply to code identifiers, URLs, file names, or anchors.
- A label followed by a number is lowercase in running text, the same way the README "Version language" section treats "version 6": step 2, phase 1, option 3. Every label in one reference uses the same casing: "phase 1, step 2", not "Phase 1, step 2". Headings and diagram labels use sentence case, so `### Phase 1` keeps its capital.
- Do not change the casing of a term that is not in the canonical list. When the page mixes forms of such a term, report it under Suggestions with the count of each form on the page and across the repository, and ask which form is canonical. Usage counts do not decide casing: Outbox is capitalized even though lowercase is more common in the repository.

Canonical casing:

- **NServiceBus, ServiceControl, ServicePulse, ServiceInsight:** product names
- **Sagas, Outbox, Subscriptions:** NServiceBus features, capitalized in running text when the text names the feature, as in "the persistence an endpoint uses for Sagas, Outbox, and Subscriptions". A term names the feature when "the ... feature" fits in its place. Outbox always names the feature, so compounds such as "Outbox storage" and "Outbox-enabled endpoint" are capitalized too. A single saga or subscription stays lowercase: "the saga handles the message", "saga data", "each subscription".

---

# Markdown Rules

ATX headers (`## Header`). Blank line before/after headers. Use `-` for lists, numbered for sequences. Blank line before/after lists. Language identifiers in code fences, from the languages the site loads (see [Code fence languages](#code-fence-languages)). Use `code` for variables. Descriptive link text — never "click here".

---

# Docs Engine Features

The docs engine supports heading chips, tabs, code block titles, and added/removed line markers, and highlights a fixed set of code fence languages. `README.md` is the reference for their syntax: "Chips on a heading", "Tabs", "Code block titles", and "Added and removed lines". `servicecontrol/migrations/ravendb-to-sql/error-instances.md` uses tabs, titles, and markers together. A construct that fails the build is a critical issue; the other checks below are improvements.

## Chips

A `chip:` line directly under a heading shows a short label on that heading, on any page. Use it for a fact a reader scanning the headings needs, most often the version that added the feature, setting, or API under that heading: `chip: Added in version 7.0.0`. `chip[kind]:` colors the chip with the alert kinds; a chip without a kind is blue, like `note`.

- Build failures: no blank line before or after the line, a `chip:` line that follows anything other than the heading or another `chip:` line, a missing colon, an empty label, or a kind other than `note`, `tip`, `important`, `warning`, or `caution`
- Not checked by the build: keep the label a short fact, not a sentence. Write versions as `X.Y.Z`, and a range with the earlier version first: `chip: Added in versions 5.4.0 to 6.4.0`. A ranged chip marks something later versions no longer use; the page must say what replaced it
- Pick the kind by meaning, the same way as an alert: `warning` and `caution` only for risk, not for emphasis
- Replace an `_Added in version X_` or `**Added in version X**` line that sits directly under a heading with a chip. A version named inside a paragraph stays in the text
- Library docs still use partials and `#if-version` for differences between majors. Inside a major's view, a chip on the heading of a minor feature names the minor that added it (`chip: Added in version 10.3.0`); when a minor changes a default, the text still states the earlier default. Product docs (ServiceControl, ServicePulse) have no version selector, so chips carry all their per-setting versions, as `AGENTS.md` describes
- Check chip versions against the supported versions of the package or product the page documents, like any other version qualifier (see [Supported Versions](#supported-versions)). A chip that every supported version already meets is obsolete: remove it
- A line that says a heading applies to one option only stays an italic line, as `AGENTS.md` describes (`_Applies only to RavenDB storage_`)
- A chip does not change the heading's anchor, and the table of contents leaves it out
- A chip line works in an include that starts with the heading. Review the chip as part of the page it renders on

## Tabs

`#tab Label` starts a tab and `#end-tabs` closes the group. Use tabs when one step has different instructions per platform or option (Windows and containers, for example), instead of repeating the step under separate sub-headings. Each tab follows the `AGENTS.md` rules for content that differs by option: it is complete on its own, with its own example, and does not describe its option as changes to another tab.

- Build failures: a group with one tab, a tab without a label, duplicate labels in a group, a missing or unmatched `#end-tabs`, or two tabs on a page with the same anchor
- Each directive sits on its own line with a blank line before and after. Inside a list item, the directives and tab content are indented to the item's content
- Groups switch together only when they have the same set of labels. Flag groups on one page that name the same options differently, such as `Windows` in one group and `Windows service` in another
- A line starting with `#tab ` or `#end-tabs` is a directive even inside a code block. Flag code examples that contain such a line
- A tab's anchor is the anchor of the heading above it plus the label (`#stop-the-instance-windows`), the same as a `### Windows` sub-heading directly under `## Stop the instance`. Converting sub-headings that sit directly under that heading keeps their anchors; check inbound links when they sit deeper (see [Anchor Stability](#anchor-stability))
- Suggest converting repeated per-platform sub-headings to tabs under Suggestions; do not restructure a page into tabs in a review unless asked

## Code block titles

`title="..."` on a code fence shows a name above the code, usually the file it belongs in: `` ```xml title="ServiceControl.exe.config" ``. The title becomes an anchor made from the title alone, without parent headings, and `id="..."` overrides it.

- Use a title when the reader must know which file the code goes in, rather than naming the file only in the surrounding prose
- Both values are in double quotes. Two code blocks with the same title on one page need an `id` on one of them, or the build fails
- Links to `#title-anchor` are checked like heading links. Prefer linking to the titled block over describing where it is

## Added and removed lines

`[!code ++]` or `[!code --]` at the end of a line shows it as added or removed. Use them when the reader changes an existing file and the change sits among lines that stay the same.

- The marker is lowercase, the last thing on the line, and inside the comment syntax of the fence language (`<!-- [!code ++] -->` in XML, `# [!code ++]` in shell, env, and YAML, `// [!code ++]` in C#), so highlighting stays correct
- The copy button drops removed lines, so the code without the `--` lines must be the complete, valid result. Check this the same way as any other code sample
- Markers also work in snippets; review them there with the snippet's file syntax
- Upgrade guides keep the `Before (version 6):` and `After (version 7):` examples that `AGENTS.md` asks for

## Code fence languages

The site highlights code in the browser with highlight.js 11.6.0. It loads the common language bundle plus PowerShell and turns language detection off (`JsVersions.cs` and `_Foot.handlebars` in the DocsEngine repository). A fence with no language, or with a language the site does not load, renders as plain text. The build reports neither.

- Loaded: `bash` (`sh`), `shell` (`console`), `powershell` (`ps`, `ps1`, `pwsh`), `csharp` (`cs`, `c#`), `xml` (`html`), `json`, `yaml` (`yml`), `ini` (`toml`), `sql`, `javascript` (`js`), `typescript` (`ts`), `markdown` (`md`), `diff`, and `text` (`txt`, `plaintext`), plus the other languages in the common bundle. `mermaid` renders as a diagram
- Not loaded, so plain text: `cmd`, `bat`, `dos`, `dockerfile`, `env`, `http`, `hcl`, `bicep`, and `log`. Use `bash` for a Windows command line and `text` for console or log output
- `shell` is a shell session. Only a line that starts with a prompt is highlighted, and the text after the prompt is highlighted as bash. Lines without a prompt count as output and stay plain, so a `shell` block of bare commands gets no highlighting at all
- A prompt is `>`, `$`, `%`, or `#` at the start of the line, optionally after letters, digits, or `/~@-()[]`. Use `> ` in this repository. `C:\>` and `user@host:~$` are not prompts
- A `#` comment line in a `shell` block counts as a prompt: the comment is highlighted as a command and the command lines after it stay plain. Move the comment into the prose, or use `bash`
- The copy button copies prompts along with the commands. Use `bash` or `powershell` without prompts for commands the reader copies and runs. Use `shell` with `> ` prompts only when the block shows commands together with their output
- Flag a `shell` block of bare commands, or a `cmd` block, as a suggestion to change it to `bash`. Flag a block that holds only output as a suggestion to change it to `text`. None of these fail the build

---

# Content Quality Checks

Verify: API signatures correct, config syntax valid, versions current, deprecated APIs removed/marked, namespaces/packages correct.

Include what the reader needs for the page's task: feature purpose, when and how to use it, relevant configuration, and actionable pitfalls or troubleshooting. Do not turn this into an exhaustive inventory of implementation behavior.

---

# Code Review Checklist

Per sample: compiles, imports present, naming clear, current conventions, error handling where relevant, logic comments where needed, formatting consistent, no deprecated patterns.

When reviewing a code sample, explicitly reference this checklist and note verification of each item.

---

# Link Validation

Internal links resolve. API links reference correct versions. Link text describes destination.

Check every external link you change or remove by requesting it. Do not judge a link by its domain or age:

```bash
curl -sIL -o /dev/null -w '%{http_code} %{url_effective}\n' "URL"
```

- A link that returns 200 works, even when it redirects or points to archived content, such as a `technet.microsoft.com` link that redirects to `learn.microsoft.com/.../previous-versions/...`. Keep it. If it redirects, change the URL to the final one and drop redirect query strings such as `?redirectedfrom=MSDN`.
- Replace an outdated target only with a current page that covers the same task. You can add a command or step next to a link, but keep the link.
- Remove a link only when it is broken and no current page covers the task. Report the removal under Technical Updates with the status code.
- Some sites reject `HEAD` requests or automated clients with 403 or 405. Retry with a `GET` request (drop `-I`) before treating the link as broken. Report links you could not verify instead of removing them.

---

# Anchor Stability

Docs engine generates anchors from heading stack. New H2 resets the stack; sub-headings append. Reparenting a heading under a new H2 changes its slug and breaks external links. When restructuring, keep headings at original level or verify cross-page links.

Tabs and titled code blocks also get anchors (see [Docs Engine Features](#docs-engine-features)). Renaming a tab label, code block title, or `id` changes its anchor the same way renaming a heading does.

---

# Review Output

Format: Summary, Critical Issues, Improvements, Technical Updates, Suggestions, Edit Rationale.

**Distinguish:** broken code/missing imports/deprecated API/wrong config = critical. British spelling/passive voice/missing blank line/awkward phrasing = improvement/suggestion. Do not elevate style to critical.

**Edit Rationale:** when the review edits files, list each edit that removes a link or content, or changes a term's form or casing, with its reason and evidence, such as the link's status code or the rule in this file that requires it. PR reviewers ask about unexplained edits, so write this list so it can be copied into the PR description.

Example:
```markdown
### Critical Issues
- Line 45: Non‑existent method `GetMessageAsync()` → use `GetMessage()`
### Improvements
- Line 23: "colour" → "color"
### Technical Updates
- Line 100: Obsolete `.ConfigureAwait(false)`
```

---

# Review Focus

**New docs:** technical correctness, completeness, clarity, working code samples.
**Updated docs:** what changed, previous issues fixed, new problems, consistency with surrounding content.
**Legacy docs:** technical currency, modernization opportunities, obsolete content removal (see [Supported Versions](#supported-versions)), deprecated features.

---

# Conservative Change Philosophy

Only suggest changes backed by rules in this file. If text is correct and understandable, leave it. Prefer consistency with existing docs. Avoid churn. Removing content that only applies to unsupported versions is not churn; do not downgrade it to a suggestion because the text is accurate for an old version.

---

# Local Validation

Validate with the docstool version pinned in the repository's `.config/dotnet-tools.json`. Run from the repository root before submitting:
```bash
dotnet tool restore
dotnet docstool test --no-version-check
```

`dotnet tool restore` only restores the tools the repository declares; it does not install anything globally. Do not install docstool with `dotnet tool install -g` or `dotnet tool update -g`.

If `dotnet` is missing, the restore fails, or the Particular feed (`f.feedz.io`) is unreachable, report validation as blocked and recommend rerunning the task on GitHub Actions. Do not work around it.

If stale generated files cause failures, ask before running `git clean -dxf`; it deletes all untracked files.

`dotnet docstool test` passing is necessary but not sufficient — it does not validate external links or content quality. Link validation and content review must be done manually. It also does not check chip labels, tab content, or whether code without its removed lines is valid; see [Docs Engine Features](#docs-engine-features).
