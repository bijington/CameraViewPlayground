# Build and test results

Debug builds used .NET SDK 11.0.100, MAUI workload 11.0.100.1 and Xcode 27.2 on Apple silicon. Restore completed with NU1900 because the configured MAUI nightly feed was unavailable for vulnerability checks.

```sh
dotnet restore
dotnet build --no-restore -f net11.0-ios
dotnet build --no-restore -f net11.0-maccatalyst
dotnet build --no-restore -f net11.0-android -p:JavaSdkDirectory="$(/usr/libexec/java_home -v 17)" -p:EmbedAssembliesIntoApk=true
adb install --no-incremental -r bin/Debug/net11.0-android/*Signed.apk
```

The Android commands build a standalone debug package and install it on the connected emulator. Use adb from the Android SDK platform-tools directory. The explicit JDK path avoids a Java 11 manifest merger failure on this Mac.

| Target | Verification |
| --- | --- |
| Android API 37, emulated camera | Built, installed and launched. Granted permission. Verified brightness with monochrome preview, colour watermarked capture, monochrome capture and return to live preview. After backgrounding, live preview resumed and a manually stopped preview stayed stopped. |
| iOS 27.2, iPhone 17 simulator | Built, installed and launched. Verified scene manifest, camera permission prompt, picker contrast and no-camera message. |
| Mac Catalyst, arm64 | Built and launched. Verified scene manifest and camera entitlement in the signed bundle. The live camera reported brightness, resumed after toggling analysis off and on, and stopped on request. |
| Windows | Build and tests deferred. |

The Android camera used a synthetic scene. QR decoding, sharing, permission denial and the full hardware demo still need verification.

## Physical device checklist

- [ ] On Windows, verify webcam access, analysis, photo effects and sharing with the preview picker hidden.
- [ ] Fresh install: allow camera, then test denial and retry from Settings.
- [ ] Verify the initial camera starts, stop/start works, and background/resume releases and restores it.
- [ ] Scan the supplied QR in portrait and landscape; check that brightness updates smoothly.
- [ ] Toggle analysis off/on; preview restarts and analysis resumes.
- [ ] On Android and Apple platforms, switch all preview effects without restarting (Android may blink on first activation).
- [ ] Capture with each photo option; verify watermark, orientation, max edge and grayscale.
- [ ] On Android and Apple platforms, use monochrome preview + watermark photo: output remains in colour and QR analysis remains active.
- [ ] Test rapid taps, backgrounding during capture, and denied permissions.
- [ ] Share the latest photo; return to camera; check cache behaviour.
- [ ] Test on physical Android 12+, iPhone/iPad and a camera-equipped Mac; verify signing and camera entitlement.

