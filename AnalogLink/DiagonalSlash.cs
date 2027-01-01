using Triforge.Api;

namespace AnalogLink;

/// <summary>
/// A cut of the sword on a diagonal, as it is seen: half way round Link, as the game's own, with the corner he strikes in its
/// middle. The game's four go round its four sides only, and turning the body under them leaves their way as it is; so he is
/// drawn whole here, with his arm, his sword, its trail and his shield.
///
/// The body, the sword and the shield are cut out of the pictures of the player's own game, whichever he has; the arm and the
/// trail are drawn. Everything is in numbers of colors: below 16 of Link's palette, with <see cref="Gear"/> of his sword and shield's.
/// </summary>
internal sealed class DiagonalSlash
{
    public const int Gear = 16;                     // added to a number of the sword and shield's palette (the sprites' sixth)
    public const int W = 96, H = 96, X0 = -40, Y0 = -36;   // a picture, and where it is from Link's place

    private const int Up = 8, Down = 4, Left = 2, Right = 1;
    private const int Trail = Gear + 10, Hand = 13, Sleeve = 14, Outline = 5;   // numbers of colors
    private const int BodyRows = 44, BodyY0 = -10;  // the grid a body is made in: higher than the walk's, he bends

    // Where the blade is at each frame of a swing, in degrees from the corner; and how much of the trail is gone.
    // The sword of the game hits the corner early in a swing or late (DiagonalSword): the blade is there as it does.
    private static readonly (float Turn, int Fade)[] Early =
        [(-90, 0), (-45, 0), (-22.5f, 0), (0, 0), (22.5f, 0), (45, 0), (67.5f, 0), (90, 0), (90, 1), (90, 2)];
    private static readonly (float Turn, int Fade)[] Late =
        [(-90, 0), (-90, 0), (-90, 0), (-67.5f, 0), (-67.5f, 0), (-45, 0), (-45, 0), (-22.5f, 0), (0, 0), (22.5f, 0), (45, 0), (67.5f, 0), (90, 0)];

    // The game's pictures with the blade at each angle: facing, step, and the end of the hilt.
    private static readonly (int Angle, Facing Facing, int Step, float X, float Y)[] Blades =
    [
        (0, Facing.Right, 5, 23, 15.5f), (22, Facing.Down, 8, 17.5f, 17.5f), (45, Facing.Down, 7, 16, 19),
        (67, Facing.Down, 6, 14, 20.5f), (90, Facing.Down, 5, 11.5f, 26)
    ];

    // How far down his head is at each step of a swing, up and down.
    private static readonly int[] DropUp = [0, 0, -1, -1, -2, -5, -2, 0, 0], DropDown = [0, 0, 1, 1, 2, 5, 2, 1, 1];

    private readonly LinkLook _game;                // his body alone, its colors saying their numbers
    private readonly LinkLook _bare = new() { ShowsSword = false, ShowsShield = false }, _armed = new() { ShowsShield = false }, _whole = new();
    private readonly int _sword;
    private readonly Dictionary<(int, int), byte[]> _bodies = new();
    private readonly Dictionary<(bool, int), Dictionary<(int X, int Y), byte>> _shields = new();
    private readonly Dictionary<(int X, int Y), byte>[] _blades;
    private readonly Dictionary<int, byte[]> _made = new();

    /// <summary>For the sword and the shield he has now.</summary>
    public DiagonalSlash(LinkLook numbers)
    {
        _game = numbers;
        _sword = Game.Memory.link_sword_type;
        _blades = Blades.Select(Blade).ToArray();
    }

    /// <summary>The picture of a frame (from 0) of a swing, and a number that is its own.</summary>
    /// <param name="corner">The ways of the diagonal: two of the game's bits.</param>
    /// <param name="clockwise">It goes round him so (facing right); else the other way.</param>
    /// <param name="early">It passes the corner early.</param>
    /// <param name="frame">The frame.</param>
    public (int Key, byte[] Picture) At(int corner, bool clockwise, bool early, int frame)
    {
        var way = early ? Early : Late;
        int i = Math.Clamp(frame, 0, way.Length - 1);
        int key = corner | (clockwise ? 16 : 0) | (early ? 32 : 0) | i << 6;
        if (!_made.TryGetValue(key, out var made))
            _made[key] = made = Make(corner, clockwise ? -1 : 1, way[i].Turn, way[i].Fade);
        return (key, made);
    }

