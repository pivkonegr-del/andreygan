using Godot;
using System;
using System.Collections.Generic;

public partial class Main : Node3D
{
    private Label _status = null!;
    private RoosterPlayer? _player;
    private readonly List<Node3D> _bots = new();
    private ENetMultiplayerPeer? _peer;
    private const int Port = 24567;

    public override void _Ready()
    {
        BuildWorld();
        BuildHud();
        SpawnLocalPlayer();
        SpawnBots();
        GetViewport().SizeChanged += LayoutHud;
        SetStatus("АНДРЕЙГАН • ОФФЛАЙН • ФЕРМА");
    }

    private StandardMaterial3D Mat(Color color, float roughness = 0.9f)
    {
        return new StandardMaterial3D { AlbedoColor = color, Roughness = roughness };
    }

    private void BuildWorld()
    {
        var worldEnv = new WorldEnvironment();
        var env = new Environment
        {
            BackgroundMode = Environment.BGMode.Color,
            BackgroundColor = new Color(0.48f, 0.72f, 0.86f),
            AmbientLightSource = Environment.AmbientSource.Color,
            AmbientLightColor = new Color(0.72f, 0.76f, 0.8f),
            AmbientLightEnergy = 0.8f
        };
        worldEnv.Environment = env;
        AddChild(worldEnv);

        var sun = new DirectionalLight3D
        {
            RotationDegrees = new Vector3(-48, -32, 0),
            ShadowEnabled = true,
            LightEnergy = 1.15f
        };
        AddChild(sun);

        AddStaticBox("Трава", new Vector3(0, -0.55f, 0), new Vector3(90, 1, 90),
            new Color(0.30f, 0.52f, 0.25f));

        // Farm arena boundary and cover.
        for (int i = -4; i <= 4; i++)
        {
            AddStaticBox("Забор", new Vector3(i * 10, 0.8f, -42), new Vector3(1, 1.8f, 1), new Color(0.35f, 0.22f, 0.12f));
            AddStaticBox("Забор", new Vector3(i * 10, 0.8f, 42), new Vector3(1, 1.8f, 1), new Color(0.35f, 0.22f, 0.12f));
            AddStaticBox("Забор", new Vector3(-42, 0.8f, i * 10), new Vector3(1, 1.8f, 1), new Color(0.35f, 0.22f, 0.12f));
            AddStaticBox("Забор", new Vector3(42, 0.8f, i * 10), new Vector3(1, 1.8f, 1), new Color(0.35f, 0.22f, 0.12f));
        }

        for (int i = 0; i < 22; i++)
        {
            float x = Mathf.Sin(i * 2.13f) * 29f;
            float z = Mathf.Cos(i * 1.71f) * 29f;
            bool crate = i % 2 == 0;
            AddStaticBox(crate ? "Ящик" : "Тюк сена",
                new Vector3(x, crate ? 0.9f : 0.65f, z),
                crate ? new Vector3(2.6f, 1.8f, 2.6f) : new Vector3(2.8f, 1.3f, 2.2f),
                crate ? new Color(0.43f, 0.25f, 0.12f) : new Color(0.78f, 0.62f, 0.25f));
        }

        // Barn landmark.
        AddStaticBox("Амбар", new Vector3(-25, 3.2f, -25), new Vector3(12, 6, 10), new Color(0.62f, 0.19f, 0.13f));
        AddStaticBox("Крыша амбара", new Vector3(-25, 6.7f, -25), new Vector3(13, 1, 11), new Color(0.25f, 0.12f, 0.10f));
    }

