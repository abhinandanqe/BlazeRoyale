using UnityEngine;
using UnityEngine.InputSystem;

namespace BlazeRoyale
{
    [RequireComponent(typeof(CharacterController))]
    public class BRPlayerController : MonoBehaviour, IDamageable
    {
        public static BRPlayerController Instance { get; private set; }

        public float maxHealth = 200f;
        public float maxArmor = 100f;
        public float health = 200f;
        public float armor = 50f;
        public int medkits = 2;
        public int glooWalls = 2;
        public string playerName = "YOU";

        public bool IsAlive => health > 0f;
        public Transform AimTarget => _visual != null && _visual.HeadPivot != null ? _visual.HeadPivot : transform;
        public bool IsParachuting { get; private set; }
        public bool IsADS { get; private set; }
        public bool IsCrouching { get; private set; }
        public bool IsReloading { get; private set; }
        public bool IsHealing { get; private set; }
        public bool IsDriving => CurrentVehicle != null;
        public BRVehicle CurrentVehicle { get; private set; }
        public BRVehicle NearbyVehicle { get; private set; }
        public float ReloadProgress { get; private set; }
        public float HealProgress { get; private set; }
        public float Sensitivity { get; set; } = 0.24f;
        public int ActiveSlot { get; private set; }
        public WeaponInstance[] Slots { get; private set; }

        public WeaponInstance CurrentWeapon => Slots[ActiveSlot];

        private CharacterController _cc;
        private BRCharacterVisual _visual;
        private Camera _cam;
        private Vector3 _velocity;
        private float _yaw;
        private float _pitch = 12f;
        private float _fireCooldown;
        private float _recoilPitch;
        private float _zoneTick;
        private float _cameraShake;

        private Vector2 _touchMove;
        private bool _touchFire;

        private void Awake()
        {
            Instance = this;
            _cc = GetComponent<CharacterController>();
            _cc.radius = 0.42f;
            _cc.height = 1.85f;
            _cc.center = new Vector3(0f, 0.95f, 0f);

            _visual = gameObject.AddComponent<BRCharacterVisual>();
            _visual.BuildRig(true, new Color(0.28f, 0.42f, 0.28f), new Color(1f, 0.78f, 0.2f), false);

            Slots = new WeaponInstance[2];
            Slots[0] = new WeaponInstance(WeaponType.AssaultRifle);
            Slots[1] = new WeaponInstance(WeaponType.Shotgun);
            ActiveSlot = 0;
            _visual.SetWeaponAccent(CurrentWeapon.stats.accentColor, CurrentWeapon.stats.type);
        }

        public void BeginMatchDrop(Vector3 dropStart)
        {
            _cam = Camera.main;
            if (CurrentVehicle != null)
            {
                CurrentVehicle.SetDriver(false);
                CurrentVehicle = null;
            }
            if (_visual.BodyPivot != null) _visual.BodyPivot.gameObject.SetActive(true);

            health = maxHealth;
            armor = 60f;
            medkits = 2;
            glooWalls = 2;
            Slots[0] = new WeaponInstance(WeaponType.AssaultRifle);
            Slots[1] = new WeaponInstance(WeaponType.Shotgun);
            ActiveSlot = 0;
            IsADS = false;
            IsCrouching = false;
            IsReloading = false;
            IsHealing = false;
            _velocity = Vector3.zero;
            _yaw = Random.Range(0f, 360f);
            _pitch = 22f;

            _cc.enabled = false;
            transform.position = dropStart;
            _cc.enabled = true;

            IsParachuting = true;
            _visual.SetParachuteActive(true);
            _visual.SetWeaponAccent(CurrentWeapon.stats.accentColor, CurrentWeapon.stats.type);
        }

