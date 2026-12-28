using System;

namespace AdaptiveIndent.Detection
{
    /// <summary>
    /// The measured leading whitespace of a single line. This is all the guesser
    /// needs, which keeps the detection logic free of any editor dependency.
    /// </summary>
    public struct LineIndent : IEquatable<LineIndent>
    {
        /// <summary>A line that is empty or contains only whitespace.</summary>
        public static readonly LineIndent Blank = new LineIndent(0, 0, false);

        private readonly int _spaces;
        private readonly int _tabs;
        private readonly bool _hasContent;

        public LineIndent(int spaces, int tabs, bool hasContent)
        {
            if (spaces < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(spaces));
            }

            if (tabs < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(tabs));
            }

            _spaces = spaces;
            _tabs = tabs;
            _hasContent = hasContent;
        }

        /// <summary>Number of space characters before the first non-whitespace character.</summary>
        public int Spaces
        {
            get { return _spaces; }
        }

        /// <summary>Number of tab characters before the first non-whitespace character.</summary>
        public int Tabs
        {
            get { return _tabs; }
        }

        /// <summary>False when the line is blank or whitespace-only; such lines are ignored.</summary>
        public bool HasContent
        {
            get { return _hasContent; }
        }

        /// <summary>
        /// Measures the leading whitespace of a string. Used by the tests and by any
        /// caller that already has the line text in hand.
        /// </summary>
        public static LineIndent Measure(string line)
        {
            if (string.IsNullOrEmpty(line))
            {
                return Blank;
            }

            int spaces = 0;
            int tabs = 0;

            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];

                if (c == '\t')
                {
                    tabs++;
                }
                else if (c == ' ')
                {
                    spaces++;
                }
                else if (c == '\r' || c == '\n')
                {
                    // Trailing line break on an otherwise blank line.
                    return Blank;
                }
                else
                {
                    return new LineIndent(spaces, tabs, true);
                }
            }

            return Blank;
        }

        public bool Equals(LineIndent other)
        {
            return _spaces == other._spaces
                && _tabs == other._tabs
                && _hasContent == other._hasContent;
        }

        public override bool Equals(object obj)
        {
            return obj is LineIndent && Equals((LineIndent)obj);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = _spaces;
                hash = (hash * 397) ^ _tabs;
                hash = (hash * 397) ^ (_hasContent ? 1 : 0);
                return hash;
            }
        }

        public override string ToString()
        {
            return _hasContent
                ? string.Format("spaces={0} tabs={1}", _spaces, _tabs)
                : "blank";
        }
    }
}
