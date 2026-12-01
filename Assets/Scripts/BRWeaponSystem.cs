using UnityEngine;

namespace BlazeRoyale
{
    public class BRGlooWall : MonoBehaviour, IDamageable
    {
        public float health = 260f;
        public bool IsAlive => health > 0f;
        public Transform AimTarget => transform;

        private Renderer _rend;

        private void Awake()
        {
            _rend = GetComponentInChildren<Renderer>();
        }

        public void TakeDamage(float amount, bool isHeadshot, string attackerName, Vector3 hitPoint)
        {
            health -= amount;
            if (_rend != null)
            {
                float ratio = Mathf.Clamp01(health / 260f);
                _rend.material.SetColor("_BaseColor", Color.Lerp(new Color(0.15f, 0.35f, 0.65f), new Color(0.25f, 0.85f, 1f), ratio));
            }
            if (health <= 0f)
                Destroy(gameObject);
        }
    }

    public class BRExplosiveBarrel : MonoBehaviour, IDamageable
    {
        public float health = 60f;
        public bool IsAlive => health > 0f;
        public Transform AimTarget => transform;

        public void TakeDamage(float amount, bool isHeadshot, string attackerName, Vector3 hitPoint)
        {
            if (health <= 0f) return;
            health -= amount;
            if (health <= 0f)
                Explode(attackerName);
        }

        private void Explode(string attackerName)
        {
            Vector3 center = transform.position;
            if (BRAudioSynth.Instance != null)
            {
                float d = Camera.main != null ? Vector3.Distance(center, Camera.main.transform.position) : 10f;
                BRAudioSynth.Instance.PlayExplosion(d);
            }

            Collider[] hits = Physics.OverlapSphere(center, 8.5f);
            foreach (Collider c in hits)
            {
                IDamageable dmg = c.GetComponentInParent<IDamageable>();
                if (dmg != null && dmg != (IDamageable)this && dmg.IsAlive)
                {
                    float dist = Vector3.Distance(center, c.transform.position);
                    float falloff = Mathf.Clamp01(1f - dist / 8.5f);
                    dmg.TakeDamage(115f * falloff, false, attackerName, c.transform.position);
                }
            }

            GameObject flash = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(flash.GetComponent<Collider>());
            flash.transform.position = center;
            flash.transform.localScale = Vector3.one * 5.5f;
            BRMaterials.ApplyRendererColor(flash.GetComponent<Renderer>(), new Color(1f, 0.45f, 0.05f), new Color(1f, 0.6f, 0.1f) * 2f);
            Destroy(flash, 0.18f);
            Destroy(gameObject);
        }
    }

    public class BRWeaponSystem : MonoBehaviour
    {
        public static void FireRaycast(
            Vector3 origin,
            Vector3 aimDirection,
            Vector3 muzzlePos,
            WeaponStats stats,
            string attackerName,
            GameObject shooterRoot,
            bool isPlayerShot,
            out bool didHitEnemy,
            out bool didHeadshot,
            out float totalDamageDealt)
        {
            didHitEnemy = false;
            didHeadshot = false;
            totalDamageDealt = 0f;

            for (int p = 0; p < stats.pellets; p++)
            {
                Vector3 dir = ApplySpread(aimDirection, stats.spreadAngle);
                Vector3 endPos = origin + dir * stats.range;

                RaycastHit[] hits = Physics.RaycastAll(origin, dir, stats.range, ~0, QueryTriggerInteraction.Ignore);
                System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

                foreach (RaycastHit hit in hits)
                {
                    if (shooterRoot != null && hit.collider.transform.IsChildOf(shooterRoot.transform))
                        continue;

                    endPos = hit.point;

                    bool headshot = hit.collider.name == "Head";
                    IDamageable target = hit.collider.GetComponentInParent<IDamageable>();
                    if (target != null && target.IsAlive)
                    {
                        float dmg = stats.damage * (headshot ? stats.headshotMultiplier : 1f);
                        target.TakeDamage(dmg, headshot, attackerName, hit.point);
                        if (!(target is BRGlooWall))
                        {
                            didHitEnemy = true;
                            if (headshot) didHeadshot = true;
                            totalDamageDealt += dmg;
                        }
                        SpawnImpactSpark(hit.point, headshot ? new Color(1f, 0.85f, 0.1f) : Color.red);
                    }
                    else
                    {
                        SpawnImpactSpark(hit.point, new Color(1f, 0.9f, 0.6f));
                    }
                    break;
                }

                SpawnTracer(muzzlePos, endPos, stats.accentColor);
            }

            if (isPlayerShot && didHitEnemy && BRAudioSynth.Instance != null)
                BRAudioSynth.Instance.PlayHit(didHeadshot);
        }

        public static void SpawnGlooWall(Vector3 origin, Vector3 forward)
        {
            Vector3 flatFwd = new Vector3(forward.x, 0f, forward.z).normalized;
            if (flatFwd.sqrMagnitude < 0.01f) flatFwd = Vector3.forward;

            Vector3 spawnPos = origin + flatFwd * 2.4f + Vector3.up * 1.15f;
            if (Physics.Raycast(origin + flatFwd * 2.4f + Vector3.up * 4f, Vector3.down, out RaycastHit hit, 10f))
                spawnPos.y = hit.point.y + 1.15f;

            GameObject wall = new GameObject("GlooWall");
            wall.transform.position = spawnPos;
            wall.transform.rotation = Quaternion.LookRotation(flatFwd);
            wall.AddComponent<BRGlooWall>();

            GameObject mesh = GameObject.CreatePrimitive(PrimitiveType.Cube);
            mesh.transform.SetParent(wall.transform, false);
            mesh.transform.localScale = new Vector3(3.6f, 2.3f, 0.45f);
            BRMaterials.ApplyRendererColor(mesh.GetComponent<Renderer>(), new Color(0.22f, 0.85f, 1f), new Color(0.1f, 0.55f, 0.9f), 0.35f);

            if (BRAudioSynth.Instance != null)
                BRAudioSynth.Instance.PlayGloo();
            Destroy(wall, 18f);
        }

        private static Vector3 ApplySpread(Vector3 dir, float spreadDeg)
        {
            if (spreadDeg <= 0.01f) return dir.normalized;
            float rad = spreadDeg * Mathf.Deg2Rad;
            Vector2 rnd = Random.insideUnitCircle * Mathf.Tan(rad);
            Quaternion rot = Quaternion.LookRotation(dir);
            return (rot * new Vector3(rnd.x, rnd.y, 1f)).normalized;
        }

        private static void SpawnTracer(Vector3 start, Vector3 end, Color col)
        {
            GameObject go = new GameObject("Tracer");
            LineRenderer lr = go.AddComponent<LineRenderer>();
            lr.positionCount = 2;
            lr.SetPosition(0, start);
            lr.SetPosition(1, end);
            lr.startWidth = 0.045f;
            lr.endWidth = 0.015f;
            lr.material = BRMaterials.MakeTransparent("tracer_" + ColorUtility.ToHtmlStringRGB(col), col);
            lr.startColor = col;
            lr.endColor = new Color(col.r, col.g, col.b, 0.1f);
            Destroy(go, 0.06f);
        }

        private static void SpawnImpactSpark(Vector3 pos, Color col)
        {
            GameObject spark = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(spark.GetComponent<Collider>());
            spark.transform.position = pos;
            spark.transform.localScale = Vector3.one * 0.24f;
            BRMaterials.ApplyRendererColor(spark.GetComponent<Renderer>(), col, col * 1.5f);
            Destroy(spark, 0.09f);
        }
    }
}