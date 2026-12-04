using UnityEngine;

namespace ARTargetHunter
{
    public enum ArenaKind { Target, Drone, Bomb, Coin, Heart, Crate, Wall, Barrier, Core, Character }

    /// <summary>
    /// Any object in the arena that reacts to being hit by a projectile.
    /// Collision detection: projectiles sphere-cast every frame and call <see cref="Hit"/> on the
    /// first ArenaObject they touch; this component then reports the event to the GameManager.
    /// </summary>
    public class ArenaObject : MonoBehaviour
    {
        public ArenaKind kind;
        public bool moving;
        public int armor;      // characters: extra hits needed (helmet)
        bool consumed;

        public bool IsConsumed => consumed;

        public void Hit(Vector3 point, Vector3 direction, float impulse)
        {
            if (consumed) return;
            var gm = GameManager.Instance;
            float s = gm != null ? gm.ArenaScale : 0.5f;
            switch (kind)
            {
                case ArenaKind.Target:
                    consumed = true;
                    Effects.Burst(point, moving ? Palette.Gold : Palette.Red, s, 30);
                    gm?.OnTargetDestroyed(this, point);
                    ShrinkAndDie.Apply(gameObject);
                    break;

                case ArenaKind.Drone:
                    consumed = true;
                    Effects.Burst(point, Palette.Magenta, s, 40, 1.5f);
                    gm?.OnDroneDestroyed(this, point);
                    Destroy(gameObject);
                    break;

                case ArenaKind.Bomb:
                    consumed = true;
                    Effects.Explosion(transform.position + Vector3.up * 0.06f * s, s);
                    PushRigidbodies(transform.position, 0.5f * s, 2.5f * s);
                    gm?.OnBombHit(this, point);
                    Destroy(gameObject);
                    break;

                case ArenaKind.Coin:
                    consumed = true;
                    Effects.Burst(point, Palette.Gold, s, 20);
                    gm?.OnCoinCollected(this, point);
                    ShrinkAndDie.Apply(gameObject, 0.2f);
                    break;

                case ArenaKind.Heart:
                    consumed = true;
                    Effects.Burst(point, new Color(1f, 0.3f, 0.45f), s, 24);
                    gm?.OnHeartCollected(this, point);
                    ShrinkAndDie.Apply(gameObject, 0.2f);
                    break;

                case ArenaKind.Character:
                    if (armor > 0)
                    {
                        armor--;
                        KnockOffHelmet(direction, s);
                        Effects.Burst(point, new Color(0.75f, 0.8f, 0.9f), s, 16, 0.8f);
                        gm?.OnArmorHit(this, point);
                        break;
                    }
                    if (TryGetComponent<Rigidbody>(out var crb)) crb.AddForceAtPosition(direction * impulse, point, ForceMode.Impulse);
                    DefeatCharacter(point, false);
                    break;

                case ArenaKind.Crate:
                    if (TryGetComponent<Rigidbody>(out var rb))
                        rb.AddForceAtPosition(direction * impulse, point, ForceMode.Impulse);
                    Effects.Burst(point, Palette.Wood, s, 12, 0.6f);
                    gm?.OnShotBlocked(point);
                    break;

                default: // Wall, Barrier, Core – indestructible
                    Effects.Burst(point, Palette.Cyan, s, 10, 0.5f);
                    gm?.OnShotBlocked(point);
                    break;
            }
        }

        /// <summary>Removes a character (hit by a shot, or fell from a castle) and reports it.</summary>
        public void DefeatCharacter(Vector3 point, bool fell)
        {
            if (consumed) return;
            consumed = true;
            var gm = GameManager.Instance;
            float s = gm != null ? gm.ArenaScale : 0.5f;
            Effects.Burst(point, new Color(0.35f, 0.85f, 0.3f), s, 36, 1.2f);
            gm?.OnCharacterDefeated(this, point, fell);
            ShrinkAndDie.Apply(gameObject, 0.3f);
        }

