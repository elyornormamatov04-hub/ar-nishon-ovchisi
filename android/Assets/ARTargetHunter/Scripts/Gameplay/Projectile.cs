using UnityEngine;

namespace ARTargetHunter
{
    /// <summary>
    /// Energy ball fired by the player. Moves ballistically (custom gravity scaled to the arena size)
    /// and uses a sphere-cast each frame for reliable collision detection even at high speed.
    /// </summary>
    public class Projectile : MonoBehaviour
    {
        Vector3 velocity;
        float gravity, radius, life = 3f, impulse;
        bool done;

        public static Projectile Spawn(Vector3 pos, Vector3 vel, float gravity, float radius, float impulse)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Projectile";
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * radius * 2f;
            go.GetComponent<Renderer>().sharedMaterial = Palette.Glow(new Color(0.55f, 1f, 1f));
            var trail = go.AddComponent<TrailRenderer>();
            trail.sharedMaterial = Palette.Transparent(Palette.Cyan.WithAlpha(0.7f));
            trail.time = 0.18f;
            trail.startWidth = radius * 1.6f;
            trail.endWidth = 0f;
            trail.minVertexDistance = radius * 0.5f;
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var p = go.AddComponent<Projectile>();
            p.velocity = vel; p.gravity = gravity; p.radius = radius; p.impulse = impulse;
            return p;
        }

        void Update()
        {
            if (done) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return; // paused
            velocity += Vector3.down * (gravity * dt);
            var step = velocity * dt;
            float len = step.magnitude;
            if (len > 0f && Physics.SphereCast(transform.position, radius, step / len, out var hit, len, ~0, QueryTriggerInteraction.Ignore))
            {
                transform.position = hit.point;
                Impact(hit);
                return;
            }
            transform.position += step;
            life -= dt;
            if (life <= 0f) Finish(false);
        }

        void Impact(RaycastHit hit)
        {
            var obj = hit.collider.GetComponentInParent<ArenaObject>();
            if (obj != null)
            {
                bool scoring = obj.kind != ArenaKind.Crate && obj.kind != ArenaKind.Wall &&
                               obj.kind != ArenaKind.Barrier && obj.kind != ArenaKind.Core && obj.kind != ArenaKind.Bomb;
                obj.Hit(hit.point, velocity.normalized, impulse);
                Finish(scoring);
            }
            else
            {
                float s = GameManager.Instance != null ? GameManager.Instance.ArenaScale : 0.5f;
                Effects.Burst(hit.point, Palette.Cyan, s, 8, 0.4f);
                Finish(false);
            }
        }

        void Finish(bool scoringHit)
        {
            done = true;
            GameManager.Instance?.OnProjectileFinished(scoringHit);
            Destroy(gameObject);
        }
    }
}
