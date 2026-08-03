using System;
using System.Collections.Generic;
using System.IO;
using FinalTick.App.Models;
using Windows.Media.Core;
using Windows.Media.Playback;

namespace FinalTick.App.Services;

/// <summary>
/// 播放用户在设置里指定的提示音。每种提示各持有一个 MediaPlayer，
/// 路径没配或文件不在就静默跳过。
/// </summary>
public sealed class SoundService : IDisposable
{
    private readonly Dictionary<CueKind, MediaPlayer> _players = [];
    private readonly Dictionary<CueKind, string> _loaded = [];
    private bool _disposed;

    /// <summary>按当前设置播放对应提示音；未配置则什么都不做。</summary>
    public void Play(CueKind kind)
    {
        if (_disposed)
        {
            return;
        }

        var path = AppSettings.Current.GetSoundPath(kind);
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            return;
        }

        try
        {
            if (!_players.TryGetValue(kind, out var player))
            {
                player = new MediaPlayer { AutoPlay = false };
                _players[kind] = player;
            }

            // 换了文件才重建 source，重复播同一个只需回到开头。
            if (!_loaded.TryGetValue(kind, out var current) ||
                !string.Equals(current, path, StringComparison.OrdinalIgnoreCase))
            {
                player.Source = MediaSource.CreateFromUri(new Uri(path));
                _loaded[kind] = path;
            }
            else
            {
                player.PlaybackSession.Position = TimeSpan.Zero;
            }

            player.Volume = AppSettings.Current.GetVolume(kind);
            player.Play();
        }
        catch (Exception)
        {
            // 音频解码失败不该打断考试。
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;

        foreach (var player in _players.Values)
        {
            try
            {
                player.Dispose();
            }
            catch (Exception)
            {
                // 忽略释放期异常。
            }
        }

        _players.Clear();
        _loaded.Clear();
    }
}
