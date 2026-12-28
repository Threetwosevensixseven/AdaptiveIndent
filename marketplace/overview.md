# Adaptive Indent (Per File)

Visual Studio applies one indent setting to everything you open. In a codebase that
mixes 2-space and 4-space files — and most codebases that have been alive for a few
years do — that means every file you touch gets reindented a little as you edit it, and
your diffs fill up with whitespace nobody asked for.

Adaptive Indent measures each file as it opens and applies that file's own convention to
that file alone. A 2-space file stays 2-space; the 4-space file in the next tab stays
4-space.

## What about Visual Studio's own adaptive formatting?

Visual Studio has a setting called *Use adaptive formatting*, on by default under
**Tools → Options → Text Editor → Advanced**. Microsoft describes it this way:

> When this setting is enabled (default), Visual Studio recognizes whether you prefer to
> use **tabs or spaces** to indent code based on **your most recently updated file**.

Two limits follow from that:

- It covers indent **style** only. It says nothing about indent **width**, so it cannot
  tell 2 from 4.
- It is last-file-wins, not per-file. Open a 2-space file after a 4-space one and the
  setting follows whichever you touched last.

Adaptive Indent covers the width, and decides per file. It also switches the built-in
heuristic off for the buffers it handles, so the two don't fight.

## How it decides

The signal is the **step delta**: when a line is indented further than the line above it,
the difference is almost always exactly one indent unit. Tallying those across the file
measures the unit directly.

That matters, because the obvious alternative — looking at absolute indent widths and
finding the number that divides them — misreads real code. A 4-space file with parameters
aligned to an open parenthesis has lines at columns 33 and 41; a verbatim string literal
has lines at whatever column the prose sits at; a block pasted in from another repo is at
a foreign width. Step deltas ignore all three.

Every result carries a **confidence** score, damped when it rests on few samples. A file
with no convention of its own — an even split of tabs and spaces, a four-line stub — scores
low and keeps your global settings instead of being guessed at. Guessing wrong is worse
than not guessing.

## Settings

**Tools → Options → Adaptive Indent → General**

| Setting | Default | What it does |
|---|---|---|
| Enabled | `true` | Master switch. |
| Detect tabs vs spaces | `true` | Sets Insert spaces / Keep tabs per file. |
| Detect indent size | `true` | Sets indent width per file. |
| Set tab size to match indent size | `true` | So Tab moves one level in space-indented files. |
| Minimum confidence | `0.6` | Below this, the file keeps your global settings. |
| Lines to scan | `10000` | From the top of the file. |
| Defer to .editorconfig | `true` | Skip files an `.editorconfig` already governs. |
| File extensions | *(all)* | e.g. `.cs;.vb;.sql` to narrow the scope. |
| Re-apply window | `10s` | Restores detected settings if something overwrites them just after open. |
| Log to Output window | `false` | Reports what was detected, and why. |

## Seeing what it did

Turn on **Log to Output window** and an "Adaptive Indent" pane reports each decision with
the evidence behind it:

```
[15:01:48] OrderProcessing.cs   opened: 2 spaces (confidence 0.97) - step deltas {2:1163, 4:17, 8:12, ...} over 1202 samples
[15:01:50] DiagnosticsLogger.cs opened: 4 spaces (confidence 1.00) - step deltas {4:86} over 86 samples
[15:02:47] Checkout.aspx        opened: 4 spaces (confidence 0.95) - step deltas {4:20, 5:1} over 21 samples
[15:02:47] Checkout.aspx.cs     opened: 2 spaces (confidence 0.99) - step deltas {2:72, 4:1} over 73 samples
```

That last pair is the point: a page and its own code-behind can legitimately disagree, and
no single global setting is right for both.

## Requirements

Visual Studio 2022 (17.0 or later) or Visual Studio 2026. One build covers both.

## Source and issues

[github.com/Threetwosevensixseven/AdaptiveIndent](https://github.com/Threetwosevensixseven/AdaptiveIndent)

MIT licensed.
