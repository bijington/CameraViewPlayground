# CameraView sample

A single .NET MAUI page with two ways to analyse the live camera preview. Choose **Brightness** and cover the lens or point it at a light source. Choose **QR scanning** and point the camera at a QR code containing plain text. The same preview and picker stay on screen while the app starts a new session with the selected scenario.

## Build and run

Install the .NET 11 SDK and the MAUI workload for your platform. The sample needs a camera package that includes `FrameAnalysisCameraScenario` ([Toolkit PR #3274](https://github.com/CommunityToolkit/Maui/pull/3274)). While working from source, pass the path to the toolkit's camera project from a checkout that includes that PR:

```sh
dotnet build CameraViewSample.csproj -t:Build,Run -f net11.0-maccatalyst \
  -p:CameraToolkitProject="/path/to/Maui/src/CommunityToolkit.Maui.Camera/CommunityToolkit.Maui.Camera.csproj"
```

If you have a NuGet build that includes the scenario API, pass `-p:CameraToolkitVersion=<version>` instead. The sample also restores ZXing.Net from NuGet.

Choose `net11.0-android` for an Android device or camera-enabled emulator, `net11.0-ios` for an iPhone, or `net11.0-windows10.0.19041.0` from Windows. Select the deployment device and signing configuration in your IDE if needed. Grant camera access when prompted.

To check mode switching, scan a QR code, return to Brightness, and switch back to QR scanning. The same code should be detected again in the new session. The QR scanner reports text in the app without opening links.
