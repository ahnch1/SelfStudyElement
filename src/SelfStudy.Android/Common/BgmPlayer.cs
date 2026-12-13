using Android.Content;
using Android.Media;

namespace SelfStudy.Droid;

/// <summary>배경 음악 종류: 메뉴 화면 · 학습 중 (화면마다 Page.Music)</summary>
public enum BgmTrack { None, Menu, Progress }

/// <summary>
/// 배경 음악 (Windows BgmPlayer 와 같은 동작): assets/bgm 의 menu.mp3 · progress.mp3 를 반복 재생.
/// 곡을 바꾸면 이전 곡은 멈춰 두었다가 돌아오면 이어서. 앱이 뒤로 가면 멈춤. 파일이 없으면 조용히 넘어감
/// </summary>
public sealed class BgmPlayer(Context context) : IDisposable
{
    /// <summary>음량 (0~1): Windows 300/1000 과 같게</summary>
    public const float Volume = 0.3f;

    readonly Dictionary<BgmTrack, MediaPlayer?> players = [];
    BgmTrack current = BgmTrack.None;
    bool enabled = true, suspended;

    public bool Enabled
    {
        get => enabled;
        set { enabled = value; Update(); }
    }

    public void Play(BgmTrack track)
    {
        if (track == current) { Update(); return; }
        Pause(current);
        current = track;
        Update();
    }

    /// <summary>앱이 화면에서 사라지면 멈춤 · 돌아오면 이어서</summary>
    public void Suspend(bool value)
    {
        suspended = value;
        Update();
    }

    void Update()
    {
        if (current == BgmTrack.None) return;
        if (!enabled || suspended) { Pause(current); return; }
        if (Get(current) is { IsPlaying: false } p) p.Start();
    }

    MediaPlayer? Get(BgmTrack track)
    {
        if (players.TryGetValue(track, out var p)) return p;
        try
        {
            using var fd = context.Assets!.OpenFd(track == BgmTrack.Menu ? "menu.mp3" : "progress.mp3");
            p = new MediaPlayer();
            p.SetAudioAttributes(new AudioAttributes.Builder()!.SetUsage(AudioUsageKind.Game)!.SetContentType(AudioContentType.Music)!.Build()!);
            p.SetDataSource(fd.FileDescriptor, fd.StartOffset, fd.Length);
            p.Looping = true;
            p.SetVolume(Volume, Volume);
            p.Prepare();
        }
        catch (Exception ex) when (ex is Java.IO.IOException or IOException or Java.Lang.IllegalStateException)
        {
            p = null;
        }
        players[track] = p;
        return p;
    }

    void Pause(BgmTrack track)
    {
        if (players.TryGetValue(track, out var p) && p is { IsPlaying: true }) p.Pause();
    }

    public void Dispose()
    {
        foreach (var p in players.Values) p?.Release();
        players.Clear();
    }
}
