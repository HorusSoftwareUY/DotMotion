# Publishing BorderBeam NuGets

The workflow **Verify BorderBeam NuGets**, in `.github/workflows/verify-nuget.yml`, builds, checks and packs on pull requests, pushes to `main` and manual runs. Publication to NuGet.org is opt-in. The local `tools/build_dotmotion_private.py` still only builds and packs; it never publishes.

## Two ways to authorize publication

| Event | Publication decision |
| --- | --- |
| Pull request | Never publishes. |
| Push or merge to main | Publishes only when the repository Actions variable `AUTO_PUBLISH` equals `true` (case-insensitive). |
| Manual Run workflow on main | Publishes only when **Publish the selected packages to NuGet.org** is checked. The checkbox defaults to false. |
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

The workflow supports two validated package scopes, never Buttons or other experiments. `uno` (default) packages only BorderBeam.Uno; `all` packages these five:

1. HorusStudio.DotMotion.Maui.Core
2. HorusStudio.DotMotion.Maui.SkiaSharp
3. HorusStudio.DotMotion.Maui.DrawnUI
4. HorusStudio.DotMotion.BorderBeam.Maui
5. HorusStudio.DotMotion.BorderBeam.Uno

The four MAUI packages share the version in `DotMotion.Build.props`. Uno uses the version in `src/DotMotion.BorderBeam.Uno/DotMotion.BorderBeam.Uno.csproj`; it can have a different version. The workflow validates package IDs, versions, filenames and the presence of both mobile target assemblies. It generates a release manifest and SHA256 checksums, and uploads the exact checked packages even on dry runs.

Current source versions are MAUI 1.0.1 and Uno 2.0.0. Uno 2.0.0 targets Uno 7 and must be released using scope `uno` to avoid rebuilding/republishing unchanged MAUI 1.0.1 payloads. This does not establish that NuGet.org has accepted or indexed them. NuGet package versions cannot be overwritten; increment the relevant version for changed package contents.

## Manual publication

1. Merge the reviewed release changes to main and let checks pass.
2. Open **Actions → Verify BorderBeam NuGets → Run workflow**.
3. Select `main`, choose scope **uno** for the Uno 7 release, and check **Publish the selected packages to NuGet.org**.
4. Run the workflow and inspect both `verify` and `publish` jobs.
5. Wait for all selected NuGet packages to be indexed. Restore them from NuGet.org in independent consumer apps, checking the selected connector and resolved versions, then perform the agreed device checks before announcing the release.

To rehearse, run on main with the checkbox unchecked. You can download the generated `borderbeam-preview-nugets` artifact and inspect its manifest and packages without publishing.

## Automatic publication

With AUTO_PUBLISH=true, a push to main runs verification and, if it succeeds, publication. `PUBLISH_SCOPE` selects `uno` or `all` for push/PR runs (default `uno`); manual runs use their explicit scope input. Documentation-only merges also qualify; existing versions are skipped only if their full package payload matches. Rebuilt packages with different payloads fail closed; select `uno` when only Uno changes. This is a persistent switch, not approval for one particular version. Set it back to false to stop automatic publication. A manual unchecked run never publishes.

## Publication, GitHub release and retry

The publishing job has the write/OIDC permissions; the verification job stays read-only. It runs only in HorusSoftwareUY/DotMotion on main for push/manual events. It downloads the checked artifacts and verifies their hashes; it checks out the tested main-branch source for the publishing helper; it does not rebuild packages, execute PR code or run consuming apps.

Before uploading, the publishing helper revalidates the manifest and compares any publicly downloadable existing packages against the local payload, ignoring only ZIP metadata and the repository signature. A mismatch stops publication. Missing packages are pushed in order: Core, connectors, then MAUI and Uno effects. Uploads use the official `dotnet nuget push` client, as Skeleton does, with the temporary key in `NUGET_API_KEY` (SDK 10.0.300+). Pushes do not use `--skip-duplicate`: an HTTP 409 can also mean a reserved-prefix conflict and must remain a visible error. After uploads, the helper waits up to 15 minutes for all selected public downloads and verifies their payloads. Only after public availability is confirmed does the workflow create/update a GitHub release at the tested source commit, attach the selected packages, manifest and checksums, and link their NuGet pages. The tag is `borderbeam-uno-<UNO_VERSION>` for scope `uno`, or `borderbeam-maui-<MAUI_VERSION>-uno-<UNO_VERSION>` for scope `all`. Prerelease status is calculated only from selected package versions. A GitHub tag/release is an output here, not a third publication trigger.

NuGet publication of five packages is sequential, not atomic. Some packages may already be public if a later push fails. Inspect the NuGet versions before retrying. Rerun the failed workflow at the same source revision to finish missing packages; only publicly downloadable packages with matching payloads are skipped. If a package is still validating, wait for NuGet to finish before retrying. Do not rebuild changed package contents under an already distributed version. Main-branch runs are serialized and are not canceled mid-publication by newer runs.

## Validation boundaries

Offline tests cover the publication gate (manual, automatic, PR and non-main cases) and rejection of incomplete, unrelated or mismatched package sets. Existing runtime/source checks and mobile packaging still run in CI. A successful dry run does not test NuGet identity, ownership or public installation; those require the authorized real publication and subsequent restore checks.

## First-publication incident (2 December 2026)

Run [46890850891](https://github.com/HorusSoftwareUY/DotMotion/actions/runs/46890850891) authenticated successfully, but every push returned HTTP 409. The former `--skip-duplicate` option converted those responses into successful exits, so the workflow created a GitHub release without confirming package availability. All five public package endpoints returned 404 during the investigation; none appeared in the authenticated owner's package list. A green run or an attached GitHub release is therefore not evidence of NuGet availability.

The original response bodies were hidden by the duplicate handling, so the precise NuGet rejection is not yet confirmed. NuGet also returns 409 for reserved-prefix permissions; this is a possible cause, not a verified diagnosis. The current account is an administrator of HorusStudio and the Trusted Publishing policy targets that organization. Keep version 1.0.0 and AUTO_PUBLISH=false while investigating; do not rotate keys, change package IDs, or bump the version to bypass a permissions problem.

Run [46913839862](https://github.com/HorusSoftwareUY/DotMotion/actions/runs/46913839862) passed verification and Trusted Publishing login, then stopped on the first package with HTTP 400 and the generic body "Bad Request". No upload acceptance was confirmed and the GitHub release step was skipped. The custom HTTP uploader lacked a required protocol header; adding that header alone was not live-validated and does not establish that it caused the generic 400.

After comparing the current Skeleton workflow, PR #9 replaces the custom HTTP transport with the official NuGet client instead of maintaining a separate upload implementation. Local tests with SDK 10.0.301 confirm that it sends the temporary key and official client protocol header, and fails on HTTP 409. The CLI can still show only a generic status; do not claim that it always exposes the server response body. The original permission/namespace conflict remains unresolved until an explicitly authorized live run or NuGet support confirms it. See [the comparison](skeleton-publishing-comparison.md).
