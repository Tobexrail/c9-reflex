using Godot;

/// <summary>
/// One aim target. All art is drawn in code (vector-style, original) — no external assets.
/// Standard: blue ring, 100 pts. Bonus: small fast cyan diamond, 250 pts.
/// Decoy: red ring with a white X — hitting it costs 150 pts and breaks the combo.
/// </summary>
public partial class Target : Node2D
{
    public enum Kind { Standard, Bonus, Decoy }

    public Kind TargetKind { get; set; } = Kind.Standard;
    public float Radius { get; set; } = 34f;
    public float Lifetime { get; set; } = 1.2f;
    public Vector2 Velocity { get; set; } = Vector2.Zero;
    public Rect2 ArenaRect { get; set; } = new Rect2(40, 100, 1200, 580);
    public bool IsAlive { get; private set; } = true;

    private float _age;
    private float _pulse;

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        _age += dt;
        _pulse += dt * 7f;

        if (Velocity != Vector2.Zero)
        {
            Position += Velocity * dt;
            // Bounce inside the arena.
            if (Position.X < ArenaRect.Position.X + Radius || Position.X > ArenaRect.End.X - Radius)
            {
                Velocity = new Vector2(-Velocity.X, Velocity.Y);
                Position = new Vector2(
                    Mathf.Clamp(Position.X, ArenaRect.Position.X + Radius, ArenaRect.End.X - Radius),
                    Position.Y);
            }
            if (Position.Y < ArenaRect.Position.Y + Radius || Position.Y > ArenaRect.End.Y - Radius)
            {
                Velocity = new Vector2(Velocity.X, -Velocity.Y);
                Position = new Vector2(
                    Position.X,
                    Mathf.Clamp(Position.Y, ArenaRect.Position.Y + Radius, ArenaRect.End.Y - Radius));
            }
        }

        if (_age >= Lifetime)
        {
            IsAlive = false;
            QueueFree();
        }
        QueueRedraw();
    }

    public void Hit()
    {
        if (!IsAlive)
        {
            return;
        }
        IsAlive = false;
        QueueFree();
    }

    public override void _Draw()
    {
        float pulse = 1.0f + 0.05f * Mathf.Sin(_pulse);
        float remaining = Mathf.Clamp(1.0f - _age / Lifetime, 0.0f, 1.0f);

        switch (TargetKind)
        {
            case Kind.Standard:
                DrawCircle(Vector2.Zero, Radius * 1.5f, new Color(0.11f, 0.56f, 1.0f, 0.08f));
                DrawArc(Vector2.Zero, Radius * pulse, 0f, Mathf.Tau, 48, new Color(0.21f, 0.77f, 1.0f), 4f, true);
                DrawCircle(Vector2.Zero, Radius * 0.55f, new Color(0.12f, 0.55f, 1.0f, 0.9f));
                DrawCircle(Vector2.Zero, Radius * 0.16f, Colors.White);
                break;

            case Kind.Bonus:
                DrawCircle(Vector2.Zero, Radius * 1.5f, new Color(0.0f, 0.9f, 1.0f, 0.10f));
                DrawArc(Vector2.Zero, Radius * pulse, 0f, Mathf.Tau, 48, new Color(0.0f, 0.9f, 1.0f), 3f, true);
                Vector2[] diamond =
                {
                    new Vector2(0, -Radius * 0.6f),
                    new Vector2(Radius * 0.6f, 0),
                    new Vector2(0, Radius * 0.6f),
                    new Vector2(-Radius * 0.6f, 0)
                };
                DrawColoredPolygon(diamond, new Color(0.0f, 0.85f, 1.0f));
                DrawCircle(Vector2.Zero, Radius * 0.14f, Colors.White);
                break;

            case Kind.Decoy:
                DrawCircle(Vector2.Zero, Radius * 1.4f, new Color(1.0f, 0.23f, 0.19f, 0.08f));
                DrawArc(Vector2.Zero, Radius * pulse, 0f, Mathf.Tau, 48, new Color(1.0f, 0.23f, 0.19f), 4f, true);
                DrawCircle(Vector2.Zero, Radius * 0.62f, new Color(0.45f, 0.05f, 0.05f, 0.9f));
                float x = Radius * 0.38f;
                DrawLine(new Vector2(-x, -x), new Vector2(x, x), Colors.White, 5f, true);
                DrawLine(new Vector2(-x, x), new Vector2(x, -x), Colors.White, 5f, true);
                break;
        }

        // Lifetime ring: depletes as the target expires.
        DrawArc(Vector2.Zero, Radius + 9f, -Mathf.Pi / 2f, -Mathf.Pi / 2f + Mathf.Tau * remaining,
            48, new Color(1, 1, 1, 0.45f), 2f, true);
    }
}