    /// <summary>A pose as the game has it, with what he holds.</summary>
    public byte[] Straight(BodyPose pose, int step, Facing facing)
    {
        var to = new byte[W * H];
        var body = DiagonalPictures.Read(_game, pose, step, facing, BodyRows, BodyY0);
        for (int i = 0; i < body.Length; i++)
            to[(i / DiagonalPictures.W + BodyY0 - Y0) * W + i % DiagonalPictures.W + DiagonalPictures.X0 - X0] = body[i];
        foreach (var ((x, y), c) in Cut(_whole.Picture(pose, step, facing), _bare.Picture(pose, step, facing)))
            if (x - X0 is >= 0 and < W && y - Y0 is >= 0 and < H)
                to[(y - Y0) * W + x - X0] = c;
        return to;
    }

    private byte[] Make(int corner, int sense, float turn, int fade)
    {
        bool up = (corner & Up) != 0, left = (corner & Left) != 0;
        float middle = up ? left ? 135 : 45 : left ? 225 : 315, at = middle + sense * turn;
        double cos = Math.Cos(at * Math.PI / 180), sin = Math.Sin(at * Math.PI / 180);

        // he leans into the cut
        float off = Math.Abs(turn);
        int lean = off <= 22.5f ? 2 : off <= 45 ? 1 : 0, lx = left ? -lean : lean, ly = up ? -lean : lean;
        int step = Step(up, (at % 360 + 360) % 360);
        int cx = 8 + lx, cy = (up ? 11 : 14) + ly;
        double reach = off switch { 0 => 12, 22.5f => turn < 0 ? 11 : 11.5, 45 => turn < 0 ? 9.5 : 10.5, 67.5f => turn < 0 ? 8.5 : 9.5, _ => turn < 0 ? 8 : 8.5 };
        double hx = cx + reach * cos, hy = cy - reach * sin;

        var body = new Dictionary<(int X, int Y), byte>();
        var grid = Body(corner, step);
        for (int i = 0; i < grid.Length; i++)
            if (grid[i] != 0)
                body[(i % DiagonalPictures.W + DiagonalPictures.X0 + lx, i / DiagonalPictures.W + BodyY0 + ly)] = grid[i];

        var arm = Arm((cos >= -0.1 ? 11 : 5) + lx, (up ? 13 : 16) + ly, hx - cos, hy + sin);
        var blade = BladeAt(at, hx, hy, out double length);
        var trail = new Dictionary<(int X, int Y), byte>();
        float from = Math.Max(-92, turn - 75 + fade * 30);
        if (turn > -90 && fade < 2 && from < turn - 8)
            Sweep(trail, cx, cy, middle + sense * from, at - sense * 3, reach + length);

        var to = new byte[W * H];
        void Put(Dictionary<(int X, int Y), byte> what)
        {
            foreach (var ((x, y), c) in what)
                if (x - X0 is >= 0 and < W && y - Y0 is >= 0 and < H)
                    to[(y - Y0) * W + x - X0] = c;
        }
        var shield = ShieldOn(body, up, step, lx, ly);
        bool behind = sin > 0.3 || up && sin > -0.1;   // (above him the sword is behind him)
        Put(trail);
        if (behind) { Put(blade); Put(arm); }
        Put(body);
        Put(shield);
        if (!behind) { Put(arm); Put(blade); }
        return to;
    }

