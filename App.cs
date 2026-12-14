namespace CameraViewSample;

sealed class App : Application
{
    protected override Window CreateWindow(IActivationState? activationState)
    {
        var page = new CameraPage();
        var window = new Window(page) { Title = "CameraView Sample" };
        window.Stopped += (_, _) => page.SuspendPreview();
        window.Resumed += async (_, _) => await page.ResumePreviewAsync();
        return window;
    }
}
