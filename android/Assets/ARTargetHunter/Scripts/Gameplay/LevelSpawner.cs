using System.Collections.Generic;
using UnityEngine;

namespace ARTargetHunter
{
    /// <summary>
    /// Creates the content of a level inside the arena: targets, moving targets, walking creatures,
    /// castles with creatures, bombs, pickups, crates, walls, the Energy Core and the rotating barrier. Drones are spawned
    /// over time by <see cref="SpawnDrone"/>. All positions are in arena-local units (radius 1).
    /// </summary>
    public class LevelSpawner
    {
        readonly Transform content;
        readonly List<Vector2> occupied = new List<Vector2>();
        System.Random rng;

        public static readonly Vector3 CoreLocal = new Vector3(0, 0.23f, 0);
        const float FloorY = 0.04f; // top of the arena platform

        public LevelSpawner(Transform contentRoot) { content = contentRoot; }

        public void Clear()
        {
            // Detach first: Destroy is deferred to the end of the frame, and the new content is counted immediately.
            for (int i = content.childCount - 1; i >= 0; i--)
            {
                var child = content.GetChild(i);
                child.SetParent(null, false);
                Object.Destroy(child.gameObject);
            }
            occupied.Clear();
        }

        public void Spawn(LevelDefinition def, int attempt)
        {
            Clear();
            rng = new System.Random(def.number * 7919 + attempt * 104729);
            float delay = 0f;

            // Energy Core in the centre (defended against drones; indestructible obstacle).
            Make(ModelId.EnergyCore, new Vector3(0, FloorY, 0), Quaternion.identity, ArenaKind.Core, ref delay, 1.2f);
            occupied.Add(Vector2.zero);

            if (def.rotatingBarrier)
            {
                var pivot = new GameObject("BarrierPivot").transform;
                pivot.SetParent(content, false);
                pivot.localPosition = new Vector3(0, FloorY, 0);
                var rb = pivot.gameObject.AddComponent<Rigidbody>();
                rb.isKinematic = true;
                pivot.gameObject.AddComponent<Spinner>().Set(Vector3.up, def.barrierSpeed);
                for (int i = 0; i < 2; i++)
                {
                    var arm = ModelFactory.Build(ModelId.BarrierArm);
                    arm.transform.SetParent(pivot, false);
                    arm.transform.localRotation = Quaternion.Euler(0, i * 180f, 0);
                    arm.AddComponent<ArenaObject>().kind = ArenaKind.Barrier;
                    arm.AddComponent<PopIn>();
                }
            }

            // Walls shield the front half (towards the player at local -Z).
            for (int i = 0; i < def.walls; i++)
            {
                float ang = (240f + i * 30f) * Mathf.Deg2Rad;
                var p = new Vector3(Mathf.Cos(ang) * 0.5f, FloorY, Mathf.Sin(ang) * 0.5f);
                var rot = Quaternion.LookRotation(-new Vector3(p.x, 0, p.z).normalized);
                Make(ModelId.StoneWall, p, rot, ArenaKind.Wall, ref delay);
                occupied.Add(new Vector2(p.x, p.z));
            }

            // Angry Birds-style castles first: they need the most room.
            for (int i = 0; i < def.castles; i++)
                if (Spot(0.5f, 0.8f, 0.3f, out var p))
                    Castle(p, FacePlayer(25f), def.number >= 3 ? 2 : 1);

            for (int i = 0; i < def.staticTargets; i++)
                if (Spot(0.35f, 0.88f, 0.2f, out var p))
                    Make(ModelId.Target, p, FacePlayer(35f), ArenaKind.Target, ref delay);

            // Walking 3D characters (the first ones are armored when the level asks for it).
            for (int i = 0; i < def.walkingCharacters; i++)
            {
                if (!Spot(0.35f, 0.85f, 0.18f, out var p)) continue;
                bool armored = i < def.armoredCharacters;
                var c = Make(armored ? ModelId.ArmoredCreature : ModelId.Creature, p, FacePlayer(40f), ArenaKind.Character, ref delay, 1.1f);
                c.GetComponent<ArenaObject>().armor = armored ? 1 : 0;
                EnlargeCollider(c, 1.2f);
                c.AddComponent<CharacterWalker>().Init(def.characterSpeed, rng.Next());
            }

            for (int i = 0; i < def.movingTargets; i++)
            {
                if (!Spot(0.3f, 0.6f, 0.2f, out var p)) continue;
                var t = Make(ModelId.Target, p, FacePlayer(10f), ArenaKind.Target, ref delay);
                var obj = t.GetComponent<ArenaObject>();
                obj.moving = true;
                var axis = rng.NextDouble() < 0.5 ? Vector3.right : new Vector3(0.6f, 0, 0.8f);
                t.AddComponent<PingPongMover>().Init(axis, def.targetMoveAmplitude, def.targetMoveSpeed * (0.8f + (float)rng.NextDouble() * 0.4f));
                t.transform.GetChild(0).gameObject.AddComponent<Bobber>().Set(0.03f, 2.5f);
            }

            for (int i = 0; i < def.bombs; i++)
                if (Spot(0.3f, 0.88f, 0.18f, out var p))
                    Make(ModelId.Bomb, p, FacePlayer(180f), ArenaKind.Bomb, ref delay);

            for (int i = 0; i < def.coins; i++)
                if (Spot(0.25f, 0.9f, 0.15f, out var p))
                {
                    var c = Make(ModelId.Coin, p + Vector3.up * 0.12f, Quaternion.identity, ArenaKind.Coin, ref delay);
                    EnlargeCollider(c, 1.5f);
                    c.transform.GetChild(0).gameObject.AddComponent<Bobber>().Set(0.02f, 3f);
                }

            for (int i = 0; i < def.hearts; i++)
                if (Spot(0.25f, 0.9f, 0.15f, out var p))
                {
                    var h = Make(ModelId.Heart, p + Vector3.up * 0.15f, Quaternion.identity, ArenaKind.Heart, ref delay);
                    EnlargeCollider(h, 1.5f);
                    h.transform.GetChild(0).gameObject.AddComponent<Bobber>().Set(0.02f, 2.5f);
                }

            for (int i = 0; i < def.crates; i++)
            {
                if (!Spot(0.3f, 0.85f, 0.2f, out var p)) continue;
                int height = rng.NextDouble() < 0.4 ? 2 : 1;
                for (int h = 0; h < height; h++)
                {
                    var crate = Make(ModelId.Crate, p + Vector3.up * (0.005f + h * 0.142f), FacePlayer(25f), ArenaKind.Crate, ref delay, 1f, false);
                    var body = crate.AddComponent<Rigidbody>();
                    body.mass = 0.4f;
                    body.interpolation = RigidbodyInterpolation.Interpolate;
                    crate.AddComponent<FallCleanup>();
                }
            }
        }

