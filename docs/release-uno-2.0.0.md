# BorderBeam Uno 2.0.0 release preparation

Status: prepared for review; this change does not publish packages. Only `HorusStudio.DotMotion.BorderBeam.Uno` changes version. MAUI Core, both connectors and BorderBeam.Maui remain at 1.0.1.

## Compatibility

- Uno package 1.0.x: Uno 6.7 / SkiaSharp 3.
- Uno package 2.0.x: Uno 7 / SkiaSharp 4.
- Uno 7 tested baseline: Uno.Sdk 7.0.22, Uno.WinUI/Graphics2DSK 7.0.65, SkiaSharp 4.156.0; .NET 10, iOS/Android.
- The attached API, palettes and shared light renderer are unchanged. Apps still need the Uno 7 migration; this package does not migrate their Android heads or toolchain.

## Validation

The local `2.0.0-uno7-test.20261209.1` candidate passed 1047 automatic checks in each physical consumer: Xiaomi Mi 9T Pro Release/profiled AOT, and iPhone 13 Release/full AOT with LLVM and no interpreter. See [the regression report](uno7-regression-release.md). The 2.0.0 release preparation changes package metadata/version and documentation; it does not claim a separate physical run of the stable metadata package.

## Release checklist

- [ ] Review and merge the PR; GitHub verification must pass.
- [ ] Keep `AUTO_PUBLISH=false` while reviewing. This PR does not change the repository variable.
- [ ] Run Verify BorderBeam NuGets on main with **scope=uno**, publication unchecked; inspect the one-package artifact and manifest.
- [ ] When publication is explicitly authorized, rerun on the same main revision with **scope=uno**, publication checked. No MAUI payload belongs in this release.
- [ ] Confirm the Uno 2.0.0 download on NuGet.org and the corresponding GitHub release.
- [ ] Restore and smoke-test the actual public package in independent Uno 7 consumers before announcing support.
- [ ] Update the hosted Uno skill and landing compatibility/install examples after publication is verified. Do not present an unpublished version as already installable.

The workflow preserves both opt-in paths (manual checkbox on main, or an eligible push when AUTO_PUBLISH=true). Scope selection is not authorization to publish. Checksums, exact payload comparisons, read-only PR jobs, main-only OIDC and validation of the exact package set remain enforced.
