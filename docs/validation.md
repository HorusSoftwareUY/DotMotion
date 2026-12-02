# Private BorderBeam preview

Validated versions are MAUI 0.1.0-preview.19 and Uno 0.1.0-preview.7. The private release kit includes the five NuGets, matching checksums, and detailed test evidence.

- The three routes installed independently from the kit with exact versions and an empty cache for DotMotion.
- Physical iOS and Android checks covered scrolling with three halos, including a 44 dp inner glow and a 70 dp glow with breathing and full perimeter.
- The Uno consumer also passed the physical iOS Release check with LLVM enabled.
- All six app update paths preserved the sample data.
- The CardsApp pilot will use the authenticated private NuGet feed.

## Stable release candidate 1.0.0

The release-preparation branch aligns all five packages to 1.0.0 and adds package/repository metadata. It does not change runtime behavior or dependency baselines. Historical preview device checks above remain historical, not validation of the stable package binaries. Package-build checks and subsequent independent restore/device checks must be recorded separately in [the release checklist](release-1.0.0.md). No public NuGet availability is asserted here.
