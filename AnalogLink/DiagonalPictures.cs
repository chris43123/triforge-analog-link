using Vector2 = Microsoft.Xna.Framework.Vector2;   // (not the whole namespace: it has a Game of its own)
using Triforge.Api;

namespace AnalogLink;

/// <summary>
/// Link seen from a corner as he walks on a diagonal, and strikes on one (<see cref="DiagonalSlash"/>): the game has him from four
/// sides only.
///
/// The pictures are made here, from the player's own game: his body of the walk up or down, turned by moving its middle a pixel
/// and thinning the far arm, under a head seen from the corner. From behind, that head is the game's own (the start of
/// his swing upwards); from the front it is drawn below. Everything is in the numbers of his palette, and takes its colors as it
/// is shown: tunics, gloves, flashes and fades are right by themselves.
///
/// He counts as facing up or down meanwhile (<see cref="AnalogWalk.Turned"/>), so the game's shield is in the right hand.
/// What is kept here is for the picture alone: nothing of it goes back into the game.
/// </summary>
internal sealed class DiagonalPictures
{
    private const int Up = 8, Down = 4, Left = 2, Right = 1;
    public const int W = 18, X0 = -1;               // a picture, and where it is from Link's place
    private const int H = 28, Y0 = -3;
    private const int Steps = 9, Outline = 5;
    private const LinkParts InHand = LinkParts.Held | LinkParts.Shield;

    // His head from the front, turned to the right: the numbers of his palette.
    private static readonly string[] Front =
    [
        ".......55555......",
        ".....55ccccb5.....",
        "....5bcccccbb5....",
        "...55bccbbb6655...",
        "..5b45bbb6666585..",
        "..54455666655885..",
        "..53445555888885..",
        "..53345888885535..",
        "...5335855553135..",
        "...5558315445135..",
        "....58331544535...",
        ".....553334435....",
        ".......55335......"
    ];

    private static readonly int[] Rise = [0, 0, 1, 2, 0, 0, 1, 2, 0];   // how high his head is at each step of the walk

    private bool _on;
    /// <summary>Shown; off, the game's four.</summary>
    public bool On { get => _on; set { _on = value; Game.Link.BodyPicture = value ? Picture : null; } }

    private int _way;                               // the corner he is seen from, 0: none
    private byte[][] _made;                         // by corner and step
    private readonly Dictionary<(int Made, int Colors), (ushort[] Colors, ActorPicture Picture)> _shown = new();
    private LinkLook _numbers;                      // his body, with a palette whose colors say their numbers
    private DiagonalSlash _slash;                   // with the sword and the shield of _gear
    private (int Sword, int Shield) _gear;
    private SwordCut _cut;                          // the one shown in this frame, its Corner 0: none
    private LinkParts _hidden;                      // what was hidden before it
    private readonly LinkLook _look = new() { ShowsSword = false, ShowsShield = false };
    private ActorPicture _lookWas;
    private bool _isOther;

    /// <summary>Before a frame, once he is turned: the corner the stick points to. With the cross or the keys he walks as ever.</summary>
    /// <param name="stick">The stick.</param>
    /// <param name="cut">The cut of his sword going on.</param>
    public void BeforeFrame(Vector2 stick, SwordCut cut)
    {
        Turn(stick);
        _cut = default;
        if (!On || cut.Corner == 0 || cut.Ends || IsSomebodyElse())
            return;
        var gear = (Game.Memory.link_sword_type, Game.Memory.link_shield_type);
        if (_slash == null || _gear != gear)
        {
            (_slash, _gear) = (new DiagonalSlash(_numbers ??= Numbers()), gear);
            _shown.Clear();
        }
        // he is drawn whole in this frame: not the game's sword and shield too
        _cut = cut;
        _hidden = Game.Link.HiddenParts;
        Game.Link.HiddenParts = _hidden | InHand;
    }

    /// <summary>After it: what he holds is the game's to draw again.</summary>
    public void AfterFrame()
    {
        if (_cut.Corner != 0)
            Game.Link.HiddenParts = _hidden;
        _cut = default;
    }

    private void Turn(Vector2 stick)
    {
        int keys = Game.Memory.joypad1H_last & 15;
        if (stick == Vector2.Zero)
        {
            if (keys != 0) _way = 0;
            return;                                 // (he stands: as he stopped)
        }
        float ax = Math.Abs(stick.X), ay = Math.Abs(stick.Y), least = _way != 0 ? 0.364f : 0.466f;   // tan 20 and 25 degrees: no flicker between
        _way = ax < ay * least || ay < ax * 0.364f ? 0 : (stick.X < 0 ? Left : Right) | (stick.Y < 0 ? Up : Down);
    }

