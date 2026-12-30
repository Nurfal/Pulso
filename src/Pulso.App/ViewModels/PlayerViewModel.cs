using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Pulso.Core.Audio;
using Pulso.Core.Media;
using Pulso.Core.Models;
using Pulso.Core.Spotify;
using Pulso.Core.Logging;

namespace Pulso.App.ViewModels;

public sealed class PlayerViewModel : INotifyPropertyChanged
{
    private readonly IMediaSessionService _media;
    private readonly ISpotifyFavoriteService _favorites;
    private readonly ISpotifyVolumeService _volumeService;
    private readonly ISpotifyQueueService _queueService;
    private readonly ILoggingService _logger;
    private readonly ISpotifyPlaybackControlService _playbackControlService;
    private readonly DispatcherTimer _volumeTimer =
        new() { Interval = TimeSpan.FromSeconds(5) };
    private readonly DispatcherTimer _volumeWriteTimer =
        new() { Interval = TimeSpan.FromMilliseconds(350) };
    private readonly SemaphoreSlim _volumeWriteGate = new(1, 1);
    private readonly SemaphoreSlim _volumeRefreshGate = new(1, 1);
    private RepeatMode _currentRepeatMode = RepeatMode.Off;
    public RepeatMode CurrentRepeatMode
    {
        get => _currentRepeatMode;
        set
        {
            if (_currentRepeatMode == value) return;
            _currentRepeatMode = value;
            OnPropertyChanged();
        }
    }
    private bool _isShuffleEnabled;
    private bool _showQueueButton = true;
    private bool _showShuffleButton = true;
    private bool _showRepeatButton = true;
    public bool IsShuffleEnabled { get => _isShuffleEnabled; set => SetProperty(ref _isShuffleEnabled, value); }
    public bool ShowQueueButton 
    {
        get => _showQueueButton;
        set 
        {
            if (SetProperty(ref _showQueueButton, value))
            {
                OnPropertyChanged(nameof(PlayerWidth));
            }
        }
    }
    public bool ShowShuffleButton 
    {
        get => _showShuffleButton;
        set
        {
            if (SetProperty(ref _showShuffleButton, value))
            {
                OnPropertyChanged(nameof(PlayerWidth));
            }
        }
    }
    public bool ShowRepeatButton 
    {
        get => _showRepeatButton;
        set
        {
            if (SetProperty(ref _showRepeatButton, value))
            {
                OnPropertyChanged(nameof(PlayerWidth));
            }
        }
    }
    private PlayerState _state = PlayerState.Disabled;
    private string _title = "Sin reproducción";
    private string _artist = "Spotify";
    private bool _isFavorite;
    private float _volume;
    private bool _isVolumeAvailable;
    private bool _isUpdatingVolume;
    private float? _pendingVolume;
    private DateTimeOffset _lastVolumeWriteUtc;
    private BitmapImage? _artwork;
    private TrackInfo? _currentTrack;
    private int _trackGeneration;
    public string Title { get => _title; private set => SetProperty(ref _title, value); }
    public string Artist { get => _artist; private set => SetProperty(ref _artist, value); }
    public bool IsFavorite { get => _isFavorite; private set => SetProperty(ref _isFavorite, value); }
    public bool IsDisabled => State == PlayerState.Disabled;
    public bool IsPaused => State == PlayerState.Paused;
    public bool IsPlaying => State == PlayerState.Playing;
    public string PlayPauseGlyph => State == PlayerState.Playing ? "Ⅱ" : "▶";
    public BitmapImage? Artwork { get => _artwork; private set => SetProperty(ref _artwork, value); }
    public bool IsVolumeAvailable
    {
        get => _isVolumeAvailable;
        private set => SetProperty(ref _isVolumeAvailable, value);
    }
    public float Volume
    {
        get => _volume;
        set
        {
            if (!SetProperty(ref _volume, value) || _isUpdatingVolume)
                return;
            _pendingVolume = value;
            _volumeWriteTimer.Stop();
            _volumeWriteTimer.Start();
        }
    }
    public ICommand PlayPauseCommand { get; }
    public ICommand PreviousCommand { get; }
    public ICommand NextCommand { get; }
    public ICommand FavoriteCommand { get; }
    public ICommand QueueCommand { get; }
    public ICommand ShuffleCommand { get; }
    public ICommand RepeatCommand { get; }
    public double PlayerWidth
    {
        get
        {
            var width = 400.0;
            if (_showQueueButton) width += 32;
            if (_showShuffleButton) width += 32;
            if (_showRepeatButton) width += 32;
            return width;
        }
    }

