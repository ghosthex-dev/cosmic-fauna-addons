using System;
using System.Collections.Generic;
using Sandbox.ModAPI;
using VRage.Game;
using VRageMath;

namespace CosmicFauna
{
    /// <summary>
    /// An addon creature, as its author writes it: one XML file in their mod's Data/CosmicFauna folder (listed in
    /// Data/CosmicFauna/index.txt), or the same XML handed to the script API's RegisterCreature. Every field has a
    /// default, so a definition only needs a Key, a Name and its models. docs/ADDON_GUIDE.md explains each field;
    /// tools/check_addon_definition.py checks a file before it goes in game. Field names are the XML element names, so
    /// renaming one breaks every addon that uses it.
    /// </summary>
    public class AddonCreatureDefinition
    {
        // Who it is.
        public string Key;                         // unique, e.g. "MyMod_LanternRay"
        public string Name;
        public string Description = "";

        // Its body: a head on a spine of Segments pieces, each SegmentLength behind the last.
        public string HeadModel;                   // path inside the addon mod, e.g. Models\LanternRay\head.mwm
        public string SegmentModel;                // used for every segment unless SegmentModels lists one each
        public List<string> SegmentModels = new List<string>();
        public int Segments = 0;
        public float SegmentLength = 4f;           // metres, at scale 1
        public float HeadRadius = 3f;              // for hits and pushing: its thickness at the head...
        public float TailRadius = 1f;              // ...tapering to this at the tail's end
        public float HeadLength = 0f;              // how far the head reaches ahead of its joint (hits); 0: HeadRadius
        public float MaxBend = 0.35f;              // radians each joint may bend
        public float MinScale = 0.9f;              // natural spawns pick a size between these
        public float MaxScale = 1.1f;
        public string GlowMaterial;                // a material in its models whose glow follows its mood (optional)
        public string GlowCalm = "0.3, 0.8, 1.0";
        public string GlowCurious = "0.5, 1.0, 0.6";
        public string GlowAngry = "1.0, 0.25, 0.1";
        public string GlowAfraid = "0.4, 0.4, 0.7";
        public float GlowLevel = 1f;

        // How it moves: Drifter, Wanderer, Skittish or Predator.
        public string Behaviour = "Drifter";
        public float CruiseSpeed = 12f;            // m/s
        public float FleeSpeed = 35f;
        public float TurnRate = 0.8f;              // radians a second
        public float Sway = 1f;                    // metres its tail swings, at scale 1
        public float WaveRate = 1.5f;              // how fast it swims its wave
        public float SenseRange = 300f;            // ships and suits this close are noticed
        public float FleeHealth = 0.3f;            // below this share of health it flees
        public float FleeSeconds = 20f;

        // Predators only.
        public string Prey = "Ships";              // Ships, Astronauts or Both
        public float ChaseSpeed = 30f;
        public float BiteDamage = 150f;            // to a block, or a tenth of it to a suit
        public float BiteSeconds = 1.5f;
        public float BiteReach = 3f;               // metres beyond its head
        public float HuntSeconds = 60f;

        // Fighting.
        public float Health = 2000f;               // at scale 1
        public bool Hostile = false;               // turrets always shoot it (otherwise only turrets set to target neutrals)
        public bool TurretsTarget = true;
        public float RamSpeed = 15f;               // a ship ramming it faster than this hurts it...
        public float RamDamage = 10f;              // ...this much a m/s

        // Where and how often it turns up by itself.
        public string SpawnIn = "DeepSpace";       // DeepSpace, NearAsteroids, BioClouds or Anywhere
        public double Chance = 0.02;               // each spawn check (about every few seconds), for each player
        public int MaxInWorld = 4;
        public int GroupMin = 1;
        public int GroupMax = 1;
        public double MinDistance = 800;           // metres from the player
        public double MaxDistance = 2500;
        public bool OnByDefault = true;

        // Death.
        public string LootItem;                    // an Ore subtype id, defined in the addon's own PhysicalItems
        public int LootCount = 1;
        public string CloudColour = "0.3, 0.6, 1.0";

        // Deep Space Horizons (optional).
        public string DshName;
        public float DshSignalHz = 600f;
        public string DshSprite;
        public List<string> DshFacts = new List<string>();
    }

    /// <summary>A loaded addon creature: its definition, where it came from, and what was made of it.</summary>
    public sealed class AddonSpecies
    {
        public AddonCreatureDefinition Def;
        public string ModPath;                     // the addon mod's folder, for its models
        public string Source;                      // the mod's name and file, for messages
        public AddonBehaviour Behaviour;
        public Vector3 GlowCalm, GlowCurious, GlowAngry, GlowAfraid, Cloud;
        public string[] SegmentPaths;
        public string HeadPath;

