using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio;
using Microsoft.VisualStudio.Shell;
using AdaptiveIndent.Options;

namespace AdaptiveIndent
{
    /// <summary>
    /// Exists only to host the Tools &gt; Options page and publish the saved settings.
    /// The detection itself is pure MEF and runs whether or not this package has loaded,
    /// falling back to the built-in defaults until it does.
    /// </summary>
    [PackageRegistration(UseManagedResourcesOnly = true, AllowsBackgroundLoading = true)]
    [Guid(PACKAGE_GUID)]
    // A top-level category of its own rather than a page under the built-in "Text Editor"
    // node: adding to an existing category needs resolvable resource IDs, and getting that
    // wrong leaves the page missing or duplicated. This form is unambiguous.
    [ProvideOptionPage(
        typeof(AdaptiveIndentOptionsPage),
        "Adaptive Indent",
        "General",
        0,
        0,
        true,
        SupportsProfiles = true)]
    [ProvideAutoLoad(VSConstants.UICONTEXT.ShellInitialized_string, PackageAutoLoadFlags.BackgroundLoad)]
    public sealed class AdaptiveIndentPackage : AsyncPackage
    {
        public const string PACKAGE_GUID = "E3AE0E42-2E9F-45D8-BAD3-A5A00856DC35";

        protected override async Task InitializeAsync(
            CancellationToken cancellationToken,
            IProgress<ServiceProgressData> progress)
        {
            await base.InitializeAsync(cancellationToken, progress);

            // GetDialogPage is a UI-thread call, and reading it here is what moves the
            // user's stored settings into the snapshot the editor components read.
            await JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);

            AdaptiveIndentOptionsPage page =
                GetDialogPage(typeof(AdaptiveIndentOptionsPage)) as AdaptiveIndentOptionsPage;

            if (page != null)
            {
                page.Publish();
            }
        }
    }
}