        public void SetMoveInput(Vector2 move) => _touchMove = Vector2.ClampMagnitude(move, 1f);
        public void AddLookDelta(Vector2 delta)
        {
            float mult = IsADS ? Sensitivity * 0.55f : Sensitivity;
            _yaw += delta.x * mult;
            _pitch = Mathf.Clamp(_pitch - delta.y * mult, -38f, 65f);
        }
        public void SetFiring(bool firing) => _touchFire = firing;
        public void ToggleADS()
        {
            if (IsParachuting || IsDriving) return;
            IsADS = !IsADS;
        }
        public void ToggleCrouch()
        {
            if (IsParachuting || IsDriving) return;
            IsCrouching = !IsCrouching;
        }
        public void TriggerJump()
        {
            if (IsDriving) return;
            if (IsParachuting)
            {
                _velocity.y = -24f;
                return;
            }
            if (_cc.isGrounded)
            {
                IsCrouching = false;
                _velocity.y = 8.4f;
            }
        }
        public void TriggerReload()
        {
            if (IsParachuting || IsReloading || IsDriving) return;
            WeaponInstance w = CurrentWeapon;
            if (w.magAmmo >= w.stats.magSize || w.reserveAmmo <= 0) return;
            IsHealing = false;
            IsReloading = true;
            ReloadProgress = 0f;
            if (BRAudioSynth.Instance != null) BRAudioSynth.Instance.PlayReload();
        }
        public void TriggerMedkit()
        {
            if (IsParachuting || IsHealing || IsDriving || medkits <= 0 || health >= maxHealth) return;
            IsReloading = false;
            IsADS = false;
            IsHealing = true;
            HealProgress = 0f;
        }
        public void TriggerGlooWall()
        {
            if (IsParachuting || IsDriving || glooWalls <= 0) return;
            glooWalls--;
            BRWeaponSystem.SpawnGlooWall(transform.position, Quaternion.Euler(0f, _yaw, 0f) * Vector3.forward);
        }
        public void SelectSlot(int idx)
        {
            if (idx < 0 || idx >= Slots.Length || idx == ActiveSlot) return;
            ActiveSlot = idx;
            IsReloading = false;
            IsADS = false;
            _visual.SetWeaponAccent(CurrentWeapon.stats.accentColor, CurrentWeapon.stats.type);
        }

        public void ToggleVehicle()
        {
            if (IsParachuting) return;
            if (CurrentVehicle != null)
            {
                Vector3 exitPos = CurrentVehicle.transform.position - CurrentVehicle.transform.right * 2.4f + Vector3.up * 0.6f;
                CurrentVehicle.SetDriver(false);
                CurrentVehicle = null;
                transform.position = exitPos;
                _cc.enabled = true;
                if (_visual.BodyPivot != null) _visual.BodyPivot.gameObject.SetActive(true);
            }
            else if (NearbyVehicle != null)
            {
                IsADS = false;
                IsReloading = false;
                IsHealing = false;
                CurrentVehicle = NearbyVehicle;
                CurrentVehicle.SetDriver(true);
                _cc.enabled = false;
                if (_visual.BodyPivot != null) _visual.BodyPivot.gameObject.SetActive(false);
            }
        }

        private void Update()
        {
            if (BRGameManager.Instance == null) return;
            GameState st = BRGameManager.Instance.CurrentState;
            if (st == GameState.Lobby)
            {
                UpdateLobbyCamera();
                return;
            }
            if (st != GameState.ParachuteDrop && st != GameState.Playing) return;
            if (!IsAlive) return;

            float dt = Time.deltaTime;
            ReadKeyboardMouseFallback();

            if (IsParachuting)
            {
                UpdateParachute(dt);
                UpdateCamera(dt);
                return;
            }

            if (IsDriving)
            {
                CurrentVehicle.DriveStep(_touchMove, dt);
                transform.position = CurrentVehicle.transform.position + Vector3.up * 0.8f;
                _yaw = Mathf.LerpAngle(_yaw, CurrentVehicle.transform.eulerAngles.y, dt * 3.5f);
                CheckSafeZone(dt);
                UpdateCamera(dt);
                return;
            }

            UpdateNearbyVehicle();
            UpdateMovement(dt);
            UpdateReloadAndHeal(dt);
            UpdateShooting(dt);
            CheckPickups();
            CheckSafeZone(dt);
            UpdateCamera(dt);
        }

        private void UpdateNearbyVehicle()
        {
            NearbyVehicle = null;
            float bestSq = 22f;
            for (int i = 0; i < BRVehicle.AllVehicles.Count; i++)
            {
                BRVehicle v = BRVehicle.AllVehicles[i];
                if (v == null) continue;
                float sq = (v.transform.position - transform.position).sqrMagnitude;
                if (sq < bestSq)
                {
                    bestSq = sq;
                    NearbyVehicle = v;
                }
            }
        }

