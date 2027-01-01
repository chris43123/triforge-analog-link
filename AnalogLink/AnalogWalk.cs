using Vector2 = Microsoft.Xna.Framework.Vector2;   // (not the whole namespace: it has a Game of its own)
using Triforge.Api;

namespace AnalogLink;

/// <summary>
/// Link walks where the stick points, in every direction, as fast as it is tilted.
///
/// The game knows no such thing: it moves Link by four direction bits and ONE speed for both axes (kSpeedMod), then adds
/// what is left of a pixel (link_subpixel_x / y). So before each frame this class works out how many whole pixels Link owes
/// on each axis, and sets the bits, the speed and the two subpixels so that the game's own step comes to exactly that.
/// Walls, slopes, ledges, doors, pits, conveyors, enemies and the camera stay the game's: it still does the moving.
///
/// Nothing is remembered here between two frames: what must be is in the game's memory (the subpixels, link_direction_last),
/// so save states and replays stay true.
/// </summary>
internal sealed class AnalogWalk
{
    private const int Up = 8, Down = 4, Left = 2, Right = 1, AnyWay = 15;
    private const int Keep = 0x80;                  // in link_cant_change_direction, a bit the game has no use for: he faces as he does, for a frame
    private const int One = 256;                    // a pixel, as the game counts its subpixels
    private const float Full = 0.9f;                // tilted this far, he walks at full speed
    private const float Slowest = 0.35f;            // the least he walks, as a part of it

    // Options
    public bool TiltIsSpeed = true;
    public bool Turned = true;                      // he has pictures for the corners: there he faces up or down (DiagonalPictures)
    public int Percent = 100;                       // of the game's walking speed (up to 140: see Steps)
    public float Snap = 0.105f;                     // tan 6 degrees: closer to a straight line than this is straight

    /// <summary>For the debug view: the mod steered him this frame, and the speed it asked for (pixels a frame).</summary>
    public bool Steers { get; private set; }
    public float Speed { get; private set; }

    private int[] _lent, _before;                   // the speeds put in place for one frame, and those that were there
    private bool _isLent;

    /// <summary>Before a frame of the game. <paramref name="released"/>: directions let go since the last one.</summary>
    public void BeforeFrame(Vector2 stick, int released, long frame)
    {
        GiveBack();
        Steers = false;
        var m = Game.Memory;
        if (stick == Vector2.Zero)
        {
            // (the game plays a frame with the buttons of the one before: without this he takes one more step, in eight directions)
            m.joypad1H_last &= (byte)~released;
            return;
        }

        float length = stick.Length(), ax = Math.Abs(stick.X) / length, ay = Math.Abs(stick.Y) / length;
        if (ax < ay * Snap) (ax, ay) = (0, 1);
        else if (ay < ax * Snap) (ax, ay) = (1, 0);

        if (!CanSteer(m))
        {
            // swimming, ice, the boots, pulling, a doorway...: the game's eight directions
            if ((m.joypad1H_last & AnyWay) == 0)
                m.joypad1H_last |= (byte)Bits(ax > 0.383f ? stick.X : 0, ay > 0.383f ? stick.Y : 0);
            return;
        }

        int entry = SpeedEntry(m);
        var speeds = Game.Link.Speeds;
        int[] original = speeds.Original, own = speeds.Table;
        if (entry + 1 >= original.Length)
            return;
        int game = own != null && entry < own.Length && own[entry] >= 0 ? own[entry] : original[entry];   // 1/16 pixel a frame
        float tilt = TiltIsSpeed ? Math.Clamp(length / Full, Slowest, 1) : 1;
        float speed = Math.Min(game * 16 * Percent / 100f * tilt, 2.1f * One);

        int ways = Bits(ax > 0 ? stick.X : 0, ay > 0 ? stick.Y : 0);
        if (ways != m.link_direction_last)
            NewWay(m);
        if (m.link_cant_change_direction == 0)
            m.link_direction_facing = Turned ? FaceTurned(m.link_direction_facing, ways, ax, ay) : Face(m.link_direction_facing, ways, ax, ay);
        bool facesX = m.link_direction_facing >= 4;

        // what he owes on each axis, whole pixels and the rest (kept as the game keeps it: always counted to the right and down)
        int fx = Rest(m.link_subpixel_x, stick.X) + (int)MathF.Round(speed * ax);
        int fy = Rest(m.link_subpixel_y, stick.Y) + (int)MathF.Round(speed * ay);
        int px = fx / One, py = fy / One;
        bool stopped = ax > ay ? speed * ax >= One && m.link_x_vel == 0 : speed * ay >= One && m.link_y_vel == 0;
        int now = Steps(ref px, ref py, ax > 0, ay > 0, Turned ? null : facesX, stopped, ways, out int velocity);

        if (((facesX ? Left | Right : Up | Down) & now) == 0)
            m.link_cant_change_direction |= Keep;   // (the game would turn him to the one way left)

        m.link_direction_last = (byte)now;          // (else the game takes it for a new way, and forgets the subpixels)
        m.joypad1H_last = (byte)(m.joypad1H_last & ~AnyWay | now);
        m.link_subpixel_x = Before(px, velocity, stick.X < 0, (now & (Left | Right)) != 0);
        m.link_subpixel_y = Before(py, velocity, stick.Y < 0, (now & (Up | Down)) != 0);
        Lend(speeds, original.Length, own, entry, velocity);
        (Steers, Speed) = (true, speed / One);

        // his feet keep pace with him
        if (tilt < 1 && (long)(frame * (double)tilt) == (long)((frame + 1) * (double)tilt))
            m.link_counter_var1--;                  // (the game adds one: a frame of the walk is held)

        (_ways, _restX, _restY) = (ways, Kept(fx, stick.X), Kept(fy, stick.Y));
    }

