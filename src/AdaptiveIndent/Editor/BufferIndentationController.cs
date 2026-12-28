using System;
using System.Collections;
using System.Globalization;
using System.Reflection;
using Microsoft.VisualStudio.Text;
using Microsoft.VisualStudio.Text.Editor;
using AdaptiveIndent.Detection;
using AdaptiveIndent.Options;

namespace AdaptiveIndent.Editor
{
    /// <summary>
    /// Owns the detected indentation for one text buffer.
    ///
    /// Settings are written at <em>buffer</em> scope rather than globally, which is what makes
    /// this per-file: each open document carries its own indent size and style, and closing
    /// one leaves the others untouched. This is the same scope Visual Studio's own EditorConfig
    /// support writes to, so the C# formatter, the Tab key and auto-indent all observe it.
    ///
    /// One instance exists per buffer regardless of how many views show it, so a split window
    /// does not detect twice.
    /// </summary>
    internal sealed class BufferIndentationController : IDisposable
    {
        private const string INDENT_SIZE_KEY = "indent_size";
        private const string INDENT_STYLE_KEY = "indent_style";
        private const string TAB_WIDTH_KEY = "tab_width";

        private readonly ITextBuffer _buffer;
        private readonly IEditorOptions _options;
        private readonly string _filePath;
        private readonly ITextDocument _document;

        private IndentationGuess _appliedGuess;
        private DateTime _enforceUntilUtc;
        private bool _applying;
        private bool _subscribedToOptions;
        private bool _subscribedToDocument;
        private int _viewCount;
        private bool _disposed;

        private BufferIndentationController(
            ITextBuffer buffer,
            IEditorOptions options,
            ITextDocument document)
        {
            _buffer = buffer;
            _options = options;
            _document = document;
            _filePath = document == null ? string.Empty : (document.FilePath ?? string.Empty);
        }

        /// <summary>
        /// Returns the controller for this buffer, creating it on first use. Everything here
        /// runs on the UI thread, so no locking is needed around the buffer property bag.
        /// </summary>
        public static BufferIndentationController GetOrCreate(
            ITextBuffer buffer,
            IEditorOptionsFactoryService optionsFactory,
            ITextDocumentFactoryService documentFactory)
        {
            if (buffer == null)
            {
                throw new ArgumentNullException(nameof(buffer));
            }

            if (optionsFactory == null)
            {
                throw new ArgumentNullException(nameof(optionsFactory));
            }

            BufferIndentationController existing;
            if (buffer.Properties.TryGetProperty(typeof(BufferIndentationController), out existing))
            {
                return existing;
            }

            ITextDocument document = null;
            if (documentFactory != null)
            {
                documentFactory.TryGetTextDocument(buffer, out document);
            }

            BufferIndentationController created = new BufferIndentationController(
                buffer,
                optionsFactory.GetOptions(buffer),
                document);

            buffer.Properties[typeof(BufferIndentationController)] = created;
            return created;
        }

        /// <summary>Registers a view. The first one triggers detection.</summary>
        public void AttachView()
        {
            Microsoft.VisualStudio.Shell.ThreadHelper.ThrowIfNotOnUIThread();

            _viewCount++;

            if (_viewCount == 1)
            {
                SubscribeToDocument();
                DetectAndApply("opened");
            }
        }

        /// <summary>Unregisters a view; the last one out disposes the controller.</summary>
        public void DetachView()
        {
            Microsoft.VisualStudio.Shell.ThreadHelper.ThrowIfNotOnUIThread();

            _viewCount--;

            if (_viewCount <= 0)
            {
                Dispose();
            }
        }

