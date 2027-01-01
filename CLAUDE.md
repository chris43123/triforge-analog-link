# Analog Link: handoff

A mod for Triforge (https://github.com/Lejiww/Triforge, a C# port of A Link to the Past). Goal: movement and sword like A Link
Between Worlds. Version 1.2.1. Built against and played in Triforge 1.13.2 (mod API 14.44).

## Layout
- `AnalogLink/`: the mod, from Triforge's mod template. `AnalogWalk.cs`: 360 degree walking. `DiagonalSword.cs`: diagonal cuts and beams.
  `DiagonalPictures.cs`: Link seen from a corner. `DiagonalSlash.cs`: the pictures of a diagonal cut. `DebugView.cs`: the overlay (G).
- `bench/`: tests on the real engine sources, no ROM needed. `bench/api/Shim.cs` stands in for the mod API (hand-written: check
  signatures against the real one), `bench/engine/Decoders.cs` for the music decoders. Needs the .NET 10 SDK and Triforge's source:
  `git clone https://github.com/Lejiww/Triforge.git` here, then `dotnet run --project bench/run`. Expected: `0 failed`, also with
  `-- four` (diagonal pictures off). Its pictures are empty stubs: how things look is only seen in the game.

## How it works
- The engine moves Link by 4 direction bits and one speed for both axes. Each frame the mod sets the bits, `LinkSpeeds.Table` and
  `link_subpixel_x/y` so that the game's step comes to the wanted whole pixels. Collision stays the game's.
- The game runs a frame with the buttons of the frame before, hence writing `joypad1H_last` in `Frame.Starting`.
- Sticks come from `AddPlayer(2..4)` with `IsUsed=false, TakesTheOnlyOne=true`, so that replays keep them.
- No state in plain fields between frames (save states, replays): game memory or `context.FileData`.
- A swing passes one diagonal at steps 2-3 and the other at 6-7, where the game's hitbox is off. The mod holds those steps, skips
  the far side and hits with a `Tool` of the sword's damage class: the corner, and the side of it he does not face.
- Pictures are made at runtime from the player's game, as palette numbers, and colored from the live palette (Link's row, and 0xd0 for
  sword and shield). Never put the game's graphics in the repo. In a diagonal cut he is drawn whole, and `HiddenParts` hides the
  game's sword and shield for that frame only.

## Open
- Not tried in the game yet: switches on a diagonal, dark rooms and fades with the diagonal pictures.
- A beam's wall check at its start and the push of whom it hits are still straight.
- Ideas: diagonal bow and hookshot.
