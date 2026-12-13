using System.Runtime.InteropServices;
using System.Text;

namespace SelfStudy.Gui.Common;

/// <summary>배경 음악 종류: 메뉴 화면 · 학습 중 (화면마다 StudyPage.Music)</summary>
public enum BgmTrack { None, Menu, Progress }

/// <summary>
/// 배경 음악 (exe 옆 bgm\menu.mp3 · progress.mp3 = assets/bgm, tools/build_bgm.ps1 로 만듦).
/// Windows 내장 MCI 로 반복 재생. 곡을 바꾸면 이전 곡은 멈춰 두었다가 돌아오면 이어서 재생.
/// 파일이 없거나 소리 장치가 없으면 조용히 넘어감 (학습은 그대로)
/// </summary>
public sealed class BgmPlayer : IDisposable
{
    /// <summary>음량 (0~1000): 효과음 · 말소리보다 작게</summary>
    public const int Volume = 300;

    [DllImport("winmm.dll", CharSet = CharSet.Unicode)]
    static extern int mciSendString(string command, StringBuilder? result, int length, IntPtr callback);

    readonly string dir;
    readonly HashSet<BgmTrack> opened = [];
    BgmTrack current = BgmTrack.None;
    bool enabled = true, suspended;

    public BgmPlayer(string dir) => this.dir = dir;

    /// <summary>켜기 · 끄기 (설정 › 배경 음악)</summary>
    public bool Enabled
    {
        get => enabled;
        set { enabled = value; Update(); }
    }

    /// <summary>바꿀 곡 (같은 곡이면 그대로 이어서)</summary>
    public void Play(BgmTrack track)
    {
        if (track == current) { Update(); return; }
        Pause(current);
        current = track;
        Update();
    }

    /// <summary>창을 내렸을 때 멈춤 · 다시 올리면 이어서</summary>
    public void Suspend(bool value)
    {
        suspended = value;
        Update();
    }

    void Update()
    {
        if (current == BgmTrack.None) return;
        if (!enabled || suspended) { Pause(current); return; }
        if (!Open(current)) return;
        Send($"play {Alias(current)} repeat");
    }

    bool Open(BgmTrack track)
    {
        if (opened.Contains(track)) return true;
        string path = Path.Combine(dir, track == BgmTrack.Menu ? "menu.mp3" : "progress.mp3");
        if (!File.Exists(path)) return false;
        if (Send($"open \"{path}\" type mpegvideo alias {Alias(track)}") != 0) return false;
        Send($"setaudio {Alias(track)} volume to {Volume}");
        opened.Add(track);
        return true;
    }

    void Pause(BgmTrack track)
    {
        if (opened.Contains(track)) Send($"pause {Alias(track)}");
    }

    static string Alias(BgmTrack track) => track == BgmTrack.Menu ? "ss_bgm_menu" : "ss_bgm_progress";

    static int Send(string command)
    {
        try { return mciSendString(command, null, 0, IntPtr.Zero); }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException) { return -1; }
    }

    public void Dispose()
    {
        foreach (var t in opened) Send($"close {Alias(t)}");
        opened.Clear();
    }
}