    // Which of the game's steps has his body as he holds the sword at that angle.
    private static int Step(bool up, double at) => up
        ? at <= 46 || at >= 270 ? 2 : at <= 68 ? 3 : at <= 91 ? 4 : at <= 113 ? 6 : at <= 136 ? 7 : 8
        : at > 100 && at <= 226 ? 2 : at > 226 && at <= 248 ? 3 : at > 248 && at <= 271 ? 4 : at > 271 && at <= 293 ? 6 : at > 293 && at <= 316 ? 7 : 8;

    private byte[] Body(int corner, int step)
    {
        if (_bodies.TryGetValue((corner, step), out var made))
            return made;
        bool up = (corner & Up) != 0, left = (corner & Left) != 0;
        int drop = (up ? DropUp : DropDown)[step];
        var body = DiagonalPictures.Read(_game, BodyPose.SwingingSword, step, up ? Facing.Up : Facing.Down, BodyRows, BodyY0);
        Array.Clear(body, 0, ((up ? 11 : 12) + drop - BodyY0) * DiagonalPictures.W);
        body = DiagonalPictures.Turned(body, toRight: up == left, bothArms: !up && !left);
        var head = DiagonalPictures.Head(_game, up, left, BodyRows, BodyY0 - drop);
        for (int i = 0; i < body.Length; i++)
            if (head[i] != 0)
                body[i] = head[i];
        return _bodies[(corner, step)] = DiagonalPictures.Outlined(body);
    }

    // ---- what he holds

    // What a picture has that another has not, in numbers of the sword and shield's palette.
    private static Dictionary<(int X, int Y), byte> Cut(ActorPicture with, ActorPicture without)
    {
        var cut = new Dictionary<(int X, int Y), byte>();
        if (with == null)
            return cut;
        uint At(ActorPicture p, int x, int y) =>
            p != null && x - p.OffsetX is >= 0 and var px && px < p.Image.Width && y - p.OffsetY is >= 0 and var py && py < p.Image.Height
                ? p.Image.GetPixels()[py * p.Image.Width + px] : 0;
        var px = with.Image.GetPixels();
        for (int i = 0; i < px.Length; i++)
        {
            int x = i % with.Image.Width + with.OffsetX, y = i / with.Image.Width + with.OffsetY;
            if (px[i] != 0 && px[i] != At(without, x, y))
                cut[(x, y)] = (byte)(Gear + Number(px[i]));
        }
        return cut;
    }

    private static int Number(uint color)
    {
        int c = (int)(color >> 3 & 31 | (color >> 11 & 31) << 5 | (color >> 19 & 31) << 10);
        for (int i = 1; i < 16; i++)
            if ((Game.Memory.Get_aux_palette_buffer(0xd0 + i) & 0x7fff) == c)
                return i;
        return 13;                                  // (the outline)
    }

    private Dictionary<(int X, int Y), byte> Blade((int Angle, Facing Facing, int Step, float X, float Y) of)
    {
        var all = Cut(_armed.Picture(BodyPose.SwingingSword, of.Step, of.Facing), _bare.Picture(BodyPose.SwingingSword, of.Step, of.Facing));
        var blade = new Dictionary<(int X, int Y), byte>();
        foreach (var ((x, y), c) in all)
        {
            // without the game's trail (the first sword has that color nowhere else), and the longer ones, which reach further
            // held straight than in a swing, as long at every angle
            if (c == Trail && (_sword == 1 || of.Angle == 22 && y >= 23 || of.Angle == 45 && y >= 28))
                continue;
            int nx = x, ny = y;
            if (_sword != 1 && of.Angle == 0 && x >= 28)
                if ((nx = x - 5) < 28) continue;
            if (_sword != 1 && of.Angle == 90 && y >= 32)
                if ((ny = y - 6) < 32) continue;
            blade[(nx, ny)] = c;
        }
        return blade;
    }

