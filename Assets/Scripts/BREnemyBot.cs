using System.Collections.Generic;
using UnityEngine;

namespace BlazeRoyale
{
    [RequireComponent(typeof(CharacterController))]
    public class BREnemyBot : MonoBehaviour, IDamageable
    {
        public static readonly List<BREnemyBot> AllBots = new List<BREnemyBot>();

        public string botName = "Bot_01";
        public float health = 120f;
        public float maxHealth = 120f;

        public bool IsAlive => health > 0f;
        public Transform AimTarget => _visual != null && _visual.HeadPivot != null ? _visual.HeadPivot : transform;

        private CharacterController _cc;
        private BRCharacterVisual _visual;
        private WeaponStats _weapon;
        private Vector3 _patrolTarget;
        private Vector3 _velocity;
        private float _repathTimer;
        private float _fireCooldown;
        private float _strafeSign = 1f;
        private float _strafeTimer;
        private float _zoneTick;
        private Transform _hpBarFill;
        private Transform _hpBarRoot;

        private void OnEnable() => AllBots.Add(this);
        private void OnDisable() => AllBots.Remove(this);

        public void Initialize(string nameLabel, WeaponType weaponType, Color suitColor)
        {
            botName = nameLabel;
            _weapon = WeaponStats.GetPreset(weaponType);
            health = maxHealth;

            _cc = GetComponent<CharacterController>();
            _cc.radius = 0.42f;
            _cc.height = 1.85f;
            _cc.center = new Vector3(0f, 0.95f, 0f);

            _visual = gameObject.AddComponent<BRCharacterVisual>();
            _visual.BuildRig(false, suitColor, _weapon.accentColor, true);
            _visual.SetWeaponAccent(_weapon.accentColor);

            BuildFloatingHpBar();
            PickNewPatrolPoint();
        }

        private void BuildFloatingHpBar()
        {
            GameObject root = new GameObject("BotHpBar");
            root.transform.SetParent(transform, false);
            root.transform.localPosition = new Vector3(0f, 2.25f, 0f);
            _hpBarRoot = root.transform;

            GameObject bg = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(bg.GetComponent<Collider>());
            bg.transform.SetParent(_hpBarRoot, false);
            bg.transform.localScale = new Vector3(0.95f, 0.11f, 0.04f);
            BRMaterials.ApplyRendererColor(bg.GetComponent<Renderer>(), new Color(0.08f, 0.08f, 0.1f), Color.black);

            GameObject fill = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(fill.GetComponent<Collider>());
            fill.transform.SetParent(_hpBarRoot, false);
            fill.transform.localPosition = new Vector3(0f, 0f, -0.025f);
            fill.transform.localScale = new Vector3(0.90f, 0.08f, 0.03f);
            BRMaterials.ApplyRendererColor(fill.GetComponent<Renderer>(), new Color(1f, 0.22f, 0.2f), new Color(0.9f, 0.1f, 0.1f));
            _hpBarFill = fill.transform;
        }

        private void Update()
        {
            if (!IsAlive || BRGameManager.Instance == null) return;
            if (BRGameManager.Instance.CurrentState != GameState.Playing) return;

            float dt = Time.deltaTime;
            IDamageable target = AcquireTarget(out Vector3 targetPos, out float dist);

            Vector3 moveDir = Vector3.zero;
            bool engaging = target != null && dist < 52f && HasLineOfSight(targetPos);

            if (BRSafeZone.Instance != null && !BRSafeZone.Instance.IsInsideZone(transform.position))
            {
                Vector3 toSafe = BRSafeZone.Instance.Center - transform.position;
                toSafe.y = 0f;
                moveDir = toSafe.normalized;
                _zoneTick += dt;
                if (_zoneTick >= 1f)
                {
                    _zoneTick -= 1f;
                    TakeDamage(BRSafeZone.Instance.CurrentDps, false, "SAFE ZONE", transform.position);
                    if (!IsAlive) return;
                }
            }
            else if (engaging)
            {
                Vector3 toTarget = targetPos - transform.position;
                toTarget.y = 0f;
                if (toTarget.sqrMagnitude > 0.01f)
                {
                    Quaternion look = Quaternion.LookRotation(toTarget.normalized);
                    transform.rotation = Quaternion.Slerp(transform.rotation, look, dt * 9f);
                }

                _strafeTimer -= dt;
                if (_strafeTimer <= 0f)
                {
                    _strafeTimer = Random.Range(0.9f, 2.0f);
                    _strafeSign = Random.value > 0.5f ? 1f : -1f;
                }

                Vector3 right = transform.right * _strafeSign;
                if (dist > 22f) moveDir = (toTarget.normalized + right * 0.45f).normalized;
                else if (dist < 10f) moveDir = (-toTarget.normalized + right * 0.6f).normalized;
                else moveDir = right;

                TryShootAt(targetPos, dist, dt);
            }
            else
            {
                _repathTimer -= dt;
                Vector3 toPatrol = _patrolTarget - transform.position;
                toPatrol.y = 0f;
                if (_repathTimer <= 0f || toPatrol.magnitude < 2.2f)
                    PickNewPatrolPoint();
                else
                    moveDir = toPatrol.normalized;

                if (moveDir.sqrMagnitude > 0.01f)
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(moveDir), dt * 6f);
            }

