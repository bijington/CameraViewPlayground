using CommunityToolkit.Maui.Core;
using CommunityToolkit.Maui.Views;

namespace CameraViewSample;

sealed class CameraPage : ContentPage
{
    readonly CameraView camera = new();
    readonly ContentView previewHost = new() { BackgroundColor = Colors.Black };
    readonly Picker modePicker = new() { Title = "Analysis mode", IsEnabled = false };
    readonly Label result = new() { FontSize = 22, MaxLines = 3, LineBreakMode = LineBreakMode.TailTruncation };
    readonly Label instruction = new();
    readonly Button retry = new() { Text = "Retry camera", IsVisible = false };
    Task previewUpdate = Task.CompletedTask;
    CancellationTokenSource? pendingStart;
    bool suspended;

    public CameraPage()
    {
        modePicker.Items.Add("Brightness");
        modePicker.Items.Add("QR scanning");
        modePicker.SelectedIndex = 0;
        modePicker.SelectedIndexChanged += async (_, _) => await UpdatePreviewAsync();
        retry.Clicked += async (_, _) => await UpdatePreviewAsync();
        camera.ErrorOccurred += OnCameraError;
        Loaded += async (_, _) => await ResumePreviewAsync();
        Unloaded += (_, _) => SuspendPreview();

        SemanticProperties.SetDescription(modePicker, "Analysis mode");
        var layout = new Grid
        {
            Padding = 16,
            RowSpacing = 12,
            RowDefinitions =
            {
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Star),
                new RowDefinition(GridLength.Auto)
            }
        };
        layout.Add(modePicker);
        layout.Add(previewHost, 0, 1);
        layout.Add(new VerticalStackLayout
        {
            Spacing = 6,
            Children = { instruction, result, retry }
        }, 0, 2);
        Content = layout;
    }

    internal void SuspendPreview()
    {
        suspended = true;
        pendingStart?.Cancel();
        modePicker.IsEnabled = false;
        if (camera.Handler is not null)
            camera.StopCameraPreview();
    }

    internal async Task ResumePreviewAsync()
    {
        suspended = false;
        var interrupted = pendingStart?.IsCancellationRequested == true;
        await previewUpdate;
        if (!suspended && (interrupted || !modePicker.IsEnabled))
            await UpdatePreviewAsync();
    }

    Task UpdatePreviewAsync()
    {
        if (!suspended && previewUpdate.IsCompleted)
            previewUpdate = StartSelectedModeAsync();

        return previewUpdate;
    }

    async Task StartSelectedModeAsync()
    {
        modePicker.IsEnabled = false;
        retry.IsVisible = false;
        result.Text = "";
        instruction.Text = "Starting camera…";

        using var cancellation = new CancellationTokenSource();
        pendingStart = cancellation;
        try
        {
            if (camera.Handler is not null)
                camera.StopCameraPreview();

#if ANDROID
            if (await Permissions.RequestAsync<Permissions.Camera>() != PermissionStatus.Granted)
            {
                if (!suspended)
                    ShowError("Allow camera access in your device settings, then retry.");
                return;
            }
#endif
            cancellation.Token.ThrowIfCancellationRequested();
            if (modePicker.SelectedIndex == 1)
            {
                instruction.Text = "Point the camera at a QR code.";
                camera.Scenario = new SharedQrCodeScenario(code => result.Text = code);
            }
            else
            {
                instruction.Text = "Cover the lens, then point it at a light source.";
                camera.Scenario = new BrightnessScenario(value => result.Text = $"Brightness: {value} / 255");
            }

            if (previewHost.Content is null)
            {
                // Connecting the CameraView handler starts the first preview.
                previewHost.Content = camera;
            }
            else
            {
                // Scenario changes take effect at the next preview session.
                await camera.StartCameraPreview(cancellation.Token);
            }

            modePicker.IsEnabled = !suspended;
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
        }
        catch (Exception error)
        {
            if (!suspended)
                ShowError(error.Message);
        }
        finally
        {
            pendingStart = null;
        }
    }

    void OnCameraError(object? sender, ErrorOccurredEventArgs args)
    {
        Dispatcher.Dispatch(() =>
        {
            if (!suspended)
                ShowError(args.Exception.Message);
        });
    }

    void ShowError(string message)
    {
        instruction.Text = message;
        retry.IsVisible = true;
    }
}