        private void ReadKeyboardMouseFallback()
        {
            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                Vector2 kMove = Vector2.zero;
                if (kb.wKey.isPressed) kMove.y += 1f;
                if (kb.sKey.isPressed) kMove.y -= 1f;
                if (kb.dKey.isPressed) kMove.x += 1f;
                if (kb.aKey.isPressed) kMove.x -= 1f;
                if (kMove.sqrMagnitude > 0.01f)
                    _touchMove = kMove.normalized;

                if (kb.spaceKey.wasPressedThisFrame) TriggerJump();
                if (kb.cKey.wasPressedThisFrame) ToggleCrouch();
                if (kb.rKey.wasPressedThisFrame) TriggerReload();
                if (kb.fKey.wasPressedThisFrame) TriggerMedkit();
                if (kb.qKey.wasPressedThisFrame) TriggerGlooWall();
                if (kb.eKey.wasPressedThisFrame) ToggleVehicle();
                if (kb.digit1Key.wasPressedThisFrame) SelectSlot(0);
                if (kb.digit2Key.wasPressedThisFrame) SelectSlot(1);
            }

            Mouse mouse = Mouse.current;
            if (mouse != null && Touchscreen.current == null)
            {
                if (mouse.rightButton.wasPressedThisFrame) ToggleADS();
                _touchFire = mouse.leftButton.isPressed;
                if (mouse.leftButton.isPressed || mouse.rightButton.isPressed)
                {
                    Vector2 md = mouse.delta.ReadValue();
                    AddLookDelta(md * 0.45f);
                }
            }
        }

        private void UpdateParachute(float dt)
        {
            Vector3 fwd = Quaternion.Euler(0f, _yaw, 0f) * Vector3.forward;
            Vector3 right = Quaternion.Euler(0f, _yaw, 0f) * Vector3.right;
            Vector3 glide = (fwd * Mathf.Max(0.35f, _touchMove.y) + right * _touchMove.x) * 16f;
            float fallSpeed = Mathf.Lerp(-12.5f, _velocity.y, dt * 2f);
            _velocity.y = Mathf.Max(fallSpeed, -22f);

            _cc.Move((glide + Vector3.up * _velocity.y) * dt);
            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
            _visual.Animate(0.1f, false, false, dt, 0f);

            float groundH = BRIslandGenerator.GetTerrainHeight(transform.position.x, transform.position.z);
            if (_cc.isGrounded || transform.position.y <= groundH + 0.6f)
            {
                IsParachuting = false;
                _visual.SetParachuteActive(false);
                BRGameManager.Instance.OnPlayerLanded();
            }
        }

