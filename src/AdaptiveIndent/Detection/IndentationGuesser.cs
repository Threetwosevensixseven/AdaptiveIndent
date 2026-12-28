using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace AdaptiveIndent.Detection
{
    /// <summary>
    /// Infers the indentation convention of a file from its contents.
    ///
    /// The primary signal is the <em>step delta</em>: when one line is indented further
    /// than the line above it, the difference is almost always exactly one indent unit.
    /// Tallying those differences measures the unit directly, and it survives the things
    /// that defeat naive detectors -- continuation lines aligned to an open parenthesis,
    /// XML doc comments, verbatim string literals, and blocks pasted in at a foreign width.
    ///
    /// Divisibility of the absolute indent widths is used only as a last resort, for files
    /// too small or too flat to produce any step deltas. Using it as a veto looks appealing
    /// but misclassifies every file containing aligned continuations.
    /// </summary>
    public static class IndentationGuesser
    {
        /// <summary>Lines past this point are not examined; indentation is established long before.</summary>
        public const int DEFAULT_SCAN_LIMIT = 10000;

        /// <summary>Indent widths wider than this are treated as column alignment, not indentation.</summary>
        public const int MAX_INDENT_UNIT = 8;

        /// <summary>
        /// Evidence below this count is scaled down proportionally, so a stub file that
        /// steps inward exactly once cannot report full confidence. Without this, a
        /// four-line class skeleton outranks a thousand-line file that disagrees with itself.
        /// </summary>
        public const int SAMPLES_FOR_FULL_CONFIDENCE = 4;

        /// <summary>
        /// A single-space indent unit is deliberately absent: it matches alignment noise far
        /// more often than it reflects a real convention, and guessing it wrongly is worse
        /// than declining to guess.
        /// </summary>
        private static readonly int[] _candidateUnits = { 2, 3, 4, 5, 6, 7, 8 };

        /// <summary>
        /// Scans pre-measured lines and reports the indentation convention.
        /// </summary>
        public static IndentationGuess Guess(IEnumerable<LineIndent> lines)
        {
            if (lines == null)
            {
                throw new ArgumentNullException(nameof(lines));
            }

            int tabLines = 0;
            int spaceLines = 0;
            int[] deltaCounts = new int[MAX_INDENT_UNIT + 1];
            List<int> widths = new List<int>();

            // -1 means the previous content line was not indented purely with spaces,
            // so no step delta can be computed across it.
            int previousWidth = -1;

            foreach (LineIndent line in lines)
            {
                if (!line.HasContent)
                {
                    continue;
                }

                if (line.Tabs > 0)
                {
                    // Any tab in the leading whitespace makes this a tab-indented line.
                    // Tab and space runs are never compared against each other.
                    tabLines++;
                    previousWidth = -1;
                    continue;
                }

                if (line.Spaces > 0)
                {
                    spaceLines++;
                    widths.Add(line.Spaces);
                }

                if (previousWidth >= 0)
                {
                    int delta = line.Spaces - previousWidth;
                    if (delta > 0 && delta <= MAX_INDENT_UNIT)
                    {
                        deltaCounts[delta]++;
                    }
                }

                previousWidth = line.Spaces;
            }

            int totalStyled = tabLines + spaceLines;
            if (totalStyled == 0)
            {
                return IndentationGuess.Inconclusive("no indented lines");
            }

            if (tabLines > spaceLines)
            {
                double tabConfidence = Damp((double)tabLines / totalStyled, tabLines);
                string tabDiagnostic = string.Format(
                    CultureInfo.InvariantCulture,
                    "{0} tab-indented lines vs {1} space-indented",
                    tabLines,
                    spaceLines);

                return new IndentationGuess(IndentStyle.Tabs, 0, tabConfidence, tabDiagnostic);
            }

            if (tabLines == spaceLines)
            {
                return IndentationGuess.Inconclusive(string.Format(
                    CultureInfo.InvariantCulture,
                    "tab/space tie at {0} lines each",
                    tabLines));
            }

            double styleConfidence = (double)spaceLines / totalStyled;

            int sampleTotal = 0;
            for (int i = 0; i < _candidateUnits.Length; i++)
            {
                sampleTotal += deltaCounts[_candidateUnits[i]];
            }

            if (sampleTotal > 0)
            {
                int best = _candidateUnits[0];
                for (int i = 1; i < _candidateUnits.Length; i++)
                {
                    int unit = _candidateUnits[i];
                    int count = deltaCounts[unit];

                    // Ties go to the wider unit: a file stepping by 4 also produces a
                    // handful of 2s, but never the reverse in equal measure.
                    if (count > deltaCounts[best] || (count == deltaCounts[best] && unit > best))
                    {
                        best = unit;
                    }
                }

                double sizeConfidence = (double)deltaCounts[best] / sampleTotal;
                string diagnostic = string.Format(
                    CultureInfo.InvariantCulture,
                    "step deltas {0} over {1} samples",
                    DescribeDeltas(deltaCounts),
                    sampleTotal);

                return new IndentationGuess(
                    IndentStyle.Spaces,
                    best,
                    Damp(Math.Min(styleConfidence, sizeConfidence), sampleTotal),
                    diagnostic);
            }

            // Fallback: the file never steps inward (a stub, or one flat block).
            // Take the widest unit that divides every indent width observed.
            List<int> nonZeroWidths = new List<int>();
            for (int i = 0; i < widths.Count; i++)
            {
                if (widths[i] > 0)
                {
                    nonZeroWidths.Add(widths[i]);
                }
            }

            if (nonZeroWidths.Count == 0)
            {
                return IndentationGuess.Inconclusive("no space-indented lines");
            }

            int divisor = 0;
            for (int i = 0; i < _candidateUnits.Length; i++)
            {
                int unit = _candidateUnits[i];
                bool dividesAll = true;

                for (int j = 0; j < nonZeroWidths.Count; j++)
                {
                    if (nonZeroWidths[j] % unit != 0)
                    {
                        dividesAll = false;
                        break;
                    }
                }

                if (dividesAll && unit > divisor)
                {
                    divisor = unit;
                }
            }

            if (divisor == 0)
            {
                return IndentationGuess.Inconclusive("indent widths share no common unit");
            }

            // Halved confidence: a common divisor is much weaker evidence than step deltas,
            // which lets the caller's minimum-confidence setting filter these out.
            return new IndentationGuess(
                IndentStyle.Spaces,
                divisor,
                Damp(0.5d * styleConfidence, nonZeroWidths.Count),
                string.Format(CultureInfo.InvariantCulture, "no step deltas; widest common unit is {0}", divisor));
        }

        /// <summary>
        /// Scales confidence down when the guess rests on only a handful of observations.
        /// </summary>
        private static double Damp(double confidence, int sampleCount)
        {
            if (sampleCount >= SAMPLES_FOR_FULL_CONFIDENCE)
            {
                return confidence;
            }

            if (sampleCount <= 0)
            {
                return 0d;
            }

            return confidence * sampleCount / SAMPLES_FOR_FULL_CONFIDENCE;
        }

        /// <summary>
        /// Convenience overload for plain text. Handles CR, LF and CRLF line endings.
        /// </summary>
        public static IndentationGuess GuessFromText(string text)
        {
            return GuessFromText(text, DEFAULT_SCAN_LIMIT);
        }

        /// <summary>
        /// Convenience overload for plain text. Handles CR, LF and CRLF line endings.
        /// </summary>
        public static IndentationGuess GuessFromText(string text, int scanLimit)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            return Guess(MeasureText(text, scanLimit));
        }

        private static IEnumerable<LineIndent> MeasureText(string text, int scanLimit)
        {
            int scanned = 0;
            int spaces = 0;
            int tabs = 0;
            bool measuring = true;
            bool hasContent = false;

            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];

                if (c == '\n' || c == '\r')
                {
                    yield return hasContent ? new LineIndent(spaces, tabs, true) : LineIndent.Blank;

                    scanned++;
                    if (scanned >= scanLimit)
                    {
                        yield break;
                    }

                    // Consume the LF of a CRLF pair so it does not open an extra line.
                    if (c == '\r' && i + 1 < text.Length && text[i + 1] == '\n')
                    {
                        i++;
                    }

                    spaces = 0;
                    tabs = 0;
                    measuring = true;
                    hasContent = false;
                    continue;
                }

                if (!measuring)
                {
                    continue;
                }

                if (c == ' ')
                {
                    spaces++;
                }
                else if (c == '\t')
                {
                    tabs++;
                }
                else
                {
                    hasContent = true;
                    measuring = false;
                }
            }

            // Final line, when the text does not end with a line break.
            if (spaces > 0 || tabs > 0 || hasContent)
            {
                yield return hasContent ? new LineIndent(spaces, tabs, true) : LineIndent.Blank;
            }
        }

        private static string DescribeDeltas(int[] deltaCounts)
        {
            StringBuilder builder = new StringBuilder("{");
            bool first = true;

            for (int unit = 1; unit < deltaCounts.Length; unit++)
            {
                if (deltaCounts[unit] == 0)
                {
                    continue;
                }

                if (!first)
                {
                    builder.Append(", ");
                }

                builder.Append(unit.ToString(CultureInfo.InvariantCulture));
                builder.Append(':');
                builder.Append(deltaCounts[unit].ToString(CultureInfo.InvariantCulture));
                first = false;
            }

            builder.Append('}');
            return builder.ToString();
        }
    }
}
