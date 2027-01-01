using Vector2 = Microsoft.Xna.Framework.Vector2;   // (not the whole namespace: it has a Game of its own)
using Triforge.Api;

namespace AnalogLink;

/// <summary>
/// Link strikes the way he goes, the four diagonals too.
///
/// A swing of the game's goes half way round him, from one side to the other, so it passes one diagonal early (steps 2 and 3)
/// and the other late (6 and 7); but it hits only around the middle. For a diagonal blow the swing is played around that corner:
/// the steps there last longer, those of the far side are left out, and the sword hits there too (a <see cref="Tool"/> with the
/// strength of his own). It lasts as long as ever, and the pictures, the sound, the charge and the spin are the game's.
///
/// Where he aims and the blow going on are in the mod's file data: save states keep them, so replays stay true.
/// </summary>
internal sealed class DiagonalSword
{
    private const int Up = 8, Down = 4, Left = 2, Right = 1, AnyWay = 15;
    private const int Grace = 5;                    // frames a straight way is held before a diagonal aim is forgotten (two keys are never let go at once)
    private const int Held = 16;                    // in Blow, above the aim: how many frames its steps were held so far

    public bool On = true;

    private readonly ModFileData _kept;
    private readonly Tool _edge;

    public DiagonalSword(ModContext context)
    {
        _kept = context.FileData;
        _edge = context.AddTool("edge", "Sword");
        _edge.Works = ToolWork.Enemies | ToolWork.Switches | ToolWork.Bushes | ToolWork.Grass;
        _edge.Push = 0x50;                          // (as a cut of the sword pushes)
        _edge.CanDo = (_, hit) => hit.Work != ToolWork.Enemies || IsPlain(hit.Sprite.Slot);
        _edge.Did = (_, hit) =>
        {
            var m = Game.Memory;
            if (hit.Work != ToolWork.Enemies || m.sprite_hit_timer[hit.Sprite.Slot] == 0)
                return;
            // as the sword leaves whom it hits, safe from the rest of this swing, and Link: the blow is felt for a moment
            m.sprite_hit_timer[hit.Sprite.Slot] = 0x9d;
            (m.link_sword_delay_timer, m.set_when_damaging_enemies) = (4, 16);
        };
    }

    private int Aim { get => _kept.Get("Aim", 0); set { if (value != Aim) _kept.Set("Aim", value); } }
    private int Blow { get => _kept.Get("Blow", 0); set { if (value != Blow) _kept.Set("Blow", value); } }

    /// <summary>Before a frame: where he aims, by the stick or else the cross and the keys.</summary>
    public void BeforeFrame(Vector2 stick)
    {
        if (!On || !Game.World.IsPlaying)
            return;
        int way = stick == Vector2.Zero ? Game.Memory.joypad1H_last & AnyWay : Octant(stick), aim = Aim;
        if (IsDiagonal(way))
            Aim = way;
        else if (way != 0 && aim != 0)
            Aim = (aim >> 4) + 1 >= Grace ? 0 : aim + 16;
    }

    /// <summary>After it: the swing going on.</summary>
    public void AfterFrame()
    {
        var m = Game.Memory;
        if (!On || !IsCutting(m))
        {
            Blow = 0;
            return;
        }
        int step = m.button_b_frames, wait = m.link_delay_timer_spin_attack;
        if (step == 0 && (wait == 1 || Blow == 0))   // a swing begins (1: right after another)
        {
            int aim = Aim & AnyWay;
            bool stands = (aim & BitOf(m.link_direction_facing)) != 0;   // (else something has turned him since)
            Blow = stands ? aim : 0;
            if (!stands)
                return;
            TurnBeam(m, aim);
            if (!IsEarly(m.link_direction_facing, aim))
                (m.button_b_frames, m.link_delay_timer_spin_attack) = (2, 0);   // (the game goes to step 3)
            return;
        }
        int blow = Blow;
        if (blow == 0)
            return;
        bool early = IsEarly(m.link_direction_facing, blow);
        int first = early ? 2 : 6;
        if (step == first || step == first + 1)
        {
            Strike(m, blow & AnyWay);
            int held = blow / Held;
            if (wait == 0 && held < (step == first ? 1 : 2))
            {
                m.link_delay_timer_spin_attack = 1;
                Blow = blow + Held;
            }
        }
        else if (early && step == 5 && wait == 0)
            m.button_b_frames = 7;                  // (the far side is left out)
    }

