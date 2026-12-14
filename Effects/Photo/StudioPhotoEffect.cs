using CommunityToolkit.Maui.Core;
using SkiaSharp;

namespace CameraViewPlayground.Effects.Photo;

public enum PhotoStyle
{
    Resize,
    Watermark,
    Mono
}

// Decode once, normalise EXIF orientation, then draw a bounded-size JPEG.
public sealed class StudioPhotoEffect(PhotoStyle style) : CameraPhotoEffect
{
    public override async ValueTask<Stream> ApplyPhotoEffect(CameraPhoto photo, CancellationToken token = default)
    {
        using var input = new MemoryStream();
        await photo.Stream.CopyToAsync(input, token);
        input.Position = 0;

        using var codec = SKCodec.Create(input) ?? throw new InvalidDataException("Unsupported photo format.");
        using var original = SKBitmap.Decode(codec) ?? throw new InvalidDataException("Cannot decode photo.");
        token.ThrowIfCancellationRequested();

        var origin = codec.EncodedOrigin;
        bool swap = origin is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop or SKEncodedOrigin.RightBottom or SKEncodedOrigin.LeftBottom;
        int width = original.Width;
        int height = original.Height;
        int uprightWidth = swap ? height : width;
        int uprightHeight = swap ? width : height;
        float scale = Math.Min(1f, 1024f / Math.Max(uprightWidth, uprightHeight));
        using var result = new SKBitmap(
            Math.Max(1, (int)Math.Round(uprightWidth * scale)),
            Math.Max(1, (int)Math.Round(uprightHeight * scale)));

        using var canvas = new SKCanvas(result);
        canvas.Clear(SKColors.White);
        canvas.Save();
        canvas.Scale((float)result.Width / uprightWidth, (float)result.Height / uprightHeight);

        // Map raw pixel coordinates to upright coordinates for all eight EXIF origins.
        var orientation = origin switch
        {
            SKEncodedOrigin.TopRight => Matrix(-1, 0, width, 0, 1, 0),
            SKEncodedOrigin.BottomRight => Matrix(-1, 0, width, 0, -1, height),
            SKEncodedOrigin.BottomLeft => Matrix(1, 0, 0, 0, -1, height),
            SKEncodedOrigin.LeftTop => Matrix(0, 1, 0, 1, 0, 0),
            SKEncodedOrigin.RightTop => Matrix(0, -1, height, 1, 0, 0),
            SKEncodedOrigin.RightBottom => Matrix(0, -1, height, -1, 0, width),
            SKEncodedOrigin.LeftBottom => Matrix(0, 1, 0, -1, 0, width),
            _ => SKMatrix.Identity
        };
        canvas.Concat(orientation);

        using var mono = SKColorFilter.CreateColorMatrix(new float[]
        {
            .2126f, .7152f, .0722f, 0, 0,
            .2126f, .7152f, .0722f, 0, 0,
            .2126f, .7152f, .0722f, 0, 0,
            0, 0, 0, 1, 0
        });
        using var paint = new SKPaint { IsAntialias = true, ColorFilter = style == PhotoStyle.Mono ? mono : null };
        canvas.DrawBitmap(original, 0, 0, paint);
        canvas.Restore();

        if (style == PhotoStyle.Watermark)
        {
            DrawWatermark(canvas, result);
        }

        canvas.Flush();
        token.ThrowIfCancellationRequested();

        using var image = SKImage.FromBitmap(result);
        using var data = image.Encode(SKEncodedImageFormat.Jpeg, 90) ?? throw new IOException("JPEG encoding failed.");
        return new MemoryStream(data.ToArray(), writable: false);
    }

    static void DrawWatermark(SKCanvas canvas, SKBitmap result)
    {
        float band = Math.Max(18, result.Height * .12f);
        using var background = new SKPaint { Color = new SKColor(35, 20, 68, 220) };
        canvas.DrawRect(0, result.Height - band, result.Width, band, background);
        using var font = new SKFont(SKTypeface.Default, Math.Max(8, Math.Min(band * .38f, result.Width / 24f)));
        using var ink = new SKPaint { Color = SKColors.White, IsAntialias = true };
        canvas.DrawText(".NET MAUI  /  CameraView", result.Width * .04f, result.Height - band * .36f, SKTextAlign.Left, font, ink);
    }

    static SKMatrix Matrix(float a, float b, float c, float d, float e, float f) => new()
    { ScaleX = a, SkewX = b, TransX = c, SkewY = d, ScaleY = e, TransY = f, Persp2 = 1 };
}
