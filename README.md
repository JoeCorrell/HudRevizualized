# Valheim HUD Revizualized

A BepInEx mod that replaces Valheim's vanilla HUD with a fully custom implementation.

## Features

- **Custom hotbar** — 8 slots split symmetrically around a central guardian power icon (4 left, 4 right). Slot 1–8 key labels shown in the top-left corner of each slot. Stack counts shown in the bottom-right corner.
- **Guardian power icon** — Oversized central icon with radial cooldown overlay and cooldown timer text.
- **Four resource bars** — Health, Stamina, Eitr, and Adrenaline. Each bar uses a dual-layer animation (fast bar + slow decay bar) and displays a live `current/max` readout. Bars are pixel-aligned to their corresponding slot group edges.
- **RMB + scroll hotbar cycling** — Hold right mouse button and scroll to cycle through slots without zooming the camera.
- **Keyboard 1–8 selection** — Key presses are tracked independently to ensure the highlight always updates even when the vanilla HotkeyBar is offscreen.

## Layout

```
[===== Health =====]  [GP Icon]  [=== Stamina ====]
[ 1 ][ 2 ][ 3 ][ 4 ]  (128px)  [ 5 ][ 6 ][ 7 ][ 8 ]
[===== Eitr ======]             [== Adrenaline ===]
```

All elements are anchored to the bottom-center of the screen and scale together via `HudScale`.

## Installation

1. Install [BepInEx 5](https://thunderstore.io/c/valheim/p/denikson/BepInExPack_Valheim/) for Valheim.
2. Drop `ValheimHudRevizualized.dll` into `<Valheim>/BepInEx/plugins/`.
3. Launch the game.

## Building from Source

Requires the Valheim game installed at the default Steam path. Open the solution in Visual Studio or run:

```
dotnet build
```

The built DLL is automatically copied to the BepInEx plugins folder after each build.

## Project Structure

```
src/
  Plugin.cs              — BepInEx plugin entry point
  Patches/
    HotkeyBarPatch.cs    — Input handling: keyboard 1-8, RMB+scroll, scroll blocking
    HudPatch.cs          — Hud.Awake / Hud.Update postfixes that drive the custom HUD
  UI/
    CustomHotbar.cs      — All custom slot, bar, and GP icon construction + per-frame updates
    ResourceBarElement.cs — Reusable animated resource bar (dual-layer fill + value text)
```
