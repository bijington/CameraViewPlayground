using CommunityToolkit.Maui.Core;
using ZXing;
using ZXing.Common;

namespace CameraViewPlayground.Scenarios;

// A single scenario reports both brightness and QR results, using the same Gray8 frame.
public sealed class PlaygroundScenario(Action<string?, int> report) : FrameAnalysisCameraScenario
{
    readonly BarcodeReaderGeneric reader = new()
    {
        Options = new DecodingOptions { PossibleFormats = [BarcodeFormat.QR_CODE], TryHarder = true },
        AutoRotate = true
    };

    byte[] buffer = [];
    long lastAnalysis;

    public override void AnalyzeFrame(CameraFrame frame)
    {
        var now = Environment.TickCount64;
        if (now - lastAnalysis < 250)
        {
            return;
        }
        lastAnalysis = now;

        int length = checked(frame.Width * frame.Height);
        if (length == 0)
        {
            return;
        }

        if (buffer.Length != length)
        {
            buffer = new byte[length];
        }

        frame.CopyPixelsTo(buffer, CameraFrameFormat.Gray8);

        long total = 0;
        int count = 0;
        for (int i = 0; i < length; i += 16)
        {
            total += buffer[i];
            count++;
        }

        int light = (int)Math.Round(100d * total / (count * 255d));

        var source = new PlanarYUVLuminanceSource(buffer, frame.Width, frame.Height,
            0, 0, frame.Width, frame.Height, false);
        report(reader.Decode(source)?.Text, light);
    }
}
