# Skeleton / BorderBeam publishing audit

Reviewed on 2 December 2026 before requesting another review of PR #9.

## Evidence

- Current [Skeleton workflow](https://github.com/HorusSoftwareUY/Xamarin.Forms.Skeleton/blob/master/.github/workflows/publish-nuget.yml), blob `49deacdc0809d0cd67ffc1b36210242a210b9e70`.
- Skeleton project metadata, blob `848edaa8271911989c6f84568172782920e197bc`.
- [Skeleton manual run 35033330872](https://github.com/HorusSoftwareUY/Xamarin.Forms.Skeleton/actions/runs/35033330872): both build and publish jobs succeeded.
- BorderBeam runs [46890850891](https://github.com/HorusSoftwareUY/DotMotion/actions/runs/46890850891) and [46913839862](https://github.com/HorusSoftwareUY/DotMotion/actions/runs/46913839862).

## Comparison and decisions

| Concern | Skeleton | BorderBeam after this audit |
| --- | --- | --- |
| Build / publish separation | Separate jobs; credentials only in publish | Same separation; publish additionally requires this repository and main |
| Authorization | `NuGet/login@v1`, `NUGET_USER`, OIDC | Same; no long-lived NuGet API key |
| Manual publication | Checkbox, off by default | Same |
| Automatic publication | `AUTO_PUBLISH=true` on master pushes | Same opt-in on main; repository variable remains false |
| Upload implementation | Official `dotnet nuget push` | Official client restored; custom multipart uploader removed |
| Key delivery | CLI argument masked by GitHub | `NUGET_API_KEY` environment variable, supported by pinned SDK 10.0.301 |
| Duplicates | `--skip-duplicate` | Only skip public packages with matching payload; arbitrary 409 remains a failure |
| Public availability | No explicit wait in workflow | Verify all five downloads before creating/updating GitHub release |
| SDK | 10.0.x in publish without checkout | Exact SDK from checked-out `global.json`, roll-forward disabled |
| Package build | Portable library, no MAUI workload | iOS/Android platform assemblies; keep mobile workloads and Xcode |
| Package set | One package | Five checked packages, Core and connectors before effects |
| Metadata | MIT, repository, readme, stable version | Same conventions; no package-content/version changes in this audit |

The publication helper still validates artifacts, orders uploads and checks public downloads. It delegates the upload protocol itself to the official client. A client rejection propagates immediately and prevents the GitHub release step.

## Checks performed

- 23 offline publication checks passed, covering gates, package completeness, integrity, matching and mismatched existing packages, indexing delays, failed uploads and SDK selection.
- Workflow passes actionlint and git diff --check.
- A real SDK 10.0.301 process was tested against a loopback HTTP server, using a real local candidate archive and a dummy key. The server received the key via `NUGET_API_KEY` and the official `X-NuGet-Client-Version: 7.6.0` header. A simulated 409 caused exit code 1. No package was sent to NuGet.org.
- The client can still omit the response body and report only HTTP 409. Do not promise full server explanations merely by removing `--skip-duplicate`.

## Remaining uncertainty

The original five 409 responses are not explained by a successful OIDC login. Possible namespace/ownership restrictions must be confirmed separately; a generic status does not establish the cause. The later custom HTTP request received 400, and is now removed rather than expanded further.

Local protocol tests and Skeleton's successful run do not guarantee acceptance of BorderBeam's new package IDs. Real NuGet acceptance, repository-signed payload compatibility and independent consumer restores remain live validation steps. Skeleton's GitHub release has no nupkg asset, and its inspected run exposes no retained artifacts, so an original-versus-repository-signed binary comparison could not be made from those sources.

No changes were made to Skeleton, credentials, NuGet policy, package IDs, versions or AUTO_PUBLISH. PR #9 must be reviewed and integrated before a separately authorized publication attempt.
