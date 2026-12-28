# Publishing to the Visual Studio Marketplace

Files here are the Marketplace listing, not part of the build. The VSIX itself is
produced by the normal Release build or by the `Release` workflow.

## Before the first publish

1. **Create the publisher account.** Sign in at
   <https://marketplace.visualstudio.com/manage/publishers> and create a publisher. The
   ID you choose there is permanent and becomes part of the listing URL.

2. **Make the publisher ID consistent.** `publishManifest.json` currently uses
   `Threetwosevensixseven`. If you register a different ID, change it there, and update
   the Marketplace badge and link in the repository `README.md`, which assume an item
   name of `Threetwosevensixseven.AdaptiveIndent`. The item name is
   `{publisherId}.{Identity Id from the vsixmanifest}`.

3. **Create a personal access token.** In Azure DevOps, under your profile → Personal
   access tokens, create one with **Marketplace → Manage** scope. Treat it as a secret;
   do not commit it.

## Publishing

`VsixPublisher.exe` ships with the Visual Studio extension development workload, at
roughly:

```
"%ProgramFiles%\Microsoft Visual Studio\2022\Enterprise\VSSDK\VisualStudioIntegration\Tools\Bin\VsixPublisher.exe"
```

From the repository root, with the built VSIX in hand:

```
VsixPublisher.exe publish ^
  -payload src\AdaptiveIndent\bin\Release\AdaptiveIndent.vsix ^
  -publishManifest marketplace\publishManifest.json ^
  -personalAccessToken <token>
```

Add `-ignoreWarnings "VSIXValidatorWarning01,VSIXValidatorWarning02"` only if the
validator objects to something you have already decided to accept.

## Notes

- **Categories are validated.** `publishManifest.json` asks for `coding` and `tools`. If
  VsixPublisher rejects either, it reports the accepted list — use a value from that list
  rather than guessing again.
- **`internalName` must be unique across the Marketplace** and becomes part of the URL.
  It cannot be changed later without creating a new listing.
- **The version comes from the VSIX**, not from this manifest. Publishing a payload whose
  version is not higher than the live listing is rejected, which is the same rule the
  local installer applies.
- **`overview.md` is the listing body.** It is kept separate from the repository README
  because the audience differs: the README documents building and contributing, the
  overview sells the extension to someone deciding whether to install it.
- **Updating the listing text alone** still needs a payload. Publish a new version, or
  edit the overview in the Marketplace web UI.
