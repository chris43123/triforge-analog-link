# Analog Link: handoff

A mod for Triforge (https://github.com/Lejiww/Triforge, a C# port of A Link to the Past). Goal: movement and sword like A Link
Between Worlds. Version 1.1.0. Never yet compiled against the real Triforge.Api nor played: no ROM or game build was available.

## Layout
- `AnalogLink/`: the mod, from Triforge's mod template. `AnalogWalk.cs`: 360 degree walking. `DiagonalSword.cs`: diagonal cuts.
- `bench/`: tests on the real engine sources, no ROM needed. `bench/api/Shim.cs` stands in for the mod API (hand-written: check
  signatures against the real one), `bench/engine/Decoders.cs` for the music decoders. Needs the .NET 10 SDK and Triforge's source:
  `git clone https://github.com/Lejiww/Triforge.git` here, then `dotnet run --project bench/run`. Expected: `0 failed`.

## How it works
- The engine moves Link by 4 direction bits and one speed for both axes. Each frame the mod sets the bits, `LinkSpeeds.Table` and
  `link_subpixel_x/y` so that the game's step comes to the wanted whole pixels. Collision stays the game's.
- The game runs a frame with the buttons of the frame before, hence writing `joypad1H_last` in `Frame.Starting`.
- Sticks come from `AddPlayer(2..4)` with `IsUsed=false, TakesTheOnlyOne=true`, so that replays keep them.
- No state in plain fields between frames (save states, replays): game memory or `context.FileData`.
- A swing passes one diagonal at steps 2-3 and the other at 6-7, where the game's hitbox is off. The mod holds those steps, skips
  the far side and hits with a `Tool` of the sword's damage class.

## Open
- First real build, then play: outdoors, swing looks, cutting bushes and grass and turning switches on a diagonal.
- Ideas: diagonal bow and hookshot.