    // The sword with the end of its hilt there, turned to the nearest of the angles it has pictures of.
    private Dictionary<(int X, int Y), byte> BladeAt(float at, double hx, double hy, out double length)
    {
        at = (at % 360 + 360) % 360;
        float a = at <= 90 ? at : at <= 180 ? 180 - at : at <= 270 ? at - 180 : 360 - at;
        int best = 0;
        for (int i = 1; i < Blades.Length; i++)
            if (Math.Abs(Blades[i].Angle - a) < Math.Abs(Blades[best].Angle - a))
                best = i;
        var (_, _, _, ax, ay) = Blades[best];
        if (_sword != 1)
            (ax, ay) = best == 0 ? (22, 15) : best == Blades.Length - 1 ? (12, 25.5f) : (ax, ay);
        int mx = at is > 90 and < 270 ? -1 : 1, my = best != 0 && at <= 180 ? -1 : 1;
        int ox = (int)Math.Floor(hx - mx * ax + 0.5), oy = (int)Math.Floor(hy - my * ay + 0.5);   // (whole pixels: it keeps its shape)
        var to = new Dictionary<(int X, int Y), byte>();
        length = 0;
        foreach (var ((x, y), c) in _blades[best])
        {
            to[(mx * x + ox, my * y + oy)] = c;
            length = Math.Max(length, Math.Sqrt((x - ax) * (x - ax) + (y - ay) * (y - ay)));
        }
        return to;
    }

    // His shield as the game has it at that step, and on his arm: he is a little narrower seen from a corner.
    private Dictionary<(int X, int Y), byte> ShieldOn(Dictionary<(int X, int Y), byte> body, bool up, int step, int lx, int ly)
    {
        if (!_shields.TryGetValue((up, step), out var shield))
        {
            var facing = up ? Facing.Up : Facing.Down;
            _shields[(up, step)] = shield = Cut(_whole.Picture(BodyPose.SwingingSword, step, facing), _armed.Picture(BodyPose.SwingingSword, step, facing));
        }
        var on = shield.ToDictionary(p => (X: p.Key.X + lx, Y: p.Key.Y + ly), p => p.Value);
        for (int i = 0; i < 4 && on.Keys.Where(body.ContainsKey).Select(p => p.Y).Distinct().Count() < 4; i++)
            on = on.ToDictionary(p => (X: p.Key.X + (up ? -1 : 1), p.Key.Y), p => p.Value);
        return on;
    }

    // ---- what is drawn

    private static Dictionary<(int X, int Y), byte> Arm(double x0, double y0, double x1, double y1)
    {
        var core = new Dictionary<(int X, int Y), byte>();
        int n = (int)(Math.Max(Math.Abs(x1 - x0), Math.Abs(y1 - y0)) * 2) + 1;
        for (int i = 0; i <= n; i++)
        {
            double x = x0 + (x1 - x0) * i / n, y = y0 + (y1 - y0) * i / n;
            byte c = (byte)(Math.Sqrt((x1 - x) * (x1 - x) + (y1 - y) * (y1 - y)) < 2.2 ? Hand : Sleeve);
            for (int k = 0; k < 4; k++)
                core[((int)Math.Floor(x) + k / 2, (int)Math.Floor(y) + k % 2)] = c;
        }
        var arm = new Dictionary<(int X, int Y), byte>();
        foreach (var (x, y) in core.Keys)
            arm[(x + 1, y)] = arm[(x - 1, y)] = arm[(x, y + 1)] = arm[(x, y - 1)] = Outline;
        foreach (var (at, c) in core)
            arm[at] = c;
        return arm;
    }

    // A crescent, thin where the sword was first.
    private static void Sweep(Dictionary<(int X, int Y), byte> to, int cx, int cy, double from, double until, double reach)
    {
        const int n = 160;
        for (int i = 0; i <= n; i++)
        {
            double f = i / (double)n, a = (from + (until - from) * f) * Math.PI / 180, wide = 0.4 + 2.2 * Math.Pow(f, 1.5);
            if (f < 0.18 && i % 14 < 7)
                continue;
            for (double r = reach; r > reach - wide; r -= 0.4)
                to[((int)Math.Round(cx + r * Math.Cos(a)), (int)Math.Round(cy - r * Math.Sin(a)))] = Trail;
        }
    }
}
