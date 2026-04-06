using Godot;

namespace BouncingBallDemo;

public partial class FollowCameraController : Camera3D
{
    [Export]
    public NodePath TargetPath { get; set; } = "../Ball";

    [Export]
    public Vector3 Offset { get; set; } = new(0.0f, 4.0f, 8.0f);

    [Export]
    public float FollowSpeed { get; set; } = 5.0f;

    [Export]
    public float LookAheadFactor { get; set; } = 0.55f;

    private Node3D? _target;

    public override void _Ready()
    {
        _target = GetNodeOrNull<Node3D>(TargetPath);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_target == null)
        {
            return;
        }

        Vector3 lookAhead = Vector3.Zero;
        if (_target is RigidBody3D body)
        {
            lookAhead = body.LinearVelocity * LookAheadFactor;
        }

        Vector3 desiredPosition = _target.GlobalPosition + Offset + lookAhead;
        GlobalPosition = GlobalPosition.Lerp(desiredPosition, (float)(FollowSpeed * delta));
        LookAt(_target.GlobalPosition + lookAhead * 0.25f, Vector3.Up);
    }
}
