using System;
using System.Collections.Generic;
using Sandbox.ModAPI;
using VRageMath;

// Cosmic Fauna addon API client, version 1.
//
// Copy this file into your mod's Data/Scripts/<YourMod>/ folder and change the namespace below to your own, so it
// can't clash with another addon's copy. Don't change anything else; if Cosmic Fauna's API changes, grab the new copy
// from docs/CosmicFaunaApi.cs in the addon kit: https://github.com/ghosthex-dev/cosmic-fauna-addons
//
// Usage, from a session component:
//     var fauna = new CosmicFaunaApi();
//     fauna.Load(() => { /* Cosmic Fauna is ready: register brains, subscribe to events */ });
//     ...
//     fauna.Unload();   // in UnloadData
//
// Calls that change creatures only do anything on the server. Reads work everywhere for creatures that machine knows.
namespace ExampleAddon.CosmicFaunaAddon
{
    public class CosmicFaunaApi
    {
        public const long Channel = 3833447672L;
        public const int ClientVersion = 1;

        // Moods (GetMood / SetMood).
        public const int MoodPassive = 0, MoodCurious = 1, MoodFleeing = 2, MoodThreatening = 4, MoodCharging = 5, MoodStalking = 6, MoodFeeding = 8;

        // Event kinds (Subscribe).
        public const int EventSpawned = 1, EventDamaged = 2, EventKilled = 3, EventRemoved = 4;

        /// <summary>True once Cosmic Fauna has answered and its API version is one this file understands.</summary>
        public bool IsReady { get; private set; }

        /// <summary>The version Cosmic Fauna reported, or 0 before it answers.</summary>
        public int ServerVersion { get; private set; }

        private Action _onReady;
        private bool _listening;

        private Func<string, string, string> _registerCreature;
        private Action<string, Action<long>, int> _setBrain;
        private Action<string, Func<long, float, float>> _setHitHandler;
        private Action<string, Action<long, Vector3D>> _setDeathHandler;
        private Action<Action<int, long, string, float, Vector3D>, bool> _subscribe;
        private Func<long, bool> _exists;
        private Func<long, string> _getKey;
        private Func<long, MatrixD> _getMatrix;
        private Func<long, Vector3D> _getVelocity;
        private Func<long, Vector2> _getHealth;
        private Func<long, float> _getScale;
        private Func<long, int> _getMood;
        private Func<long, long> _getTarget;
        private Func<long, float> _getExtra;
        private Action<long, float> _setExtra;
        private Action<long, int> _setMood;
        private Action<long, Vector3D, float, float> _steer;
        private Action<long, float> _damage;
        private Action<long> _remove;
        private Func<string, Vector3D, float, long> _spawn;
        private Action<Vector3D, double, List<long>> _inSphere;
        private Func<string, bool> _speciesEnabled;
        private Action<List<string>> _speciesKeys;

        /// <summary>Starts listening for Cosmic Fauna and asks it for its API. onReady runs once, when it's ready.</summary>
        public void Load(Action onReady = null)
        {
            _onReady = onReady;
            if (!_listening)
            {
                MyAPIGateway.Utilities.RegisterMessageHandler(Channel, OnMessage);
                _listening = true;
            }
            MyAPIGateway.Utilities.SendModMessage(Channel, "CosmicFauna.ApiRequest");
        }

        public void Unload()
        {
            if (_listening)
                MyAPIGateway.Utilities.UnregisterMessageHandler(Channel, OnMessage);
            _listening = false;
            IsReady = false;
            _onReady = null;
        }

        private void OnMessage(object message)
        {
            var api = message as Dictionary<string, Delegate>;
            if (api == null || IsReady)
                return;
            try
            {
                ServerVersion = ((Func<int>)api["ApiVersion"])();
                if (ServerVersion < ClientVersion)
                {
                    VRage.Utils.MyLog.Default.WriteLineAndConsole("[CosmicFaunaApi] Cosmic Fauna's API is version " + ServerVersion + ", older than this file's " + ClientVersion + ". Update Cosmic Fauna.");
                    return;
                }
                _registerCreature = (Func<string, string, string>)api["RegisterCreature"];
                _setBrain = (Action<string, Action<long>, int>)api["SetBrain"];
                _setHitHandler = (Action<string, Func<long, float, float>>)api["SetHitHandler"];
                _setDeathHandler = (Action<string, Action<long, Vector3D>>)api["SetDeathHandler"];
                _subscribe = (Action<Action<int, long, string, float, Vector3D>, bool>)api["Subscribe"];
                _exists = (Func<long, bool>)api["Exists"];
                _getKey = (Func<long, string>)api["GetKey"];
                _getMatrix = (Func<long, MatrixD>)api["GetMatrix"];
                _getVelocity = (Func<long, Vector3D>)api["GetVelocity"];
                _getHealth = (Func<long, Vector2>)api["GetHealth"];
                _getScale = (Func<long, float>)api["GetScale"];
                _getMood = (Func<long, int>)api["GetMood"];
                _getTarget = (Func<long, long>)api["GetTarget"];
                _getExtra = (Func<long, float>)api["GetExtra"];
                _setExtra = (Action<long, float>)api["SetExtra"];
                _setMood = (Action<long, int>)api["SetMood"];
                _steer = (Action<long, Vector3D, float, float>)api["Steer"];
                _damage = (Action<long, float>)api["Damage"];
                _remove = (Action<long>)api["Remove"];
                _spawn = (Func<string, Vector3D, float, long>)api["Spawn"];
                _inSphere = (Action<Vector3D, double, List<long>>)api["GetCreaturesInSphere"];
                _speciesEnabled = (Func<string, bool>)api["IsSpeciesEnabled"];
                _speciesKeys = (Action<List<string>>)api["GetSpeciesKeys"];
                IsReady = true;
            }
            catch (Exception e)
            {
                VRage.Utils.MyLog.Default.WriteLineAndConsole("[CosmicFaunaApi] Couldn't read Cosmic Fauna's API: " + e.Message);
                return;
            }
            var ready = _onReady;
            _onReady = null;
            if (ready != null)
                ready();
        }

