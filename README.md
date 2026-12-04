# Cosmic Fauna addon kit

Everything you need to add your own creatures to Cosmic Fauna (Deep Space Horizons: Fauna Expansion), a Space
Engineers mod by GhostHex.

**Read the guide here: https://ghosthex-dev.github.io/cosmic-fauna-addons/**

What's in this repo:

| Path | What it is |
|---|---|
| `docs/ADDON_GUIDE.md` | The guide (the same text as the website). |
| `docs/CosmicFaunaApi.cs` | Copy this into your mod if you want to script your creature. |
| `ExampleAddon/` | The Lantern Ray: a complete addon mod to copy and change. |
| `tools/check_addon_definition.py` | Checks your addon's definition files before you load the game. |
| `tools/AddonDefinitions.cs` | Cosmic Fauna's definition class, for reference (the checker reads its fields from it). |

Quick start: download this repo (green Code button, Download ZIP), copy `ExampleAddon` into
`%AppData%\SpaceEngineers\Mods\`, add it to a world next to Cosmic Fauna, and type `/fauna spawn ExampleAddon_LanternRay`.

Check your own addon with:

```
python tools/check_addon_definition.py path\to\your\mod
```

Found a problem with the kit, or made something? Open an issue.

The kit is MIT licensed (see `LICENSE`): copy the example, change it, publish your addon however you like.
