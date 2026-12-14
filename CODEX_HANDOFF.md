# Codex handoff — CameraView Playground

## Objective

Continue an existing .NET MAUI sample showcasing the three extensibility features introduced in `CommunityToolkit.Maui.Camera` 9.0.0. The developer commissioning this sample contributed these features to the toolkit. The goal is a polished, working, publicly shareable reference application for a LinkedIn release announcement and subsequent technical blog posts, not a production camera application.

Work in the user's repository if available; otherwise extract `CameraViewPlayground-v2.zip` into a new repository. Inspect the working tree and preserve user changes. Do not recreate the application unnecessarily.

## Current state

The Apple scene lifecycle patch is present. Both built bundles contain the scene delegate and launch with Xcode 27.2. The signed Mac Catalyst app includes the camera entitlement. See [test results](docs/TESTING.md) for the current scope of verification. The checklist below describes the original review plan.

The sample now includes a conditional WinUI target. Camera 9.0.0 supports scenarios and photo effects on Windows. Keep live preview filters limited to Android, iOS and Mac Catalyst. Mac live analysis and Android emulated capture passed smoke tests. Windows and the full physical device checklist remain outstanding.

## Baseline stack

| Item | Current project value |
|---|---|
| Target frameworks | `net11.0-android;net11.0-ios;net11.0-maccatalyst` plus `net11.0-windows10.0.19041.0` on Windows |
| Microsoft.Maui.Controls | 11.0.10 |
| CommunityToolkit.Maui.Camera | 9.0.0 |
| ZXing.Net | 0.16.11 |
| SkiaSharp | 3.119.1 |
| Minimum OS settings | Android API 31; iOS 15.5, Mac Catalyst 17.0, Windows 10 build 17763 |
| App ID | `com.example.cameraviewplayground` (placeholder) |

Keep Camera 9.0.0 as the reference release unless a change is necessary and documented. Avoid unrelated upgrades.

Primary upstream reference: https://github.com/CommunityToolkit/Maui/releases#release-9.0.0-camera

Verify the actual tagged source, examples, package APIs and lifecycle semantics rather than assuming this generated sample is correct. README documentation links should also be checked before publication.

## Source map

- `CameraViewPlayground.csproj`: target frameworks, packages, resources, platform minimums.
- `MauiProgram.cs`: camera-only toolkit registration.
- `App.cs`: creates CameraPage and hooks Window.Stopped / Window.Resumed.
- `CameraPage.xaml`: dark, purple-accented single-screen UI, viewfinder, analysis indicator, preview/photo pickers, capture and result panel.
- `CameraPage.xaml.cs`: permission handling, serialized start/stop/capture, scenario registration, effect assignment, photo review and sharing.
- `Scenarios/PlaygroundScenario.cs`: `FrameAnalysisCameraScenario`, Gray8 copy, ZXing QR decoding and relative brightness, throttled to approximately four analyses per second.
- `Effects/Photo/StudioPhotoEffect.cs`: `CameraPhotoEffect`, SkiaSharp decode, eight EXIF orientation transforms, max edge 1024 px without upscaling, optional watermark or monochrome, JPEG output.
- `Effects/Preview/SaturationPreviewEffect.cs`: `CameraPreviewEffect`, Android RenderEffect/ColorMatrix and Apple Core Image CIColorControls; original, monochrome, muted and vivid presets.
- `Platforms/`: Android permission/activity setup and Apple permission, signing entitlement and scene lifecycle files. Windows includes the WinUI host and webcam capability.
- `README.md`: concise setup and demo instructions.
- `docs/TESTING.md`: existing unchecked smoke-test checklist.
- `docs/demo-qr.png`: sample QR pointing to the toolkit release.

## Behaviour to preserve

One viewfinder with three independent pipelines:

1. **Camera scenarios:** scan a QR code and update brightness in real time. Display decoded text, never automatically navigate. Toggling analysis restarts preview as needed; register the scenario before preview starts.
2. **Photo effects:** Original, Resize 1024, Watermark, Monochrome. Show the actual captured output and support native sharing. Original bypasses processing; the other modes currently resize as well as applying their named transformation.
3. **Live preview effects:** Original, Monochrome, Muted, Vivid. Switch while the preview is running without an intentional session restart. Verify platform-specific behaviour.

Key acceptance demo: QR analysis remains active while monochrome preview is shown; a watermarked capture is still in colour. Then select monochrome photo processing and capture again. Verify the independence against the release's actual contracts.

## Suggested work sequence

