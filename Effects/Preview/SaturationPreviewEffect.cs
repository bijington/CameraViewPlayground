#if !WINDOWS
using CommunityToolkit.Maui.Core;
using System.Runtime.Versioning;

namespace CameraViewPlayground.Effects.Preview;

#if ANDROID
[SupportedOSPlatform("android31.0")]
#endif
public sealed class SaturationPreviewEffect(float saturation) : CameraPreviewEffect
{
#if ANDROID
    protected override Android.Graphics.RenderEffect? CreateRenderEffect()
    {
        using var matrix = new Android.Graphics.ColorMatrix();
        matrix.SetSaturation(saturation);
        using var filter = new Android.Graphics.ColorMatrixColorFilter(matrix);
        return Android.Graphics.RenderEffect.CreateColorFilterEffect(filter);
    }
#elif IOS || MACCATALYST
    public override CoreImage.CIImage? ApplyPreviewEffect(CoreImage.CIImage frame)
    {
        using var filter = new CoreImage.CIColorControls { InputImage = frame, Saturation = saturation };
        return filter.OutputImage;
    }
#endif
}
#endif
