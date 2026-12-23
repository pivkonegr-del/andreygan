using Godot;

public partial class RoosterBot : CharacterBody3D
{
    private float _hp = 100;
    private float _think;
    private Vector3 _target;
    private MeshInstance3D _body = null!;

    public override void _Ready()
    {
        var mat = new StandardMaterial3D { AlbedoColor = new Color(0.82f, 0.32f, 0.18f), Roughness = 0.8f };
        _body = new MeshInstance3D { Mesh = new CapsuleMesh(), Scale = new Vector3(0.9f, 1.2f, 0.9f), Position = new Vector3(0, 1.2f, 0), MaterialOverride = mat };
        AddChild(_body);
        var shape = new CollisionShape3D { Shape = new CapsuleShape3D { Radius = 0.55f, Height = 2.4f } };
        AddChild(shape);
        _target = GlobalPosition;
    }

    public void TakeDamage(float amount)
    {
        _hp -= amount;
        if (_hp <= 0) QueueFree();
    }

    public override void _PhysicsProcess(double delta)
    {
        _think -= (float)delta;
        if (_think <= 0)
        {
            _think = GD.Randf() * 2.5f + 1f;
            _target = new Vector3(GD.RandRange(-32, 32), 0, GD.RandRange(-32, 32));
        }
        Vector3 d = _target - GlobalPosition;
        d.Y = 0;
        if (d.Length() > 1.2f)
        {
            Velocity = d.Normalized() * 2.2f;
            LookAt(GlobalPosition + d, Vector3.Up);
        }
        else Velocity = Vector3.Zero;
        MoveAndSlide();
    }
}
