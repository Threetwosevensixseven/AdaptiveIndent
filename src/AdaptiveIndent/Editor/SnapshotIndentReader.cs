using System;
using System.Collections.Generic;
using Microsoft.VisualStudio.Text;
using AdaptiveIndent.Detection;

namespace AdaptiveIndent.Editor
{
    /// <summary>
    /// Measures leading whitespace straight off a text snapshot, without materialising
    /// line strings. Opening a large file should not allocate ten thousand strings just
    /// to look at the first few characters of each line.
    /// </summary>
    internal static class SnapshotIndentReader
    {
        /// <summary>
        /// Leading whitespace beyond this is column alignment in a generated or minified
        /// file, not indentation, so the line is skipped rather than scanned to its end.
        /// </summary>
        private const int MAX_LEADING_WHITESPACE = 256;

        public static IEnumerable<LineIndent> Read(ITextSnapshot snapshot, int scanLimit)
        {
            if (snapshot == null)
            {
                throw new ArgumentNullException(nameof(snapshot));
            }

            int lineCount = Math.Min(snapshot.LineCount, Math.Max(scanLimit, 1));

            for (int i = 0; i < lineCount; i++)
            {
                yield return Measure(snapshot, snapshot.GetLineFromLineNumber(i));
            }
        }

        private static LineIndent Measure(ITextSnapshot snapshot, ITextSnapshotLine line)
        {
            int start = line.Start.Position;
            int end = line.End.Position; // Excludes the line break.
            int limit = Math.Min(end, start + MAX_LEADING_WHITESPACE);

            int spaces = 0;
            int tabs = 0;

            for (int position = start; position < end; position++)
            {
                if (position >= limit)
                {
                    return LineIndent.Blank;
                }

                char c = snapshot[position];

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
                    return new LineIndent(spaces, tabs, true);
                }
            }

            return LineIndent.Blank;
        }
    }
}