    public PlayerViewModel(
        IMediaSessionService media,
        ISpotifyFavoriteService favorites,
        ISpotifyQueueService queueService,
        ISpotifyVolumeService volumeService,
        ISpotifyPlaybackControlService playbackControlService,
        ILoggingService logger)
    {
        _media = media;
        _favorites = favorites;
        _volumeService = volumeService;
        _queueService = queueService;
        _playbackControlService = playbackControlService;
        _logger = logger;
        _volumeTimer.Tick += (_, _) => _ = RefreshVolumeAsync();
        _volumeWriteTimer.Tick += (_, _) =>
        {
            _volumeWriteTimer.Stop();
            if (!_pendingVolume.HasValue)
                return;

            var volume = _pendingVolume.Value;
            _pendingVolume = null;
            _ = SetVolumeAsync(volume);
        };
        _media.TrackChanged += (_, track) =>
        {
            var generation = ++_trackGeneration;
            _currentTrack = IsUsableTrack(track) ? track : null;
            System.Windows.Application.Current.Dispatcher.Invoke(() =>
            {
                Title = track?.Title ?? "Sin reproducción";
                Artist = track?.Artist ?? "Spotify";
                Artwork = track?.Artwork is { Length: > 0 } bytes
                    ? CreateArtwork(bytes)
                    : null;
                IsFavorite = false;
                RaiseCommandChanges();
            });
            if (IsUsableTrack(track))
                _ = RefreshFavoriteAsync(track!, generation);
        };
        _media.StateChanged += (_, state) =>
        {
            System.Windows.Application.Current.Dispatcher.Invoke(() =>
            {
                State = state;
                if (state == PlayerState.Disabled)
                {
                    _volumeTimer.Stop();
                    ++_trackGeneration;
                    ResetToDisabledTrack();
                }
                else if (!_volumeTimer.IsEnabled)
                {
                    _volumeTimer.Start();
                }
            });
        };

        PlayPauseCommand = new RelayCommand(
            _media.PlayPauseAsync,
            () => State != PlayerState.Disabled,
            LogError);
        PreviousCommand = new RelayCommand(
            _media.PreviousAsync,
            () => State != PlayerState.Disabled,
            LogError);
        NextCommand = new RelayCommand(
            _media.NextAsync,
            () => State != PlayerState.Disabled,
            LogError);
        FavoriteCommand = new RelayCommand(
            ToggleFavoriteAsync,
            () => State != PlayerState.Disabled && _currentTrack is not null,
            LogError);
        QueueCommand = new RelayCommand(
            QueueCurrentTrackAsync,
            () => State != PlayerState.Disabled && _currentTrack is not null,
            LogError);
        ShuffleCommand = new RelayCommand(
            ToggleShuffleAsync,
            () => State != PlayerState.Disabled,
            LogError);
        RepeatCommand = new RelayCommand(
            CycleRepeatAsync,
            () => State != PlayerState.Disabled,
            LogError);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public PlayerState State
    {
        get => _state;
        private set
        {
            if (SetProperty(ref _state, value))
            {
                OnPropertyChanged(nameof(IsDisabled));
                OnPropertyChanged(nameof(IsPaused));
                OnPropertyChanged(nameof(IsPlaying));
                OnPropertyChanged(nameof(PlayPauseGlyph));
                RaiseCommandChanges();
            }
        }
    }

    public async Task InitializeAsync()
    {
        await _media.StartAsync();
        await RefreshVolumeAsync();
        await RefreshPlaybackModesAsync();
        _volumeTimer.Start();
    }

    private async Task ToggleFavoriteAsync()
    {
        if (_currentTrack is null) return;
        if (!_favorites.IsAuthenticated)
            await _favorites.AuthenticateAsync();
        try
        {
            IsFavorite = await _favorites.ToggleFavoriteAsync(_currentTrack);
        }
        catch (Exception exception)
        {
            LogError(exception);
        }
    }

    private async Task QueueCurrentTrackAsync()
    {
        if (_currentTrack is null) return;
        if (!_queueService.IsAuthenticated)
            await _queueService.AuthenticateAsync();
        try
        {
            await _queueService.AddToQueueAsync(_currentTrack);
        }
        catch (Exception exception)
        {
            LogError(exception);
        }
    }

    private async Task RefreshFavoriteAsync(TrackInfo track, int generation)
    {
        try
        {
            if (!_favorites.IsAuthenticated) return;
            var isFavorite = await _favorites.IsFavoriteAsync(track);
            if (generation != _trackGeneration) return;
            IsFavorite = isFavorite;
        }
        catch (Exception exception)
        {
            if (generation != _trackGeneration) return;
            LogError(exception);
        }
    }

    private async Task RefreshVolumeAsync()
    {
        if (_pendingVolume.HasValue ||
            State == PlayerState.Disabled ||
            DateTimeOffset.UtcNow - _lastVolumeWriteUtc < TimeSpan.FromSeconds(2))
            return;

        if (!await _volumeRefreshGate.WaitAsync(0))
            return;

        try
        {
            var state = await _volumeService.GetVolumeAsync();
            System.Windows.Application.Current.Dispatcher.Invoke(() =>
            {
                _isUpdatingVolume = true;
                Volume = state.Volume;
                IsVolumeAvailable = state.IsAvailable;
                _isUpdatingVolume = false;
            });
        }
        catch (Exception exception)
        {
            LogError(exception);
        }
        finally
        {
            _volumeRefreshGate.Release();
        }
    }

    private async Task SetVolumeAsync(float volume)
    {
        await _volumeWriteGate.WaitAsync();
        try
        {
            await _volumeService.SetVolumeAsync(volume);
            _lastVolumeWriteUtc = DateTimeOffset.UtcNow;
        }
        catch (Exception exception)
        {
            LogError(exception);
        }
        finally
        {
            _volumeWriteGate.Release();
        }
    }

    private void ResetToDisabledTrack()
    {
        _currentTrack = null;
        Title = "Sin reproducción";
        Artist = "Spotify";
        Artwork = null;
        IsFavorite = false;
    }

    private void LogError(Exception exception)
        => _logger.LogError("Pulso operation failed.", exception);

    private static bool IsUsableTrack(TrackInfo? track)
        => track.IsResolvable();

    private static BitmapImage CreateArtwork(byte[] bytes)
    {
        var image = new BitmapImage();
        using var stream = new MemoryStream(bytes);
        image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.StreamSource = stream;
        image.EndInit();
        image.Freeze();
        return image;
    }

    private void RaiseCommandChanges()
    {
        (PlayPauseCommand as RelayCommand)?.RaiseCanExecuteChanged();
        (PreviousCommand as RelayCommand)?.RaiseCanExecuteChanged();
        (NextCommand as RelayCommand)?.RaiseCanExecuteChanged();
        (FavoriteCommand as RelayCommand)?.RaiseCanExecuteChanged();
        (QueueCommand as RelayCommand)?.RaiseCanExecuteChanged();
        (ShuffleCommand as RelayCommand)?.RaiseCanExecuteChanged();
        (RepeatCommand as RelayCommand)?.RaiseCanExecuteChanged();
    }

    private bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value;
        OnPropertyChanged(name);
        return true;
    }

    private void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    
    private async Task CycleRepeatAsync()
    {
        var next = CurrentRepeatMode switch
        {
            RepeatMode.Off => RepeatMode.Context,
            RepeatMode.Context => RepeatMode.Track,
            _ => RepeatMode.Off
        };

        var ok = await _playbackControlService.SetRepeatAsync(next);
        if (ok)
        {
            CurrentRepeatMode = next;
        }
    }

    private async Task ToggleShuffleAsync()
    {
        var next = !IsShuffleEnabled;
        var ok = await _playbackControlService.SetShuffleAsync(next);
        if (ok)
        {
            IsShuffleEnabled = next;
        }
    }

    private async Task RefreshPlaybackModesAsync()
    {
        try
        {
            var modes = await _playbackControlService.GetPlaybackModesAsync();
            if (modes is null) return;

            System.Windows.Application.Current.Dispatcher.Invoke(() =>
            {
                IsShuffleEnabled = modes.Value.Shuffle;
                CurrentRepeatMode = modes.Value.Repeat;
            });
        }
        catch (Exception exception)
        {
            LogError(exception);
        }
    }
}