    private void Strike(GameMemory m, int way)
    {
        // between the reach of a straight cut and Link's own corner: the longer swords go further
        int sword = m.link_sword_type, off = sword == 1 ? 13 : 15, half = sword == 1 ? 7 : 8;
        int x = Game.Link.X + 8 + ((way & Left) != 0 ? -off : off), y = Game.Link.Y + 12 + ((way & Up) != 0 ? -off : off);
        _edge.HitsAs = (Weapon)sword;               // (the game's damage classes 1 to 4 are its four swords)
        _edge.Use(new Box(x - half, y - half, half * 2, half * 2), by: Game.Link);
    }

    // The beam of a sword at full health, just sent off straight ahead.
    private static void TurnBeam(GameMemory m, int way)
    {
        for (int k = 0; k < 10; k++)
        {
            if (m.ancilla_type[k] != 0x0c || m.ancilla_G[k] > 1)
                continue;
            int x = (sbyte)m.ancilla_x_vel[k], y = (sbyte)m.ancilla_y_vel[k];
            if (x != 0 && y != 0)
                continue;
            int speed = (int)MathF.Round(Math.Max(Math.Abs(x), Math.Abs(y)) * 0.7071f);
            m.ancilla_x_vel[k] = (byte)(sbyte)((way & Left) != 0 ? -speed : speed);
            m.ancilla_y_vel[k] = (byte)(sbyte)((way & Up) != 0 ? -speed : speed);
        }
    }

    private static bool IsCutting(GameMemory m) =>
        Game.World.IsPlaying && (m.button_mask_b_y & 0x80) != 0 && m.button_b_frames < 9 &&
        m.link_player_handler_state == 0 && m.link_sword_type is >= 1 and <= 4 &&
        (m.link_is_running | m.link_item_in_hand | m.link_position_mode | m.link_incapacitated_timer) == 0 &&
        Game.Link.CurrentMove == null && Game.Players.Links.Count < 2;

    // Those the game's sword has rules of its own for (they shock, they parry, only a side is soft...) are left to it.
    private static bool IsPlain(int k)
    {
        var m = Game.Memory;
        return (m.sprite_defl_bits[k] & 4) == 0 &&
            m.sprite_type[k] is not (0x02 or 0x09 or 0x0d or 0x13 or 0x23 or 0x24 or 0x26 or 0x54 or 0x7a or 0x7b or 0x92
                or 0xcb or 0xcc or 0xcd or 0xce or 0xd6 or 0xd7);
    }

    private static int Octant(Vector2 stick)
    {
        const float half = 0.4142f;                 // tan 22.5 degrees
        float ax = Math.Abs(stick.X), ay = Math.Abs(stick.Y);
        return (ax < ay * half ? 0 : stick.X < 0 ? Left : Right) | (ay < ax * half ? 0 : stick.Y < 0 ? Up : Down);
    }

    private static bool IsDiagonal(int way) => (way & (Up | Down)) != 0 && (way & (Left | Right)) != 0;
    private static int BitOf(int facing) => facing switch { 0 => Up, 2 => Down, 4 => Left, _ => Right };

    // The swings: facing up from right to left, down from left to right, to either side from above to below.
    private static bool IsEarly(int facing, int way) => facing switch { 0 => (way & Right) != 0, 2 => (way & Left) != 0, _ => (way & Up) != 0 };
}
