using Avalonia.Media.Imaging;
using Pixicon.Desktop.Infrastructure;

namespace Pixicon.Desktop.ViewModels;

public enum BatchItemState
{
    Pending,
    Exporting,
    Succeeded,
    Failed
}

public sealed class BatchItemViewModel : ObservableObject, IDisposable
{
    private readonly bool _isTemporary;
    private Bitmap? _thumbnail;
    private BatchItemState _state = BatchItemState.Pending;
    private string _statusText = string.Empty;
    private string? _error;

    public BatchItemViewModel(string sourcePath, bool isTemporary = false)
    {
        SourcePath = sourcePath;
        _isTemporary = isTemporary;
    }

    public string SourcePath { get; }
    public bool IsTemporary => _isTemporary;
    public string FileName => Path.GetFileName(SourcePath);

    public Bitmap? Thumbnail
    {
        get => _thumbnail;
        set => SetProperty(ref _thumbnail, value);
    }

    public BatchItemState State
    {
        get => _state;
        private set
        {
            if (!SetProperty(ref _state, value)) return;
            OnPropertyChanged(nameof(IsSucceeded));
            OnPropertyChanged(nameof(IsFailed));
            OnPropertyChanged(nameof(IsBusy));
        }
    }

    public string StatusText
    {
        get => _statusText;
        private set => SetProperty(ref _statusText, value);
    }

    public string? Error
    {
        get => _error;
        private set => SetProperty(ref _error, value);
    }

    public bool IsSucceeded => State == BatchItemState.Succeeded;
    public bool IsFailed => State == BatchItemState.Failed;
    public bool IsBusy => State == BatchItemState.Exporting;

    public void SetState(BatchItemState state, string? error, string statusText)
    {
        State = state;
        Error = error;
        StatusText = statusText;
    }

    public void Dispose()
    {
        Thumbnail?.Dispose();
        Thumbnail = null;
        if (!_isTemporary) return;

        try
        {
            if (File.Exists(SourcePath))
                File.Delete(SourcePath);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Temporary clipboard files are best-effort cleanup.
        }
    }
}