        private void UpdateMovement(float dt)
        {
            Vector3 fwd = Quaternion.Euler(0f, _yaw, 0f) * Vector3.forward;
            Vector3 right = Quaternion.Euler(0f, _yaw, 0f) * Vector3.right;
            Vector3 moveDir = fwd * _touchMove.y + right * _touchMove.x;

            float mag = Mathf.Clamp01(_touchMove.magnitude);
            float baseSpeed = IsCrouching ? 4.0f : (mag > 0.82f && !IsADS && !IsHealing ? 8.8f : 6.4f);
            if (IsADS || IsHealing) baseSpeed *= 0.65f;

            Vector3 horiz = moveDir.normalized * (mag * baseSpeed);

            if (_cc.isGrounded && _velocity.y < 0f)
                _velocity.y = -2.5f;
            _velocity.y -= 21f * dt;

            _cc.Move((horiz + Vector3.up * _velocity.y) * dt);
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0f, _yaw, 0f), dt * 16f);
            _visual.Animate(mag, IsCrouching, _cc.isGrounded, dt, _pitch);
        }

        private void UpdateReloadAndHeal(float dt)
        {
            if (IsReloading)
            {
                ReloadProgress += dt / CurrentWeapon.stats.reloadTime;
                if (ReloadProgress >= 1f)
                {
                    WeaponInstance w = CurrentWeapon;
                    int needed = w.stats.magSize - w.magAmmo;
                    int take = Mathf.Min(needed, w.reserveAmmo);
                    w.magAmmo += take;
                    w.reserveAmmo -= take;
                    IsReloading = false;
                    ReloadProgress = 0f;
                }
            }

            if (IsHealing)
            {
                HealProgress += dt / 2.2f;
                if (HealProgress >= 1f)
                {
                    medkits = Mathf.Max(0, medkits - 1);
                    health = Mathf.Min(maxHealth, health + 85f);
                    IsHealing = false;
                    HealProgress = 0f;
                    if (BRAudioSynth.Instance != null) BRAudioSynth.Instance.PlayHeal();
                }
            }
        }

        private void UpdateShooting(float dt)
        {
            _fireCooldown = Mathf.Max(0f, _fireCooldown - dt);
            _recoilPitch = Mathf.MoveTowards(_recoilPitch, 0f, dt * 8f);

            if (!_touchFire || _fireCooldown > 0f || IsReloading) return;

            WeaponInstance w = CurrentWeapon;
            if (w.magAmmo <= 0)
            {
                TriggerReload();
                return;
            }

            IsHealing = false;
            w.magAmmo--;
            _fireCooldown = w.stats.fireInterval;

            if (_cam == null) _cam = Camera.main;
            Vector3 rayOrigin = _cam != null ? _cam.transform.position : transform.position + Vector3.up * 1.55f;
            Vector3 rayDir = _cam != null ? _cam.transform.forward : transform.forward;

            BREnemyBot assistTarget = FindAimAssistTarget(rayOrigin, rayDir, w.stats.range);
            if (assistTarget != null && assistTarget.AimTarget != null)
            {
                Vector3 toTarget = (assistTarget.AimTarget.position - rayOrigin).normalized;
                rayDir = Vector3.Slerp(rayDir, toTarget, IsADS ? 0.55f : 0.35f).normalized;
            }

            Vector3 muzzle = _visual.MuzzlePoint != null ? _visual.MuzzlePoint.position : transform.position + Vector3.up * 1.35f;
            BRWeaponSystem.FireRaycast(
                rayOrigin, rayDir, muzzle, w.stats, playerName, gameObject, true,
                out bool didHit, out bool didHeadshot, out float dmgDealt);

            if (didHit && BRMobileHUD.Instance != null)
                BRMobileHUD.Instance.ShowHitmarker(didHeadshot, dmgDealt);

            if (didHit && BRGameManager.Instance != null)
                BRGameManager.Instance.TotalPlayerDamage += dmgDealt;

            _visual.TriggerRecoil();
            _recoilPitch = Mathf.Min(4.5f, _recoilPitch + (w.stats.type == WeaponType.Sniper ? 2.6f : 0.65f));
            _cameraShake = w.stats.type == WeaponType.Sniper ? 0.14f : 0.045f;

            if (BRAudioSynth.Instance != null)
                BRAudioSynth.Instance.PlayWeapon(w.stats.type, 0.55f);

            if (w.magAmmo == 0 && w.reserveAmmo > 0)
                TriggerReload();
        }

        private BREnemyBot FindAimAssistTarget(Vector3 origin, Vector3 dir, float range)
        {
            BREnemyBot best = null;
            float bestDot = 0.996f;
            for (int i = 0; i < BREnemyBot.AllBots.Count; i++)
            {
                BREnemyBot b = BREnemyBot.AllBots[i];
                if (b == null || !b.IsAlive || b.AimTarget == null) continue;
                Vector3 to = b.AimTarget.position - origin;
                float dist = to.magnitude;
                if (dist > range || dist < 1f) continue;
                float dot = Vector3.Dot(dir, to / dist);
                if (dot > bestDot)
                {
                    bestDot = dot;
                    best = b;
                }
            }
            return best;
        }

        private void CheckPickups()
        {
            Vector3 p = transform.position;
            for (int i = BRLootPickup.AllPickups.Count - 1; i >= 0; i--)
            {
                BRLootPickup item = BRLootPickup.AllPickups[i];
                if (item == null) continue;
                if ((item.transform.position - p).sqrMagnitude > 4.2f) continue;

                bool picked = false;
                switch (item.lootType)
                {
                    case LootType.Medkit:
                        if (medkits < 6) { medkits++; picked = true; }
                        break;
                    case LootType.Armor:
                        if (armor < maxArmor) { armor = Mathf.Min(maxArmor, armor + 50f); picked = true; }
                        break;
                    case LootType.GlooWall:
                        if (glooWalls < 6) { glooWalls++; picked = true; }
                        break;
                    case LootType.Ammo:
                        CurrentWeapon.reserveAmmo = Mathf.Min(CurrentWeapon.stats.maxReserve, CurrentWeapon.reserveAmmo + CurrentWeapon.stats.magSize * 2);
                        picked = true;
                        break;
                    case LootType.Weapon:
                        Slots[ActiveSlot] = new WeaponInstance(item.weaponType);
                        _visual.SetWeaponAccent(CurrentWeapon.stats.accentColor, CurrentWeapon.stats.type);
                        if (BRMobileHUD.Instance != null)
                            BRMobileHUD.Instance.ShowAnnouncement("EQUIPPED " + CurrentWeapon.stats.displayName, CurrentWeapon.stats.accentColor);
                        picked = true;
                        break;
                }

                if (picked)
                {
                    if (BRAudioSynth.Instance != null) BRAudioSynth.Instance.PlayReload();
                    Destroy(item.gameObject);
                }
            }
        }

        private void CheckSafeZone(float dt)
        {
            if (BRSafeZone.Instance == null) return;
            if (!BRSafeZone.Instance.IsInsideZone(transform.position))
            {
                _zoneTick += dt;
                if (_zoneTick >= 1f)
                {
                    _zoneTick -= 1f;
                    TakeDamage(BRSafeZone.Instance.CurrentDps, false, "SAFE ZONE", transform.position);
                }
            }
            else
            {
                _zoneTick = 0f;
            }
        }

        public void TakeDamage(float amount, bool isHeadshot, string attackerName, Vector3 hitPoint)
        {
            if (!IsAlive) return;
            if (armor > 0f && attackerName != "SAFE ZONE")
            {
                float absorbed = Mathf.Min(armor, amount * 0.45f);
                armor -= absorbed;
                amount -= absorbed;
            }

            health = Mathf.Max(0f, health - amount);
            _visual.TriggerHitFlash();
            _cameraShake = 0.1f;

            if (health <= 0f && BRGameManager.Instance != null)
                BRGameManager.Instance.OnPlayerDied(attackerName);
        }

        private void UpdateLobbyCamera()
        {
            if (_cam == null) _cam = Camera.main;
            if (_cam == null) return;
            float t = Time.time * 0.35f;
            Vector3 p = transform.position + new Vector3(Mathf.Sin(t) * 3.5f, 1.55f, Mathf.Cos(t) * 3.5f);
            _cam.transform.position = p;
            _cam.transform.LookAt(transform.position + Vector3.up * 1.15f);
            _cam.fieldOfView = 50f;
        }

        private void UpdateCamera(float dt)
        {
            if (_cam == null) _cam = Camera.main;
            if (_cam == null) return;

            float targetFov = IsDriving ? 70f : (IsParachuting ? 72f : (IsADS ? CurrentWeapon.stats.adsFov : 62f));
            _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, targetFov, dt * 12f);

            Quaternion rot = Quaternion.Euler(_pitch - _recoilPitch, _yaw, 0f);
            float dist = IsDriving ? 7.2f : (IsParachuting ? 6.8f : (IsADS ? 1.85f : 3.9f));
            Vector3 pivot = transform.position + Vector3.up * (IsDriving ? 1.8f : (IsCrouching ? 1.15f : 1.55f)) + rot * new Vector3(IsDriving ? 0f : (IsADS ? 0.55f : 0.42f), 0f, 0f);
            Vector3 desired = pivot - rot * Vector3.forward * dist;

            if (Physics.Linecast(pivot, desired, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore))
            {
                if (!hit.collider.transform.IsChildOf(transform) && (CurrentVehicle == null || !hit.collider.transform.IsChildOf(CurrentVehicle.transform)))
                    desired = hit.point + hit.normal * 0.25f;
            }

            _cameraShake = Mathf.MoveTowards(_cameraShake, 0f, dt * 1.2f);
            if (_cameraShake > 0.001f)
                desired += Random.insideUnitSphere * _cameraShake;

            _cam.transform.position = Vector3.Lerp(_cam.transform.position, desired, dt * 22f);
            _cam.transform.rotation = rot;
        }
    }
}