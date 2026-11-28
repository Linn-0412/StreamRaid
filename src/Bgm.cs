using System.Collections.Generic;
using Godot;

namespace StreamRaid;

/// <summary>
/// BGM(制作: りんのゲーム部屋)。assets/bgm/*.ogg を場面ごとに切り替える。
/// 曲は短いので全部ループ。切り替えは 1 秒のクロスフェード。
/// ファイルは配信で話し声の後ろに流れる大きさ(-24 LUFS)にそろえてあり、設定の「BGM の音量」でさらに調整できる。
/// 元の WAV は BGM/ フォルダ(.gdignore でゲームには含めない)。
/// </summary>
public static class Bgm
{
    const float Fade = 1f;
    static readonly AudioStreamPlayer[] Players = new AudioStreamPlayer[2];
    static readonly Dictionary<string, AudioStream> Cache = new();
    static int _cur;
    static string _key;
    static Tween _tween;

    /// <summary>0〜100(設定の「BGM の音量」)。</summary>
    public static int Volume
    {
        get => _volume;
        set { _volume = Mathf.Clamp(value, 0, 100); if (Players[_cur] != null && _key != null) Players[_cur].VolumeDb = TargetDb; }
    }
    static int _volume = 70;
    static float TargetDb => _volume <= 0 ? -80 : Mathf.LinearToDb(_volume / 100f);

    public static void Init(Node owner)
    {
        for (int i = 0; i < Players.Length; i++)
        {
            // 設定画面での一時停止中も流し続ける
            Players[i] = new AudioStreamPlayer { ProcessMode = Node.ProcessModeEnum.Always, VolumeDb = -80 };
            owner.AddChild(Players[i]);
        }
    }

    /// <summary>
    /// 曲を切り替える(同じ曲なら何もしない)。key: lobby / stratum1〜5 / guardian / final_guardian / result / credits
    /// </summary>
    public static void Play(string key)
    {
        if (key == _key || Players[0] == null) return;
        var stream = Load(key);
        if (stream == null) return;
        _key = key;
        GD.Print($"[bgm] {key}");
        var from = Players[_cur];
        _cur = 1 - _cur;
        var to = Players[_cur];
        to.Stream = stream;
        to.VolumeDb = -40;
        to.Play();

        _tween?.Kill();
        _tween = to.CreateTween().SetParallel();
        _tween.TweenProperty(to, "volume_db", TargetDb, Fade);
        if (from.Playing) _tween.TweenProperty(from, "volume_db", -60f, Fade);
        _tween.Chain().TweenCallback(Callable.From(() => from.Stop()));
    }

    static AudioStream Load(string key)
    {
        if (Cache.TryGetValue(key, out var s)) return s;
        var path = $"res://assets/bgm/{key}.ogg";
        if (!ResourceLoader.Exists(path)) { GD.PushWarning($"BGM がありません: {path}"); return null; }
        var stream = GD.Load<AudioStream>(path);
        if (stream is AudioStreamOggVorbis ogg) ogg.Loop = true;
        Cache[key] = stream;
        return stream;
    }
}