            if (_cc.isGrounded && _velocity.y < 0f) _velocity.y = -2f;
            _velocity.y -= 20f * dt;

            float speed = engaging ? 4.4f : 4.8f;
            _cc.Move((moveDir * speed + Vector3.up * _velocity.y) * dt);
            _visual.Animate(moveDir.magnitude, false, _cc.isGrounded, dt);

            if (_hpBarRoot != null && Camera.main != null)
            {
                _hpBarRoot.LookAt(Camera.main.transform);
                _hpBarRoot.gameObject.SetActive(health < maxHealth && dist < 55f);
            }
        }

        private IDamageable AcquireTarget(out Vector3 pos, out float dist)
        {
            IDamageable best = null;
            float bestDist = 60f;
            pos = Vector3.zero;

            BRPlayerController player = BRPlayerController.Instance;
            if (player != null && player.IsAlive && !player.IsParachuting)
            {
                float d = Vector3.Distance(transform.position, player.transform.position);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = player;
                    pos = player.AimTarget.position;
                }
            }

            // Bots also fight each other for authentic Battle Royale action!
            for (int i = 0; i < AllBots.Count; i++)
            {
                BREnemyBot other = AllBots[i];
                if (other == null || other == this || !other.IsAlive) continue;
                float d = Vector3.Distance(transform.position, other.transform.position);
                if (d < bestDist * 0.9f)
                {
                    bestDist = d;
                    best = other;
                    pos = other.AimTarget.position;
                }
            }

            dist = bestDist;
            return best;
        }

        private bool HasLineOfSight(Vector3 targetPos)
        {
            Vector3 eye = transform.position + Vector3.up * 1.45f;
            Vector3 dir = targetPos - eye;
            float d = dir.magnitude;
            if (d < 0.5f) return true;
            if (Physics.Raycast(eye, dir / d, out RaycastHit hit, d, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.transform.IsChildOf(transform)) return true;
                return hit.collider.GetComponentInParent<IDamageable>() != null;
            }
            return true;
        }

        private void TryShootAt(Vector3 targetPos, float dist, float dt)
        {
            _fireCooldown -= dt;
            if (_fireCooldown > 0f) return;

            _fireCooldown = Mathf.Max(_weapon.fireInterval * 2.2f, 0.35f) + Random.Range(0f, 0.25f);
            Vector3 muzzle = _visual.MuzzlePoint != null ? _visual.MuzzlePoint.position : transform.position + Vector3.up * 1.35f;
            Vector3 aimDir = (targetPos - muzzle).normalized;

            // Tuned bot spread so mobile battles feel exciting & fair
            WeaponStats botStats = _weapon;
            botStats.damage *= 0.42f;
            botStats.spreadAngle = Mathf.Max(_weapon.spreadAngle, 5.2f);

            BRWeaponSystem.FireRaycast(
                muzzle, aimDir, muzzle, botStats, botName, gameObject, false,
                out _, out _, out _);
            _visual.TriggerRecoil();

            if (dist < 45f && BRAudioSynth.Instance != null)
                BRAudioSynth.Instance.PlayWeapon(_weapon.type, Mathf.Clamp01(1f - dist / 45f) * 0.28f);
        }

        private void PickNewPatrolPoint()
        {
            _repathTimer = Random.Range(3.5f, 6.5f);
            Vector3 center = BRSafeZone.Instance != null ? BRSafeZone.Instance.Center : Vector3.zero;
            float rad = BRSafeZone.Instance != null ? Mathf.Min(85f, BRSafeZone.Instance.CurrentRadius * 0.78f) : 70f;
            Vector2 rnd = Random.insideUnitCircle * rad;
            _patrolTarget = new Vector3(center.x + rnd.x, 1f, center.z + rnd.y);
        }

        public void TakeDamage(float amount, bool isHeadshot, string attackerName, Vector3 hitPoint)
        {
            if (!IsAlive) return;
            health = Mathf.Max(0f, health - amount);
            _visual.TriggerHitFlash();

            if (_hpBarFill != null)
            {
                float ratio = Mathf.Clamp01(health / maxHealth);
                _hpBarFill.localScale = new Vector3(0.90f * ratio, 0.08f, 0.03f);
            }

            if (health <= 0f)
            {
                if (BRGameManager.Instance != null)
                    BRGameManager.Instance.RegisterElimination(attackerName, botName, _weapon.displayName, isHeadshot);

                // Drop loot crate
                Vector3 dropPos = transform.position + Vector3.up * 0.2f;
                BRLootPickup.Spawn(dropPos, LootType.Medkit);
                BRLootPickup.Spawn(dropPos + Vector3.right * 0.9f, LootType.GlooWall);

                Destroy(gameObject);
            }
        }
    }
}