        void KnockOffHelmet(Vector3 direction, float s)
        {
            var helmet = transform.Find("Visual/Helmet");
            if (helmet == null) return;
            helmet.SetParent(null, true);
            helmet.gameObject.AddComponent<FlyAway>().Init(direction + Vector3.up * 1.5f, s);
        }

        static void PushRigidbodies(Vector3 center, float radius, float force)
        {
            foreach (var col in Physics.OverlapSphere(center, radius))
            {
                var rb = col.attachedRigidbody;
                if (rb != null && !rb.isKinematic) rb.AddExplosionForce(force, center, radius, 0.3f, ForceMode.Impulse);
            }
        }
    }

    /// <summary>Enemy drone: flies from the arena edge towards the Energy Core.</summary>
    public class DroneAI : MonoBehaviour
    {
        Vector3 coreLocal;
        float speed;           // arena units per second
        float reachDistance = 0.16f;
        float wobble;

        public void Init(Vector3 corePosLocal, float unitsPerSecond)
        {
            coreLocal = corePosLocal;
            speed = unitsPerSecond;
            wobble = Random.value * 10f;
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || !gm.IsPlaying) return;
            var p = transform.localPosition;
            var to = coreLocal - p;
            float dist = to.magnitude;
            if (dist < reachDistance)
            {
                if (TryGetComponent<ArenaObject>(out var obj) && !obj.IsConsumed)
                {
                    Effects.Explosion(transform.position, gm.ArenaScale * 0.7f);
                    gm.OnCoreReached(this);
                    Destroy(gameObject);
                }
                return;
            }
            var dir = to / dist;
            // Slight side-to-side weave makes drones harder to hit.
            var side = Vector3.Cross(Vector3.up, dir) * (Mathf.Sin((Time.time + wobble) * 2.2f) * 0.35f);
            transform.localPosition = p + (dir + side).normalized * (speed * Time.deltaTime);
            var flat = new Vector3(dir.x, 0, dir.z);
            if (flat.sqrMagnitude > 1e-4f) transform.localRotation = Quaternion.LookRotation(-flat, Vector3.up) * Quaternion.Euler(-8f, 0, 0); // eye (-Z) faces travel direction, nose tilted down
        }
    }

    /// <summary>Removes physics objects that fall off the arena.</summary>
    public class FallCleanup : MonoBehaviour
    {
        void Update()
        {
            if (transform.localPosition.y < -0.5f) Destroy(gameObject);
        }
    }

    /// <summary>
    /// Walking creature: wanders between random points of the arena (avoiding the core in the centre),
    /// swings its legs and arms while walking and waves while idle.
    /// </summary>
    public class CharacterWalker : MonoBehaviour
    {
        float speed;
        Vector3 goal;
        float idleTimer, phase;
        Transform legL, legR, armL, armR, visual;
        Vector3 visualBase;
        System.Random rng;

        public void Init(float unitsPerSecond, int seed)
        {
            speed = unitsPerSecond;
            rng = new System.Random(seed);
            phase = (float)rng.NextDouble() * 6f;
            visual = transform.Find("Visual");
            if (visual != null)
            {
                visualBase = visual.localPosition;
                legL = visual.Find("LegL"); legR = visual.Find("LegR");
                armL = visual.Find("ArmL"); armR = visual.Find("ArmR");
            }
            PickGoal();
        }

        void PickGoal()
        {
            float ang = (float)(rng.NextDouble() * Mathf.PI * 2.0);
            float r = 0.32f + (float)rng.NextDouble() * 0.5f;
            goal = new Vector3(Mathf.Cos(ang) * r, transform.localPosition.y, Mathf.Sin(ang) * r);
        }

        void Update()
        {
            var gm = GameManager.Instance;
            bool active = gm != null && gm.IsPlaying;
            float t = Time.time * 9f + phase;
            if (!active || idleTimer > 0f)
            {
                if (active) idleTimer -= Time.deltaTime;
                SetLimbs(0f, Mathf.Sin(t * 0.6f) * 60f - 60f); // idle: wave the right arm
                if (active && idleTimer <= 0f) PickGoal();
                return;
            }
            var p = transform.localPosition;
            var to = goal - p; to.y = 0;
            float d = to.magnitude;
            if (d < 0.03f)
            {
                idleTimer = 0.6f + (float)rng.NextDouble() * 1.2f;
                return;
            }
            var dir = to / d;
            transform.localPosition = p + dir * Mathf.Min(d, speed * Time.deltaTime);
            transform.localRotation = Quaternion.Slerp(transform.localRotation, Quaternion.LookRotation(-dir, Vector3.up), 8f * Time.deltaTime);
            SetLimbs(Mathf.Sin(t) * 35f, Mathf.Sin(t) * -30f);
            if (visual != null) visual.localPosition = visualBase + Vector3.up * (Mathf.Abs(Mathf.Sin(t)) * 0.012f);
        }

        void SetLimbs(float leg, float armR_)
        {
            if (legL) legL.localRotation = Quaternion.Euler(leg, 0, 0);
            if (legR) legR.localRotation = Quaternion.Euler(-leg, 0, 0);
            if (armL) armL.localRotation = Quaternion.Euler(-leg, 0, 0);
            if (armR) armR.localRotation = Quaternion.Euler(armR_, 0, 0);
        }
    }

    /// <summary>
    /// Creature standing on a castle (Angry Birds style). If the castle is knocked down and the creature
    /// falls (drops or tips over), it counts as defeated.
    /// </summary>
    public class CastleSitter : MonoBehaviour
    {
        float startY;
        float settle = 1.0f;

        void Start() => startY = transform.localPosition.y;

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || !gm.IsPlaying) return;
            if (settle > 0f) { settle -= Time.deltaTime; startY = Mathf.Max(startY, transform.localPosition.y); return; }
            bool dropped = transform.localPosition.y < startY - 0.07f;
            bool tipped = Vector3.Angle(transform.up, transform.parent != null ? transform.parent.up : Vector3.up) > 65f;
            if ((dropped || tipped) && TryGetComponent<ArenaObject>(out var obj) && !obj.IsConsumed)
                obj.DefeatCharacter(transform.position + Vector3.up * 0.1f * gm.ArenaScale, true);
        }
    }

    /// <summary>A knocked-off piece (helmet) that flies away, spins and disappears.</summary>
    public class FlyAway : MonoBehaviour
    {
        Vector3 velocity; float life = 1.2f, g;
        public void Init(Vector3 dir, float scale) { velocity = dir.normalized * 1.2f * scale; g = 3f * scale; }
        void Update()
        {
            velocity += Vector3.down * g * Time.deltaTime;
            transform.position += velocity * Time.deltaTime;
            transform.Rotate(400f * Time.deltaTime, 250f * Time.deltaTime, 0);
            life -= Time.deltaTime;
            if (life <= 0f) Destroy(gameObject);
        }
    }

    /// <summary>Idle animation for a creature standing still (castle guard): waves and looks around.</summary>
    public class CreatureIdle : MonoBehaviour
    {
        Transform armR, armL, visual;
        float phase;
        void Start()
        {
            visual = transform.Find("Visual");
            if (visual != null) { armR = visual.Find("ArmR"); armL = visual.Find("ArmL"); }
            phase = Random.value * 5f;
        }
        void Update()
        {
            float t = Time.time * 4f + phase;
            if (armR) armR.localRotation = Quaternion.Euler(-90f - Mathf.Sin(t) * 40f, 0, 0);
            if (armL) armL.localRotation = Quaternion.Euler(Mathf.Sin(t * 0.5f) * 15f, 0, 0);
        }
    }
}
