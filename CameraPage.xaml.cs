using CameraViewPlayground.Scenarios;
using CameraViewPlayground.Effects.Photo;
#if !WINDOWS
using CameraViewPlayground.Effects.Preview;
#endif

namespace CameraViewPlayground;

public partial class CameraPage : ContentPage
{
    readonly SemaphoreSlim gate = new(1, 1);
    CancellationTokenSource? session;
    bool running;
    bool visible;
    bool suspended;
    bool ready;
    bool busy;
    bool previewRequested = true;
    int generation;
    string? lastPhoto;

    public CameraPage()
    {
        InitializeComponent();
#if WINDOWS
        // Camera 9 supports analysis and photo processing on Windows, but no preview filters.
        PreviewOptions.IsVisible = false;
        Grid.SetColumn(PhotoOptions, 0);
        Grid.SetColumnSpan(PhotoOptions, 2);
#else
        PreviewPicker.ItemsSource = new[] { "Original", "Monochrome", "Muted", "Vivid" };
        PreviewPicker.SelectedIndex = 0;
#endif

        PhotoPicker.ItemsSource = new[] { "Original", "Resize 1024", "Watermark", "Monochrome" };
        PhotoPicker.SelectedIndex = 2;
        ready = true;

        Camera.Loaded += async (_, _) => await StartAsync();
        Camera.ErrorOccurred += (_, e) =>
            MainThread.BeginInvokeOnMainThread(() => StatusLabel.Text = e.Exception.Message);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        visible = true;
        await StartAsync();
    }

    protected override void OnDisappearing()
    {
        visible = false;
        CancelAndStop();
        base.OnDisappearing();
    }

    internal void SuspendCamera()
    {
        suspended = true;
        CancelAndStop();
    }

    void CancelAndStop()
    {
        session?.Cancel();
        _ = StopAsync();
    }

    internal async Task ResumeCameraAsync()
    {
        suspended = false;
        if (visible)
        {
            await StartAsync();
        }
    }

    async Task StopAsync()
    {
        await gate.WaitAsync();
        try
        {
            StopCore();
        }
        finally
        {
            gate.Release();
        }
    }

    void StopCore()
    {
        generation++;
        session?.Cancel();
        if (session is not null && Camera.Handler is not null)
        {
            try
            {
                Camera.StopCameraPreview();
            }
            catch (Exception ex)
            {
                StatusLabel.Text = ex.Message;
            }
        }

        session?.Dispose();
        session = null;
        running = false;
        LiveLabel.Text = "STOPPED";
        UpdateControls();
    }

    async Task StartAsync(bool restart = false)
    {
        await gate.WaitAsync();
        try
        {
            if (!visible || suspended || !previewRequested || !Camera.IsLoaded)
            {
                return;
            }

            if (running && !restart)
            {
                return;
            }

            StopCore();
            busy = true;
            UpdateControls();

            var permission = await Permissions.CheckStatusAsync<Permissions.Camera>();

            if (permission != PermissionStatus.Granted)
            {
                permission = await Permissions.RequestAsync<Permissions.Camera>();
            }

            if (permission != PermissionStatus.Granted)
            {
                StatusLabel.Text = "Camera permission required. Enable it in settings and tap Start.";
                return;
            }

            if (!visible || suspended)
            {
                return;
            }

            ConfigureAnalysis();
            ApplyPreview();
            ApplyPhoto();

            session = new CancellationTokenSource();
            await Camera.StartCameraPreview(session.Token);

            running = true;
            LiveLabel.Text = "LIVE";
            StatusLabel.Text = "Photo effects apply only to captured images.";

            if (suspended || !visible)
            {
                StopCore();
            }
        }
        catch (OperationCanceledException)
        {
            StopCore();
        }
        catch (Exception ex)
        {
            StopCore();
            StatusLabel.Text = ex.Message;
        }
        finally
        {
            busy = false;
            UpdateControls();
            gate.Release();
        }
    }

