# Publishing BorderBeam NuGets

The workflow **Verify BorderBeam NuGets**, in `.github/workflows/verify-nuget.yml`, builds, checks and packs on pull requests, pushes to `main` and manual runs. Publication to NuGet.org is opt-in. The local `tools/build_dotmotion_private.py` still only builds and packs; it never publishes.

## Two ways to authorize publication

| Event | Publication decision |
| --- | --- |
| Pull request | Never publishes. |
| Push or merge to main | Publishes only when the repository Actions variable `AUTO_PUBLISH` equals `true` (case-insensitive). |
| Manual Run workflow on main | Publishes only when **Publish the five packages to NuGet.org** is checked. The checkbox defaults to false. |
| Manual run on another branch or tag | Builds and checks only; cannot publish. |

The manual checkbox is independent of AUTO_PUBLISH: an unchecked manual run remains a dry run even if automatic publication is enabled. Missing or unrecognized variable values keep publication off. Do not enable AUTO_PUBLISH until the team wants eligible pushes to main to publish automatically. This change does not set the variable or publish any packages by itself.

## One-time setup before the first publication

An account authorized to publish the five package IDs must configure [NuGet Trusted Publishing](https://learn.microsoft.com/en-us/nuget/nuget-org/trusted-publishing):

- Repository owner: `HorusSoftwareUY`.
- Repository: `DotMotion`.
- Workflow file: `verify-nuget.yml` (filename only; preserve this name unless updating the policy too).
- Environment: leave empty; this workflow does not select a GitHub Environment.

In GitHub repository **Settings → Secrets and variables → Actions**, add the secret `NUGET_USER` with that NuGet account's profile username, not its email address. Trusted Publishing creates a short-lived API key just before publication; no permanent NuGet API key is stored by this workflow. Verify the account's package ownership/organization permissions and the publishing policy before enabling a real run.

Leave the repository variable AUTO_PUBLISH absent or set it to `false` initially. A user with the required repository rights can later enable it in **Settings → Secrets and variables → Actions → Variables** by setting `AUTO_PUBLISH=true`.

## Versions and package set

The workflow publishes exactly these five packages, not Buttons or other experiments:

1. HorusStudio.DotMotion.Maui.Core
2. HorusStudio.DotMotion.Maui.SkiaSharp
3. HorusStudio.DotMotion.Maui.DrawnUI
4. HorusStudio.DotMotion.BorderBeam.Maui
5. HorusStudio.DotMotion.BorderBeam.Uno

The four MAUI packages share the version in `DotMotion.Build.props`. Uno uses the version in `src/DotMotion.BorderBeam.Uno/DotMotion.BorderBeam.Uno.csproj`; it can have a different version. The workflow validates package IDs, versions, filenames and the presence of both mobile target assemblies. It generates a release manifest and SHA256 checksums, and uploads the exact checked packages even on dry runs.

Current source versions remain MAUI `0.1.0-preview.20` and Uno `0.1.0-preview.8`. This workflow does not turn them into stable versions. Before a stable launch, update the intended versions, matching DotMotion dependency references, quickstart and integration examples in a reviewed PR. NuGet package versions cannot be overwritten; increment the relevant version for changed package contents.

## Manual publication

1. Merge the reviewed release changes to main and let checks pass.
2. Open **Actions → Verify BorderBeam NuGets → Run workflow**.
3. Select `main` and check **Publish the five packages to NuGet.org**.
4. Run the workflow and inspect both `verify` and `publish` jobs.
5. Wait for all five NuGet packages to be indexed. Restore them from NuGet.org in independent consumer apps, checking the selected connector and resolved versions, then perform the agreed device checks before announcing the release.

To rehearse, run on main with the checkbox unchecked. You can download the generated `borderbeam-preview-nugets` artifact and inspect its manifest and packages without publishing.

## Automatic publication

With AUTO_PUBLISH=true, a push to main runs verification and, if it succeeds, publication. Documentation-only merges also qualify; unchanged package versions are skipped by NuGet. This is a persistent switch, not approval for one particular version. Set it back to false to stop automatic publication. A manual unchecked run never publishes.

## Publication, GitHub release and retry

The publishing job has the write/OIDC permissions; the verification job stays read-only. It runs only in HorusSoftwareUY/DotMotion on main for push/manual events. It downloads the checked artifacts and verifies their hashes; it does not build PR code or run the consuming apps.

Core is pushed first, then connectors, then the MAUI and Uno effect packages. Only after all pushes succeed does the workflow create/update a GitHub release at the tested source commit, attach the five packages, manifest and checksums, and link their NuGet pages. The tag is `borderbeam-maui-<MAUI_VERSION>-uno-<UNO_VERSION>`. If either version contains a prerelease suffix, the GitHub release is marked prerelease. A GitHub tag/release is an output here, not a third publication trigger.

NuGet publication of five packages is sequential, not atomic. Some packages may already be public if a later push fails. Inspect the NuGet versions before retrying. Rerun the failed workflow at the same source revision to finish missing packages; `--skip-duplicate` skips existing versions and does not replace them. Do not rebuild changed package contents under an already distributed version. Main-branch runs are serialized and are not canceled mid-publication by newer runs.

## Validation boundaries

Offline tests cover the publication gate (manual, automatic, PR and non-main cases) and rejection of incomplete, unrelated or mismatched package sets. Existing runtime/source checks and mobile packaging still run in CI. A successful dry run does not test NuGet identity, ownership or public installation; those require the authorized real publication and subsequent restore checks.
