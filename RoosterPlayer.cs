using Godot;
using System;

public partial class RoosterPlayer : CharacterBody3D
{
    private Camera3D _camera = null!;
    private Node3D _body = null!;
    private Label3D? _ammoLabel;
    private float _yaw;
    private float _pitch;
    private float _fireCooldown;
    private int _ammo = 12;
    private int _reserve = 120;
    private bool _local;
    private bool _mouseCaptured;
    private float _health = 100;
    private const float Speed = 7.5f;
    private const float JumpVelocity = 5.2f;
    private const float Gravity = 18f;

    public override void _Ready()
    {
        BuildRooster();
        var collision = new CollisionShape3D { Shape = new CapsuleShape3D { Radius = 0.42f, Height = 1.9f }, Position = new Vector3(0, 0.95f, 0) };
        AddChild(collision);
        _camera = new Camera3D { Current = true, Position = new Vector3(0, 1.65f, 0) };
        AddChild(_camera);
        _camera.Current = true;
        var ray = new RayCast3D { TargetPosition = new Vector3(0, 0, -80), Enabled = true };
        _camera.AddChild(ray);
        _camera.Fov = 78;
    }

    public void SetAsLocal()
    {
        _local = true;
        if (OS.HasFeature("pc")) Input.MouseMode = Input.MouseModeEnum.Captured;
    }

    private StandardMaterial3D Mat(Color c) => new() { AlbedoColor = c, Roughness = 0.75f };

    private void BuildRooster()
    {
        _body = new Node3D { Name = "RoosterModel" };
        AddChild(_body);
        AddCapsule("Тело", new Vector3(0, 0.95f, 0), new Vector3(0.85f, 1.05f, 0.62f), new Color(0.92f, 0.88f, 0.72f));
        AddSphere("Голова", new Vector3(0, 1.85f, -0.05f), new Vector3(0.58f, 0.55f, 0.55f), new Color(0.95f, 0.91f, 0.78f));
        AddSphere("Гребень", new Vector3(0, 2.36f, -0.08f), new Vector3(0.18f, 0.34f, 0.13f), new Color(0.85f, 0.08f, 0.08f));
        AddSphere("Клюв", new Vector3(0, 1.83f, -0.58f), new Vector3(0.23f, 0.14f, 0.24f), new Color(1f, 0.58f, 0.05f));
        AddSphere("Глаз_L", new Vector3(-0.22f, 1.98f, -0.52f), new Vector3(0.09f, 0.09f, 0.06f), Colors.Black);
        AddSphere("Глаз_R", new Vector3(0.22f, 1.98f, -0.52f), new Vector3(0.09f, 0.09f, 0.06f), Colors.Black);
        AddCapsule("Нога_L", new Vector3(-0.22f, 0.28f, 0), new Vector3(0.13f, 0.5f, 0.13f), new Color(1f, 0.55f, 0.05f));
        AddCapsule("Нога_R", new Vector3(0.22f, 0.28f, 0), new Vector3(0.13f, 0.5f, 0.13f), new Color(1f, 0.55f, 0.05f));
    }

    private void AddSphere(string n, Vector3 p, Vector3 scale, Color c)
    {
        var m = new MeshInstance3D { Name = n, Mesh = new SphereMesh(), Position = p, Scale = scale, MaterialOverride = Mat(c) };
        _body.AddChild(m);
    }

    private void AddCapsule(string n, Vector3 p, Vector3 scale, Color c)
    {
        var m = new MeshInstance3D { Name = n, Mesh = new CapsuleMesh(), Position = p, Scale = scale, MaterialOverride = Mat(c) };
        _body.AddChild(m);
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (!_local) return;
        if (e is InputEventMouseButton mb && mb.Pressed && mb.ButtonIndex == MouseButton.Left)
            Input.MouseMode = Input.MouseModeEnum.Captured;
        if (e is InputEventMouseMotion mm && Input.MouseMode == Input.MouseModeEnum.Captured)
        {
            _yaw -= mm.Relative.X * 0.0025f;
            _pitch = Mathf.Clamp(_pitch - mm.Relative.Y * 0.0025f, -1.35f, 1.35f);
            Rotation = new Vector3(0, _yaw, 0);
            _camera.Rotation = new Vector3(_pitch, 0, 0);
        }
        if (e is InputEventScreenDrag drag)
        {
            _yaw -= drag.Relative.X * 0.004f;
            _pitch = Mathf.Clamp(_pitch - drag.Relative.Y * 0.004f, -1.35f, 1.35f);
            Rotation = new Vector3(0, _yaw, 0);
            _camera.Rotation = new Vector3(_pitch, 0, 0);
        }
        if (e is InputEventKey k && k.Pressed && k.Keycode == Key.Escape)
            Input.MouseMode = Input.MouseModeEnum.Visible;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!_local) return;
        float dt = (float)delta;
        _fireCooldown = Mathf.Max(0, _fireCooldown - dt);
        Vector2 input = Vector2.Zero;
        if (Input.IsKeyPressed(Key.W) || Input.IsKeyPressed(Key.Up) || Input.IsActionPressed("move_forward")) input.Y -= 1;
        if (Input.IsKeyPressed(Key.S) || Input.IsKeyPressed(Key.Down) || Input.IsActionPressed("move_back")) input.Y += 1;
        if (Input.IsKeyPressed(Key.A) || Input.IsKeyPressed(Key.Left) || Input.IsActionPressed("move_left")) input.X -= 1;
        if (Input.IsKeyPressed(Key.D) || Input.IsKeyPressed(Key.Right) || Input.IsActionPressed("move_right")) input.X += 1;

        Vector3 dir = (Transform.Basis * new Vector3(input.X, 0, input.Y)).Normalized();
        Velocity = new Vector3(dir.X * Speed, Velocity.Y, dir.Z * Speed);
        if (!IsOnFloor()) Velocity = new Vector3(Velocity.X, Velocity.Y - Gravity * dt, Velocity.Z);
        if (Input.IsKeyPressed(Key.Space) && IsOnFloor()) Velocity = new Vector3(Velocity.X, JumpVelocity, Velocity.Z);
        if (Input.IsKeyPressed(Key.R)) Reload();
        if (Input.IsMouseButtonPressed(MouseButton.Left)) Fire();
        MoveAndSlide();
    }

    public void Jump()
    {
        if (IsOnFloor()) Velocity = new Vector3(Velocity.X, JumpVelocity, Velocity.Z);
    }

    public void Fire()
    {
        if (_fireCooldown > 0 || _ammo <= 0) return;
        _fireCooldown = 0.22f;
        _ammo--;
        var ray = _camera.GetNode<RayCast3D>("RayCast3D");
        ray.ForceRaycastUpdate();
        if (ray.IsColliding() && ray.GetCollider() is RoosterBot bot) bot.TakeDamage(34);
    }

    public void Reload()
    {
        if (_ammo == 12 || _reserve <= 0) return;
        int need = 12 - _ammo;
        int take = Math.Min(need, _reserve);
        _ammo += take;
        _reserve -= take;
    }
}
