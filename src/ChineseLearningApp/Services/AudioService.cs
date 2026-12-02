using System.Collections.Immutable;
using System.Text.RegularExpressions;
using Microsoft.UI.Dispatching;
using Windows.Foundation;
using Windows.Media.Core;
using Windows.Media.Playback;

namespace ChineseLearningApp.Services;

public sealed record AudioSegment(string Audio, string Tag);

public sealed class AudioService : IDisposable
{
    private static readonly Regex SafeAudioName =
        new(@"^[A-Za-z0-9_-]+\.mp3\z", RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private MediaPlayer? _player;
    private MediaPlaybackList? _list;
    private readonly Dictionary<MediaPlaybackItem, string> _tags = new();
    private readonly DispatcherQueue? _dispatcher = DispatcherQueue.GetForCurrentThread();
    private TypedEventHandler<MediaPlaybackSession, object>? _stateChangedHandler;
    private int _generation;
    private double _rate;

    public AudioService(double rate = 1.0) => _rate = rate;

    public double Rate => _rate;

    /// <summary>
    /// Resolves a content-supplied audio name to a file inside Assets/Audio.
    /// Rejects rooted paths, separators, traversal, URI schemes/UNC targets and
    /// anything outside the strict simple-name grammar.
    /// </summary>
    private static string? SafeAudioPath(string audio)
    {
        if (string.IsNullOrWhiteSpace(audio)) return null;
        if (Path.IsPathRooted(audio)) return null;
        if (audio.IndexOfAny(new[] { '/', '\\', Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar }) >= 0) return null;
        if (audio.Contains("..", StringComparison.Ordinal)) return null;
        if (Uri.TryCreate(audio, UriKind.Absolute, out _)) return null;
        if (!SafeAudioName.IsMatch(audio)) return null;
        return Path.Combine(AppContext.BaseDirectory, "Assets", "Audio", audio);
    }

    public static bool HasFile(string audio)
    {
        var path = SafeAudioPath(audio);
        return path != null && File.Exists(path);
    }

    public event EventHandler<string>? SegmentChanged;
    public event EventHandler? StateChanged;

    public bool IsPaused => _player?.PlaybackSession.PlaybackState == MediaPlaybackState.Paused;
    public bool IsStopped => _player == null || _player.PlaybackSession.PlaybackState == MediaPlaybackState.None;
    public bool HasTrack => _player != null;

    public void Play(string audio)
    {
        // Detach from the old player/list before replacing either one, even
        // when the caller never invoked Stop().
        ReleaseCurrent();
        var path = SafeAudioPath(audio);
        if (path == null) return;
        _player = new MediaPlayer { Source = MediaSource.CreateFromUri(new Uri(path)) };
        AttachState(_player);
        _player.PlaybackRate = _rate;
        _player.Play();
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    public void PlaySequence(IReadOnlyList<AudioSegment> segments)
    {
        ReleaseCurrent();
        if (segments.Count == 0) return;

        _list = new MediaPlaybackList();
        _tags.Clear();
        foreach (var segment in segments)
        {
            var path = SafeAudioPath(segment.Audio);
            if (path == null) continue;
            var item = new MediaPlaybackItem(MediaSource.CreateFromUri(new Uri(path)));
            _list.Items.Add(item);
            _tags[item] = segment.Tag;
        }
        if (_list.Items.Count == 0)
        {
            ReleaseCurrent();
            return;
        }

        // Snapshot the tag map so clearing it in ReleaseCurrent cannot race
        // the callback. A generation token invalidates any dispatcher callback
        // that is still queued when Stop/Dispose replaces the playback list.
        var tags = _tags.ToImmutableDictionary();
        var generation = ++_generation;
        _list.CurrentItemChanged += (_, args) =>
        {
            if (generation != _generation) return;
            var newItem = args.NewItem;
            if (newItem == null) return;
            _dispatcher?.TryEnqueue(() =>
            {
                if (generation != _generation) return;
                if (tags.TryGetValue(newItem, out var tag))
                    SegmentChanged?.Invoke(this, tag);
            });
        };
        _player = new MediaPlayer { Source = _list };
        AttachState(_player);
        _player.PlaybackRate = _rate;
        _player.Play();
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    public void Pause()
    {
        if (_player == null) return;
        _player.Pause();
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    public void Resume()
    {
        if (_player == null) return;
        if (_player.PlaybackSession.PlaybackState != MediaPlaybackState.Playing)
            _player.Play();
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    public void SetRate(double rate)
    {
        _rate = rate;
        if (_player != null) _player.PlaybackRate = rate;
    }

    public void Stop()
    {
        ReleaseCurrent();
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    public void Dispose() => Stop();

    /// <summary>
    /// Invalidates queued playback-list callbacks via the generation token and
    /// detaches the playback-state handler from the old player before discarding it.
    /// </summary>
    private void ReleaseCurrent()
    {
        _generation++;
        if (_player != null)
        {
            if (_stateChangedHandler != null)
                _player.PlaybackSession.PlaybackStateChanged -= _stateChangedHandler;
            _player.Pause();
            _player.Dispose();
            _player = null;
        }
        _stateChangedHandler = null;

        if (_list != null)
        {
            _list.Items.Clear();
            _list = null;
        }

        _tags.Clear();
    }

    private void AttachState(MediaPlayer player)
    {
        _stateChangedHandler = (_, _) =>
            _dispatcher?.TryEnqueue(() => StateChanged?.Invoke(this, EventArgs.Empty));
        player.PlaybackSession.PlaybackStateChanged += _stateChangedHandler;
    }
}
