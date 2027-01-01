# Analog Link

A mod for [Triforge](https://github.com/Lejiww/Triforge): the left stick moves Link in every direction, and its tilt sets his speed. He is seen from the corners as he walks, and his sword and its beams strike the four diagonals too.

## Build and play

You need the .NET 9 SDK, and Triforge started once with your ROM added.

    dotnet build        # the first time, asks where Triforge is (or: -p:TriforgeGame=FOLDER)
    dotnet run          # plays with this mod only

To install it in your usual game:

    dotnet publish -p:PublishProfile=Triforge

then add `.triforge/Packages/AnalogLink-1.2.0.tfmod` in the launcher (My mods).

## Options (Options > Controls)

- **Analog movement**: on / off
- **Tilt sets the speed**: off, he always walks at full speed
- **Walking speed (stick)**: 100% to 140%
- **Diagonal sword**: on / off; it works with the D-pad and the keyboard too. A diagonal cut hits the corner and both sides of it
- **Diagonal pictures**: Link seen from the corner as he walks with the stick, and a half-circle slash around the corner he strikes. Off: the game's four pictures
- **Show the stick and the walk** (also the G key): draws over Link what the stick asks (blue), how he really moves (yellow) and where the sword aims (green)

The diagonal pictures are made while you play, from your own copy of the game: no graphics of the game are in the mod. Only his head
seen from the front corner, his arm in a slash and the sword's trail are drawn by the mod.

## What stays the game's

- Eight directions: swimming, ice, doorways, pulling and pushing with A, the Pegasus boots' run.
- With the D-pad and the keyboard he walks as ever, with the game's four pictures; only his diagonal cuts have new ones.
- The first frame of a swing is the game's picture. The glitter of the better swords is left out of diagonal cuts.
- A beam sent off right against a wall may burst at once: the game looks for walls straight ahead. Whom a diagonal beam hits is pushed straight.
- If another mod gives Link another shape, the diagonal pictures stand aside.
- Enemies with sword rules of their own (some bosses, those that shock) answer only to the game's own part of the swing.
- Items (bow, rods, hookshot, boomerang) and the dash go the game's ways.
- With several Links in the game, the mod stands aside.
- Triforge must recognise the controller (one read as raw buttons has no stick for mods).
- It reads the stick through the API's players 2 to 4: a mod that adds a second player takes that controller from it, and with four
  or more controllers connected it cannot read Link's.

`AnalogWalk.cs`, `DiagonalSword.cs`, `DiagonalPictures.cs` and `DiagonalSlash.cs` explain how they work.
The `Triforge.*` files come from Triforge's mod template (MIT, see LICENSE-Triforge-template.txt).
