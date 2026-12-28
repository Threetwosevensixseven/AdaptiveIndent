# Changelog

All notable changes to this project are documented here.

The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and
the project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [1.0.0] - 2026-12-28

First public release.

### Added

- Per-file indentation detection: each file's indent style (tabs or spaces) and
  indent width are measured as the file opens and applied to that buffer alone.
- Detection based on step deltas between consecutive lines, which is unaffected by
  continuation lines aligned to an open parenthesis, XML doc comments, verbatim
  string literals, and blocks pasted in at a foreign width.
- A confidence score, damped on thin evidence, with a configurable minimum below
  which a file keeps the global Tools > Options settings rather than being guessed at.
- Options page under Tools > Options > Adaptive Indent > General.
- Optional diagnostics to an "Adaptive Indent" pane in the Output window, reporting
  what was detected for each file and the evidence behind it.
- Deference to `.editorconfig`: files already governed by one are left alone by
  default.
- Re-detection when a file is reloaded from disk, so switching branches re-measures.
- A re-apply window that restores the detected settings if Visual Studio's
  asynchronous coding-convention load overwrites them shortly after a file opens.
- Single build targeting Visual Studio 2022 and Visual Studio 2026.

[Unreleased]: https://github.com/Threetwosevensixseven/AdaptiveIndent/compare/v1.0.0...HEAD
[1.0.0]: https://github.com/Threetwosevensixseven/AdaptiveIndent/releases/tag/v1.0.0