        private void DetectAndApply(string trigger)
        {
            Microsoft.VisualStudio.Shell.ThreadHelper.ThrowIfNotOnUIThread();

            if (_disposed)
            {
                return;
            }

            AdaptiveIndentSettings settings = AdaptiveIndentSettings.Current;

            if (!settings.Enabled)
            {
                return;
            }

            if (!settings.DetectIndentStyle && !settings.DetectIndentSize)
            {
                return;
            }

            if (!settings.AppliesTo(_filePath))
            {
                Log(settings, "skipped ({0}): extension not in scope", trigger);
                return;
            }

            if (settings.DeferToEditorConfig && HasEditorConfigIndentSettings())
            {
                Log(settings, "skipped ({0}): .editorconfig already specifies indentation", trigger);
                return;
            }

            IndentationGuess guess;
            try
            {
                guess = IndentationGuesser.Guess(
                    SnapshotIndentReader.Read(_buffer.CurrentSnapshot, settings.ScanLineLimit));
            }
            catch (Exception ex)
            {
                // A detection failure must never stop a file from opening.
                Log(settings, "detection failed: {0}", ex.Message);
                return;
            }

            if (!guess.IsConclusive)
            {
                Log(settings, "no change ({0}): {1}", trigger, guess.Diagnostic);
                return;
            }

            if (guess.Confidence < settings.MinimumConfidence)
            {
                Log(
                    settings,
                    "no change ({0}): would be {1} but confidence {2:0.00} is below the {3:0.00} minimum - {4}",
                    trigger,
                    Describe(guess),
                    guess.Confidence,
                    settings.MinimumConfidence,
                    guess.Diagnostic);
                return;
            }

            ApplyGuess(guess, settings);
            _appliedGuess = guess;

            if (settings.EnforceWindowSeconds > 0)
            {
                _enforceUntilUtc = DateTime.UtcNow.AddSeconds(settings.EnforceWindowSeconds);
                SubscribeToOptions();
            }

            Log(
                settings,
                "{0}: {1} (confidence {2:0.00}) - {3}",
                trigger,
                Describe(guess),
                guess.Confidence,
                guess.Diagnostic);
        }

        private void ApplyGuess(IndentationGuess guess, AdaptiveIndentSettings settings)
        {
            _applying = true;
            try
            {
                // Visual Studio's own adaptive formatting infers tabs-vs-spaces from whichever
                // file was edited most recently, which would undo a per-file decision. Turn it
                // off for this buffer so the measured values stand.
                _options.SetOptionValue(DefaultOptions.AdaptiveFormattingOptionId, false);

                if (settings.DetectIndentStyle)
                {
                    _options.SetOptionValue(
                        DefaultOptions.ConvertTabsToSpacesOptionId,
                        guess.Style == IndentStyle.Spaces);
                }

                if (guess.Style == IndentStyle.Spaces && settings.DetectIndentSize && guess.IndentSize > 0)
                {
                    _options.SetOptionValue(DefaultOptions.IndentSizeOptionId, guess.IndentSize);

                    if (settings.AlsoSetTabSize)
                    {
                        _options.SetOptionValue(DefaultOptions.TabSizeOptionId, guess.IndentSize);
                    }
                }

                // Tab width for a tab-indented file is a display preference, not something the
                // file can tell us, so the user's own tab size is deliberately left alone.
            }
            finally
            {
                _applying = false;
            }
        }

        private void OnOptionChanged(object sender, EditorOptionChangedEventArgs e)
        {
            Microsoft.VisualStudio.Shell.ThreadHelper.ThrowIfNotOnUIThread();

            if (_applying || _disposed || _appliedGuess == null)
            {
                return;
            }

            if (!IsIndentationOption(e.OptionId))
            {
                return;
            }

            if (DateTime.UtcNow > _enforceUntilUtc)
            {
                // The window has passed; from here on the user's own changes stick.
                UnsubscribeFromOptions();
                return;
            }

            AdaptiveIndentSettings settings = AdaptiveIndentSettings.Current;

            if (!settings.Enabled)
            {
                UnsubscribeFromOptions();
                return;
            }

            if (settings.DeferToEditorConfig && HasEditorConfigIndentSettings())
            {
                // Coding conventions arrived after the document opened and the user asked for
                // them to win, so stand down rather than fight them.
                UnsubscribeFromOptions();
                Log(settings, "yielded to .editorconfig loaded after open");
                return;
            }

            ApplyGuess(_appliedGuess, settings);
            Log(settings, "re-applied {0} after an external change to {1}", Describe(_appliedGuess), e.OptionId);
        }