    private int _ways;                              // from BeforeFrame to AfterFrame of the same frame, never further
    private byte _restX, _restY;

    /// <summary>After it: the game's speeds back, and what is left of a pixel put where the game keeps it.</summary>
    public void AfterFrame()
    {
        if (!_isLent)
            return;
        GiveBack();
        var m = Game.Memory;
        m.link_cant_change_direction &= Keep ^ 0xff;
        if (!CanSteer(m) || m.link_direction_last == 0)
            return;                                 // the game took him: a pit, a door, a blow
        m.link_direction_last = (byte)_ways;
        (m.link_subpixel_x, m.link_subpixel_y) = (_restX, _restY);
    }

    /// <summary>He walks, and the game listens to the buttons to do it (the conditions of its own code for it).</summary>
    private static bool CanSteer(GameMemory m) =>
        Game.World.IsPlaying &&
        m.link_player_handler_state is 0 or 23 or 28 &&                             // on the ground, as Link or as a rabbit
        (m.link_auxiliary_state | m.link_incapacitated_timer | m.link_is_in_deep_water | m.link_is_running) == 0 &&
        (m.link_flag_moving | m.link_unk_master_sword | m.link_is_transforming | m.flag_is_link_immobilized | m.link_prevent_from_moving) == 0 &&
        (m.link_grabbing_wall | m.link_item_in_hand | m.link_position_mode | m.link_state_bits & 0x7f) == 0 &&
        ((m.link_state_bits & 0x80) == 0 || (m.link_picking_throw_state & 1) == 0) &&
        (m.button_b_frames >= 9 || (m.button_mask_b_y & 0x20) != 0 || (m.button_mask_b_y & 0x80) == 0) &&
        (m.player_near_pit_state | m.link_speed_modifier | m.is_standing_in_doorway | m.player_on_somaria_platform) == 0 &&
        (m.force_move_any_direction & AnyWay) == 0 &&
        Game.Link.CurrentMove == null &&
        Game.Players.Links.Count < 2;                                               // (one set of speeds for all the Links)

