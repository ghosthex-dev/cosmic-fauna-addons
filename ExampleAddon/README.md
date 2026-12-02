# Lantern Ray: an example Cosmic Fauna addon

This folder is a complete Space Engineers mod that adds one creature to Cosmic Fauna. Copy it, rename things, and
you've got the skeleton of your own addon.

What's in it:

```
Data/CosmicFauna/index.txt            lists the definition files Cosmic Fauna should read
Data/CosmicFauna/LanternRay.xml       the creature itself
Data/PhysicalItems_LanternRay.sbc     the item it drops when killed
Data/Scripts/ExampleAddon/            optional script: the ray rides alongside whales
Models/CosmicFauna/LanternRay/        its models (head + 4 tail pieces)
Textures/CosmicFauna/Models/          its textures
```

To try it: copy this folder into `%AppData%\SpaceEngineers\Mods\` (call it `CosmicFaunaExampleAddon` or whatever you
like), add it to a world alongside Cosmic Fauna, and in game type `/fauna addons`, then
`/fauna spawn ExampleAddon_LanternRay`.

To make it yours:

1. Rename the folder.
2. In `LanternRay.xml`, change the `Key` to start with your own mod's name. Keys must be unique across every addon
   anyone has ever made, so a prefix is the easy way.
3. Swap the models for your own and fix the paths.
4. Rename the loot item's `SubtypeId` in both the `.sbc` and the definition.
5. If you keep the script, change its namespace (and the one in `CosmicFaunaApi.cs`) so it can't clash with another
   addon's copy.

Before going in game, run the checker from the addon kit. It catches most mistakes in seconds:

```
python tools/check_addon_definition.py path\to\your\mod
```

The full guide is `docs/ADDON_GUIDE.md` in the addon kit, and online at https://ghosthex-dev.github.io/cosmic-fauna-addons/.
