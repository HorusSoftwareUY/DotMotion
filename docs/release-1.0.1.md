# BorderBeam 1.0.1 preparation

This change prepares source and package metadata; it does not publish a release. Keep automatic publication disabled. Public installation instructions still target 1.0.0 until 1.0.1 is verified on NuGet.org.

## Changes

- Align all five package versions to 1.0.1; published 1.0.0 packages must not be overwritten.
- Spectrum uses the approved DotMotion identity, in order: `#47D4ED`, `#4E8AE1`, `#9E72F4`, `#E468B0`, `#F48783`, `#E9BC76`. This intentionally changes the default appearance. Other presets, the number of presets (10), and custom Colors precedence do not change.
- MAUI/SkiaSharp and MAUI/DrawnUI use the same palette catalog. Uno compiles that same source; there is no second palette definition to maintain.
- Include the package icon already integrated into main. No rendering algorithm or dependency baseline changes are included.
- Explain app-owned DrawnUI Canvas acceleration in the MAUI skill. Native MAUI decorations already use connector-owned accelerated surfaces. Do not silently switch existing canvas/cache choices.
- Both skills distinguish the published 1.0.0 Spectrum from the source update for 1.0.1, so agents do not assume an unpublished package exists.

## Verification before publication

- [x] Validate both single-file skills and run the existing check suites.
- [x] Build/pack MAUI and Uno for iOS and Android; inspect versions, shared Spectrum colors, peer dependency versions and embedded icons.
- [ ] Review and integrate the PR; no publication is authorized by this checklist.
- [ ] Install the candidate independently with Colors empty and Palette=Spectrum on all three routes. Compare against the approved identity without six custom Colors masking the preset.
- [ ] Check light/dark appearance and a custom Colors override followed by clearing Colors to restore Spectrum.
- [ ] After an explicitly authorized publication, update installation baselines and landing version references, then repeat public-feed restore checks. Sync hosted skills; a repository change alone does not deploy skills.horus.com.uy.

## Future Uno iOS startup regression checks

The initial public acceptance consumer crashed before page initialization in Mono `load_aot_module` (SIGABRT). A clean Release rebuild with unchanged code, package versions and LLVM configuration recovered, stayed active after two launches and wrote 14/14 consumer checks; the user confirmed the UI on 3 December 2026. The exact conflicting dependency was not identified. This is a regression scenario to investigate further, not a proven DotMotion runtime defect or a universal clean-build workaround.

- [ ] Record the SDK/workload, Xcode, Uno and DotMotion versions for each future run.
- [ ] Build Release from empty app bin/obj, install, launch at least twice, and verify the process remains active beyond startup and a new report is generated. A successful install/launch command is insufficient.
- [ ] Repeat after an incremental app update, retaining app data, to compare clean and incremental outputs.
- [ ] Check writing/Save, background/resume and system reduced motion on the resulting app.
- [ ] If the crash returns, preserve the failing app/symbol UUID and crash report before cleaning. Compare the same app without BorderBeam and inspect dependency/AOT loading before attributing the fault to the effect. Do not silently enable an interpreter or change dependencies just to obtain a passing launch.

Local preparation on 3 December 2026: both skills validated; all four existing check suites passed (including 384 painter comparisons); the five private candidates passed release-manifest validation. Metadata inspection confirmed the six identity stops in both platform assemblies of both effect packages, ten presets, aligned DotMotion dependencies and identical embedded icons. These are package/build checks, not physical acceptance of 1.0.1. Private outputs are under artifacts/packages and artifacts/verification/1.0.1; they are not committed or published.