        /// <summary>
        /// Builds a small physics castle: two crate pillars (1 or 2 crates high), a plank on top and a creature
        /// standing on the plank. Knocking the castle over makes the creature fall, which defeats it.
        /// </summary>
        void Castle(Vector3 basePos, Quaternion rot, int height)
        {
            var right = rot * Vector3.right;
            for (int side = -1; side <= 1; side += 2)
                for (int h = 0; h < height; h++)
                {
                    var crate = Make(ModelId.Crate, basePos + right * (0.1f * side) + Vector3.up * (0.002f + h * 0.142f), rot, ArenaKind.Crate, ref dummyDelay, 1f, false);
                    AddBody(crate, 0.4f);
                }
            float plankY = basePos.y + height * 0.142f + 0.004f;
            var plank = Make(ModelId.Plank, new Vector3(basePos.x, plankY, basePos.z), rot, ArenaKind.Crate, ref dummyDelay, 1f, false);
            AddBody(plank, 0.3f);
            var creature = Make(ModelId.Creature, new Vector3(basePos.x, plankY + 0.033f, basePos.z), rot, ArenaKind.Character, ref dummyDelay, 1f, false);
            AddBody(creature, 0.25f);
            creature.AddComponent<CastleSitter>();
            creature.AddComponent<CreatureIdle>();
        }

        float dummyDelay;

        static void AddBody(GameObject go, float mass)
        {
            var body = go.AddComponent<Rigidbody>();
            body.mass = mass;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            go.AddComponent<FallCleanup>();
        }

        /// <summary>Spawns one drone at the arena edge, flying towards the core.</summary>
        public GameObject SpawnDrone(LevelDefinition def)
        {
            float ang = (float)(rng.NextDouble() * Mathf.PI * 2.0);
            float height = 0.32f + (float)rng.NextDouble() * 0.2f;
            var pos = new Vector3(Mathf.Cos(ang) * 1.15f, height, Mathf.Sin(ang) * 1.15f);
            var go = ModelFactory.Build(ModelId.Drone);
            go.transform.SetParent(content, false);
            go.transform.localPosition = pos;
            go.transform.localScale = Vector3.one * 1.25f;
            EnlargeCollider(go, 1.3f);
            go.AddComponent<ArenaObject>().kind = ArenaKind.Drone;
            go.AddComponent<DroneAI>().Init(CoreLocal, def.droneSpeed);
            go.AddComponent<PopIn>();
            go.transform.GetChild(0).gameObject.AddComponent<Bobber>().Set(0.015f, 4f);
            return go;
        }

        // ------------------------------------------------------------------ helpers

        GameObject Make(ModelId id, Vector3 localPos, Quaternion localRot, ArenaKind kind, ref float delay,
            float scale = 1f, bool pop = true)
        {
            var go = ModelFactory.Build(id);
            go.transform.SetParent(content, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = Vector3.one * scale;
            go.AddComponent<ArenaObject>().kind = kind;
            if (pop) // physics objects (crates) skip the pop-in so their colliders never have zero size
            {
                var popIn = go.AddComponent<PopIn>();
                popIn.delay = delay;
                delay += 0.04f;
            }
            return go;
        }

        Quaternion FacePlayer(float jitterDegrees)
            => Quaternion.Euler(0, ((float)rng.NextDouble() * 2f - 1f) * jitterDegrees, 0);

        /// <summary>Finds a free spot in an annulus that keeps a minimum distance to other objects.</summary>
        bool Spot(float rMin, float rMax, float minDist, out Vector3 pos)
        {
            for (int attempt = 0; attempt < 60; attempt++)
            {
                float ang = (float)(rng.NextDouble() * Mathf.PI * 2.0);
                float r = Mathf.Lerp(rMin, rMax, Mathf.Sqrt((float)rng.NextDouble()));
                var p = new Vector2(Mathf.Cos(ang) * r, Mathf.Sin(ang) * r);
                bool ok = true;
                foreach (var o in occupied)
                    if ((o - p).sqrMagnitude < minDist * minDist) { ok = false; break; }
                if (!ok) continue;
                occupied.Add(p);
                pos = new Vector3(p.x, FloorY, p.y);
                return true;
            }
            pos = default;
            return false;
        }

        static void EnlargeCollider(GameObject go, float factor)
        {
            if (go.TryGetComponent<BoxCollider>(out var box)) box.size *= factor;
        }
    }
}