    /// <summary>Which of the game's speeds he walks at (as Link_HandleVelocity picks it): walking, slowed, in grass or shallow water...</summary>
    private static int SpeedEntry(GameMemory m) =>
        m.draw_water_ripples_or_grass == 0 ? m.link_speed_setting : m.link_speed_setting switch { 16 => 22, 12 => 14, _ => 12 };

    /// <summary>What the game does when he turns.</summary>
    private static void NewWay(GameMemory m)
    {
        m.link_subpixel_x = m.link_subpixel_y = 0;
        m.link_moving_against_diag_tile = m.bitmask_of_dragstate = 0;
        (m.link_timer_push_get_tired, m.link_timer_jump_ledge) = (32, 19);
    }

    private static int Bits(float x, float y) =>
        (x < 0 ? Left : x > 0 ? Right : 0) | (y < 0 ? Up : y > 0 ? Down : 0);

    // Of his four pictures, the one nearest to where he goes; near 45 degrees the one he has, so that he does not flicker.
    private static byte Face(byte facing, int ways, float ax, float ay)
    {
        int bit = facing switch { 0 => Up, 2 => Down, 4 => Left, _ => Right };
        bool keep = (ways & bit) != 0 && (facing >= 4 ? ay <= ax * 1.11f : ax <= ay * 1.11f);
        if (keep) return facing;
        return ax > ay ? (ways & Left) != 0 ? (byte)4 : (byte)6 : (ways & Up) != 0 ? (byte)0 : (byte)2;
    }

    // To a side only near to it: 20 degrees to turn there, 25 to leave it.
    private static byte FaceTurned(byte facing, int ways, float ax, float ay) =>
        ay <= ax * (facing >= 4 ? 0.466f : 0.364f) ? (ways & Left) != 0 ? (byte)4 : (byte)6 : (ways & Up) != 0 ? (byte)0 : (byte)2;

    // One speed moves both axes, so with both held their steps may be 1 pixel apart at most. An axis that owes nothing is let go
    // for the frame instead - never the one he faces (null: any, see Keep), nor while a wall holds the other (he would start to push it).
    private static int Steps(ref int px, ref int py, bool onX, bool onY, bool? facesX, bool stopped, int ways, out int velocity)
    {
        if (onX && onY)
        {
            if (Math.Abs(px - py) >= 2)
            {
                bool lazyX = px < py;
                if ((lazyX ? px : py) == 0 && lazyX != facesX && !stopped)
                {
                    velocity = 16 * (lazyX ? py : px);
                    return ways & (lazyX ? Up | Down : Left | Right);
                }
                if (lazyX) py = px + 1; else px = py + 1;
            }
            velocity = 16 * Math.Min(px, py) + 8;
            return ways;
        }
        velocity = 16 * (onX ? px : py) + 8;
        return ways;
    }

    // The subpixel that makes the game's step (16 x velocity 256ths, rounded down) so many whole pixels.
    private static byte Before(int pixels, int velocity, bool back, bool moves) =>
        !moves ? (byte)0 : pixels * 16 > velocity ? (byte)(back ? 0 : 128) : (byte)(back ? 128 : 0);

    // Left and up, the game's subpixels run the other way.
    private static int Rest(byte subpixel, float way) => way < 0 ? (One - subpixel) % One : subpixel;
    private static byte Kept(int owed, float way) => (byte)(way < 0 ? (One - owed % One) % One : owed % One);

    private void Lend(LinkSpeeds speeds, int length, int[] own, int entry, int velocity)
    {
        var table = new int[length];
        for (int i = 0; i < length; i++)
            table[i] = own != null && i < own.Length ? own[i] : -1;
        table[entry] = table[entry + 1] = velocity;
        speeds.Table = table;
        (_before, _lent, _isLent) = (own, speeds.Table, true);
    }

    private void GiveBack()
    {
        if (_isLent && ReferenceEquals(Game.Link.Speeds.Table, _lent))   // (another mod's change of this very frame is left alone)
            Game.Link.Speeds.Table = _before;
        (_before, _lent, _isLent) = (null, null, false);
    }

    public void Stop()
    {
        GiveBack();
        Steers = false;
    }
}
