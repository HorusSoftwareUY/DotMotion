# Private BorderBeam preview

Validated versions are MAUI 0.1.0-preview.19 and Uno 0.1.0-preview.7. The private release kit includes the five NuGets, matching checksums, and detailed test evidence.

- The three routes installed independently from the kit with exact versions and an empty cache for DotMotion.
- Physical iOS and Android checks covered scrolling with three halos, including a 44 dp inner glow and a 70 dp glow with breathing and full perimeter.
- The Uno consumer also passed the physical iOS Release check with LLVM enabled.
- All six app update paths preserved the sample data.
- The CardsApp pilot will use the authenticated private NuGet feed.

## Stable release candidate 1.0.0

The release-preparation branch aligns all five packages to 1.0.0 and adds package/repository metadata. It does not change runtime behavior or dependency baselines. Historical preview device checks above remain historical, not validation of the stable package binaries. Package-build checks and subsequent independent restore/device checks must be recorded separately in [the release checklist](release-1.0.0.md). No public NuGet availability is asserted here.


## Public 1.0.0 acceptance — 4 December 2026

Independent consumers restored the public 1.0.0 packages for MAUI + SkiaSharp, MAUI + DrawnUI and Uno. Separate agents received no inherited chat history and used the supplied testing integration prompt plus the skills served at their public URLs. Package setup, XAML structure, native styling, bindings and commands were preserved by source comparison; no renderer was copied and no ProjectReference was used. Android Release APK checks and iOS compile checks were followed by full signed iOS Release builds and installation/launch on physical iPhone 13 and Xiaomi Mi 9T Pro. The user approved the three routes on both devices with one visual exception.

The exception is an existing DrawnUI ContentLayout with rounded geometry implemented by an app-owned Clipping callback: requested effect radius -1 leaves a square contour because that callback is not inferable. The callback and requested setting were preserved. This remains a documented integration limitation; no runtime correction is claimed. A matching explicit effect radius may be agreed without restyling the target.

Earlier acceptance also covered the requested controls, dynamic property bindings, states, scrolling/hosts and recycled-content scenarios. The extreme native-MAUI-row scrolling case with DrawnUI on iOS and full accessibility review remain deferred. These checks do not establish presented FPS, absence of leaks, desktop/WebAssembly support or physical acceptance of the separate 1.0.1 candidate.
