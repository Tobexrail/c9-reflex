using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

/// <summary>
/// C9 Reflex — 60-second aim trainer.
/// Menu → countdown → round → results → instant replay.
/// Mouse and touch. High scores saved locally (user://c9reflex_scores.json).
/// Run with "-- --smoke-test" for a headless auto-played round (see _Ready).
/// </summary>
public partial class Main : Node2D
{
    private enum GameState { Menu, Countdown, Playing, Results }

    // Cloud9 blue on dark. All art is drawn in code; nothing is copied from any game.
    private static readonly Color BgColor = new Color(0.027f, 0.043f, 0.086f);
    private static readonly Color GridColor = new Color(0.10f, 0.20f, 0.35f, 0.35f);
    private static readonly Color NeonBlue = new Color(0.21f, 0.77f, 1.0f);
    private static readonly Color TextSoft = new Color(0.72f, 0.83f, 0.94f);
    private static readonly Color Gold = new Color(1.0f, 0.83f, 0.30f);
    private static readonly Color Danger = new Color(1.0f, 0.23f, 0.19f);
    private static readonly Color Footnote = new Color(0.35f, 0.48f, 0.62f);

    private const float RoundDuration = 60.0f;
    private const float TestDuration = 8.0f;
    private const int MaxTargets = 6;
    private const int TopScores = 5;
    private const string ScoresPath = "user://c9reflex_scores.json";

    private readonly Rect2 _arena = new Rect2(40, 100, 1200, 580);

    private GameState _state = GameState.Menu;
    private Node2D _arenaNode;
    private Sfx _sfx;
    private CanvasLayer _ui;

    private Control _hud;
    private Label _scoreLabel;
    private Label _timerLabel;
    private Label _comboLabel;
    private Label _countdownLabel;
    private Control _menu;
    private Label _bestLabel;
    private Control _results;
    private Label _resultsScore;
    private Label _resultsNewBest;
    private Label _resultsStats;
    private Label _resultsTable;

    private float _roundTimeLeft;
    private float _roundDuration = RoundDuration;
    private float _spawnTimer;
    private float _countdownT;
    private int _countdownStep = -1;
    private float _goTimer;
    private int _score;
    private int _hits;
    private int _shots;
    private int _streak;
    private int _multiplier = 1;
    private int _bestStreak;
    private int _bestMultiplier = 1;
    private int _spawned;

    private readonly List<Target> _targets = new();
    private readonly RandomNumberGenerator _rng = new();
    private List<ScoreEntry> _highScores = new();

    private bool _smokeTest;
    private float _autoClickTimer;

    private class ScoreEntry
    {
        public int Score;
        public int Accuracy;
        public string Date = "";
    }

    public override void _Ready()
    {
        _rng.Randomize();
        _arenaNode = GetNode<Node2D>("Arena");
        _sfx = GetNode<Sfx>("Sfx");
        _ui = GetNode<CanvasLayer>("UI");
        GetViewport().SizeChanged += QueueRedraw;

        BuildUi();
        LoadScores();
        ShowMenu();

        var args = OS.GetCmdlineUserArgs();
        _smokeTest = args.Contains("--smoke-test");
        if (_smokeTest)
        {
            GD.Print("SMOKE TEST MODE — auto-playing a short round");
            CallDeferred(MethodName.StartRound);
        }
    }

