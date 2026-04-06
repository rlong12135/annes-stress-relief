using Godot;
using System;

namespace BouncingBallDemo;

public partial class BallController : RigidBody3D
{
    private static bool s_roundActive;

    [Export]
    public bool IsGameController { get; set; }

    [Export]
    public Vector3 StartPosition { get; set; } = new(0.0f, 1.1f, 6.8f);

    [Export]
    public float ResetHeight { get; set; } = -4.0f;

    [Export]
    public NodePath PrimaryCameraPath { get; set; } = "../Camera3D";

    [Export]
    public NodePath SecondaryCameraPath { get; set; } = "../SideCamera3D";

    [Export]
    public NodePath FollowCameraPath { get; set; } = "../FollowCamera3D";

    [Export]
    public NodePath ScoreZonePath { get; set; } = "../ScoreZone";

    [Export]
    public NodePath TargetsRootPath { get; set; } = "../Targets";

    [Export]
    public NodePath ScoreLabelPath { get; set; } = "../CanvasLayer/Hud/ScoreLabel";

    [Export]
    public NodePath TimerLabelPath { get; set; } = "../CanvasLayer/Hud/TimerLabel";

    [Export]
    public NodePath ComboLabelPath { get; set; } = "../CanvasLayer/Hud/ComboLabel";

    [Export]
    public NodePath AimLabelPath { get; set; } = "../CanvasLayer/Hud/AimLabel";

    [Export]
    public NodePath MessageLabelPath { get; set; } = "../CanvasLayer/Hud/MessageLabel";

    [Export]
    public NodePath RoundTimerPath { get; set; } = "../RoundTimer";

    [Export]
    public NodePath TitleOverlayPath { get; set; } = "../CanvasLayer/TitleOverlay";

    [Export]
    public NodePath TitleLabelPath { get; set; } = "../CanvasLayer/TitleOverlay/Panel/VBox/TitleLabel";

    [Export]
    public NodePath TitleBodyPath { get; set; } = "../CanvasLayer/TitleOverlay/Panel/VBox/BodyLabel";

    [Export]
    public NodePath ScoreSoundPlayerPath { get; set; } = "../ScoreSoundPlayer";

    [Export]
    public NodePath StartSoundPlayerPath { get; set; } = "../StartSoundPlayer";

    [Export]
    public NodePath WinSoundPlayerPath { get; set; } = "../WinSoundPlayer";

    [Export]
    public NodePath LoseSoundPlayerPath { get; set; } = "../LoseSoundPlayer";

    [Export]
    public NodePath MusicPlayerPath { get; set; } = "../MusicPlayer";

    [Export]
    public float RoundLengthSeconds { get; set; } = 45.0f;

    [Export]
    public int PointsPerTarget { get; set; } = 10;

    [Export]
    public float ComboWindowSeconds { get; set; } = 3.0f;

    [Export]
    public float MinShotPower { get; set; } = 9.0f;

    [Export]
    public float MaxShotPower { get; set; } = 18.0f;

    [Export]
    public float PowerStep { get; set; } = 0.12f;

    [Export]
    public float AimStepDegrees { get; set; } = 55.0f;

    [Export]
    public float ShotUpwardLift { get; set; } = 2.6f;

    [Export]
    public float RecallDelaySeconds { get; set; } = 0.9f;

    [Export]
    public float AimGuideLength { get; set; } = 5.5f;

    [Export]
    public float ToppleDotThreshold { get; set; } = 0.55f;

    [Export]
    public float LateralMoveSpeed { get; set; } = 5.5f;

    [Export]
    public float MinLateralOffset { get; set; } = -5.5f;

    [Export]
    public float MaxLateralOffset { get; set; } = 5.5f;

