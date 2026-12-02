# BorderBeam 1.0.0 release checklist

Status: preparing the first stable release; nothing published by this change. Scope is MAUI/SkiaSharp, MAUI/DrawnUI and Uno on iOS and Android. Applying BorderBeam to supported button controls is included. The separate DotMotion Buttons animation library, desktop and WebAssembly are excluded.

## Reviewed decisions

- All five packages start at 1.0.0: Maui.Core, Maui.SkiaSharp, Maui.DrawnUI, BorderBeam.Maui and BorderBeam.Uno under HorusStudio.DotMotion.
- MIT license, Horus Studio authorship, GitHub repository/project links, package tags and first-stable-release notes.
- No runtime or dependency update during release preparation. In particular DrawnUI's minimum stays 1.10.7.9; the separate Android comparison tested a consumer override to 1.10.9.6 and does not replace all-platform validation of a new dependency baseline.
- First publication should be manual. Keep AUTO_PUBLISH absent/false until the team explicitly enables automatic publication.

## Before publication

- [ ] Review and integrate the publishing workflow PR (#6); checks must pass. Read its docs/publishing.md for manual/automatic gates and Trusted Publishing setup.
- [ ] Review the 1.0.0 metadata, package readmes, quickstart and single-file skills.
- [x] Build the five candidate packages with both iOS and Android assemblies; verify package IDs, versions, MIT metadata, readmes and DotMotion dependency alignment (local preparation, 1 December 2026).
- [ ] Record candidate hashes and source revision. Do not overwrite a distributed candidate under the same package version if its contents change.
- [ ] Configure the DotMotion NuGet Trusted Publishing policy for verify-nuget.yml and the NUGET_USER secret with an authorized NuGet profile username. Check package/organization ownership.
- [ ] Confirm that AUTO_PUBLISH is absent/false before integrating release changes.
- [ ] Run a main-branch dry run with the publish checkbox unchecked and inspect the generated five-package artifact.

## Explicit publication step

- [ ] With the team ready, execute the main workflow manually and check Publish the five packages to NuGet.org.
- [ ] Confirm all five pushes and GitHub release completed; allow NuGet.org indexing to finish.
- [ ] If a push fails, inspect partial publication and rerun the same revision for missing versions; do not modify and overwrite published contents.

## Public-feed acceptance

- [ ] In independent MAUI apps with no local DotMotion source/cache, install BorderBeam 1.0.0 with exactly one matching connector (SkiaSharp, then DrawnUI in a separate app).
- [ ] In an independent Uno app, install BorderBeam.Uno 1.0.0 from NuGet.org.
- [ ] Verify resolved package versions and absence of an unwanted second connector. Record installed app/package hashes and devices.
- [ ] On physical iOS and Android, review appearance, corners, input editing and focus, commands/press, scroll, Active/Motion, background/resume and system reduced motion for the agreed scenarios.
- [ ] Seba and Toto confirm the installations in real apps.
- [ ] Update README/quickstart/skills and landing to confirmed public 1.0.0 availability, then announce. Remaining deferred accessibility/desktop work stays explicitly separate.

The public-feed checks cannot be completed before NuGet.org publication. A passing package build is not evidence of public installation or stable-binary physical validation.

## Local candidate checks

All four existing check suites passed: 22 integration/focus/gesture checks, three late-handler checks, 17 layout checks, and the painter suite including 384 reference frames, line-opacity independence and disposal. Both single-file skills passed structural validation. The five packages contain matching 1.0.0 DotMotion dependency references and iOS/Android assemblies, their own readmes, MIT license metadata and repository links.

The MAUI effect build reported one CS1591 warning for the undocumented public SetLineOpacity setter. There were no build errors. These are source/package checks only; no physical 1.0.0 consumer or public-feed installation is claimed. Candidate hashes are kept in the local preparation artifact; CI will generate its own manifest for its independently built packages.
