using System.Linq;
using Godot;

namespace StreamRaid;

/// <summary>
/// 開発用のコマンド入力(デバッグ版だけ。配布するリリース版には出ない)。
/// F12 で開閉し、コマンドを打って Enter。起動オプション(--start-floor など)を付け直さずに確認できる。
/// </summary>
public partial class DevConsole : CanvasLayer
{
    const string Help =
        "floor N    N 階へ(例: floor 21 / floor 5 で番人 / floor 100)\n" +
        "god        無敵の切り替え\n" +
        "kill       敵と番人をすべて倒す\n" +
        "credits    エンドロール\n" +
        "win / lose 結果発表(到達 / 全滅)\n" +
        "lobby      参加受付へ戻る\n" +
        "reset      進み具合(続きから)を消す / reset all で視聴者の記録も\n" +
        "bgm 名前   曲だけ切り替え(lobby / stratum1〜5 / guardian / final_guardian / result / credits)\n" +
        "help       この説明";

    PanelContainer _panel;
    LineEdit _input;
    Label _log;
    public bool Open => _panel.Visible;

    public override void _Ready()
    {
        Layer = 90;
        GD.Print("[dev] console ready (F12)");
        ProcessMode = ProcessModeEnum.Always;
        _panel = new PanelContainer { Visible = false };
        _panel.SetAnchorsPreset(Control.LayoutPreset.TopWide);
        _panel.OffsetLeft = 40; _panel.OffsetRight = -40; _panel.OffsetTop = 60;
        var bg = new StyleBoxFlat { BgColor = new Color(0.05f, 0.04f, 0.1f, 0.92f), ContentMarginLeft = 16, ContentMarginRight = 16, ContentMarginTop = 12, ContentMarginBottom = 12 };
        bg.SetCornerRadiusAll(8);
        _panel.AddThemeStyleboxOverride("panel", bg);
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 8);
        _log = new Label { Text = "デバッグ用コマンド(F12 で閉じる)\n" + Help };
        _log.AddThemeFontSizeOverride("font_size", 22);
        _log.AddThemeColorOverride("font_color", new Color("c9c3e6"));
        _input = new LineEdit { PlaceholderText = "コマンドを入力して Enter", CustomMinimumSize = new Vector2(0, 44) };
        _input.AddThemeFontSizeOverride("font_size", 24);
        _input.TextSubmitted += Run;
        box.AddChild(_log);
        box.AddChild(_input);
        _panel.AddChild(box);
        AddChild(_panel);
    }

    public override void _Input(InputEvent e)
    {
        if (e is not InputEventKey { Pressed: true, Echo: false } k) return;
        if (k.Keycode == Key.F12 || (Open && k.Keycode == Key.Escape))
        {
            _panel.Visible = k.Keycode == Key.F12 && !_panel.Visible;
            if (_panel.Visible) { _input.Clear(); _input.CallDeferred(Control.MethodName.GrabFocus); }
            else _input.ReleaseFocus();
            GetViewport().SetInputAsHandled();
        }
    }

    void Run(string text)
    {
        _input.Clear();
        var parts = text.Trim().Split(' ', System.StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0) return;
        var arg = parts.Length > 1 ? parts[1] : "";
        var result = Main.I.DevCommand(parts[0].ToLowerInvariant(), arg);
        _log.Text = $"> {text}\n{result ?? Help}";
        // 場面が変わるコマンドは閉じて見やすく
        if (parts[0] is "floor" or "credits" or "win" or "lose" or "lobby" or "reset") { _panel.Visible = false; _input.ReleaseFocus(); }
    }
}