    private Camera3D? _primaryCamera;
    private Camera3D? _secondaryCamera;
    private Camera3D? _followCamera;
    private Area3D? _scoreZone;
    private Node3D? _targetsRoot;
    private Label? _scoreLabel;
    private Label? _timerLabel;
    private Label? _comboLabel;
    private Label? _aimLabel;
    private Label? _messageLabel;
    private Timer? _roundTimer;
    private Control? _titleOverlay;
    private Label? _titleLabel;
    private Label? _titleBody;
    private AudioStreamPlayer? _scoreSoundPlayer;
    private AudioStreamPlayer? _startSoundPlayer;
    private AudioStreamPlayer? _winSoundPlayer;
    private AudioStreamPlayer? _loseSoundPlayer;
    private AudioStreamPlayer? _musicPlayer;
    private MeshInstance3D? _aimGuide;
    private int _cameraMode;
    private int _score;
    private int _scoredTargets;
    private int _targetCount;
    private int _comboMultiplier = 1;
    private double _timeLeft;
    private double _comboTimeLeft;
    private double _shotYawDegrees;
    private float _shotPower = 12.0f;
    private float _lateralOffset;
    private bool _shotReady;
    private double _settledTime;
    private double _shotTravelTime;

    public override void _Ready()
    {
        _primaryCamera = GetNodeOrNull<Camera3D>(PrimaryCameraPath);
        _secondaryCamera = GetNodeOrNull<Camera3D>(SecondaryCameraPath);
        _followCamera = GetNodeOrNull<Camera3D>(FollowCameraPath);

        if (!IsGameController)
        {
            Freeze = true;
            Sleeping = true;
            Visible = false;
            return;
        }

        _scoreZone = GetNodeOrNull<Area3D>(ScoreZonePath);
        _targetsRoot = GetNodeOrNull<Node3D>(TargetsRootPath);
        _scoreLabel = GetNodeOrNull<Label>(ScoreLabelPath);
        _timerLabel = GetNodeOrNull<Label>(TimerLabelPath);
        _comboLabel = GetNodeOrNull<Label>(ComboLabelPath);
        _aimLabel = GetNodeOrNull<Label>(AimLabelPath);
        _messageLabel = GetNodeOrNull<Label>(MessageLabelPath);
        _roundTimer = GetNodeOrNull<Timer>(RoundTimerPath);
        _titleOverlay = GetNodeOrNull<Control>(TitleOverlayPath);
        _titleLabel = GetNodeOrNull<Label>(TitleLabelPath);
        _titleBody = GetNodeOrNull<Label>(TitleBodyPath);
        _scoreSoundPlayer = GetNodeOrNull<AudioStreamPlayer>(ScoreSoundPlayerPath);
        _startSoundPlayer = GetNodeOrNull<AudioStreamPlayer>(StartSoundPlayerPath);
        _winSoundPlayer = GetNodeOrNull<AudioStreamPlayer>(WinSoundPlayerPath);
        _loseSoundPlayer = GetNodeOrNull<AudioStreamPlayer>(LoseSoundPlayerPath);
        _musicPlayer = GetNodeOrNull<AudioStreamPlayer>(MusicPlayerPath);
        _aimGuide = GetNodeOrNull<MeshInstance3D>("AimGuide");

        if (_scoreZone != null)
        {
            _scoreZone.BodyEntered += OnScoreZoneBodyEntered;
        }

        if (_roundTimer != null)
        {
            _roundTimer.Timeout += OnRoundTimedOut;
        }

        CacheTargets();
        PrepareSounds();
        SetCameraMode(0);
        ShowTitleScreen(
            "Easter Ball Challenge",
            "Aim the silver ball and knock over every target.\n\nQ / E moves the ball left and right.\nA / D changes aim.\nW / S changes shot power.\nSpace or Enter fires the shot and also starts a new round.");
        StartPreviewState();
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!IsGameController)
        {
            return;
        }

        HandleGameInput(delta);

        if (!s_roundActive)
        {
            return;
        }

        _timeLeft = Math.Max(0.0, _timeLeft - delta);

        if (_comboTimeLeft > 0.0)
        {
            _comboTimeLeft = Math.Max(0.0, _comboTimeLeft - delta);
            if (_comboTimeLeft == 0.0)
            {
                _comboMultiplier = 1;
            }
        }

