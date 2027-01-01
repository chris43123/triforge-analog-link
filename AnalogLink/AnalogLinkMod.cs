using Vector2 = Microsoft.Xna.Framework.Vector2;   // (not the whole namespace: it has a Game of its own)
using Keys = Microsoft.Xna.Framework.Input.Keys;
using Triforge.Api;

namespace AnalogLink;

/// <summary>Analog movement for Link: 360 degrees, with the tilt of the stick for his speed; and his sword on the diagonals.</summary>
public sealed class AnalogLinkMod : Mod
{
    public override string Id => "AnalogLink";
    public override string Name => "Analog Link";
    public override Version Version => new(1, 2, 1);
    public override string Author => "Chris";
    public override string Description => "Link walks in every direction with the left stick, faster or slower as you tilt it. He is seen from the corners too, and his sword and its beams strike diagonally.";

    // Its part on the server: none, only how this player's Link walks.
    public override void LoadServer(ModServer server) { }

    private static readonly int[] Speeds = [100, 110, 120, 130, 140];

    private readonly AnalogWalk _walk = new();
    private DiagonalSword _sword;
    private DebugView _debug;
    private DiagonalPictures _pictures;
    private Vector2 _stick;                         // from Before to the end of the same frame
    private PlayerController[] _pads;
    private bool _on;

    public override void Load(ModContext context)
    {
        // The API gives sticks for players 2 to 4 only. Asked for this way, the controllers go on moving Link and are read here too,
        // and what the sticks say is kept in replays and bug reports.
        _pads = [context.AddPlayer(2), context.AddPlayer(3), context.AddPlayer(4)];
        foreach (var pad in _pads)
            (pad.IsUsed, pad.TakesTheOnlyOne) = (false, true);

        var kept = context.Settings;
        _on = kept.Get("On", true);
        _walk.TiltIsSpeed = kept.Get("Tilt", true);
        _walk.Percent = Speeds[Math.Clamp(kept.Get("Speed", 0), 0, Speeds.Length - 1)];

        context.AddOption(OptionsPage.Controls, "Analog movement", "The left stick moves Link in every direction. Off: the game's eight.",
            () => _on, v => kept.Set("On", _on = v));
        context.AddOption(OptionsPage.Controls, "Tilt sets the speed", "Tilt the stick a little to walk slowly. Off: always at full speed.",
            () => _walk.TiltIsSpeed, v => kept.Set("Tilt", _walk.TiltIsSpeed = v));
        context.AddOption(OptionsPage.Controls, "Walking speed (stick)", "How fast Link walks with the stick fully tilted. 100%: as in the game.",
            Speeds.Select(s => $"{s}%").ToArray(), () => Array.IndexOf(Speeds, _walk.Percent),
            v => { _walk.Percent = Speeds[v]; kept.Set("Speed", v); });

        _sword = new DiagonalSword(context) { On = kept.Get("Sword", true) };
        context.AddOption(OptionsPage.Controls, "Diagonal sword", "Link strikes the way he goes, diagonals too (stick, D-pad or keys). Off: the game's four ways.",
            () => _sword.On, v => kept.Set("Sword", _sword.On = v));

        _pictures = new DiagonalPictures { On = _walk.Turned = _sword.HasPictures = kept.Get("Pictures", true) };
        context.AddOption(OptionsPage.Controls, "Diagonal pictures", "Link is seen from the corner as he walks diagonally with the stick, and as he strikes diagonally. Off: the game's four pictures.",
            () => _pictures.On, v => kept.Set("Pictures", _pictures.On = _walk.Turned = _sword.HasPictures = v));

        _debug = new DebugView { On = kept.Get("Debug", false) };
        void Show(bool on) => kept.Set("Debug", _debug.On = on);
        context.AddOption(OptionsPage.Controls, "Show the stick and the walk", "Draws over Link what the stick asks (blue) and how he really moves (yellow).",
            () => _debug.On, Show);
        context.AddControl("debug", "Show the stick and the walk", "Draws over Link what the stick asks and how he really moves.", ControlInput.OfKey(Keys.G), null)
            .Pressed.Subscribe(() => Show(!_debug.On));

        Game.Events.Frame.Starting.Subscribe(Before, HandlerOrder.Last);   // (after the mods that change his speeds)
        Game.Events.Frame.Ended.Subscribe(_ => { _walk.AfterFrame(); _pictures.AfterFrame(); _sword.AfterFrame(); _debug.AfterFrame(_stick, _walk, _sword.Aimed); }, HandlerOrder.First);
    }

    private void Before(FrameArgs frame)
    {
        var (stick, released) = (Vector2.Zero, Buttons.None);
        foreach (var pad in _pads)
        {
            if (stick == Vector2.Zero)
                stick = pad.LeftStick;
            released |= pad.Released;
        }
        _stick = stick;
        _sword.BeforeFrame(_on ? stick : Vector2.Zero);
        if (!_on)
        {
            _walk.Stop();
            _pictures.BeforeFrame(Vector2.Zero, _sword.Cut);
            return;
        }
        // (the game's byte: up 8, down 4, left 2, right 1)
        int ways = ((released & Buttons.Up) != 0 ? 8 : 0) | ((released & Buttons.Down) != 0 ? 4 : 0)
                 | ((released & Buttons.Left) != 0 ? 2 : 0) | ((released & Buttons.Right) != 0 ? 1 : 0);
        _walk.BeforeFrame(stick, ways, frame.Frame);
        _pictures.BeforeFrame(stick, _sword.Cut);
    }

    // Only the aim and the blow of the moment are in the file data, kept as they change: nothing to add.
    public override void OnSaving(ModFileData data) { }

    public override void Unload()
    {
        _walk.Stop();
        _pictures.AfterFrame();
        _pictures.On = false;
    }
}