        // ---- Your creatures --------------------------------------------------------------------------------------------

        /// <summary>A creature from definition XML (same format as a Data/CosmicFauna file). modPath: your ModContext.ModPath. Returns null, or what's wrong.</summary>
        public string RegisterCreature(string xml, string modPath) { return IsReady ? _registerCreature(xml, modPath) : "Cosmic Fauna isn't ready"; }

        /// <summary>Server: calls think(creatureId) for every creature of that key, every everyFrames frames (60 a second), after its movement preset.</summary>
        public void SetBrain(string key, Action<long> think, int everyFrames = 1) { if (IsReady) _setBrain(key, think, everyFrames); }

        /// <summary>Server: handler(creatureId, damage) returns the damage it really takes (0 to shrug it off).</summary>
        public void SetHitHandler(string key, Func<long, float, float> handler) { if (IsReady) _setHitHandler(key, handler); }

        /// <summary>Server: handler(creatureId, position) when one dies, after its loot drops.</summary>
        public void SetDeathHandler(string key, Action<long, Vector3D> handler) { if (IsReady) _setDeathHandler(key, handler); }

        /// <summary>Server: handler(kind, creatureId, key, amount, position) for every creature, built-in ones too. Kinds: EventSpawned, EventDamaged, EventKilled, EventRemoved.</summary>
        public void Subscribe(Action<int, long, string, float, Vector3D> handler) { if (IsReady) _subscribe(handler, true); }
        public void Unsubscribe(Action<int, long, string, float, Vector3D> handler) { if (IsReady) _subscribe(handler, false); }

        // ---- Any creature, by id ---------------------------------------------------------------------------------------

        public bool Exists(long id) { return IsReady && _exists(id); }
        /// <summary>Its species key: an addon's Key, or a built-in name like "SpaceWhale".</summary>
        public string GetKey(long id) { return IsReady ? _getKey(id) : null; }
        /// <summary>Where it is and which way it faces (Translation, Forward, Up).</summary>
        public MatrixD GetMatrix(long id) { return IsReady ? _getMatrix(id) : MatrixD.Identity; }
        public Vector3D GetPosition(long id) { return GetMatrix(id).Translation; }
        public Vector3D GetVelocity(long id) { return IsReady ? _getVelocity(id) : Vector3D.Zero; }
        /// <summary>X: health now, Y: its maximum.</summary>
        public Vector2 GetHealth(long id) { return IsReady ? _getHealth(id) : Vector2.Zero; }
        public float GetScale(long id) { return IsReady ? _getScale(id) : 0f; }
        public int GetMood(long id) { return IsReady ? _getMood(id) : 0; }
        /// <summary>An addon creature's current target entity (what it's watching, avoiding or hunting), or 0.</summary>
        public long GetTarget(long id) { return IsReady ? _getTarget(id) : 0L; }
        /// <summary>A number of your own, synced to every player with its movement.</summary>
        public float GetExtra(long id) { return IsReady ? _getExtra(id) : 0f; }
        public void SetExtra(long id, float value) { if (IsReady) _setExtra(id, value); }
        public void SetMood(long id, int mood) { if (IsReady) _setMood(id, mood); }
        /// <summary>Server, addon creatures only: steer it this frame (call it every frame you want control). Speed in m/s, turn rate in radians a second.</summary>
        public void Steer(long id, Vector3D direction, float speed, float turnRate) { if (IsReady) _steer(id, direction, speed, turnRate); }
        public void Damage(long id, float amount) { if (IsReady) _damage(id, amount); }
        public void Remove(long id) { if (IsReady) _remove(id); }

        // ---- The world ---------------------------------------------------------------------------------------------------

        /// <summary>Server: a creature by key at a point; returns its id, or 0. Built-in keys work for creatures of open space.</summary>
        public long Spawn(string key, Vector3D position, float scale = 1f) { return IsReady ? _spawn(key, position, scale) : 0L; }
        public void GetCreaturesInSphere(Vector3D centre, double radius, List<long> results) { if (IsReady) _inSphere(centre, radius, results); else if (results != null) results.Clear(); }
        public bool IsSpeciesEnabled(string key) { return IsReady && _speciesEnabled(key); }
        public void GetSpeciesKeys(List<string> results) { if (IsReady) _speciesKeys(results); else if (results != null) results.Clear(); }
    }
}
