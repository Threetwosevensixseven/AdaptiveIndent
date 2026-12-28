using System;
using System.Collections.Generic;
using System.IO;

namespace AdaptiveIndent.Options
{
    /// <summary>
    /// A plain snapshot of the user's settings, decoupled from the Tools > Options page
    /// so the editor components stay free of shell dependencies and remain testable.
    /// </summary>
    public sealed class AdaptiveIndentSettings
    {
        private static AdaptiveIndentSettings _current = new AdaptiveIndentSettings();

        private readonly bool _enabled;
        private readonly bool _detectIndentStyle;
        private readonly bool _detectIndentSize;
        private readonly bool _alsoSetTabSize;
        private readonly bool _deferToEditorConfig;
        private readonly double _minimumConfidence;
        private readonly int _scanLineLimit;
        private readonly int _enforceWindowSeconds;
        private readonly bool _logToOutputWindow;
        private readonly string[] _fileExtensions;

        public AdaptiveIndentSettings()
            : this(true, true, true, true, true, 0.6d, 10000, 10, false, null)
        {
        }

        public AdaptiveIndentSettings(
            bool enabled,
            bool detectIndentStyle,
            bool detectIndentSize,
            bool alsoSetTabSize,
            bool deferToEditorConfig,
            double minimumConfidence,
            int scanLineLimit,
            int enforceWindowSeconds,
            bool logToOutputWindow,
            string fileExtensions)
        {
            _enabled = enabled;
            _detectIndentStyle = detectIndentStyle;
            _detectIndentSize = detectIndentSize;
            _alsoSetTabSize = alsoSetTabSize;
            _deferToEditorConfig = deferToEditorConfig;
            _minimumConfidence = Clamp(minimumConfidence, 0d, 1d);
            _scanLineLimit = Math.Max(scanLineLimit, 100);
            _enforceWindowSeconds = Math.Max(enforceWindowSeconds, 0);
            _logToOutputWindow = logToOutputWindow;
            _fileExtensions = ParseExtensions(fileExtensions);
        }

        /// <summary>
        /// The settings in force. Replaced by the package when the options page is saved;
        /// defaults apply until then, so the editor components never wait on the shell.
        /// </summary>
        public static AdaptiveIndentSettings Current
        {
            get { return _current; }
            set { _current = value ?? new AdaptiveIndentSettings(); }
        }

        public bool Enabled
        {
            get { return _enabled; }
        }

        public bool DetectIndentStyle
        {
            get { return _detectIndentStyle; }
        }

        public bool DetectIndentSize
        {
            get { return _detectIndentSize; }
        }

        public bool AlsoSetTabSize
        {
            get { return _alsoSetTabSize; }
        }

        public bool DeferToEditorConfig
        {
            get { return _deferToEditorConfig; }
        }

        public double MinimumConfidence
        {
            get { return _minimumConfidence; }
        }

        public int ScanLineLimit
        {
            get { return _scanLineLimit; }
        }

        public int EnforceWindowSeconds
        {
            get { return _enforceWindowSeconds; }
        }

        public bool LogToOutputWindow
        {
            get { return _logToOutputWindow; }
        }

        /// <summary>
        /// True when this file is in scope. An empty extension list means every file.
        /// </summary>
        public bool AppliesTo(string filePath)
        {
            if (_fileExtensions.Length == 0)
            {
                return true;
            }

            if (string.IsNullOrEmpty(filePath))
            {
                // No path on disk (a scratch buffer, say) and the user has narrowed the
                // scope by extension, so there is nothing to match against.
                return false;
            }

            string extension;
            try
            {
                extension = Path.GetExtension(filePath);
            }
            catch (ArgumentException)
            {
                return false;
            }

            if (string.IsNullOrEmpty(extension))
            {
                return false;
            }

            for (int i = 0; i < _fileExtensions.Length; i++)
            {
                if (string.Equals(_fileExtensions[i], extension, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Accepts ".cs;.vb,.sql cshtml" and similar; separators and leading dots are optional.
        /// </summary>
        private static string[] ParseExtensions(string raw)
        {
            if (string.IsNullOrEmpty(raw))
            {
                return new string[0];
            }

            string[] parts = raw.Split(new[] { ';', ',', ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            List<string> result = new List<string>(parts.Length);

            for (int i = 0; i < parts.Length; i++)
            {
                string part = parts[i].Trim();
                if (part.Length == 0)
                {
                    continue;
                }

                if (part[0] == '*')
                {
                    part = part.Substring(1);
                }

                if (part.Length == 0)
                {
                    continue;
                }

                if (part[0] != '.')
                {
                    part = "." + part;
                }

                result.Add(part);
            }

            return result.ToArray();
        }

        private static double Clamp(double value, double min, double max)
        {
            if (double.IsNaN(value))
            {
                return min;
            }

            if (value < min)
            {
                return min;
            }

            return value > max ? max : value;
        }
    }
}