        private void OnFileActionOccurred(object sender, TextDocumentFileActionEventArgs e)
        {
            Microsoft.VisualStudio.Shell.ThreadHelper.ThrowIfNotOnUIThread();

            // A reload (switching branches, an external edit, Undo Checkout) can replace the
            // contents wholesale, so the previous detection no longer describes the file.
            if (e.FileActionType == FileActionTypes.ContentLoadedFromDisk)
            {
                _appliedGuess = null;
                UnsubscribeFromOptions();
                DetectAndApply("reloaded from disk");
            }
        }

        private static bool IsIndentationOption(string optionId)
        {
            return string.Equals(optionId, DefaultOptions.IndentSizeOptionName, StringComparison.Ordinal)
                || string.Equals(optionId, DefaultOptions.TabSizeOptionName, StringComparison.Ordinal)
                || string.Equals(optionId, DefaultOptions.ConvertTabsToSpacesOptionName, StringComparison.Ordinal);
        }

        /// <summary>
        /// True when an .editorconfig in scope sets any indentation property for this file.
        /// Read defensively: the shape of the conventions snapshot is an implementation
        /// detail of the editor and has changed between releases.
        /// </summary>
        private bool HasEditorConfigIndentSettings()
        {
            try
            {
                if (!_options.IsOptionDefined(DefaultOptions.RawCodingConventionsSnapshotOptionName, false))
                {
                    return false;
                }

                object raw = _options.GetOptionValue(DefaultOptions.RawCodingConventionsSnapshotOptionName);
                return ContainsIndentKey(raw);
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static bool ContainsIndentKey(object conventions)
        {
            IEnumerable entries = conventions as IEnumerable;
            if (entries == null)
            {
                return false;
            }

            foreach (object entry in entries)
            {
                string key = TryReadKey(entry);
                if (key == null)
                {
                    continue;
                }

                if (string.Equals(key, INDENT_SIZE_KEY, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(key, INDENT_STYLE_KEY, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(key, TAB_WIDTH_KEY, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private static string TryReadKey(object entry)
        {
            if (entry == null)
            {
                return null;
            }

            // Works for KeyValuePair<string, object>, KeyValuePair<string, string>, and
            // DictionaryEntry alike, without binding to any one of them.
            PropertyInfo keyProperty = entry.GetType().GetProperty("Key");
            if (keyProperty == null)
            {
                return null;
            }

            object key = keyProperty.GetValue(entry, null);
            return key as string;
        }

        private void SubscribeToOptions()
        {
            if (_subscribedToOptions || _disposed)
            {
                return;
            }

            _options.OptionChanged += OnOptionChanged;
            _subscribedToOptions = true;
        }

        private void UnsubscribeFromOptions()
        {
            if (!_subscribedToOptions)
            {
                return;
            }

            _options.OptionChanged -= OnOptionChanged;
            _subscribedToOptions = false;
        }

        private void SubscribeToDocument()
        {
            if (_subscribedToDocument || _document == null)
            {
                return;
            }

            _document.FileActionOccurred += OnFileActionOccurred;
            _subscribedToDocument = true;
        }

        private void UnsubscribeFromDocument()
        {
            if (!_subscribedToDocument || _document == null)
            {
                return;
            }

            _document.FileActionOccurred -= OnFileActionOccurred;
            _subscribedToDocument = false;
        }

        private string Describe(IndentationGuess guess)
        {
            return guess.Style == IndentStyle.Tabs
                ? "tabs"
                : string.Format(CultureInfo.CurrentCulture, "{0} spaces", guess.IndentSize);
        }

        private void Log(AdaptiveIndentSettings settings, string format, params object[] args)
        {
            Microsoft.VisualStudio.Shell.ThreadHelper.ThrowIfNotOnUIThread();

            if (!settings.LogToOutputWindow)
            {
                return;
            }

            string name = string.IsNullOrEmpty(_filePath) ? "(unsaved buffer)" : System.IO.Path.GetFileName(_filePath);
            string detail = string.Format(CultureInfo.CurrentCulture, format, args);

            OutputLog.Write(string.Format(CultureInfo.CurrentCulture, "{0}  {1}", name, detail));
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;

            UnsubscribeFromOptions();
            UnsubscribeFromDocument();

            _buffer.Properties.RemoveProperty(typeof(BufferIndentationController));
        }
    }
}