    private ActorPicture Picture(LinkShown link)
    {
        if (_cut.Corner != 0)
        {
            if (link.Pose != BodyPose.SwingingSword)   // (a blow stopped him in this very frame: as the game has him, with what was hidden)
                return Colored(1 << 24 | (int)link.Pose << 8 | link.Step << 2 | (int)link.Facing, Whole(link), DiagonalSlash.W, DiagonalSlash.X0, DiagonalSlash.Y0);
            var (key, slash) = _slash.At(_cut.Corner, _cut.IsClockwise, _cut.IsEarly, link.Step == 0 && _cut.Frame > 1 ? 0 : _cut.Frame);   // (0: another cut has begun)
            return Colored(1 << 25 | key, slash, DiagonalSlash.W, DiagonalSlash.X0, DiagonalSlash.Y0);
        }
        if (_way == 0 || link.Pose != BodyPose.Walking || (uint)link.Step >= Steps ||
            link.Facing != ((_way & Up) != 0 ? Facing.Up : Facing.Down) || IsSomebodyElse())
            return null;
        _made ??= Make(_numbers ??= Numbers());
        int at = (((_way & Up) != 0 ? 2 : 0) + ((_way & Left) != 0 ? 1 : 0)) * Steps + link.Step;
        return Colored(at, _made[at], W, X0, Y0);
    }

    // A picture in the colors of the moment: Link's, and from DiagonalSlash.Gear on his sword and shield's.
    private ActorPicture Colored(int made, byte[] numbers, int width, int x0, int y0)
    {
        var m = Game.Memory;
        int first = 0x80 + (m.link_palette_bits_of_oam >> 9 & 7) * 16;
        var colors = new ushort[32];
        for (int i = 1; i < 16; i++)
            (colors[i], colors[DiagonalSlash.Gear + i]) = (m.Get_main_palette_buffer(first + i), m.Get_main_palette_buffer(0xd0 + i));
        var hash = new HashCode();
        foreach (ushort c in colors) hash.Add(c);
        var key = (made, hash.ToHashCode());
        if (_shown.TryGetValue(key, out var kept) && kept.Colors.AsSpan().SequenceEqual(colors))
            return kept.Picture;
        if (_shown.Count >= 512)                    // (a fade makes many)
            _shown.Clear();
        var rgba = new uint[numbers.Length];
        for (int i = 0; i < rgba.Length; i++)
            if (numbers[i] is not 0 and var n)
                rgba[i] = 0xff000000 | Eight(colors[n] >> 10) << 16 | Eight(colors[n] >> 5) << 8 | Eight(colors[n]);
        var picture = new ActorPicture(new ModImage(width, numbers.Length / width, rgba), x0, y0);
        _shown[key] = (colors, picture);
        return picture;
    }

    private byte[] Whole(LinkShown link) => _slash.Straight(link.Pose, link.Step, link.Facing);

    private static uint Eight(int five) => (uint)((five & 31) << 3 | (five & 31) >> 2);

    // Another mod has given him another shape: these pictures are not of that one. (The same picture comes back while his look is the same.)
    private bool IsSomebodyElse()
    {
        var now = _look.Picture(BodyPose.Walking);
        if (now == null)
            return true;
        if (ReferenceEquals(now, _lookWas))
            return _isOther;
        _lookWas = now;
        var own = new LinkLook { Sprite = Game.Graphics.Link.Original, ShowsSword = false, ShowsShield = false }.Picture(BodyPose.Walking);
        return _isOther = own == null || (now.Image.Width, now.Image.Height) != (own.Image.Width, own.Image.Height) ||
            !now.Image.GetPixels().Select(c => c != 0).SequenceEqual(own.Image.GetPixels().Select(c => c != 0));
    }

    // ---- making them

    private static LinkLook Numbers()
    {
        var numbers = new byte[LinkSprite.PaletteSize];
        for (int i = 1; i < 16; i++)
            numbers[(i - 1) * 2] = (byte)i;
        return new LinkLook { Sprite = new LinkSprite(Game.Graphics.Link.Original.Sheet, numbers), ShowsSword = false, ShowsShield = false };
    }

