using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;
using Pulso.Core.Media;
using Pulso.Core.Models;
using Pulso.Core.Spotify;

namespace Pulso.App.ViewModels;

public sealed class PlayerViewModel : INotifyPropertyChanged
{
    private readonly IMediaSessionService _media;
    private readonly ISpotifyFavoriteService _favorites;
    private PlayerState _state = PlayerState.Disabled;
    private string _title = "Sin reproducción";
    private string _artist = "Spotify";
    private bool _isFavorite;
    private BitmapImage? _artwork;

    public PlayerViewModel(IMediaSessionService media, ISpotifyFavoriteService favorites)
    {
        _media = media;
        _favorites = favorites;
        _media.TrackChanged += (_, track) =>
        {
            System.Windows.Application.Current.Dispatcher.Invoke(() =>
            {
                Title = track?.Title ?? "Sin reproducción";
                Artist = track?.Artist ?? "Spotify";
                Artwork = track?.Artwork is { Length: > 0 } bytes
                    ? CreateArtwork(bytes)
                    : null;
                IsFavorite = false;
            });
        };
        _media.StateChanged += (_, state) =>
        {
            System.Windows.Application.Current.Dispatcher.Invoke(() => State = state);
        };

        PlayPauseCommand = new RelayCommand(_media.PlayPauseAsync, () => State != PlayerState.Disabled);
        PreviousCommand = new RelayCommand(_media.PreviousAsync, () => State != PlayerState.Disabled);
        NextCommand = new RelayCommand(_media.NextAsync, () => State != PlayerState.Disabled);
        FavoriteCommand = new RelayCommand(ToggleFavoriteAsync, () =>
            State != PlayerState.Disabled && _favorites.IsAuthenticated);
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

    public string Title { get => _title; private set => SetProperty(ref _title, value); }
    public string Artist { get => _artist; private set => SetProperty(ref _artist, value); }
    public bool IsFavorite { get => _isFavorite; private set => SetProperty(ref _isFavorite, value); }
    public bool IsDisabled => State == PlayerState.Disabled;
    public bool IsPaused => State == PlayerState.Paused;
    public bool IsPlaying => State == PlayerState.Playing;
    public string PlayPauseGlyph => State == PlayerState.Playing ? "Ⅱ" : "▶";
    public BitmapImage? Artwork { get => _artwork; private set => SetProperty(ref _artwork, value); }

    public ICommand PlayPauseCommand { get; }
    public ICommand PreviousCommand { get; }
    public ICommand NextCommand { get; }
    public ICommand FavoriteCommand { get; }

    public async Task InitializeAsync()
        => await _media.StartAsync();

    private async Task ToggleFavoriteAsync()
    {
        var track = new TrackInfo { Title = Title, Artist = Artist };
        IsFavorite = await _favorites.ToggleFavoriteAsync(track);
    }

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
}