    public override void _Draw()
    {
        Vector2 size = GetViewportRect().Size;
        DrawRect(new Rect2(Vector2.Zero, size), BgColor);
        for (float x = 0; x <= size.X; x += 64f)
        {
            DrawLine(new Vector2(x, 0), new Vector2(x, size.Y), GridColor, 1f);
        }
        for (float y = 0; y <= size.Y; y += 64f)
        {
            DrawLine(new Vector2(0, y), new Vector2(size.X, y), GridColor, 1f);
        }
        DrawRect(_arena, new Color(0.21f, 0.77f, 1.0f, 0.25f), false, 2f);
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;

        switch (_state)
        {
            case GameState.Countdown:
                _countdownT -= dt;
                int step = Mathf.CeilToInt(_countdownT);
                if (step != _countdownStep && step > 0)
                {
                    _countdownStep = step;
                    _countdownLabel.Text = step.ToString();
                    _sfx.PlayCount();
                }
                if (_countdownT <= 0f)
                {
                    _state = GameState.Playing;
                    _roundTimeLeft = _roundDuration;
                    _countdownLabel.Text = "GO!";
                    _sfx.PlayGo();
                    _goTimer = 0.6f;
                    _spawnTimer = 0.2f;
                    UpdateHud();
                }
                break;

            case GameState.Playing:
                if (_goTimer > 0f)
                {
                    _goTimer -= dt;
                    if (_goTimer <= 0f)
                    {
                        _countdownLabel.Text = "";
                    }
                }

                _roundTimeLeft -= dt;
                _timerLabel.Text = Mathf.Max(0f, _roundTimeLeft).ToString("F1");
                if (_roundTimeLeft <= 10f)
                {
                    _timerLabel.AddThemeColorOverride("font_color", Danger);
                }

                _spawnTimer -= dt;
                if (_spawnTimer <= 0f)
                {
                    float progress = 1.0f - _roundTimeLeft / _roundDuration;
                    _spawnTimer = Mathf.Lerp(0.9f, 0.45f, progress);
                    PruneTargets();
                    if (_targets.Count < MaxTargets)
                    {
                        SpawnTarget();
                    }
                }
                PruneTargets();

                if (_smokeTest)
                {
                    AutoClick(dt);
                }

                if (_roundTimeLeft <= 0f)
                {
                    EndRound();
                }
                break;
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (_state != GameState.Playing)
        {
            return;
        }

        if (@event is InputEventMouseButton mb && mb.Pressed && mb.ButtonIndex == MouseButton.Left)
        {
            HandleShot(GetGlobalMousePosition());
        }
        else if (@event is InputEventScreenTouch st && st.Pressed)
        {
            Vector2 p = GetCanvasTransform().AffineInverse() * st.Position;
            HandleShot(p);
        }
    }

    private void ShowMenu()
    {
        _state = GameState.Menu;
        _results.Visible = false;
        _hud.Visible = false;
        _countdownLabel.Text = "";
        _bestLabel.Text = _highScores.Count > 0 ? $"BEST {_highScores[0].Score:N0}" : "BEST —";
        _menu.Visible = true;
    }

    private void StartRound()
    {
        foreach (var t in _targets)
        {
            if (GodotObject.IsInstanceValid(t))
            {
                t.QueueFree();
            }
        }
        _targets.Clear();

        _score = 0;
        _hits = 0;
        _shots = 0;
        _streak = 0;
        _multiplier = 1;
        _bestStreak = 0;
        _bestMultiplier = 1;
        _spawned = 0;
        _roundDuration = _smokeTest ? TestDuration : RoundDuration;

        _menu.Visible = false;
        _results.Visible = false;
        _hud.Visible = true;
        _timerLabel.Text = _roundDuration.ToString("F1");
        _timerLabel.AddThemeColorOverride("font_color", Colors.White);
        _countdownLabel.Text = "3";
        _countdownStep = 3;
        _countdownT = 3.0f;
        _state = GameState.Countdown;
        _sfx.PlayCount();
        UpdateHud();
    }

    private void EndRound()
    {
        _state = GameState.Results;

        foreach (var t in _targets)
        {
            if (GodotObject.IsInstanceValid(t))
            {
                t.QueueFree();
            }
        }
        _targets.Clear();

        int acc = _shots > 0 ? (int)Mathf.Round(_hits * 100.0f / _shots) : 0;
        bool isBest = false;
        if (_score > 0)
        {
            isBest = AddScore(_score, acc);
        }

        _resultsScore.Text = _score.ToString("N0");
        _resultsNewBest.Visible = isBest;
        _resultsStats.Text = $"Accuracy {acc}%  ·  Hits {_hits}  ·  Shots {_shots}  ·  Best combo ×{_bestMultiplier} ({_bestStreak} in a row)";
        _resultsTable.Text = BuildTableText();
        _hud.Visible = false;
        _countdownLabel.Text = "";
        _results.Visible = true;
        _sfx.PlayEnd();

        GD.Print($"ROUND END score={_score} acc={acc} hits={_hits} shots={_shots} bestCombo=x{_bestMultiplier} spawned={_spawned}");
        if (_smokeTest)
        {
            GD.Print($"SMOKE-TEST RESULT score={_score} acc={acc} hits={_hits} shots={_shots} bestCombo=x{_bestMultiplier} spawned={_spawned} highscores={_highScores.Count}");
            GetTree().Quit();
        }
    }

    private void SpawnTarget()
    {
        float progress = 1.0f - _roundTimeLeft / _roundDuration;
        float roll = _rng.Randf();
        Target.Kind kind = roll < 0.70f ? Target.Kind.Standard
            : roll < 0.85f ? Target.Kind.Bonus
            : Target.Kind.Decoy;

        var target = new Target();
        target.TargetKind = kind;
        target.ArenaRect = _arena;

        if (kind == Target.Kind.Bonus)
        {
            target.Radius = Mathf.Lerp(20f, 16f, progress);
            target.Lifetime = 0.9f;
            float angle = _rng.Randf() * Mathf.Tau;
            float speed = Mathf.Lerp(130f, 230f, progress);
            target.Velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed;
        }
        else
        {
            target.Radius = kind == Target.Kind.Decoy
                ? Mathf.Lerp(34f, 28f, progress)
                : Mathf.Lerp(34f, 26f, progress);
            target.Lifetime = Mathf.Lerp(1.25f, 0.85f, progress);
            target.Velocity = Vector2.Zero;
        }

        // Find a spot that does not overlap other live targets (up to 6 tries).
        Vector2 pos = Vector2.Zero;
        for (int i = 0; i < 6; i++)
        {
            pos = new Vector2(
                _rng.RandfRange(_arena.Position.X + target.Radius, _arena.End.X - target.Radius),
                _rng.RandfRange(_arena.Position.Y + target.Radius, _arena.End.Y - target.Radius));
            bool ok = true;
            foreach (var t in _targets)
            {
                if (GodotObject.IsInstanceValid(t) && t.IsAlive && t.Position.DistanceTo(pos) < 100f)
                {
                    ok = false;
                    break;
                }
            }
            if (ok)
            {
                break;
            }
        }

        target.Position = pos;
        _arenaNode.AddChild(target);
        _targets.Add(target);
        _spawned++;
    }

    private void HandleShot(Vector2 pos)
    {
        if (_state != GameState.Playing)
        {
            return;
        }

        _shots++;
        Target hit = null;
        foreach (var t in _targets)
        {
            if (GodotObject.IsInstanceValid(t) && t.IsAlive && t.Position.DistanceTo(pos) <= t.Radius)
            {
                hit = t;
                break;
            }
        }

        if (hit == null)
        {
            // Miss: the combo breaks.
            _streak = 0;
            _multiplier = 1;
            _sfx.PlayMiss();
            UpdateHud();
            return;
        }

        if (hit.TargetKind == Target.Kind.Decoy)
        {
            _score = Math.Max(0, _score - 150);
            _streak = 0;
            _multiplier = 1;
            _sfx.PlayDecoy();
            SpawnFloatText(hit.Position, "-150", Danger);
            hit.Hit();
            UpdateHud();
            return;
        }

        int basePts = hit.TargetKind == Target.Kind.Bonus ? 250 : 100;
        _hits++;
        _streak++;
        _bestStreak = Math.Max(_bestStreak, _streak);

        int newMult = MultiplierForStreak(_streak);
        if (newMult > _multiplier)
        {
            _multiplier = newMult;
            _bestMultiplier = Math.Max(_bestMultiplier, newMult);
            _sfx.PlayComboUp();
            FlashCombo();
        }
        else
        {
            _sfx.PlayHit(hit.TargetKind == Target.Kind.Bonus);
        }

        int pts = basePts * _multiplier;
        _score += pts;
        SpawnFloatText(hit.Position, $"+{pts}", hit.TargetKind == Target.Kind.Bonus ? Gold : NeonBlue);
        hit.Hit();
        UpdateHud();
    }

    private static int MultiplierForStreak(int streak)
    {
        if (streak >= 10) return 5;
        if (streak >= 6) return 3;
        if (streak >= 3) return 2;
        return 1;
    }

    private void PruneTargets()
    {
        _targets.RemoveAll(t => !GodotObject.IsInstanceValid(t) || !t.IsAlive);
    }

    private void UpdateHud()
    {
        _scoreLabel.Text = $"SCORE {_score:N0}";
        _comboLabel.Text = $"COMBO ×{_multiplier}";
    }

    private void FlashCombo()
    {
        _comboLabel.Modulate = Gold;
        var tw = CreateTween();
        tw.TweenProperty(_comboLabel, "modulate", Colors.White, 0.5f);
    }

    private void SpawnFloatText(Vector2 pos, string text, Color color)
    {
        var label = new Label();
        label.Text = text;
        label.AddThemeFontSizeOverride("font_size", 28);
        label.AddThemeColorOverride("font_color", color);
        label.AddThemeColorOverride("font_outline_color", new Color(0, 0, 0, 0.8f));
        label.AddThemeConstantOverride("outline_size", 6);
        label.Position = pos + new Vector2(-24, -16);
        label.MouseFilter = Control.MouseFilterEnum.Ignore;
        _hud.AddChild(label);

        var tw = label.CreateTween();
        tw.TweenProperty(label, "position:y", label.Position.Y - 48, 0.7f);
        tw.Parallel().TweenProperty(label, "modulate:a", 0.0f, 0.7f);
        tw.TweenCallback(Callable.From(label.QueueFree));
    }

    private void AutoClick(float dt)
    {
        // Headless smoke test: play the round by clicking live targets.
        _autoClickTimer -= dt;
        if (_autoClickTimer > 0f)
        {
            return;
        }
        _autoClickTimer = 0.25f;
        PruneTargets();
        if (_targets.Count > 0)
        {
            var t = _targets[_rng.RandiRange(0, _targets.Count - 1)];
            HandleShot(t.Position);
        }
        else
        {
            HandleShot(new Vector2(_rng.RandfRange(60, 1220), _rng.RandfRange(120, 660)));
        }
    }

    // ---- High scores (local top 5) ----

    private bool AddScore(int score, int acc)
    {
        _highScores.Add(new ScoreEntry
        {
            Score = score,
            Accuracy = acc,
            Date = Time.GetDateStringFromSystem()
        });
        _highScores.Sort((a, b) => b.Score.CompareTo(a.Score));
        bool isBest = _highScores.Count > 0 && _highScores[0].Score == score && score > 0;
        if (_highScores.Count > TopScores)
        {
            _highScores.RemoveRange(TopScores, _highScores.Count - TopScores);
        }
        SaveScores();
        return isBest;
    }

    private string BuildTableText()
    {
        if (_highScores.Count == 0)
        {
            return "No scores yet — be the first!";
        }

        var lines = new List<string> { "TOP SCORES" };
        for (int i = 0; i < _highScores.Count; i++)
        {
            var e = _highScores[i];
            lines.Add($"{i + 1}.  {e.Score:N0}  —  {e.Accuracy}%  —  {e.Date}");
        }
        return string.Join("\n", lines);
    }

    private void LoadScores()
    {
        _highScores = new List<ScoreEntry>();
        if (!FileAccess.FileExists(ScoresPath))
        {
            return;
        }

        using var f = FileAccess.Open(ScoresPath, FileAccess.ModeFlags.Read);
        if (f == null)
        {
            return;
        }

        var json = new Json();
        if (json.Parse(f.GetAsText()) != Error.Ok)
        {
            return;
        }

        if (json.Data.VariantType == Variant.Type.Array)
        {
            var arr = json.Data.AsGodotArray();
            foreach (Variant item in arr)
            {
                if (item.VariantType == Variant.Type.Dictionary)
                {
                    var d = item.AsGodotDictionary();
                    int score = 0;
                    int acc = 0;
                    string date = "";
                    if (d.TryGetValue("score", out Variant sv)) score = (int)sv.AsDouble();
                    if (d.TryGetValue("acc", out Variant av)) acc = (int)av.AsDouble();
                    if (d.TryGetValue("date", out Variant dv)) date = dv.AsString();
                    _highScores.Add(new ScoreEntry { Score = score, Accuracy = acc, Date = date });
                }
            }
        }
    }

    private void SaveScores()
    {
        var arr = new Godot.Collections.Array();
        foreach (var e in _highScores)
        {
            var d = new Godot.Collections.Dictionary
            {
                ["score"] = e.Score,
                ["acc"] = e.Accuracy,
                ["date"] = e.Date
            };
            arr.Add(d);
        }

        using var f = FileAccess.Open(ScoresPath, FileAccess.ModeFlags.Write);
        if (f == null)
        {
            return;
        }
        f.StoreString(Json.Stringify(arr));
    }

    // ---- UI (built in code so the scene file stays trivial) ----

    private Label MakeLabel(string text, int fontSize, Color color)
    {
        var l = new Label();
        l.Text = text;
        l.AddThemeFontSizeOverride("font_size", fontSize);
        l.AddThemeColorOverride("font_color", color);
        l.MouseFilter = Control.MouseFilterEnum.Ignore;
        return l;
    }

    private Button MakeButton(string text, int fontSize)
    {
        var b = new Button();
        b.Text = text;
        b.AddThemeFontSizeOverride("font_size", fontSize);
        b.CustomMinimumSize = new Vector2(280, 72);

        var normal = new StyleBoxFlat();
        normal.BgColor = new Color(0.05f, 0.35f, 0.75f);
        normal.SetCornerRadiusAll(12);
        normal.ContentMarginLeft = 24;
        normal.ContentMarginRight = 24;
        normal.ContentMarginTop = 12;
        normal.ContentMarginBottom = 12;

        var hover = (StyleBoxFlat)normal.Duplicate();
        hover.BgColor = new Color(0.08f, 0.45f, 0.95f);
        var pressed = (StyleBoxFlat)normal.Duplicate();
        pressed.BgColor = new Color(0.03f, 0.25f, 0.55f);

        b.AddThemeStyleboxOverride("normal", normal);
        b.AddThemeStyleboxOverride("hover", hover);
        b.AddThemeStyleboxOverride("pressed", pressed);
        b.AddThemeStyleboxOverride("focus", new StyleBoxEmpty());
        b.AddThemeColorOverride("font_color", Colors.White);
        b.AddThemeColorOverride("font_hover_color", Colors.White);
        b.AddThemeColorOverride("font_pressed_color", Colors.White);
        return b;
    }

    private void BuildUi()
    {
        // HUD (full-rect, click-through)
        _hud = new Control();
        _hud.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _hud.MouseFilter = Control.MouseFilterEnum.Ignore;
        _ui.AddChild(_hud);

        _scoreLabel = MakeLabel("SCORE 0", 32, Colors.White);
        _scoreLabel.Position = new Vector2(24, 14);
        _hud.AddChild(_scoreLabel);

        _timerLabel = MakeLabel("60.0", 44, Colors.White);
        _timerLabel.AnchorLeft = 0.5f;
        _timerLabel.AnchorRight = 0.5f;
        _timerLabel.OffsetLeft = -120;
        _timerLabel.OffsetRight = 120;
        _timerLabel.OffsetTop = 6;
        _timerLabel.OffsetBottom = 62;
        _timerLabel.HorizontalAlignment = HorizontalAlignment.Center;
        _hud.AddChild(_timerLabel);

        _comboLabel = MakeLabel("COMBO ×1", 32, NeonBlue);
        _comboLabel.AnchorLeft = 1f;
        _comboLabel.AnchorRight = 1f;
        _comboLabel.OffsetLeft = -280;
        _comboLabel.OffsetRight = -24;
        _comboLabel.OffsetTop = 14;
        _comboLabel.OffsetBottom = 56;
        _comboLabel.HorizontalAlignment = HorizontalAlignment.Right;
        _hud.AddChild(_comboLabel);

        _countdownLabel = MakeLabel("", 120, NeonBlue);
        _countdownLabel.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _countdownLabel.HorizontalAlignment = HorizontalAlignment.Center;
        _countdownLabel.VerticalAlignment = VerticalAlignment.Center;
        _hud.AddChild(_countdownLabel);

        // Menu
        _menu = new Control();
        _menu.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _menu.MouseFilter = Control.MouseFilterEnum.Ignore;
        _ui.AddChild(_menu);

        var menuCenter = new CenterContainer();
        menuCenter.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        menuCenter.MouseFilter = Control.MouseFilterEnum.Ignore;
        _menu.AddChild(menuCenter);

        var menuBox = new VBoxContainer();
        menuBox.Alignment = BoxContainer.AlignmentMode.Center;
        menuBox.AddThemeConstantOverride("separation", 18);
        menuCenter.AddChild(menuBox);

        var title = MakeLabel("C9 REFLEX", 96, NeonBlue);
        title.HorizontalAlignment = HorizontalAlignment.Center;
        menuBox.AddChild(title);

        var sub = MakeLabel("Cloud9 booth aim trainer", 28, TextSoft);
        sub.HorizontalAlignment = HorizontalAlignment.Center;
        menuBox.AddChild(sub);

        _bestLabel = MakeLabel("BEST —", 24, Gold);
        _bestLabel.HorizontalAlignment = HorizontalAlignment.Center;
        menuBox.AddChild(_bestLabel);

        var play = MakeButton("PLAY", 36);
        play.Pressed += StartRound;
        var playCenter = new CenterContainer();
        playCenter.MouseFilter = Control.MouseFilterEnum.Ignore;
        playCenter.AddChild(play);
        menuBox.AddChild(playCenter);

        var howto = MakeLabel("Click the blue targets — don't touch the red X.\nChain hits to raise your combo. 60 seconds.", 20, TextSoft);
        howto.HorizontalAlignment = HorizontalAlignment.Center;
        menuBox.AddChild(howto);

        var foot = MakeLabel("Godot + C#  ·  Cloud9 x JetBrains Hackathon 2026", 14, Footnote);
        foot.HorizontalAlignment = HorizontalAlignment.Center;
        menuBox.AddChild(foot);

        // Results
        _results = new Control();
        _results.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _results.MouseFilter = Control.MouseFilterEnum.Ignore;
        _results.Visible = false;
        _ui.AddChild(_results);

        var resCenter = new CenterContainer();
        resCenter.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        resCenter.MouseFilter = Control.MouseFilterEnum.Ignore;
        _results.AddChild(resCenter);

        var resBox = new VBoxContainer();
        resBox.Alignment = BoxContainer.AlignmentMode.Center;
        resBox.AddThemeConstantOverride("separation", 14);
        resCenter.AddChild(resBox);

        var timeUp = MakeLabel("TIME!", 72, NeonBlue);
        timeUp.HorizontalAlignment = HorizontalAlignment.Center;
        resBox.AddChild(timeUp);

        _resultsScore = MakeLabel("0", 64, Colors.White);
        _resultsScore.HorizontalAlignment = HorizontalAlignment.Center;
        resBox.AddChild(_resultsScore);

        _resultsNewBest = MakeLabel("NEW BEST!", 28, Gold);
        _resultsNewBest.HorizontalAlignment = HorizontalAlignment.Center;
        resBox.AddChild(_resultsNewBest);

        _resultsStats = MakeLabel("", 22, TextSoft);
        _resultsStats.HorizontalAlignment = HorizontalAlignment.Center;
        resBox.AddChild(_resultsStats);

        _resultsTable = MakeLabel("", 20, TextSoft);
        _resultsTable.HorizontalAlignment = HorizontalAlignment.Center;
        resBox.AddChild(_resultsTable);

        var btnRow = new HBoxContainer();
        btnRow.Alignment = BoxContainer.AlignmentMode.Center;
        btnRow.AddThemeConstantOverride("separation", 16);
        resBox.AddChild(btnRow);

        var again = MakeButton("PLAY AGAIN", 28);
        again.Pressed += StartRound;
        btnRow.AddChild(again);

        var menuBtn = MakeButton("MENU", 28);
        menuBtn.Pressed += ShowMenu;
        btnRow.AddChild(menuBtn);

        _hud.Visible = false;
    }
}