    /// <summary>His head seen from a corner, alone, in a grid of so many rows from y0.</summary>
    public static byte[] Head(LinkLook game, bool up, bool left, int rows, int y0)
    {
        byte[] head;
        if (up)
        {
            head = Read(game, BodyPose.SwingingSword, 0, Facing.Up, rows, y0);
            for (int i = 0; i < head.Length; i++)   // (to the end of his hair)
            {
                int x = i % W, y = i / W + y0;
                if (y > 12 || y == 11 && x is < 4 or > 13 || y == 12 && x is < 5 or > 11)
                    head[i] = 0;
            }
        }
        else
        {
            head = new byte[W * rows];
            for (int y = 0; y < Front.Length; y++)
                for (int x = 0; x < W; x++)
                    if (Front[y][x] != '.' && y + 1 - y0 is >= 0 and var row && row < rows)
                        head[row * W + x] = Convert.ToByte(Front[y][x].ToString(), 16);
        }
        return left ? Mirrored(head) : head;
    }

    private static byte[][] Make(LinkLook game)
    {
        var made = new byte[4 * Steps][];
        for (int corner = 0; corner < 4; corner++)
        {
            bool up = corner >= 2, left = (corner & 1) != 0;
            for (int s = 0; s < Steps; s++)
            {
                var body = Read(game, BodyPose.Walking, s, up ? Facing.Up : Facing.Down, H, Y0);
                Array.Clear(body, 0, ((up ? 11 : 12) - Rise[s] - Y0) * W);   // (without the head it has)
                body = Turned(body, toRight: up == left);
                var head = Head(game, up, left, H, Y0 + Rise[s]);
                for (int i = 0; i < body.Length; i++)
                    if (head[i] != 0)
                        body[i] = head[i];
                made[corner * Steps + s] = Outlined(body);
            }
        }
        return made;
    }

    /// <summary>His body in a pose, in a grid of so many rows from y0.</summary>
    public static byte[] Read(LinkLook game, BodyPose pose, int step, Facing facing, int rows, int y0)
    {
        var to = new byte[W * rows];
        if (game.Picture(pose, step, facing) is not { } p)
            return to;
        var px = p.Image.GetPixels();
        for (int y = 0; y < p.Image.Height; y++)
            for (int x = 0; x < p.Image.Width; x++)
            {
                int tx = x + p.OffsetX - X0, ty = y + p.OffsetY - y0;
                if (px[y * p.Image.Width + x] is not 0 and var c && tx is >= 0 and < W && ty >= 0 && ty < rows)
                    to[ty * W + tx] = (byte)((c & 0xff) >> 3);
            }
        return to;
    }

    private static byte[] Mirrored(byte[] of)
    {
        var to = new byte[of.Length];
        for (int i = 0; i < of.Length; i++)
            to[i] = of[i / W * W + W - 1 - i % W];
        return to;
    }

    // The columns each picture takes from the one seen straight: his middle a pixel aside, the far arm a pixel thinner (-1: nothing).
    private static readonly int[] ToRight = [0, 1, 2, 3, 4, 5, 5, 6, 7, 8, 9, 10, 12, 13, 15, 16, 17, -1];
    private static readonly int[] ToLeft = [-1, 0, 1, 2, 4, 5, 7, 8, 9, 10, 11, 12, 12, 13, 14, 15, 16, 17];

    private static readonly int[] ToRightWhole = [0, 1, 2, 3, 4, 5, 5, 6, 7, 8, 9, 10, 12, 13, 14, 15, 16, 17];   // (both arms as they are)

    public static byte[] Turned(byte[] of, bool toRight, bool bothArms = false)
    {
        var to = new byte[of.Length];
        var from = bothArms ? ToRightWhole : toRight ? ToRight : ToLeft;
        for (int i = 0; i < of.Length; i++)
            to[i] = from[i % W] < 0 ? (byte)0 : of[i / W * W + from[i % W]];
        return to;
    }

    // Turning him opens his outline here and there.
    public static byte[] Outlined(byte[] of)
    {
        int rows = of.Length / W;
        var to = (byte[])of.Clone();
        bool Inside(int x, int y) => x is >= 0 and < W && y >= 0 && y < rows && of[y * W + x] is not 0 and not Outline;
        for (int y = 0; y < rows; y++)
            for (int x = 0; x < W; x++)
                if (of[y * W + x] == 0 && (Inside(x - 1, y) || Inside(x + 1, y) || Inside(x, y - 1) || Inside(x, y + 1)))
                    to[y * W + x] = Outline;
        return to;
    }
}