        if (!_shotReady)
        {
            _shotTravelTime += delta;
            if (GlobalPosition.Y < ResetHeight)
            {
                QueueNextShot();
            }
            else if (LinearVelocity.Length() < 0.08f && AngularVelocity.Length() < 0.08f)
            {
                _settledTime += delta;
                if (_settledTime >= 0.8)
                {
                    QueueNextShot();
                }
            }
            else
            {
                _settledTime = 0.0;
            }
        }

        UpdateToppledTargets();
        UpdateHud();

        if (_scoredTargets >= _targetCount && _targetCount > 0)
        {
            FinishRound(won: true);
        }
    }

    private void HandleGameInput(double delta)
    {
        bool acceptPressed = Input.IsActionJustPressed("start_round") || Input.IsActionJustPressed("ui_accept");

        if (Input.IsActionJustPressed("restart_round"))
        {
            StartRound();
            return;
        }

        if (Input.IsActionJustPressed("switch_camera"))
        {
            SetCameraMode((_cameraMode + 1) % 2);
        }

        if (Input.IsActionJustPressed("switch_follow_camera"))
        {
            SetCameraMode(_cameraMode == 2 ? 0 : 2);
        }

        if (acceptPressed)
        {
            if (!s_roundActive)
            {
                StartRound();
            }
            else if (_shotReady)
            {
                FireShot();
            }
            else if (_shotTravelTime >= RecallDelaySeconds)
            {
                QueueNextShot();
            }
        }

        if (!s_roundActive || !_shotReady)
        {
            return;
        }

        float lateralInput =
            (Input.GetActionStrength("move_right") + Input.GetActionStrength("ui_right")) -
            (Input.GetActionStrength("move_left") + Input.GetActionStrength("ui_left"));
        if (Math.Abs(lateralInput) > 0.001f)
        {
            _lateralOffset = Math.Clamp(
                _lateralOffset + (lateralInput * LateralMoveSpeed * (float)delta),
                MinLateralOffset,
                MaxLateralOffset);
            GlobalPosition = StartPosition + new Vector3(_lateralOffset, 0.0f, 0.0f);
        }

        double aimInput = Input.GetActionStrength("aim_left") - Input.GetActionStrength("aim_right");
        if (Math.Abs(aimInput) > 0.001)
        {
            _shotYawDegrees = Math.Clamp(_shotYawDegrees + (aimInput * AimStepDegrees * delta), -38.0, 38.0);
        }

        float powerInput = Input.GetActionStrength("power_up") - Input.GetActionStrength("power_down");
        if (Math.Abs(powerInput) > 0.001f)
        {
            _shotPower = Math.Clamp(_shotPower + (powerInput * PowerStep * 60.0f * (float)delta), MinShotPower, MaxShotPower);
        }

        Rotation = new Vector3(0.0f, Mathf.DegToRad((float)_shotYawDegrees), 0.0f);
        UpdateHud();
    }

    private void StartRound()
    {
        _score = 0;
        _scoredTargets = 0;
        _comboMultiplier = 1;
        _comboTimeLeft = 0.0;
        _timeLeft = RoundLengthSeconds;
        s_roundActive = true;
        _titleOverlay?.Hide();
        _startSoundPlayer?.Play();
        ResetTargets();
        PrepareBallForShot();
        _roundTimer?.Start(RoundLengthSeconds);
        _messageLabel?.SetText("Knock over every target. Line up the shot, then fire.");
        UpdateHud();
    }

    private void StartPreviewState()
    {
        s_roundActive = false;
        _score = 0;
        _scoredTargets = 0;
        _comboMultiplier = 1;
        _comboTimeLeft = 0.0;
        _timeLeft = RoundLengthSeconds;
        ResetTargets();
        PrepareBallForShot();
        UpdateHud();
    }

    private void PrepareBallForShot()
    {
        Freeze = true;
        Sleeping = true;
        _shotReady = true;
        _settledTime = 0.0;
        _shotTravelTime = 0.0;
        GlobalPosition = StartPosition + new Vector3(_lateralOffset, 0.0f, 0.0f);
        LinearVelocity = Vector3.Zero;
        AngularVelocity = Vector3.Zero;
        Rotation = new Vector3(0.0f, Mathf.DegToRad((float)_shotYawDegrees), 0.0f);
        UpdateAimGuide();
    }

    private void FireShot()
    {
        _shotReady = false;
        _settledTime = 0.0;
        _shotTravelTime = 0.0;
        Freeze = false;
        Sleeping = false;
        Vector3 shotDirection = new(
            -Mathf.Sin(Mathf.DegToRad((float)_shotYawDegrees)),
            0.0f,
            -Mathf.Cos(Mathf.DegToRad((float)_shotYawDegrees)));
        Vector3 impulse = (shotDirection * _shotPower) + (Vector3.Up * ShotUpwardLift);
        ApplyCentralImpulse(impulse);
        ApplyTorqueImpulse(new Vector3(0.18f, 0.08f, 0.22f) * _shotPower);
        _messageLabel?.SetText("Shot away. Press Space again after a moment to ready the next ball.");
        UpdateAimGuide();
    }

    private void QueueNextShot()
    {
        PrepareBallForShot();
        _messageLabel?.SetText("Next ball ready. Adjust aim and power, then fire.");
    }

    private void FinishRound(bool won)
    {
        if (!s_roundActive)
        {
            return;
        }

        s_roundActive = false;
        _roundTimer?.Stop();
        PrepareBallForShot();

        if (won)
        {
            _messageLabel?.SetText($"All targets knocked over. Final score: {_score}.");
            ShowTitleScreen(
                "Round Won",
                $"You knocked over all {_targetCount} targets with {_timeLeft:0.0} seconds left.\n\nFinal score: {_score}\n\nPress Space, Enter, or T to play again.");
            _winSoundPlayer?.Play();
        }
        else
        {
            _messageLabel?.SetText($"Time ran out. Final score: {_score}.");
            ShowTitleScreen(
                "Round Lost",
                $"Time expired before every target was knocked over.\n\nFinal score: {_score}\nTargets toppled: {_scoredTargets}/{_targetCount}\n\nPress Space, Enter, or T to try again.");
            _loseSoundPlayer?.Play();
        }

        UpdateHud();
    }

    private void OnScoreZoneBodyEntered(Node3D body)
    {
        if (!_scoreZone?.Monitoring ?? true)
        {
            return;
        }

        if (!s_roundActive || !body.IsInGroup("targets"))
        {
            return;
        }

        if (body.GetMeta("scored", false).AsBool())
        {
            return;
        }

        body.SetMeta("zone_entered", true);
    }

    private void OnRoundTimedOut()
    {
        FinishRound(won: false);
    }

    private void ResetTargets()
    {
        if (_targetsRoot == null)
        {
            return;
        }

        foreach (Node child in _targetsRoot.GetChildren())
        {
            if (child is RigidBody3D target)
            {
                Vector3 startPosition = target.GetMeta("start_position").AsVector3();
                Basis startBasis = new(target.GetMeta("start_basis").AsQuaternion());
                target.Freeze = true;
                target.GlobalPosition = startPosition;
                target.GlobalBasis = startBasis;
                target.LinearVelocity = Vector3.Zero;
                target.AngularVelocity = Vector3.Zero;
                target.SetMeta("scored", false);
                target.SetMeta("zone_entered", false);
                target.Freeze = false;
            }
        }
    }

    private void CacheTargets()
    {
        _targetCount = 0;
        if (_targetsRoot == null)
        {
            return;
        }

        foreach (Node child in _targetsRoot.GetChildren())
        {
            if (child is Node3D node3D)
            {
                node3D.AddToGroup("targets");
                _targetCount += 1;
            }
        }
    }

    private void UpdateHud()
    {
        _scoreLabel?.SetText($"Score: {_score}");
        _timerLabel?.SetText($"Time: {Math.Ceiling(_timeLeft):00}");
        _comboLabel?.SetText(_comboTimeLeft > 0.0 ? $"Combo: x{_comboMultiplier}" : "Combo: x1");

        if (_aimLabel != null)
        {
            string stateText = _shotReady
                ? "Ready"
                : (_shotTravelTime >= RecallDelaySeconds ? "Space: next ball" : "Shot in motion");
            _aimLabel.Text = $"Lane: {_lateralOffset:+0.0;-0.0;0.0}  Aim: {_shotYawDegrees:+00;-00;00}°  Power: {_shotPower:0.0}  {stateText}";
        }

        UpdateAimGuide();
    }

    private void ShowTitleScreen(string heading, string body)
    {
        _titleOverlay?.Show();
        _titleLabel?.SetText(heading);
        _titleBody?.SetText(body);
    }

    private void SetCameraMode(int mode)
    {
        _cameraMode = mode;
        if (_primaryCamera != null)
        {
            _primaryCamera.Current = mode == 0;
        }

        if (_secondaryCamera != null)
        {
            _secondaryCamera.Current = mode == 1;
        }

        if (_followCamera != null)
        {
            _followCamera.Current = mode == 2;
        }
    }

    private void PrepareSounds()
    {
        if (_scoreSoundPlayer != null)
        {
            _scoreSoundPlayer.Stream = CreateToneStream(880.0, 0.10, 0.38f);
        }

        if (_startSoundPlayer != null)
        {
            _startSoundPlayer.Stream = CreateToneStream(523.25, 0.18, 0.32f);
        }

        if (_winSoundPlayer != null)
        {
            _winSoundPlayer.Stream = CreateToneStream(659.25, 0.30, 0.36f);
        }

        if (_loseSoundPlayer != null)
        {
            _loseSoundPlayer.Stream = CreateToneStream(220.0, 0.36, 0.34f);
        }

        if (_musicPlayer != null)
        {
            _musicPlayer.Stream = CreateRetroLoopStream();
            _musicPlayer.VolumeDb = -22.0f;
            if (!_musicPlayer.Playing)
            {
                _musicPlayer.Play();
            }
        }
    }

    private void UpdateAimGuide()
    {
        if (_aimGuide == null)
        {
            return;
        }

        _aimGuide.Visible = _shotReady;
        if (!_shotReady)
        {
            return;
        }

        float lengthScale = Mathf.Lerp(0.7f, 1.3f, Mathf.InverseLerp(MinShotPower, MaxShotPower, _shotPower));
        _aimGuide.Position = new Vector3(0.0f, 0.12f, -(AimGuideLength * lengthScale * 0.5f) - 0.7f);
        _aimGuide.Scale = new Vector3(0.08f, 0.08f, AimGuideLength * lengthScale);
    }

    private void UpdateToppledTargets()
    {
        if (_targetsRoot == null || !s_roundActive)
        {
            return;
        }

        foreach (Node child in _targetsRoot.GetChildren())
        {
            if (child is not RigidBody3D target)
            {
                continue;
            }

            if (target.GetMeta("scored", false).AsBool())
            {
                continue;
            }

            float uprightDot = target.GlobalBasis.Y.Dot(Vector3.Up);
            if (uprightDot > ToppleDotThreshold)
            {
                continue;
            }

            target.SetMeta("scored", true);
            _scoredTargets += 1;
            _comboMultiplier = _comboTimeLeft > 0.0 ? _comboMultiplier + 1 : 1;
            _comboTimeLeft = ComboWindowSeconds;
            _score += PointsPerTarget * _comboMultiplier;
            _messageLabel?.SetText(_comboMultiplier > 1
                ? $"Combo x{_comboMultiplier}. Another target went down."
                : "Target knocked over. Keep the chain going.");
            _scoreSoundPlayer?.Play();
        }
    }

    private static AudioStreamWav CreateToneStream(double frequency, double durationSeconds, float amplitude)
    {
        const int sampleRate = 44100;
        int sampleCount = (int)(sampleRate * durationSeconds);
        byte[] data = new byte[sampleCount * 2];

        for (int i = 0; i < sampleCount; i++)
        {
            double progress = (double)i / sampleCount;
            double attack = Math.Min(1.0, progress / 0.08);
            double release = Math.Min(1.0, (1.0 - progress) / 0.18);
            double envelope = Math.Min(attack, release);
            short sample = (short)(Math.Sin(2.0 * Math.PI * frequency * i / sampleRate) * amplitude * envelope * short.MaxValue);
            data[i * 2] = (byte)(sample & 0xff);
            data[(i * 2) + 1] = (byte)((sample >> 8) & 0xff);
        }

        return new AudioStreamWav
        {
            Format = AudioStreamWav.FormatEnum.Format16Bits,
            MixRate = sampleRate,
            Stereo = false,
            Data = data,
        };
    }

    private static AudioStreamWav CreateRetroLoopStream()
    {
        const int sampleRate = 22050;
        const int steps = 48;
        const double stepDuration = 0.18;
        int[] scale = { 392, 440, 494, 523, 587, 659, 698, 784 };
        Random random = new();
        int[] melody = new int[steps];
        int scaleIndex = random.Next(0, scale.Length);

        for (int i = 0; i < steps; i++)
        {
            bool strongBeat = i % 4 == 0;
            bool phraseEnd = i % 8 == 7;
            int motion = random.Next(-2, 3);

            if (strongBeat)
            {
                motion += random.Next(0, 2);
            }

            scaleIndex = Math.Clamp(scaleIndex + motion, 0, scale.Length - 1);
            int frequency = scale[scaleIndex];

            if (phraseEnd && random.NextDouble() < 0.65)
            {
                frequency = scale[Math.Max(0, scaleIndex - 1)];
            }
            else if (random.NextDouble() < 0.22)
            {
                frequency *= 2;
            }
            else if (random.NextDouble() < 0.18)
            {
                frequency = scale[Math.Max(0, scaleIndex - 2)];
            }

            melody[i] = frequency;
        }

        int totalSamples = (int)(melody.Length * stepDuration * sampleRate);
        byte[] data = new byte[totalSamples * 2];

        for (int noteIndex = 0; noteIndex < melody.Length; noteIndex++)
        {
            int frequency = melody[noteIndex];
            int startSample = (int)(noteIndex * stepDuration * sampleRate);
            int noteSamples = (int)(stepDuration * sampleRate);

            for (int i = 0; i < noteSamples; i++)
            {
                int sampleIndex = startSample + i;
                if (sampleIndex >= totalSamples)
                {
                    break;
                }

                double progress = (double)i / noteSamples;
                double attack = Math.Min(1.0, progress / 0.08);
                double release = Math.Min(1.0, (1.0 - progress) / 0.22);
                double envelope = Math.Min(attack, release);
                if ((noteIndex % 8) == 6)
                {
                    envelope *= 0.82;
                }

                double leadPhase = (frequency * i) / (double)sampleRate;
                double bassPhase = ((frequency / 2.0) * i) / sampleRate;
                double lead = Math.Sign(Math.Sin(2.0 * Math.PI * leadPhase)) * 0.18;
                double bass = Math.Sin(2.0 * Math.PI * bassPhase) * 0.07;
                double accent = (noteIndex % 4) == 0 ? 0.12 : ((noteIndex % 4) == 2 ? 0.05 : 0.0);
                double beat = (i < sampleRate * 0.022) ? accent : 0.0;
                double sparkle = ((noteIndex + 2) % 8 == 0 && progress > 0.45 && progress < 0.7) ? 0.04 : 0.0;
                short sample = (short)((lead + bass + beat + sparkle) * envelope * short.MaxValue);

                data[sampleIndex * 2] = (byte)(sample & 0xff);
                data[(sampleIndex * 2) + 1] = (byte)((sample >> 8) & 0xff);
            }
        }

        return new AudioStreamWav
        {
            Format = AudioStreamWav.FormatEnum.Format16Bits,
            MixRate = sampleRate,
            Stereo = false,
            LoopMode = AudioStreamWav.LoopModeEnum.Forward,
            LoopBegin = 0,
            LoopEnd = totalSamples,
            Data = data,
        };
    }
}
