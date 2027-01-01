# Analog Link

A mod for [Triforge](https://github.com/Lejiww/Triforge): the left stick moves Link in every direction, and its tilt sets his speed. His sword strikes the four diagonals too.

## Build and play

You need the .NET 9 SDK, and Triforge started once with your ROM added.

    dotnet build        # the first time, asks where Triforge is (or: -p:TriforgeGame=FOLDER)
    dotnet run          # plays with this mod only

To install it in your usual game:

    dotnet publish -p:PublishProfile=Triforge

then add `.triforge/Packages/AnalogLink-1.1.0.tfmod` in the launcher (My mods).

## Options (Options > Controls)

- **Analog movement**: on / off
- **Tilt sets the speed**: off, he always walks at full speed
- **Walking speed (stick)**: 100% to 140%
- **Diagonal sword**: on / off; it works with the D-pad and the keyboard too

## What stays the game's

- Eight directions: swimming, ice, doorways, pulling and pushing with A, the Pegasus boots' run.
- Link has four pictures: he shows the one nearest to where he walks.
- With the D-pad and the keyboard he walks as ever.
- The pictures of the swing are the game's four; on a diagonal they are timed around that corner.
- Enemies with sword rules of their own (some bosses, those that shock) answer only to the game's own part of the swing.
- Items (bow, rods, hookshot, boomerang) and the dash go the game's ways.
- With several Links in the game, the mod stands aside.
- Triforge must recognise the controller (one read as raw buttons has no stick for mods).
- It reads the stick through the API's players 2 to 4: a mod that adds a second player takes that controller from it.

`AnalogWalk.cs` and `DiagonalSword.cs` explain how they work.
The `Triforge.*` files come from Triforge's mod template (MIT, see LICENSE-Triforge-template.txt).
