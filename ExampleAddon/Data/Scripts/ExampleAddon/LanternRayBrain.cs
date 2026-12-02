using System.Collections.Generic;
using ExampleAddon.CosmicFaunaAddon;
using Sandbox.ModAPI;
using VRage.Game.Components;
using VRageMath;

namespace ExampleAddon
{
    // An optional script for the Lantern Ray. The ray works without it (its definition gives it the Skittish preset);
    // this adds two things on top:
    //   - a ray that finds an Aether Whale nearby swims alongside it, like a pilot fish;
    //   - when a whale is killed, rays nearby scatter for a while.
    // It only runs on the server, because that's where creatures think. Cosmic Fauna tells clients where they went.
    [MySessionComponentDescriptor(MyUpdateOrder.NoUpdate)]
    public class LanternRayBrain : MySessionComponentBase
    {
        private const string Key = "ExampleAddon_LanternRay";

        private CosmicFaunaApi _fauna;
        private readonly List<long> _nearby = new List<long>();
        private readonly Dictionary<long, long> _riding = new Dictionary<long, long>();      // ray -> whale
        private readonly Dictionary<long, int> _scaredUntil = new Dictionary<long, int>();   // ray -> frame
        private readonly Dictionary<long, Vector3D> _scaredOf = new Dictionary<long, Vector3D>();
        private int _frame;

        public override void LoadData()
        {
            if (!MyAPIGateway.Session.IsServer)
                return;
            _fauna = new CosmicFaunaApi();
            _fauna.Load(OnFaunaReady);
        }

        protected override void UnloadData()
        {
            if (_fauna != null)
            {
                _fauna.Unsubscribe(OnFaunaEvent);
                _fauna.Unload();
            }
            _fauna = null;
        }

        private void OnFaunaReady()
        {
            // Every frame, so steering stays smooth; the expensive part below only runs now and then.
            _fauna.SetBrain(Key, Think, 1);
            _fauna.Subscribe(OnFaunaEvent);
        }

        private void Think(long ray)
        {
            _frame = MyAPIGateway.Session.GameplayFrameCounter;
            Vector3D position = _fauna.GetPosition(ray);

            // Scared: away from where the whale died, fast, until the time is up.
            int until;
            if (_scaredUntil.TryGetValue(ray, out until))
            {
                if (_frame < until)
                {
                    _fauna.SetMood(ray, CosmicFaunaApi.MoodFleeing);
                    _fauna.Steer(ray, position - _scaredOf[ray], 30f, 2f);
                    return;
                }
                _scaredUntil.Remove(ray);
                _scaredOf.Remove(ray);
            }

            // Look for a whale twice a second, not every frame.
            if ((_frame + ray) % 30 == 0)
                FindWhale(ray, position);

            long whale;
            if (!_riding.TryGetValue(ray, out whale) || !_fauna.Exists(whale))
            {
                _riding.Remove(ray);
                return;   // no whale: the Skittish preset carries on as normal
            }

            // Hold a spot beside and a little above the whale, matching its speed.
            MatrixD w = _fauna.GetMatrix(whale);
            double side = (ray % 2 == 0) ? 1.0 : -1.0;
            Vector3D spot = w.Translation + w.Right * (side * 40.0) + w.Up * 15.0;
            Vector3D toSpot = spot - position;
            float speed = (float)_fauna.GetVelocity(whale).Length() + (float)MathHelper.Clamp(toSpot.Length() * 0.2, 0.0, 20.0);
            _fauna.SetMood(ray, CosmicFaunaApi.MoodCurious);
            _fauna.Steer(ray, toSpot.LengthSquared() > 25.0 ? toSpot : w.Forward, speed, 1.5f);
        }

        private void FindWhale(long ray, Vector3D position)
        {
            _fauna.GetCreaturesInSphere(position, 600, _nearby);
            long best = 0;
            double bestDistance = double.MaxValue;
            for (int i = 0; i < _nearby.Count; i++)
            {
                if (_fauna.GetKey(_nearby[i]) != "SpaceWhale")
                    continue;
                double d = Vector3D.DistanceSquared(position, _fauna.GetPosition(_nearby[i]));
                if (d < bestDistance)
                {
                    bestDistance = d;
                    best = _nearby[i];
                }
            }
            if (best != 0)
                _riding[ray] = best;
            else
                _riding.Remove(ray);
        }

        private void OnFaunaEvent(int kind, long id, string key, float amount, Vector3D position)
        {
            if (kind == CosmicFaunaApi.EventRemoved || kind == CosmicFaunaApi.EventKilled)
            {
                _riding.Remove(id);
                _scaredUntil.Remove(id);
                _scaredOf.Remove(id);
            }
            if (kind != CosmicFaunaApi.EventKilled || key != "SpaceWhale")
                return;

            // A whale died: every ray within 2 km scatters for 20 seconds.
            _fauna.GetCreaturesInSphere(position, 2000, _nearby);
            int frame = MyAPIGateway.Session.GameplayFrameCounter;
            for (int i = 0; i < _nearby.Count; i++)
            {
                if (_fauna.GetKey(_nearby[i]) != Key)
                    continue;
                _scaredUntil[_nearby[i]] = frame + 20 * 60;
                _scaredOf[_nearby[i]] = position;
                _riding.Remove(_nearby[i]);
            }
        }
    }
}
