namespace AdaptiveIndent.Detection
{
    /// <summary>What a file appears to be indented with.</summary>
    public enum IndentStyle
    {
        /// <summary>Not enough evidence; the caller should leave the editor alone.</summary>
        Unknown = 0,

        /// <summary>The file is indented with spaces.</summary>
        Spaces = 1,

        /// <summary>The file is indented with tabs.</summary>
        Tabs = 2
    }

    /// <summary>The result of scanning a file for its indentation convention.</summary>
    public sealed class IndentationGuess
    {
        private readonly IndentStyle _style;
        private readonly int _indentSize;
        private readonly double _confidence;
        private readonly string _diagnostic;

        public IndentationGuess(IndentStyle style, int indentSize, double confidence, string diagnostic)
        {
            _style = style;
            _indentSize = indentSize;
            _confidence = confidence;
            _diagnostic = diagnostic ?? string.Empty;
        }

        /// <summary>Spaces, tabs, or unknown.</summary>
        public IndentStyle Style
        {
            get { return _style; }
        }

        /// <summary>
        /// Detected indent width in columns. Meaningful only when <see cref="Style"/>
        /// is <see cref="IndentStyle.Spaces"/>; zero otherwise.
        /// </summary>
        public int IndentSize
        {
            get { return _indentSize; }
        }

        /// <summary>
        /// How strongly the file agrees with itself, from 0 to 1. A file indented
        /// consistently scores near 1; a file with no clear convention scores near 0.
        /// </summary>
        public double Confidence
        {
            get { return _confidence; }
        }

        /// <summary>Human-readable explanation of how the guess was reached, for the log.</summary>
        public string Diagnostic
        {
            get { return _diagnostic; }
        }

        /// <summary>True when the guess is usable, i.e. the style was determined.</summary>
        public bool IsConclusive
        {
            get { return _style != IndentStyle.Unknown; }
        }

        public static IndentationGuess Inconclusive(string diagnostic)
        {
            return new IndentationGuess(IndentStyle.Unknown, 0, 0d, diagnostic);
        }

        public override string ToString()
        {
            if (_style == IndentStyle.Unknown)
            {
                return string.Format("unknown ({0})", _diagnostic);
            }

            if (_style == IndentStyle.Tabs)
            {
                return string.Format("tabs, confidence {0:0.00}", _confidence);
            }

            return string.Format("{0} spaces, confidence {1:0.00}", _indentSize, _confidence);
        }
    }
}