        // Script hooks (Session.AddonApi.cs), set by the addon on this machine.
        public Action<long> Brain;
        public int BrainEvery = 1;
        public Func<long, float, float> OnHit;
        public Action<long, Vector3D> OnDeath;

        public int Points { get { return Def.Segments + 1; } }

        /// <summary>Its thickness at spine point i (0 the head joint), at scale 1.</summary>
        public float RadiusAt(int i)
        {
            float t = Def.Segments > 0 ? (float)i / Def.Segments : 0f;
            return Def.HeadRadius + (Def.TailRadius - Def.HeadRadius) * t;
        }
    }

    public enum AddonBehaviour { Drifter, Wanderer, Skittish, Predator }

    /// <summary>Reading and checking addon definitions (Session.Addons.cs keeps the loaded ones).</summary>
    public static class AddonLoader
    {
        public const string Folder = "Data/CosmicFauna/";
        public const string Index = "Data/CosmicFauna/index.txt";

        /// <summary>Every definition in every loaded mod's Data/CosmicFauna (listed in its index.txt).</summary>
        public static void LoadAll(List<AddonSpecies> into, List<string> errors)
        {
            var mods = MyAPIGateway.Session != null ? MyAPIGateway.Session.Mods : null;
            if (mods == null)
                return;
            foreach (var mod in mods)
            {
                try
                {
                    if (!MyAPIGateway.Utilities.FileExistsInModLocation(Index, mod))
                        continue;
                    string name = string.IsNullOrEmpty(mod.FriendlyName) ? mod.Name : mod.FriendlyName;
                    var files = new List<string>();
                    using (var reader = MyAPIGateway.Utilities.ReadFileInModLocation(Index, mod))
                    {
                        string line;
                        while ((line = reader.ReadLine()) != null)
                        {
                            line = line.Trim();
                            if (line.Length > 0 && !line.StartsWith("#"))
                                files.Add(line);
                        }
                    }
                    for (int i = 0; i < files.Count; i++)
                    {
                        string file = Folder + files[i];
                        string source = name + ", " + file;
                        if (!MyAPIGateway.Utilities.FileExistsInModLocation(file, mod))
                        {
                            errors.Add(source + ": index.txt lists it, but the file isn't there");
                            continue;
                        }
                        string xml;
                        using (var reader = MyAPIGateway.Utilities.ReadFileInModLocation(file, mod))
                            xml = reader.ReadToEnd();
                        AddonSpecies species;
                        string error = Parse(xml, mod.GetPath(), source, out species);
                        if (error == null)
                            error = MissingModel(species, mod, source);
                        if (error != null)
                            errors.Add(error);
                        else
                            into.Add(species);
                    }
                }
                catch (Exception e)
                {
                    errors.Add("Reading " + mod.Name + "'s creatures failed: " + e.Message);
                }
            }
        }

        /// <summary>One definition from its XML: null and the species, or a message saying what is wrong.</summary>
        public static string Parse(string xml, string modPath, string source, out AddonSpecies species)
        {
            species = null;
            AddonCreatureDefinition def;
            try
            {
                def = MyAPIGateway.Utilities.SerializeFromXML<AddonCreatureDefinition>(xml);
            }
            catch (Exception e)
            {
                return source + ": not a readable AddonCreatureDefinition (" + FirstLine(e.Message) + ")";
            }
            if (def == null)
                return source + ": empty";
            string problem = Check(def);
            if (problem != null)
                return source + ": " + problem;

            species = new AddonSpecies { Def = def, ModPath = modPath ?? "", Source = source };
            AddonBehaviour behaviour;
            species.Behaviour = Enum.TryParse(def.Behaviour, true, out behaviour) ? behaviour : AddonBehaviour.Drifter;
            species.GlowCalm = Colour(def.GlowCalm, new Vector3(0.3f, 0.8f, 1f));
            species.GlowCurious = Colour(def.GlowCurious, new Vector3(0.5f, 1f, 0.6f));
            species.GlowAngry = Colour(def.GlowAngry, new Vector3(1f, 0.25f, 0.1f));
            species.GlowAfraid = Colour(def.GlowAfraid, new Vector3(0.4f, 0.4f, 0.7f));
            species.Cloud = Colour(def.CloudColour, new Vector3(0.3f, 0.6f, 1f));
            species.HeadPath = ModelPath(species.ModPath, def.HeadModel);
            species.SegmentPaths = new string[def.Segments];
            for (int i = 0; i < def.Segments; i++)
            {
                string model = i < def.SegmentModels.Count && !string.IsNullOrEmpty(def.SegmentModels[i]) ? def.SegmentModels[i] : def.SegmentModel;
                species.SegmentPaths[i] = ModelPath(species.ModPath, model);
            }
            return null;
        }

