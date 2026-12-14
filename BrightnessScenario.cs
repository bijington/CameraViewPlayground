using CommunityToolkit.Maui.Core;
using Microsoft.Maui.ApplicationModel;

namespace CameraViewSample;

sealed class BrightnessScenario(Action<int> reportBrightness)
    : FrameAnalysisCameraScenario
{
    object? session;
    TimeSpan? lastReport;

    protected override void OnAttached()
    {
        lastReport = null;
        Volatile.Write(ref session, new object());
    }

    protected override void OnDetached() => Volatile.Write(ref session, null);

    public override void AnalyzeFrame(CameraFrame frame)
    {
        var attachment = Volatile.Read(ref session);
        if (attachment is null ||
            (lastReport is TimeSpan previous &&
                frame.Timestamp - previous < TimeSpan.FromMilliseconds(250)))
        {
            return;
        }

        lastReport = frame.Timestamp;

        var row = frame.GetRow(frame.Height / 2);
        long total = 0;
        foreach (var brightness in row)
        {
            total += brightness;
        }

        var average = (int)(total / row.Length);
        MainThread.BeginInvokeOnMainThread(() =>
        {
            if (ReferenceEquals(attachment, Volatile.Read(ref session)))
                reportBrightness(average);
        });
    }
}