    void ConfigureAnalysis()
    {
        LightLabel.Text = "Light —";
        AnalysisLabel.Text = AnalysisSwitch.IsToggled ? "Point at a QR code" : "Analysis off";

        if (!AnalysisSwitch.IsToggled)
        {
            Camera.Scenario = null;
            return;
        }

        // Ignore reports queued by a previous preview session.
        int current = generation;
        Camera.Scenario = new PlaygroundScenario((code, light) =>
            MainThread.BeginInvokeOnMainThread(() =>
            {
                if (current != generation || !running)
                {
                    return;
                }

                if (code is not null)
                {
                    AnalysisLabel.Text = "QR: " + code;
                }

                string level = light < 25 ? "Low" : light > 75 ? "Bright" : "Balanced";
                LightLabel.Text = $"Light {light}% • {level}";
            }));
    }

    void UpdateControls()
    {
        StartButton.Text = running ? "Stop" : "Start";
        StartButton.IsEnabled = !busy;
        CaptureButton.IsEnabled = running && !busy && !ResultPanel.IsVisible;
        AnalysisSwitch.IsEnabled = !busy;
        PreviewPicker.IsEnabled = !busy;
        PhotoPicker.IsEnabled = !busy;
        ShareButton.IsEnabled = !busy && lastPhoto is not null;
    }

    void ApplyPreview()
    {
#if !WINDOWS
        Camera.PreviewEffect = PreviewPicker.SelectedIndex switch
        {
            1 => new SaturationPreviewEffect(0),
            2 => new SaturationPreviewEffect(.35f),
            3 => new SaturationPreviewEffect(1.7f),
            _ => null
        };
#endif
    }

    void ApplyPhoto() => Camera.PhotoEffect = PhotoPicker.SelectedIndex switch
    {
        1 => new StudioPhotoEffect(PhotoStyle.Resize),
        2 => new StudioPhotoEffect(PhotoStyle.Watermark),
        3 => new StudioPhotoEffect(PhotoStyle.Mono),
        _ => null
    };

    void PreviewChanged(object? sender, EventArgs e)
    {
        if (ready)
        {
            ApplyPreview();
        }
    }

    void PhotoChanged(object? sender, EventArgs e)
    {
        if (ready)
        {
            ApplyPhoto();
        }
    }

    async void AnalysisToggled(object? sender, ToggledEventArgs e)
    {
        if (ready && running)
        {
            await StartAsync(restart: true);
        }
    }

    async void StartClicked(object? sender, EventArgs e)
    {
        previewRequested = !running;
        if (previewRequested)
        {
            await StartAsync();
        }
        else
        {
            await StopAsync();
        }
    }

    async void CaptureClicked(object? sender, EventArgs e)
    {
        await gate.WaitAsync();
        try
        {
            if (!running || session is null)
            {
                return;
            }

            busy = true;
            UpdateControls();

            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(session.Token);
            timeout.CancelAfter(TimeSpan.FromSeconds(30));
            using var stream = await Camera.CaptureImage(timeout.Token);

            using var buffer = new MemoryStream();
            await stream.CopyToAsync(buffer, timeout.Token);
            byte[] bytes = buffer.ToArray();
            string extension = bytes.Length >= 8 && bytes[0] == 137 && bytes[1] == 80 ? ".png" : ".jpg";

            var path = Path.Combine(FileSystem.CacheDirectory, $"camera-{Guid.NewGuid():N}{extension}");
            await File.WriteAllBytesAsync(path, bytes, timeout.Token);

            lastPhoto = path;
            ResultImage.Source = ImageSource.FromStream(() => new MemoryStream(bytes, false));
            ResultLabel.Text = $"{PhotoPicker.SelectedItem} • {bytes.Length / 1024:N0} KB";
            ResultPanel.IsVisible = true;
            StatusLabel.Text = "Captured photo shown. Preview remains independent.";
        }
        catch (Exception ex)
        {
            StatusLabel.Text = ex.Message;
        }
        finally
        {
            busy = false;
            UpdateControls();
            gate.Release();
        }
    }

    void BackClicked(object? sender, EventArgs e)
    {
        ResultPanel.IsVisible = false;
        ResultImage.Source = null;
        UpdateControls();
    }

    async void ShareClicked(object? sender, EventArgs e)
    {
        if (lastPhoto is null)
        {
            return;
        }

        try
        {
            await Share.Default.RequestAsync(new ShareFileRequest
            {
                Title = "Camera Playground photo",
                File = new ShareFile(lastPhoto)
            });
        }
        catch (Exception ex)
        {
            StatusLabel.Text = ex.Message;
        }
    }
}