        /// <summary>What is wrong with a definition, or null.</summary>
        public static string Check(AddonCreatureDefinition d)
        {
            if (string.IsNullOrWhiteSpace(d.Key))
                return "it needs a Key";
            for (int i = 0; i < d.Key.Length; i++)
            {
                char c = d.Key[i];
                if (!char.IsLetterOrDigit(c) && c != '_' && c != '-')
                    return "Key \"" + d.Key + "\" may only use letters, digits, _ and -";
            }
            if (string.IsNullOrWhiteSpace(d.Name))
                return "it needs a Name";
            if (string.IsNullOrWhiteSpace(d.HeadModel))
                return "it needs a HeadModel";
            if (d.Segments < 0 || d.Segments > 32)
                return "Segments must be 0 to 32";
            if (d.Segments > 0 && string.IsNullOrWhiteSpace(d.SegmentModel) && d.SegmentModels.Count < d.Segments)
                return "it has Segments but no SegmentModel (or not enough SegmentModels)";
            if (d.SegmentLength <= 0f || d.HeadRadius <= 0f || d.TailRadius <= 0f)
                return "SegmentLength, HeadRadius and TailRadius must be above 0";
            if (d.Health <= 0f)
                return "Health must be above 0";
            if (d.MinScale <= 0f || d.MaxScale < d.MinScale)
                return "MinScale must be above 0 and MaxScale at least MinScale";
            if (d.MaxInWorld < 0 || d.GroupMin < 1 || d.GroupMax < d.GroupMin)
                return "MaxInWorld must be 0 or more, GroupMin at least 1 and GroupMax at least GroupMin";
            if (d.MinDistance < 0 || d.MaxDistance < d.MinDistance)
                return "MinDistance must be 0 or more and MaxDistance at least MinDistance";
            if (d.CruiseSpeed < 0f || d.FleeSpeed < 0f || d.ChaseSpeed < 0f || d.TurnRate <= 0f)
                return "speeds must be 0 or more and TurnRate above 0";
            return null;
        }

        /// <summary>The first of its models that isn't in the mod, as a message, or null.</summary>
        private static string MissingModel(AddonSpecies species, MyObjectBuilder_Checkpoint.ModItem mod, string source)
        {
            var d = species.Def;
            if (!MyAPIGateway.Utilities.FileExistsInModLocation(d.HeadModel.Replace('\\', '/').TrimStart('/'), mod))
                return source + ": HeadModel \"" + d.HeadModel + "\" isn't in the mod";
            for (int i = 0; i < d.Segments; i++)
            {
                string model = i < d.SegmentModels.Count && !string.IsNullOrEmpty(d.SegmentModels[i]) ? d.SegmentModels[i] : d.SegmentModel;
                if (!MyAPIGateway.Utilities.FileExistsInModLocation(model.Replace('\\', '/').TrimStart('/'), mod))
                    return source + ": segment model \"" + model + "\" isn't in the mod";
            }
            return null;
        }

        private static string ModelPath(string modPath, string model)
        {
            if (string.IsNullOrEmpty(model))
                return null;
            model = model.Replace('/', '\\').TrimStart('\\');
            return string.IsNullOrEmpty(modPath) ? model : modPath.TrimEnd('\\', '/') + "\\" + model;
        }

        /// <summary>"r, g, b" (0 to 1 each) as a colour.</summary>
        public static Vector3 Colour(string text, Vector3 fallback)
        {
            if (string.IsNullOrWhiteSpace(text))
                return fallback;
            string[] parts = text.Split(',');
            if (parts.Length != 3)
                return fallback;
            float r, g, b;
            if (!float.TryParse(parts[0].Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out r)
                || !float.TryParse(parts[1].Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out g)
                || !float.TryParse(parts[2].Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out b))
                return fallback;
            return new Vector3(MathHelper.Clamp(r, 0f, 4f), MathHelper.Clamp(g, 0f, 4f), MathHelper.Clamp(b, 0f, 4f));
        }

        private static string FirstLine(string text)
        {
            if (string.IsNullOrEmpty(text))
                return "no details";
            int n = text.IndexOf('\n');
            return n > 0 ? text.Substring(0, n).Trim() : text.Trim();
        }
    }
}
