# Making creatures for Cosmic Fauna

*by GhostHex*

Cosmic Fauna can load creatures from other mods. You make a normal Space Engineers mod, drop a definition file and
some models in it, and anyone who runs both mods gets your creature swimming around their world: spawning on its own,
showing up in the admin window, taking damage from turrets, dropping loot, and appearing on the Deep Space Horizons
scanner if they've got that too.

There are two levels to this.

- **Definition only.** One XML file describes the creature: its models, how big it is, how it moves (from four
  built-in behaviours), where it spawns, what it drops. No code. Most creatures can be made this way.
- **Definition plus a script.** If you know some C#, your mod can take over the steering, react when your creature
  is hit or killed, listen for things happening to any creature (including mine), and spawn creatures itself.

Everything you need is in the addon kit, [github.com/ghosthex-dev/cosmic-fauna-addons](https://github.com/ghosthex-dev/cosmic-fauna-addons): this guide, the API file
for scripts, the definition checker, and a working example to copy, the **Lantern Ray**, in `ExampleAddon/`. Grab it
with the green Code button (Download ZIP). I'd start from the example rather than a blank folder. This guide walks through it and then covers everything else.

---

## What you need

- Space Engineers, and Cosmic Fauna 0.22.0 or later.
- Some way to make `.mwm` models. Blender with the SEUT addon works, as does Keen's own MwmBuilder. Any tool that
  makes models for SE blocks will do; creature models are just models.
- A text editor.
- Python 3, if you want to run the definition checker (recommended, it takes seconds and saves you game restarts).
- For scripts: C# and a little patience with the mod API. Not needed otherwise.

## How an addon fits together

An addon is its own mod. It doesn't contain any of Cosmic Fauna's files, and it doesn't replace anything. It just
sits next to Cosmic Fauna in the world's mod list. The folder looks like this:

```
YourAddon/
  Data/
    CosmicFauna/
      index.txt              <- lists your definition files, one per line
      MyCreature.xml         <- one file per creature
    PhysicalItems_*.sbc      <- the item your creature drops, if it drops one
    Scripts/YourAddon/       <- only if you write a script
  Models/...                 <- your .mwm files (any folder you like)
  Textures/...               <- your textures
```

Why `index.txt`? Mods can't list the contents of another mod's folders, only open files by name. So Cosmic Fauna
reads `Data/CosmicFauna/index.txt` from every mod in the world and then opens each file it names. Forget to add a
file to the index and it simply won't load. (This catches everyone once.)

---

## Your first creature

The quickest way in is to copy the example and change it.

1. **Copy `ExampleAddon/`** into `%AppData%\SpaceEngineers\Mods\` and give the folder a new name.

2. **Change the key.** Open `Data/CosmicFauna/LanternRay.xml`. The `Key` is how Cosmic Fauna tells creatures apart,
   in saves, in chat commands and over the network. It has to be unique across every addon out there, so start it
   with your mod's name: `MyMod_GlassShark`, not `GlassShark`. Letters, digits, `_` and `-` only.

3. **Give it a name and a description.** These show in the admin window and in chat.

4. **Point it at your models.** `HeadModel` is the front piece. `Segments` is how many pieces follow it, and either
   `SegmentModel` (one model used for all of them) or `SegmentModels` (one each, in order). Paths are relative to
   your mod's folder.

5. **List the file in `index.txt`.** If you renamed `LanternRay.xml`, change that line too.

6. **Check it.** From the addon kit's folder:

   ```
   python tools/check_addon_definition.py "%AppData%\SpaceEngineers\Mods\YourAddon"
   ```

   It reads your index and every definition, and tells you about unknown fields, typos in names, bad numbers, and
   models that aren't where you said. Fix whatever it says until it prints `PASS`.

7. **Load it.** Make a world with Cosmic Fauna and your addon. In chat:

   - `/fauna addons`: is your creature listed? Any problems show here too.
   - `/fauna spawn MyMod_GlassShark`: spawns one in front of you.

   Or open the admin window (`/fauna menu`). Your creature is on the Spawn page after the built-in ones, and the
   Addons page has its on/off switch and spawn rate.

That's a working creature. Everything after this is making it yours.

---

## The definition, field by field

Every field has a default, so you only write the ones you want to change. Names are case-sensitive (`HeadModel`, not
`headmodel`). Numbers use a dot for decimals, whatever your Windows language settings are.

### Who it is

| Field | Default | What it does |
|---|---|---|
| `Key` | (required) | Unique ID. Prefix it with your mod's name. |
| `Name` | (required) | What players see. |
| `Description` | empty | A line or two for the admin window. |

### Its body

The body is a **head** and a chain of **segments** behind it, like a spine. Cosmic Fauna moves the head and the
segments follow it, swinging in a swimming wave. A creature with no segments is just a head, which is fine for
something compact like a jellyfish-ish blob.

| Field | Default | What it does |
|---|---|---|
| `HeadModel` | (required) | Path to the head's `.mwm`, inside your mod. |
| `Segments` | 0 | How many pieces follow the head (up to 32). |
| `SegmentModel` | | One model used for every segment. |
| `SegmentModels` | | Or one per segment, as `<string>` items, front to back. |
| `SegmentLength` | 4 | Metres between joints. |
| `HeadRadius` | 3 | How thick it is at the head, for bullets and bumping into ships. |
| `TailRadius` | 1 | How thick at the tail's end. It tapers between the two. |
| `HeadLength` | 0 | How far the head reaches forward of its joint. 0 means the same as `HeadRadius`. |
| `MaxBend` | 0.35 | How far each joint can bend, in radians. Lower is stiffer. |
| `MinScale`, `MaxScale` | 0.9, 1.1 | Natural spawns pick a size between these. 1 is the size you modelled. |

### Its glow

If one of your materials is meant to glow, name it here and Cosmic Fauna will colour it by mood: calm when it's
cruising, curious when it's looking at something, angry when it's hunting, afraid when it's running.

| Field | Default | What it does |
|---|---|---|
| `GlowMaterial` | none | The material's name, exactly as it is in your model. |
| `GlowCalm` | `0.3, 0.8, 1.0` | Red, green, blue, each 0 to 1. |
| `GlowCurious` | `0.5, 1.0, 0.6` | |
| `GlowAngry` | `1.0, 0.25, 0.1` | |
| `GlowAfraid` | `0.4, 0.4, 0.7` | |
| `GlowLevel` | 1 | Brightness. Push it past 1 for a hot glow. |

Where the material glows is up to its texture: the green channel of the `_add` texture is the glow mask. Black
doesn't glow, white glows fully.

### How it moves

Pick a `Behaviour`:

- **Drifter**: wanders slowly between far-off points, staying in the general area of players. Ignores everyone.
  Good for big gentle things.
- **Wanderer**: like a drifter, but when a ship or an astronaut comes within `SenseRange` it comes over for a look,
  circles for a bit, and goes on its way.
- **Skittish**: wanders, and keeps away from ships and astronauts it notices. Flees when it's shot.
- **Predator**: hunts. Chases what it's set to hunt (`Prey`) within `SenseRange`, bites when its head reaches it,
  and gives up after `HuntSeconds`.

All of them run away once they're badly hurt.

| Field | Default | What it does |
|---|---|---|
| `Behaviour` | Drifter | Drifter, Wanderer, Skittish or Predator. |
| `CruiseSpeed` | 12 | m/s while wandering. |
| `FleeSpeed` | 35 | m/s when running away. |
| `TurnRate` | 0.8 | Radians a second. 1 is about a full turn in six seconds. |
| `Sway` | 1 | How many metres its tail swings side to side, at scale 1. |
| `WaveRate` | 1.5 | How fast that swimming wave goes. |
| `SenseRange` | 300 | Metres. How close a ship or astronaut has to be before it notices. |
| `FleeHealth` | 0.3 | It runs once its health drops below this share (0.3 is 30%). |
| `FleeSeconds` | 20 | How long it runs for. |

Predators also use:

| Field | Default | What it does |
|---|---|---|
| `Prey` | Ships | Ships, Astronauts or Both. |
| `ChaseSpeed` | 30 | m/s while hunting. |
| `BiteDamage` | 150 | Damage to the block it bites. An astronaut takes a tenth of this. |
| `BiteSeconds` | 1.5 | Time between bites. |
| `BiteReach` | 3 | How close (in metres, beyond its head) it has to get to bite. |
| `HuntSeconds` | 60 | It gives up after this long and leaves that target alone for a minute. |

### Fighting

| Field | Default | What it does |
|---|---|---|
| `Health` | 2000 | At scale 1. Bigger ones get more. |
| `Hostile` | false | If true, turrets always shoot it. If false, only turrets set to target neutrals do. A predator counts as hostile while it's hunting either way. |
| `TurretsTarget` | true | Set false and turrets will never aim at it at all. |
| `RamSpeed` | 15 | A ship hitting it faster than this (m/s) hurts it... |
| `RamDamage` | 10 | ...this much per m/s. |

### Where and how often it spawns

Cosmic Fauna checks every 5 seconds, for each player out in space (not on a planet), whether anything should turn
up. For your creature, the chance each check is `Chance` times whatever spawn rate the admin has set (100% by
default). So `0.03` means roughly once every three minutes per player, if there's room under `MaxInWorld`.

| Field | Default | What it does |
|---|---|---|
| `SpawnIn` | DeepSpace | DeepSpace, NearAsteroids, BioClouds (needs Deep Space Horizons) or Anywhere. |
| `Chance` | 0.02 | Chance per check. Keep it small. |
| `MaxInWorld` | 4 | Never more than this many at once. |
| `GroupMin`, `GroupMax` | 1, 1 | How many turn up together. |
| `MinDistance`, `MaxDistance` | 800, 2500 | How far from the player, in metres. |
| `OnByDefault` | true | Whether it's switched on in a new world. Admins can change it either way. |

Creatures are removed once every player is more than 12 km away, like the built-in ones.

### When it dies

| Field | Default | What it does |
|---|---|---|
| `LootItem` | none | The SubtypeId of an item your mod defines. It must be an **Ore** item (see the example's `.sbc`). |
| `LootCount` | 1 | How many, scaled by its size. |
| `CloudColour` | `0.3, 0.6, 1.0` | The colour of the cloud it leaves. |

The body breaks up and drifts off like the built-in creatures do.

### Deep Space Horizons

If the player also runs Deep Space Horizons, your creature can show up on its scanner and in its specimen log.
Leave `DshName` out and it won't.

| Field | Default | What it does |
|---|---|---|
| `DshName` | none | Its name in DSH. |
| `DshSignalHz` | 600 | Its bio-signal pitch on the scanner. |
| `DshSprite` | none | An LCD texture for the specimen screen, if your mod defines one. |
| `DshFacts` | none | A few short facts, as `<string>` items, revealed as players study it. Capitals read best on the LCD. |

---

## Making the models

This is where most of the time goes, so a few things that will save you some.

**The spine.** Cosmic Fauna places each piece on a joint:

- The **head's** origin is its back joint, where the first segment attaches. The head itself extends forward
  from there.
- Each **segment's** origin is its own front joint. The segment extends backward, `SegmentLength` metres to the next
  joint.
- Models face **-Z** (forward), with **+Y** up. Same as SE blocks.
- Units are metres, at scale 1. What you build is the size it'll be.

Joints need some thought, or you'll see gaps open as it turns. Two ways that work:

- Make each segment a little longer than `SegmentLength` at the back, and slightly narrower at the front than the
  piece ahead of it, so it tucks inside when the body bends.
- Or do what the Lantern Ray does: round off both pieces at each joint into a ball the same size, centred on the
  joint. However the joint bends, the two balls stay on top of each other and nothing opens.

**Keep each piece within about 250 m of its own origin.** SE stores model positions at half precision, so a piece
much bigger than that comes out with visibly jittery, stepped geometry. For a big creature, use more segments rather
than bigger ones.

**Watch for back faces.** SE doesn't draw the back of a face. If a part of your model is inside out, or you can see
into it from somewhere, that bit will be invisible in game. In Blender, turn on backface culling (or colour back faces
red) and look all round it.

**After changing a model, restart the game.** Not just the world: the whole game. SE keeps models loaded and won't
pick up a changed `.mwm` otherwise. Same for textures.

**Glow material.** Give the glowing parts their own material and put its name in `GlowMaterial`. The `_add`
texture's green channel says where it glows.

**Collision.** Cosmic Fauna doesn't use your model for hits. It uses simple capsules along the spine, sized by
`HeadRadius`, `TailRadius` and `HeadLength`. If bullets seem to pass through it or hit thin air, adjust those, not
the model.

---

## Testing

- `/fauna addons` lists every addon creature that loaded, which mod it came from, whether it's on, its spawn rate,
  how many are out, and any problems. Start here whenever something's off.
- `/fauna spawn <key>` spawns one ahead of you. `/fauna spawn <key> 2` spawns it at double size.
- `/fauna species <key> on|off` and `/fauna rate <key> <percent>` switch it and set its rate (or use the admin
  window's Addons page).
- Problems are also written to the game's log, `%AppData%\SpaceEngineers\SpaceEngineers.log` (search for
  `[CosmicFauna]`).
- To see natural spawning without waiting, turn its rate up to 500% for a test, and remember to turn it back.

---

## Scripting

You only need this if the four behaviours aren't enough. The script can steer your creature, decide how much damage
it takes, do something when it dies, and react to things happening to any creature in the world.

### Setting up

1. Copy `docs/CosmicFaunaApi.cs` from the addon kit into your mod's `Data/Scripts/YourAddon/` folder.
2. Change its namespace to your own (`namespace YourAddon.CosmicFaunaAddon`). Every addon has its own copy of this
   file, and if two copies share a namespace the game won't compile either of them.
3. Write a session component that creates it and calls `Load`.

```csharp
[MySessionComponentDescriptor(MyUpdateOrder.NoUpdate)]
public class GlassSharkBrain : MySessionComponentBase
{
    private CosmicFaunaApi _fauna;

    public override void LoadData()
    {
        if (!MyAPIGateway.Session.IsServer)
            return;                       // creatures only think on the server
        _fauna = new CosmicFaunaApi();
        _fauna.Load(OnReady);             // OnReady runs once Cosmic Fauna answers
    }

    protected override void UnloadData()
    {
        if (_fauna != null)
            _fauna.Unload();
    }

    private void OnReady()
    {
        _fauna.SetBrain("MyMod_GlassShark", Think, 1);
    }

    private void Think(long shark)
    {
        // runs every frame for every Glass Shark in the world
    }
}
```

It doesn't matter whether your mod loads before or after Cosmic Fauna. Whichever comes second, they find each other.

### Brains and steering

`SetBrain(key, think, everyFrames)` gives Cosmic Fauna a method to call for each of your creatures. It runs on the
server, after the creature's built-in behaviour has had its turn, so you can either take over or just add to it.

`Steer(id, direction, speed, turnRate)` sets where it goes **for this frame only**. Call it every frame you want
control, and stop calling it to hand back to the behaviour. That's why brains usually run every frame
(`everyFrames` = 1) and do anything expensive less often:

```csharp
private void Think(long shark)
{
    if ((MyAPIGateway.Session.GameplayFrameCounter + shark) % 30 == 0)
        LookForPrey(shark);               // twice a second, spread across creatures

    long prey;
    if (_targets.TryGetValue(shark, out prey) && _fauna.Exists(prey))
        _fauna.Steer(shark, _fauna.GetPosition(prey) - _fauna.GetPosition(shark), 40f, 2f);
}
```

`SetMood` works the same way: the behaviour sets a mood each frame, and if your brain sets one after it, yours wins
for that frame. The mood drives the glow colour.

`SetExtra` / `GetExtra` give you one number per creature that's sent to every player along with its movement. Use it
for anything clients need to know that isn't position (a charge level, a phase), and read it from a client-side
script.

### Hits and deaths

```csharp
_fauna.SetHitHandler("MyMod_GlassShark", (id, damage) => damage * 0.5f);   // armoured: takes half
_fauna.SetDeathHandler("MyMod_GlassShark", (id, position) => { /* spawn something, log it, ... */ });
```

The hit handler gets the damage about to be done and returns what should really be done. Return 0 to shrug it off.

### Events

```csharp
_fauna.Subscribe(OnFaunaEvent);

private void OnFaunaEvent(int kind, long id, string key, float amount, Vector3D position)
{
    if (kind == CosmicFaunaApi.EventKilled && key == "SpaceWhale")
    {
        // someone killed a whale, at position
    }
}
```

| Kind | When | `amount` | `position` |
|---|---|---|---|
| `EventSpawned` | A creature appeared (any way: natural, admin, script) | 0 | where |
| `EventDamaged` | It lost health this frame | how much | where it is |
| `EventKilled` | It died | 0 | where |
| `EventRemoved` | It went without dying (out of range, or removed by an admin) | 0 | zero |

Events cover every creature, built-in ones included. Their keys are: `SpaceWhale`, `SpaceJellyfish`,
`ShieldbackCrab`, `PlanktonSwarm`, `VoidEel`, `HullLeech`, `StarManta`, `VoidReef`, `Siphonophore`,
`AsteroidGrazer`, `CraterStriker`, `Leviathan`, `VoidReaper`, `VoidKraken`, `IronjawLeviathan`.

### A few things that bite people

- **Server only.** Steering, damage, spawning and removing only do anything on the server (or in single player).
  On a client they're ignored. Reading positions and moods works anywhere, for creatures that player can see.
- **Don't allocate in a brain.** It runs every frame for every creature. Keep lists as fields and reuse them, like
  the example does.
- **Exceptions are caught.** If your brain, hit handler or death handler throws, the error goes in the log and the
  world carries on. After 20 failures Cosmic Fauna switches that hook off for the session. An event handler that
  throws is unsubscribed straight away. Check the log if your script "stops working".
- **Raycasts.** If you do your own, keep them short. Long raycasts every frame for every creature add up fast on a
  server.
- **Network messages.** If your mod sends its own, remember SE silently drops unreliable messages over 1 KB.

### Registering creatures from a script

You can skip the XML file and register a creature from code. Same format, as a string:

```csharp
string error = _fauna.RegisterCreature(xmlText, ModContext.ModPath);
```

Do this on every machine (not just the server), because clients need the definition to draw the creature. Pass
`ModContext.ModPath` so your model paths resolve. The return value is null if it worked, or says what was wrong.

---

## API reference

Everything below is on the `CosmicFaunaApi` object. "Server" means it only does anything on the server.

| Call | What it does |
|---|---|
| `Load(onReady)` / `Unload()` | Connect to Cosmic Fauna; disconnect. |
| `IsReady` | True once connected. |
| `RegisterCreature(xml, modPath)` | Add a creature from definition XML. Returns null or an error. |
| `SetBrain(key, think, everyFrames)` | Server. Call `think(id)` for each creature of that key. |
| `SetHitHandler(key, handler)` | Server. `handler(id, damage)` returns the damage to apply. |
| `SetDeathHandler(key, handler)` | Server. `handler(id, position)` when one dies. |
| `Subscribe(handler)` / `Unsubscribe(handler)` | Server. Events for every creature. |
| `Exists(id)` | Is it still in the world? |
| `GetKey(id)` | Its species key. |
| `GetMatrix(id)` / `GetPosition(id)` | Where it is and which way it faces. |
| `GetVelocity(id)` | m/s. |
| `GetHealth(id)` | `X` is health now, `Y` its maximum. |
| `GetScale(id)` | Its size; 1 is as modelled. |
| `GetMood(id)` / `SetMood(id, mood)` | Mood constants are on `CosmicFaunaApi` (`MoodPassive`, `MoodCurious`, `MoodFleeing`, `MoodCharging`...). Setting is server only. |
| `GetTarget(id)` | Addon creatures: the entity it's watching, avoiding or hunting, or 0. |
| `GetExtra(id)` / `SetExtra(id, value)` | Your own synced number. Setting is server only. |
| `Steer(id, direction, speed, turnRate)` | Server, addon creatures. This frame only. |
| `Damage(id, amount)` | Server. |
| `Remove(id)` | Server. Gone, no death, no loot. |
| `Spawn(key, position, scale)` | Server. Returns the new id, or 0. Built-in keys work for creatures that live in open space (whale, jellyfish, eel, manta, reaper, kraken, plankton, leech). |
| `GetCreaturesInSphere(centre, radius, list)` | Fills your list with ids. |
| `IsSpeciesEnabled(key)` | Is it switched on in this world? |
| `GetSpeciesKeys(list)` | Every species key, built-in and addon. |

---

## Publishing

1. Publish your addon from the game's mod screen like any other mod.
2. On its Workshop page, add Cosmic Fauna as a **required item**, so players get it automatically.
3. Don't copy any of Cosmic Fauna's files into your mod. You don't need them, and they'd go out of date.
4. Say what Cosmic Fauna version you tested with. I'll keep the API growing rather than changing, so old addons keep
   working. If a call your copy of the client file uses ever does change, it writes the problem to the log instead
   of crashing, and you grab the new file.

If you make something, I'd genuinely like to see it.

---

## When it doesn't work

**My creature isn't in `/fauna addons` at all.** Is the file listed in `Data/CosmicFauna/index.txt`? Is the index in
exactly that folder? Is your mod actually loaded in this world? Then run the checker.

**It's listed with a problem.** The message says what's wrong and which file. Most are typos in field names (they're
case-sensitive) or a model path that doesn't match the file.

**It spawns but I can't see it.** Check the model paths are relative to your mod's folder, and that the `.mwm` files
open in whatever tool you built them with. Restart the whole game after changing models. If parts of it are missing, look for inside-out
faces.

**It's invisible to other players.** They need your mod too. The workshop required-item setting takes care of that.

**Bullets go straight through it, or it's hit from too far away.** Adjust `HeadRadius`, `TailRadius` and
`HeadLength`. Collision doesn't come from the model.

**Gaps open in its body when it turns.** Lower `MaxBend`, or make the segments overlap more in the model.

**It never spawns by itself.** Spawning only happens for players in space, not on planets. Check it's switched on,
its rate isn't 0%, `Chance` isn't tiny, and for `NearAsteroids` there's an asteroid within `MaxDistance`. Turn the
rate up to 500% while testing.

**My script does nothing.** Is it running on the server (`IsServer`)? Did `OnReady` run? Is the key in `SetBrain`
exactly the definition's `Key`? Look in the log for `[CosmicFauna]` and `[CosmicFaunaApi]` lines.

**The game won't load my script.** Two copies of `CosmicFaunaApi.cs` in the same namespace. Change yours.

---

## What you can't do (yet)

- Change the built-in creatures' behaviour or models.
- Animate individual parts of a model (jaws, fins) beyond the spine's swimming wave. A script can't move model parts.
- Make creatures that live on planets. Cosmic Fauna only spawns things in space.
- Give creatures sounds. That's coming for the built-in ones first.

If one of these is stopping you, let me know what you're trying to make.
