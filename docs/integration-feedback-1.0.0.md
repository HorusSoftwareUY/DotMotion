# Integration feedback follow-up — public 1.0.0

Documentation-only preparation. No package version, runtime API, renderer, publishing workflow or supported platform set changes. Keep the five public packages at 1.0.0 for ongoing acceptance. This branch is based on main, independently of the pending Spectrum/GPU guidance PR 12.

## Findings and decisions

| Feedback | Decision |
| --- | --- |
| Generic prompt fixed the beam at 24 while the existing Border radius was 34 | Explain reconciliation before applying a radius. Prefer unset/-1 when supported inference should follow the existing shape; do not silently change the app's native geometry or an intentional binding. Apply the same principle to the Uno skill. |
| DrawnUI ContentLayout uses an app-owned rounded Clipping callback | Document that -1 reads supported radius properties and does not infer callback geometry. Explain a square-light/rounded-content mismatch, agree a matching explicit effect radius when wanted, preserve the callback and any radius bindings. |
| Auto-detection/defaults unclear | Both attached and wrapper CornerRadius properties default to -1. Separate native MAUI attached fallback 16 dp, wrapper fallback 24 dp after content inference, and Uno square fallback. Native MAUI full-bounds uniform clips take precedence. Platform-themed Button sentinel detection remains limited. |
| Multi-target apps fail on desktop assets | Document conditional mobile PackageReferences, guarded registration and code-based attached setup when shared XAML cannot reference absent desktop assemblies. Preserve original TFMs. This is not desktop support. |
| Private/local preview feed mapping blocks public restore | Diagnose rather than treating every NU1102 as mapping. Check exact-ID and prefix precedence. Preserve private dependencies. Avoid duplicating the winning pattern across feeds as the default remedy because source selection can become ambiguous. |
| Existing SkiaSharp 3.x app needs migration warning | Keep the pre-existing preflight and expand the search examples. Do not infer incompatibility from a method name alone or silently upgrade unrelated constraints. |
| DrawnUI support table listed only previews | State all 14 supported types for stable 1.0.0; keep preview context explicitly historical. |
| Empty desktop/no-op packages | Deferred. It would require a designed cross-target API and registration/connector behavior, not merely empty assemblies. Desktop remains outside validated scope. |
| Optional Debug radius-mismatch warning | Deferred for a separate runtime decision. No logging API or behavior change added to 1.0.0 or silently included in 1.0.1. If later implemented, it must account for clipping precedence, radius bindings, clamping and supported geometry without noisy repeated messages. |

## What was already shipped

The imported attached API already used CornerRadius=-1 and UniformCornerRadius.Resolve(target, 16). PR 2 imported that behavior. The public baseline skill on main (including merged PR 10) already documented the -1 default and the native-platform Button fallback limitation. No new public package is needed to make the existing uniform Border example infer radius 34.

The new instruction addresses a conflicting explicit request: a nonnegative attached value overrides inference. It does not claim to fix resolved native platform Button radius detection, non-uniform corners or arbitrary clipping.

## Verification

- Both SKILL.md files pass quick_validate; this checks structure, not agent behavior.
- The conditional ItemGroup from the skill was evaluated with MSBuild for net10.0-ios, net10.0-android, net10.0-maccatalyst, net10.0-windows10.0.19041.0 and net10.0. Only iOS/Android received the two package references. This is item evaluation, not a desktop app build or a restore of every TFM.
- Radius guidance was checked against current native MAUI, DrawnUI and Uno resolver source on the public baseline. No renderer changes were needed.
- Source-mapping advice was checked against Microsoft's documented precedence: https://learn.microsoft.com/en-us/nuget/consume-packages/package-source-mapping.
- The first conditional snippet draft had incorrect outer quotes and failed MSBuild evaluation. It was corrected; all five final evaluations passed. The published example is the validated one.

## Delivery still required

Open/review/merge the documentation change, then update the hosted skills at their existing public URLs. A local Git edit does not update skills.horus.com.uy. Keep the shortened landing prompt pointed at those URLs and avoid labeling a fixed radius 24 as the package default. Three agents without inherited chat history subsequently completed integrations using the supplied testing prompt and the public skills. All three consumers built and ran on iPhone 13 and Xiaomi Mi 9T Pro; the user approved them except the DrawnUI custom-clip contour mismatch documented above. This confirms the tested integration path, not arbitrary clipping inference, presented FPS or universal framework support.