    private void AddStaticBox(string title, Vector3 pos, Vector3 size, Color color)
    {
        var body = new StaticBody3D { Name = title, Position = pos };
        var shape = new CollisionShape3D { Shape = new BoxShape3D { Size = size } };
        body.AddChild(shape);
        var mesh = new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = size },
            MaterialOverride = Mat(color)
        };
        body.AddChild(mesh);
        AddChild(body);
    }

    private void SpawnLocalPlayer()
    {
        _player = new RoosterPlayer { Name = "Player" };
        AddChild(_player);
        _player.Position = new Vector3(0, 0, 8);
        _player.SetAsLocal();
    }

    private void SpawnBots()
    {
        for (int i = 0; i < 5; i++)
        {
            var bot = new RoosterBot { Name = "Bot_" + i };
            AddChild(bot);
            bot.Position = new Vector3((i - 2) * 7, 0, -12 - (i % 2) * 7);
            _bots.Add(bot);
        }
    }

    private void BuildHud()
    {
        var layer = new CanvasLayer();
        layer.Name = "HUD";
        AddChild(layer);
        var root = new Control { Name = "Root", AnchorRight = 1, AnchorBottom = 1, ProcessMode = Node.ProcessModeEnum.Always };
        layer.AddChild(root);

        _status = new Label
        {
            Text = "Загрузка...",
            Position = new Vector2(18, 12),
            Size = new Vector2(560, 40)
        };
        _status.AddThemeFontSizeOverride("font_size", 22);
        root.AddChild(_status);

        AddHudButton(root, "HOST", new Vector2(-190, 18), () => StartHost());
        AddHudButton(root, "JOIN", new Vector2(-190, 70), () => JoinLocal());
        AddHudButton(root, "ОГОНЬ", new Vector2(-175, -100), () => _player?.Fire());
        AddHudButton(root, "ПРЫЖОК", new Vector2(-175, -48), () => _player?.Jump());
        AddHudButton(root, "ПЕРЕЗАРЯДКА", new Vector2(18, -55), () => _player?.Reload());
        AddMoveButton(root, "ВПЕРЁД", new Vector2(18, -170), "move_forward");
        AddMoveButton(root, "НАЗАД", new Vector2(18, -118), "move_back");
        AddMoveButton(root, "ВЛЕВО", new Vector2(170, -170), "move_left");
        AddMoveButton(root, "ВПРАВО", new Vector2(170, -118), "move_right");
        AddHudButton(root, "ПАУЗА", new Vector2(18, 62), () => GetTree().Paused = !GetTree().Paused);
        LayoutHud();
    }

    private void AddHudButton(Control parent, string title, Vector2 offset, Action action)
    {
        var b = new Button
        {
            Text = title,
            CustomMinimumSize = new Vector2(145, 44),
            Size = new Vector2(145, 44),
            AnchorLeft = offset.X < -150 ? 1 : 0,
            AnchorRight = offset.X < -150 ? 1 : 0,
            AnchorTop = offset.Y < -20 ? 1 : 0,
            AnchorBottom = offset.Y < -20 ? 1 : 0,
            OffsetLeft = offset.X,
            OffsetRight = offset.X + 145,
            OffsetTop = offset.Y,
            OffsetBottom = offset.Y + 44
        };
        b.Pressed += action;
        parent.AddChild(b);
    }


    private void AddMoveButton(Control parent, string title, Vector2 offset, string action)
    {
        var b = new Button
        {
            Text = title,
            CustomMinimumSize = new Vector2(140, 44),
            Size = new Vector2(140, 44),
            AnchorLeft = 0,
            AnchorRight = 0,
            AnchorTop = 1,
            AnchorBottom = 1,
            OffsetLeft = offset.X,
            OffsetRight = offset.X + 140,
            OffsetTop = offset.Y,
            OffsetBottom = offset.Y + 44
        };
        b.ButtonDown += () => Input.ActionPress(action);
        b.ButtonUp += () => Input.ActionRelease(action);
        parent.AddChild(b);
    }

    private void LayoutHud()
    {
        // Anchored controls adapt to landscape phone and desktop sizes.
        if (_status != null) _status.Position = new Vector2(18, 12);
    }

    private void StartHost()
    {
        _peer = new ENetMultiplayerPeer();
        var err = _peer.CreateServer(Port, 8);
        if (err != Error.Ok) { SetStatus("Не удалось создать комнату: " + err); return; }
        Multiplayer.MultiplayerPeer = _peer;
        SetStatus("HOST запущен • порт " + Port + " • для интернета нужен сервер/проброс порта");
    }

    private void JoinLocal()
    {
        _peer = new ENetMultiplayerPeer();
        var err = _peer.CreateClient("127.0.0.1", Port);
        if (err != Error.Ok) { SetStatus("Не удалось подключиться: " + err); return; }
        Multiplayer.MultiplayerPeer = _peer;
        SetStatus("Подключение к localhost. Для удалённой игры нужен IP сервера.");
    }

    private void SetStatus(string text)
    {
        if (_status != null) _status.Text = text;
        GD.Print(text);
    }
}
