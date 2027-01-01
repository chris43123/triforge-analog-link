# The mod's package

What players and the list of mods see of the mod, beside its name, version, author and description (those come from
`AnalogLinkMod.cs`). Everything here but the benchmarks is set in the **publish panel**: right click on the project in Visual Studio,
**Publish**. The panel keeps it in this folder:

- `package.json` — its website, license, tags and what changed in this version;
- `icon.png` — a square picture (256 x 256 is good);
- `banner.png` — a wide picture, about 3.5 : 1, 800 pixels wide or more;
- `screenshots/` — pictures of the mod in the game;
- `Benchmarks/` — the mod's benchmarks and the settings they weigh, put here by the game (Options, System, Benchmark, For mod makers).

The panel's **Compile** asks where to save `AnalogLink-<version>.tfmod`: the one file a player puts in the game's `Mods`
folder (the game installs it when it starts). This file (README.md) is not put in the package.
