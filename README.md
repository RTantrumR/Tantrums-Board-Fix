# Tantrum's Board Fix

Your minions stay where you put them on the Battlegrounds board.

Out of the box, Hearthstone moves the cards on your board one by one as the server's updates come in, so the board
jumps around while you buy, drop and reorder. A magnetic minion is the worst case: for a moment it flies to the far
side before it merges, and a few magnetics in a row reshuffle the whole board. This mod keeps the board in one steady
order and moves it once, after the server has answered.

- Only your own board, while you buy and place minions. The combat phase and every other mode are untouched.
- If anything goes wrong inside the fix, it switches itself off until the game restarts, and the game behaves as it
  always did.

## Install

1. Download `TantrumsBoardFix-Setup-<version>.exe` from [Releases](../../releases).
2. Close Hearthstone and run the setup. It finds your Hearthstone folder; check it and click Install.
3. Start Hearthstone from Battle.net as usual.

The setup brings [BepInEx](https://github.com/BepInEx/BepInEx), the mod loader, if you don't have it yet. Already using
BepInEx? Put `com.rtantrumr.dancefix.dll` from [Releases](../../releases) in `BepInEx\plugins` instead.

To turn the fix off without uninstalling, set `FixEnabled = false` in `BepInEx\config\com.rtantrumr.dancefix.cfg`.

**Requirements:** Windows, Hearthstone for PC.

## Build

`dotnet build -c Release` in `plugin\` compiles against the game's own assemblies in
`E:\Games\Hearthstone\Hearthstone_Data\Managed\` (change `HearthstoneManagedPath` in `plugin\BoardFix.csproj`).
`installer\build.ps1` builds the setup with Inno Setup 6.

## About

An unofficial, client-side mod, not supported by Blizzard. It only changes what you see on your own screen: it plays
nothing for you, shows nothing the game doesn't already show, and sends nothing anywhere.

The first fix for this bug was "Nomi Can't Dance", part of [Nomi's Kitchen](https://github.com/RainWritesCode/NomisKitchenHDT).
It was studied separately and this fix was written from scratch against the game's own code: a smaller, open-source
approach that uses none of its code.

Copyright 2026 TantrumUA(RTantrumR). Licensed under the [Apache License 2.0](LICENSE); see [NOTICE](NOTICE).
Built on [BepInEx](https://github.com/BepInEx/BepInEx) and [HarmonyX](https://github.com/BepInEx/HarmonyX).

Not affiliated with or endorsed by Blizzard Entertainment. Hearthstone is a trademark of Blizzard Entertainment, Inc.
