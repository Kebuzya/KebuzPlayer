using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media.Imaging;
using Avalonia.VisualTree;
using KebuzPlayer.Models;
using KebuzPlayer.ViewModels;

namespace KebuzPlayer.Controls;

public sealed class RadioStationThumbnail : Image
{
    public static readonly StyledProperty<PlayerViewModel?> PlayerProperty =
        AvaloniaProperty.Register<RadioStationThumbnail, PlayerViewModel?>(nameof(Player));

    private PlayerViewModel? _subscribedPlayer;
    private int _loadVersion;

    public PlayerViewModel? Player
    {
        get => GetValue(PlayerProperty);
        set => SetValue(PlayerProperty, value);
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        SubscribeTo(Player);
        _ = LoadAsync();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        SubscribeTo(null);
        _loadVersion++;
        SetThumbnail(null);
        base.OnDetachedFromVisualTree(e);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property != PlayerProperty && change.Property != DataContextProperty) return;
        if (!this.IsAttachedToVisualTree()) return;
        if (change.Property == PlayerProperty) SubscribeTo(Player);
        SetThumbnail(null);
        _ = LoadAsync();
    }

    private void SubscribeTo(PlayerViewModel? player)
    {
        if (ReferenceEquals(_subscribedPlayer, player)) return;
        if (_subscribedPlayer != null) _subscribedPlayer.RadioCoverChanged -= OnCoverChanged;
        _subscribedPlayer = player;
        if (player != null) player.RadioCoverChanged += OnCoverChanged;
    }

    private void OnCoverChanged(string address)
    {
        if (DataContext is RadioStation station && station.Address == address) _ = LoadAsync();
    }

    private async Task LoadAsync()
    {
        int version = ++_loadVersion;
        if (Player is not { } player || DataContext is not RadioStation station) return;
        var thumbnail = await player.LoadRadioThumbnailAsync(station.Address);
        if (version == _loadVersion) SetThumbnail(thumbnail);
        else thumbnail?.Dispose();
    }

    private void SetThumbnail(Bitmap? thumbnail)
    {
        var previous = Source as Bitmap;
        Source = thumbnail;
        previous?.Dispose();
    }
}
