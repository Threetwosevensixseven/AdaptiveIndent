using System;
using System.ComponentModel.Composition;
using Microsoft.VisualStudio.Text;
using Microsoft.VisualStudio.Text.Editor;
using Microsoft.VisualStudio.Utilities;

namespace AdaptiveIndent.Editor
{
    /// <summary>
    /// Hooks every document window the editor opens and hands its buffer to a
    /// <see cref="BufferIndentationController"/>.
    ///
    /// The content type is "text", the root of the content-type hierarchy, so this covers
    /// C#, VB, SQL, JavaScript, JSON, XML and anything else that lands in the editor. The
    /// view-role filter keeps it to real document windows, away from the output pane, the
    /// Find box, interactive windows and the like.
    /// </summary>
    [Export(typeof(IWpfTextViewCreationListener))]
    [ContentType("text")]
    [TextViewRole(PredefinedTextViewRoles.Document)]
    [TextViewRole(PredefinedTextViewRoles.Editable)]
    internal sealed class AdaptiveIndentTextViewListener : IWpfTextViewCreationListener
    {
        private readonly IEditorOptionsFactoryService _editorOptionsFactory;
        private readonly ITextDocumentFactoryService _textDocumentFactory;

        [ImportingConstructor]
        public AdaptiveIndentTextViewListener(
            IEditorOptionsFactoryService editorOptionsFactory,
            ITextDocumentFactoryService textDocumentFactory)
        {
            _editorOptionsFactory = editorOptionsFactory;
            _textDocumentFactory = textDocumentFactory;
        }

        public void TextViewCreated(IWpfTextView textView)
        {
            Microsoft.VisualStudio.Shell.ThreadHelper.ThrowIfNotOnUIThread();

            if (textView == null)
            {
                return;
            }

            try
            {
                ITextBuffer buffer = GetDocumentBuffer(textView);
                if (buffer == null)
                {
                    return;
                }

                BufferIndentationController controller = BufferIndentationController.GetOrCreate(
                    buffer,
                    _editorOptionsFactory,
                    _textDocumentFactory);

                controller.AttachView();

                EventHandler onClosed = null;
                onClosed = delegate
                {
                    textView.Closed -= onClosed;
                    controller.DetachView();
                };

                textView.Closed += onClosed;
            }
            catch (Exception ex)
            {
                // Never let this stop a document from opening.
                OutputLog.Write("failed to attach to a view: " + ex.Message);
            }
        }

        /// <summary>
        /// Prefers the document buffer so that files hosted inside a projection -- Razor and
        /// .cshtml, for instance -- are measured and configured as the single file on disk
        /// rather than as the generated projection above it.
        /// </summary>
        private static ITextBuffer GetDocumentBuffer(ITextView textView)
        {
            ITextDataModel dataModel = textView.TextDataModel;

            if (dataModel != null && dataModel.DocumentBuffer != null)
            {
                return dataModel.DocumentBuffer;
            }

            return textView.TextBuffer;
        }
    }
}
