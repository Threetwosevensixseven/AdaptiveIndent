using System.ComponentModel;
using System.Runtime.InteropServices;
using Microsoft.VisualStudio.Shell;

namespace AdaptiveIndent.Options
{
    /// <summary>
    /// Tools &gt; Options &gt; Adaptive Indent &gt; General.
    /// </summary>
    [Guid("1442EBED-B062-4662-B0CA-8607D99744E0")]
    [ComVisible(true)]
    public class AdaptiveIndentOptionsPage : DialogPage
    {
        private const string CATEGORY_GENERAL = "General";
        private const string CATEGORY_DETECTION = "Detection";
        private const string CATEGORY_SCOPE = "Scope";
        private const string CATEGORY_DIAGNOSTICS = "Diagnostics";

        private bool _enabled = true;
        private bool _detectIndentStyle = true;
        private bool _detectIndentSize = true;
        private bool _alsoSetTabSize = true;
        private bool _deferToEditorConfig = true;
        private double _minimumConfidence = 0.6d;
        private int _scanLineLimit = 10000;
        private int _enforceWindowSeconds = 10;
        private bool _logToOutputWindow;
        private string _fileExtensions = string.Empty;

        [Category(CATEGORY_GENERAL)]
        [DisplayName("Enabled")]
        [Description("Detect each file's indentation as it is opened and apply it to that file only.")]
        public bool Enabled
        {
            get { return _enabled; }
            set { _enabled = value; }
        }

        [Category(CATEGORY_DETECTION)]
        [DisplayName("Detect tabs vs spaces")]
        [Description("Set Insert spaces / Keep tabs to match the file.")]
        public bool DetectIndentStyle
        {
            get { return _detectIndentStyle; }
            set { _detectIndentStyle = value; }
        }

        [Category(CATEGORY_DETECTION)]
        [DisplayName("Detect indent size")]
        [Description("Set the indent width (2, 4, and so on) to match the file. This is the setting Visual Studio's own adaptive formatting does not cover.")]
        public bool DetectIndentSize
        {
            get { return _detectIndentSize; }
            set { _detectIndentSize = value; }
        }

        [Category(CATEGORY_DETECTION)]
        [DisplayName("Set tab size to match indent size")]
        [Description("When a file is indented with spaces, also set the tab size so the Tab key moves by one indent level.")]
        public bool AlsoSetTabSize
        {
            get { return _alsoSetTabSize; }
            set { _alsoSetTabSize = value; }
        }

        [Category(CATEGORY_DETECTION)]
        [DisplayName("Minimum confidence")]
        [Description("Between 0 and 1. Files whose indentation is ambiguous score below this and keep your global Tools > Options settings instead of being guessed at. 0.6 is a good default; raise it to be more cautious.")]
        public double MinimumConfidence
        {
            get { return _minimumConfidence; }
            set { _minimumConfidence = value; }
        }

        [Category(CATEGORY_DETECTION)]
        [DisplayName("Lines to scan")]
        [Description("How many lines from the top of the file to examine. A file's convention is established well before 10000 lines.")]
        public int ScanLineLimit
        {
            get { return _scanLineLimit; }
            set { _scanLineLimit = value; }
        }

        [Category(CATEGORY_SCOPE)]
        [DisplayName("Defer to .editorconfig")]
        [Description("Leave files alone when an .editorconfig already specifies indent_style or indent_size for them. Turn this off to let detection win everywhere.")]
        public bool DeferToEditorConfig
        {
            get { return _deferToEditorConfig; }
            set { _deferToEditorConfig = value; }
        }

        [Category(CATEGORY_SCOPE)]
        [DisplayName("File extensions")]
        [Description("Limit detection to these extensions, for example: .cs;.vb;.sql. Leave empty to apply to every file.")]
        public string FileExtensions
        {
            get { return _fileExtensions; }
            set { _fileExtensions = value ?? string.Empty; }
        }

        [Category(CATEGORY_SCOPE)]
        [DisplayName("Re-apply window (seconds)")]
        [Description("Visual Studio applies coding conventions asynchronously after a document opens and can overwrite the detected settings. For this many seconds after opening a file, the detected settings are restored if something else changes them. Set to 0 to apply once and never re-assert.")]
        public int EnforceWindowSeconds
        {
            get { return _enforceWindowSeconds; }
            set { _enforceWindowSeconds = value; }
        }

        [Category(CATEGORY_DIAGNOSTICS)]
        [DisplayName("Log to Output window")]
        [Description("Write what was detected for each file, and why, to the Adaptive Indent pane of the Output window. Useful when a file is not being detected as you expect.")]
        public bool LogToOutputWindow
        {
            get { return _logToOutputWindow; }
            set { _logToOutputWindow = value; }
        }

        /// <summary>Publishes the edited values once the user accepts the dialog.</summary>
        public override void SaveSettingsToStorage()
        {
            base.SaveSettingsToStorage();
            Publish();
        }

        /// <summary>Publishes the stored values when Visual Studio loads the page.</summary>
        public override void LoadSettingsFromStorage()
        {
            base.LoadSettingsFromStorage();
            Publish();
        }

        internal void Publish()
        {
            AdaptiveIndentSettings.Current = new AdaptiveIndentSettings(
                _enabled,
                _detectIndentStyle,
                _detectIndentSize,
                _alsoSetTabSize,
                _deferToEditorConfig,
                _minimumConfidence,
                _scanLineLimit,
                _enforceWindowSeconds,
                _logToOutputWindow,
                _fileExtensions);
        }
    }
}
