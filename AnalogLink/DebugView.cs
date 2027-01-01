using Color = Microsoft.Xna.Framework.Color;
using Rectangle = Microsoft.Xna.Framework.Rectangle;
using Vector2 = Microsoft.Xna.Framework.Vector2;   // (not the whole namespace: it has a Game of its own)
using Triforge.Api;
using Triforge.Presentation.Ui;

namespace AnalogLink;

/// <summary>
/// What the stick asks and what Link does, drawn over him: his four pictures cannot show it.
///
/// The ring is the game's full walking speed. Blue: the stick (the ring: fully tilted). Yellow: how he really moved over the
/// last frames, measured from his place in the world, so walls and slopes show. Green: the diagonal his sword is aimed at.
/// The dots are where he has been.
///
/// It only reads the game. Its plain fields are for the picture alone: nothing of them goes back into the game.
/// </summary>
internal sealed class DebugView
{
    private const int Trail = 90, Window = 12;      // frames: of the dots, of the measure
    private const float Radius = 30, GameSpeed = 1.5f;   // the ring, in the game's pixels; pixels a frame

    private static readonly Color Asked = new(90, 200, 255), Real = new(255, 215, 60), Sword = new(110, 255, 120);

    public bool On;

    private readonly Vector2[] _been = new Vector2[Trail];
    private int _count, _next;
    private Vector2 _stick;
    private float _wanted;
    private int _aim;
    private bool _steers;

    public DebugView() => Game.Ui.Hud.AddFixed(Draw);

    /// <summary>After a frame of the game, once the mod has put the subpixels back.</summary>
    public void AfterFrame(Vector2 stick, AnalogWalk walk, int aim)
    {
        if (!On || !Game.World.IsPlaying)
        {
            _count = 0;
            return;
        }
        var m = Game.Memory;
        var at = new Vector2(Game.Link.X + m.link_subpixel_x / 256f, Game.Link.Y + m.link_subpixel_y / 256f);
        if (_count > 0 && (at - Back(0)).Length() > 12)
            _count = 0;                             // (a door, another area, a state loaded: not a walk)
        _been[_next] = at;
        _next = (_next + 1) % Trail;
        _count = Math.Min(_count + 1, Trail);
        (_stick, _steers, _wanted, _aim) = (stick, walk.Steers, walk.Speed, aim);
    }

    private Vector2 Back(int frames) => _been[(_next - 1 - frames + 2 * Trail) % Trail];

    private void Draw(UiPainter p)
    {
        if (!On || _count == 0 || !Game.World.IsPlaying)
            return;
        float s = p.GameScale, r = Radius * s, thin = Math.Max(1, s * 0.5f);
        Vector2 On_(Vector2 place) => Game.World.PointOn(p, place.X + 8, place.Y + 12);
        var middle = On_(new Vector2(Game.Link.X, Game.Link.Y));

        for (int i = _count - 1; i > 0; i -= 3)
            p.Disc(On_(Back(i)), s, Real * (0.8f * (1 - i / (float)Trail)));

        const int sides = 48;
        for (int i = 0; i < sides; i++)
            p.Line(middle + Round(i, sides) * r, middle + Round(i + 1, sides) * r, thin, Color.White * 0.45f);

        if (_aim != 0)
        {
            var way = new Vector2((_aim & 2) != 0 ? -0.7071f : 0.7071f, (_aim & 8) != 0 ? -0.7071f : 0.7071f);
            p.Line(middle + way * (r * 0.85f), middle + way * (r * 1.15f), 3 * thin, Sword);
        }

        int over = Math.Min(Window, _count - 1);
        var moved = over > 0 ? (Back(0) - Back(over)) * (1f / over) : Vector2.Zero;
        float speed = moved.Length(), tilt = _stick.Length();
        if (tilt > 0) Arrow(p, middle, _stick * r, 2 * thin, Asked);
        if (speed > 0.05f) Arrow(p, middle, moved * (r / GameSpeed), 3 * thin, Real);

        var lines = new (string Text, Color Color)[]
        {
            (tilt > 0 ? $"stick  {Degrees(_stick),3:0}°  {tilt * 100:0}%" : "stick  -", Asked),
            (speed > 0.05f ? $"moves  {Degrees(moved),3:0}°  {speed:0.00} px/f" : "moves  -", Real),
            (tilt == 0 ? "no stick" : _steers ? $"360°, asks {_wanted:0.00} px/f" : "the game's 8 ways", Color.White),
        };
        float high = p.LineHeight(UiTextSize.Small), wide = lines.Max(l => p.Measure(l.Text, UiTextSize.Small).X), pad = 3 * s;
        float x = middle.X + r * 1.5f, y = middle.Y - high * 1.5f;
        if (x + wide + pad > p.GameView.Right)
            x = middle.X - r * 1.5f - wide;
        y = Math.Clamp(y, p.GameView.Top + pad, Math.Max(p.GameView.Top + pad, p.GameView.Bottom - 3 * high - pad));
        p.Fill(new Rectangle((int)(x - pad), (int)(y - pad), (int)(wide + 2 * pad), (int)(3 * high + 2 * pad)), Color.Black * 0.6f);
        foreach (var (text, color) in lines)
        {
            p.Text(text, x, y, color, UiTextSize.Small);
            y += high;
        }
    }

    private static Vector2 Round(int i, int sides)
    {
        var (sin, cos) = MathF.SinCos(i * MathF.Tau / sides);
        return new Vector2(cos, sin);
    }

    private static void Arrow(UiPainter p, Vector2 from, Vector2 by, float width, Color color)
    {
        Vector2 to = from + by, back = by * (-1 / by.Length()), side = new(-back.Y, back.X);
        float head = width * 3;
        p.Line(from, to, width, color);
        p.Line(to, to + (back + side * 0.6f) * head, width, color);
        p.Line(to, to + (back - side * 0.6f) * head, width, color);
    }

    // 0 to the right, 90 up, as on paper
    private static float Degrees(Vector2 way) => (MathF.Round(MathF.Atan2(-way.Y, way.X) * 180 / MathF.PI) + 360) % 360;
}