1. Inspect git status, repo files, `dotnet --info`, `dotnet workload list`, and on macOS `xcodebuild -version`. Check whether the scene patch is already present; apply only missing changes.
2. Restore the relevant MAUI workload/packages and build the user's selected framework. Record exact commands and errors; fix compiler/XAML/API mismatches using the actual toolkit package/tag and platform bindings. Example commands from repo root:

   ```sh
   dotnet workload restore CameraViewPlayground.csproj
   dotnet build CameraViewPlayground.csproj -f net11.0-ios
   dotnet build CameraViewPlayground.csproj -f net11.0-maccatalyst
   dotnet build CameraViewPlayground.csproj -f net11.0-android
   ```

   Run Apple targets only on a suitable macOS/Xcode host; if needed restrict `TargetFrameworks` during restore to the available target. Resolve signing and application ID with the user, without committing credentials. Clean `bin`/`obj` if stale artifacts interfere.
3. Validate deploy and launch with scene lifecycle enabled. Test real camera permissions, denial/retry, startup, suspend/resume and capture on hardware where available. Report unavailable hardware explicitly.
4. Review the potential issues below. Fix reproducible problems with small, understandable changes; add targeted tests where practical.
5. Polish UI for a vertical screen recording (safe areas, picker contrast, long QR text, compact screens, orientation and accessibility). Keep sample code readable and avoid unnecessary frameworks or abstractions.
6. Update README and testing checklist with actual verified platforms, commands and known limitations. Provide a concise change summary, build/test results, remaining blockers and any decisions requiring the developer's input.

## Specific review targets (hypotheses, not confirmed failures)

- `CameraPage.OnDisappearing` now cancels without suspending the window. Verify re-entry and the camera Loaded callback on hardware.
- `StartAsync` holds a semaphore while awaiting permissions/startup; `SuspendCamera` cancels the session and queues stop. Review cancellation/disposal races, partial startup failure, rapid taps and user intent when manually stopped before backgrounding.
- Confirm camera selection/default camera, error reporting and actual `StartCameraPreview`, `StopCameraPreview`, `CaptureImage`, scenario and effect signatures. Verify UI dispatch and whether callbacks can arrive concurrently or after a scenario is detached.
- Confirm frame lifetime, Gray8 layout/stride, buffer reuse/thread safety, rotation behaviour, decoder failures and QR readability on real devices. Brightness is relative pixel intensity, not measured lux.
- Verify native preview effect object ownership/disposal, Core Image bindings and Android API guards. Confirm Apple camera entitlement and scene declaration in the built application, not just the source plist.
- Check SkiaSharp native assets on all targets, stream ownership/position, codec support and EXIF transforms with all eight orientations. Verify watermark rendering and memory usage on large images. Current original-capture file extension detection only distinguishes PNG from assumed JPEG; verify actual formats/content types and correct sharing extension.
- Review cache cleanup, sharing error visibility, permission retry, and responsiveness. Avoid retaining captured images longer than needed; all processing should stay on-device.
- Check trim/AOT compatibility if feasible; do not claim it for the sample merely because the toolkit supports it.

## Acceptance checklist

- [ ] Restore and compile the target frameworks available on the host; document unavailable targets.
- [ ] Apple 27 SDK scene validation passes and app launches on the selected device/runtime.
- [ ] Camera permission allow/deny/retry; preview starts, stops and resumes reliably.
- [ ] QR and brightness work in portrait and landscape; analysis toggles correctly.
- [ ] All preview presets work live; all photo presets produce correct output, orientation and dimensions.
- [ ] Combined pipeline demo proves independent preview, analysis and captured-photo effects.
- [ ] Capture/share, rapid interaction, backgrounding and return to camera behave reliably.
- [ ] README matches actual behaviour and build prerequisites; no unverified claims.
- [ ] Record which devices/SDKs were tested, with any remaining limitations.

## Publication and recording

Keep the sample small, approachable and local-only (no backend, accounts or API keys). Dark UI with .NET purple accents is the chosen initial design, not a hard requirement. The repository name, license and final app ID remain the developer's choice; do not assume a license or copyright holder. Do not publish, push or create a remote repository unless requested.

Suggested 40-second video: 0–10s QR + brightness; 10–20s live filters; 20–32s monochrome preview + colour watermarked capture; 32–40s monochrome photo capture. Use actual device footage, not simulated camera output. Future articles can cover an overview, camera scenarios, photo effects and live preview effects independently.

## Definition of done for this iteration

A buildable, runnable sample on the user's available development target, with real-camera behaviour verified where hardware is accessible, a concise accurate README, and clear evidence of what was and was not tested. Prioritise functional correctness over cosmetic additions. Do not claim a successful build, deployment or device test without executing it.
