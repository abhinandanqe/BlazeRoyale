using UnityEngine;

namespace BlazeRoyale
{
    public class BRCharacterVisual : MonoBehaviour
    {
        public Transform HeadPivot { get; private set; }
        public Transform MuzzlePoint { get; private set; }
        public Transform BodyPivot { get; private set; }
        public Collider HeadCollider { get; private set; }
        public Collider BodyCollider { get; private set; }

        private Transform _upperBody;
        private Transform _leftThigh;
        private Transform _rightThigh;
        private Transform _leftShin;
        private Transform _rightShin;
        private Transform _leftArm;
        private Transform _rightArm;
        private Transform _parachute;
        private Transform _weaponScope;
        private Renderer _gunAccentRenderer;
        private Renderer[] _bodyRenderers;
        private Color[] _origColors;
        private Color[] _origEmissions;
        private float _flashTimer;
        private float _walkPhase;
        private float _recoilKick;
        private float _idleTime;

        public void BuildRig(bool isPlayer, Color primaryColor, Color accentColor, bool hasCollider = true)
        {
            BodyPivot = new GameObject("BodyRig").transform;
            BodyPivot.SetParent(transform, false);

            Texture2D camoTex = BRMaterials.GetProceduralTexture("camo", primaryColor, primaryColor * 0.55f, 6f, 64);
            Texture2D pantTex = BRMaterials.GetProceduralTexture("camo", new Color(0.18f, 0.20f, 0.22f), new Color(0.11f, 0.13f, 0.15f), 8f, 64);
            Color skinCol = new Color(0.84f, 0.66f, 0.54f);
            Color gearCol = new Color(0.14f, 0.16f, 0.19f);

            // Pelvis
            CreateTexturedPart("Pelvis", PrimitiveType.Sphere, BodyPivot, new Vector3(0f, 0.86f, 0f), new Vector3(0.40f, 0.24f, 0.28f), pantTex, Color.white, 0.15f, false);

            // Left & Right Legs (Thigh -> Shin -> Boot)
            _leftThigh = new GameObject("LeftThighPivot").transform;
            _leftThigh.SetParent(BodyPivot, false);
            _leftThigh.localPosition = new Vector3(-0.13f, 0.84f, 0f);
            CreateTexturedPart("LThigh", PrimitiveType.Capsule, _leftThigh, new Vector3(0f, -0.20f, 0f), new Vector3(0.17f, 0.22f, 0.17f), pantTex, Color.white, 0.15f, false);
            _leftShin = new GameObject("LeftShinPivot").transform;
            _leftShin.SetParent(_leftThigh, false);
            _leftShin.localPosition = new Vector3(0f, -0.40f, 0f);
            CreatePart("LKnee", PrimitiveType.Sphere, _leftShin, Vector3.zero, new Vector3(0.15f, 0.15f, 0.15f), gearCol, Color.black, false);
            CreateTexturedPart("LShin", PrimitiveType.Capsule, _leftShin, new Vector3(0f, -0.19f, 0f), new Vector3(0.14f, 0.21f, 0.14f), pantTex, Color.white, 0.15f, false);
            CreatePart("LBoot", PrimitiveType.Cube, _leftShin, new Vector3(0f, -0.40f, 0.05f), new Vector3(0.15f, 0.11f, 0.26f), new Color(0.09f, 0.09f, 0.10f), Color.black, false);

            _rightThigh = new GameObject("RightThighPivot").transform;
            _rightThigh.SetParent(BodyPivot, false);
            _rightThigh.localPosition = new Vector3(0.13f, 0.84f, 0f);
            CreateTexturedPart("RThigh", PrimitiveType.Capsule, _rightThigh, new Vector3(0f, -0.20f, 0f), new Vector3(0.17f, 0.22f, 0.17f), pantTex, Color.white, 0.15f, false);
            _rightShin = new GameObject("RightShinPivot").transform;
            _rightShin.SetParent(_rightThigh, false);
            _rightShin.localPosition = new Vector3(0f, -0.40f, 0f);
            CreatePart("RKnee", PrimitiveType.Sphere, _rightShin, Vector3.zero, new Vector3(0.15f, 0.15f, 0.15f), gearCol, Color.black, false);
            CreateTexturedPart("RShin", PrimitiveType.Capsule, _rightShin, new Vector3(0f, -0.19f, 0f), new Vector3(0.14f, 0.21f, 0.14f), pantTex, Color.white, 0.15f, false);
            CreatePart("RBoot", PrimitiveType.Cube, _rightShin, new Vector3(0f, -0.40f, 0.05f), new Vector3(0.15f, 0.11f, 0.26f), new Color(0.09f, 0.09f, 0.10f), Color.black, false);

            // Upper Body Pivot
            _upperBody = new GameObject("UpperBody").transform;
            _upperBody.SetParent(BodyPivot, false);
            _upperBody.localPosition = new Vector3(0f, 0.92f, 0f);

            // Sculpted Torso + Kevlar Tactical Vest + Pouches + Backpack
            Transform torso = CreateTexturedPart("Torso", PrimitiveType.Capsule, _upperBody, new Vector3(0f, 0.25f, 0f), new Vector3(0.46f, 0.34f, 0.29f), camoTex, Color.white, 0.22f, hasCollider);
            if (hasCollider) BodyCollider = torso.GetComponent<Collider>();

            CreatePart("KevlarFront", PrimitiveType.Cube, _upperBody, new Vector3(0f, 0.28f, 0.02f), new Vector3(0.42f, 0.44f, 0.31f), gearCol, Color.black, false);
            CreatePart("ChestMag1", PrimitiveType.Cube, _upperBody, new Vector3(-0.09f, 0.20f, 0.18f), new Vector3(0.11f, 0.16f, 0.06f), new Color(0.24f, 0.24f, 0.20f), Color.black, false);
            CreatePart("ChestMag2", PrimitiveType.Cube, _upperBody, new Vector3(0.09f, 0.20f, 0.18f), new Vector3(0.11f, 0.16f, 0.06f), new Color(0.24f, 0.24f, 0.20f), Color.black, false);
            CreatePart("Backpack", PrimitiveType.Cube, _upperBody, new Vector3(0f, 0.26f, -0.22f), new Vector3(0.34f, 0.42f, 0.18f), new Color(0.24f, 0.21f, 0.16f), Color.black, false);
            CreatePart("RadioAntenna", PrimitiveType.Cylinder, _upperBody, new Vector3(-0.12f, 0.56f, -0.24f), new Vector3(0.02f, 0.18f, 0.02f), Color.black, Color.black, false);

            // Neck + Head + Tactical Helmet + Combat Goggles
            CreatePart("Neck", PrimitiveType.Cylinder, _upperBody, new Vector3(0f, 0.54f, 0f), new Vector3(0.14f, 0.08f, 0.14f), skinCol, Color.black, false);
            HeadPivot = CreatePart("Head", PrimitiveType.Sphere, _upperBody, new Vector3(0f, 0.69f, 0f), new Vector3(0.28f, 0.31f, 0.28f), skinCol, Color.black, hasCollider);
            if (hasCollider) HeadCollider = HeadPivot.GetComponent<Collider>();

            CreatePart("Helmet", PrimitiveType.Sphere, HeadPivot, new Vector3(0f, 0.16f, -0.03f), new Vector3(1.16f, 0.88f, 1.18f), gearCol, Color.black, false);
            CreatePart("HelmetBand", PrimitiveType.Cylinder, HeadPivot, new Vector3(0f, 0.14f, -0.02f), new Vector3(1.18f, 0.12f, 1.20f), accentColor, accentColor * 0.25f, false);
            CreatePart("CombatVisor", PrimitiveType.Cube, HeadPivot, new Vector3(0f, 0.06f, 0.44f), new Vector3(0.76f, 0.24f, 0.24f), new Color(0.08f, 0.10f, 0.14f), accentColor * 0.45f, false);

            // Left & Right Arms + Detailed Multi-Part Weapon
            _leftArm = new GameObject("LeftArmPivot").transform;
            _leftArm.SetParent(_upperBody, false);
            _leftArm.localPosition = new Vector3(-0.27f, 0.45f, 0f);
            CreatePart("LShoulder", PrimitiveType.Sphere, _leftArm, Vector3.zero, new Vector3(0.16f, 0.16f, 0.16f), gearCol, Color.black, false);
            CreateTexturedPart("LUpperArm", PrimitiveType.Capsule, _leftArm, new Vector3(0f, -0.15f, 0f), new Vector3(0.12f, 0.16f, 0.12f), camoTex, Color.white, 0.15f, false);
            CreatePart("LForearm", PrimitiveType.Capsule, _leftArm, new Vector3(0.04f, -0.34f, 0.12f), new Vector3(0.10f, 0.14f, 0.10f), skinCol, Color.black, false).localRotation = Quaternion.Euler(-45f, 0f, 0f);
            CreatePart("LGlove", PrimitiveType.Sphere, _leftArm, new Vector3(0.10f, -0.41f, 0.24f), new Vector3(0.10f, 0.10f, 0.10f), gearCol, Color.black, false);
            _leftArm.localRotation = Quaternion.Euler(48f, 26f, 0f);

            _rightArm = new GameObject("RightArmPivot").transform;
            _rightArm.SetParent(_upperBody, false);
            _rightArm.localPosition = new Vector3(0.27f, 0.45f, 0f);
            CreatePart("RShoulder", PrimitiveType.Sphere, _rightArm, Vector3.zero, new Vector3(0.16f, 0.16f, 0.16f), gearCol, Color.black, false);
            CreateTexturedPart("RUpperArm", PrimitiveType.Capsule, _rightArm, new Vector3(0f, -0.15f, 0f), new Vector3(0.12f, 0.16f, 0.12f), camoTex, Color.white, 0.15f, false);
            CreatePart("RForearm", PrimitiveType.Capsule, _rightArm, new Vector3(-0.02f, -0.34f, 0.12f), new Vector3(0.10f, 0.14f, 0.10f), skinCol, Color.black, false).localRotation = Quaternion.Euler(-42f, 0f, 0f);
            CreatePart("RGlove", PrimitiveType.Sphere, _rightArm, new Vector3(-0.05f, -0.40f, 0.24f), new Vector3(0.10f, 0.10f, 0.10f), gearCol, Color.black, false);
            _rightArm.localRotation = Quaternion.Euler(68f, -8f, 0f);

            // Multi-part Realistic Weapon attached to Right Hand
            Transform gunRoot = new GameObject("WeaponModel").transform;
            gunRoot.SetParent(_rightArm, false);
            gunRoot.localPosition = new Vector3(-0.06f, -0.39f, 0.30f);
            gunRoot.localRotation = Quaternion.Euler(-68f, 0f, 0f);

            CreatePart("Receiver", PrimitiveType.Cube, gunRoot, new Vector3(0f, 0.03f, 0.08f), new Vector3(0.075f, 0.12f, 0.48f), new Color(0.12f, 0.13f, 0.15f), Color.black, false);
            CreatePart("Stock", PrimitiveType.Cube, gunRoot, new Vector3(0f, 0.01f, -0.22f), new Vector3(0.06f, 0.11f, 0.22f), new Color(0.18f, 0.16f, 0.14f), Color.black, false);
            CreatePart("Grip", PrimitiveType.Cube, gunRoot, new Vector3(0f, -0.07f, -0.04f), new Vector3(0.05f, 0.13f, 0.06f), gearCol, Color.black, false).localRotation = Quaternion.Euler(18f, 0f, 0f);
            CreatePart("Magazine", PrimitiveType.Cube, gunRoot, new Vector3(0f, -0.10f, 0.12f), new Vector3(0.045f, 0.18f, 0.08f), new Color(0.22f, 0.22f, 0.24f), Color.black, false).localRotation = Quaternion.Euler(-12f, 0f, 0f);
            Transform barrel = CreatePart("Barrel", PrimitiveType.Cylinder, gunRoot, new Vector3(0f, 0.05f, 0.44f), new Vector3(0.035f, 0.22f, 0.035f), accentColor, accentColor * 0.25f, false);
            barrel.localRotation = Quaternion.Euler(90f, 0f, 0f);
            _gunAccentRenderer = barrel.GetComponent<Renderer>();

            _weaponScope = CreatePart("Scope", PrimitiveType.Cylinder, gunRoot, new Vector3(0f, 0.12f, 0.06f), new Vector3(0.048f, 0.12f, 0.048f), new Color(0.08f, 0.09f, 0.11f), Color.black, false);
            _weaponScope.localRotation = Quaternion.Euler(90f, 0f, 0f);

            GameObject muzzle = new GameObject("MuzzlePoint");
            muzzle.transform.SetParent(gunRoot, false);
            muzzle.transform.localPosition = new Vector3(0f, 0.05f, 0.66f);
            MuzzlePoint = muzzle.transform;

            // Domed Parachute with Straps
            GameObject chute = new GameObject("Parachute");
            chute.transform.SetParent(_upperBody, false);
            chute.transform.localPosition = new Vector3(0f, 2.7f, 0f);
            CreatePart("Canopy", PrimitiveType.Sphere, chute.transform, Vector3.zero, new Vector3(3.6f, 1.0f, 2.8f), accentColor, accentColor * 0.25f, false);
            CreatePart("CordL", PrimitiveType.Cylinder, chute.transform, new Vector3(-0.75f, -1.1f, 0f), new Vector3(0.03f, 1.15f, 0.03f), Color.white, Color.black, false).localRotation = Quaternion.Euler(0f, 0f, -22f);
            CreatePart("CordR", PrimitiveType.Cylinder, chute.transform, new Vector3(0.75f, -1.1f, 0f), new Vector3(0.03f, 1.15f, 0.03f), Color.white, Color.black, false).localRotation = Quaternion.Euler(0f, 0f, 22f);
            chute.SetActive(false);
            _parachute = chute.transform;

            _bodyRenderers = BodyPivot.GetComponentsInChildren<Renderer>(true);
            _origColors = new Color[_bodyRenderers.Length];
            _origEmissions = new Color[_bodyRenderers.Length];
            for (int i = 0; i < _bodyRenderers.Length; i++)
            {
                _origColors[i] = _bodyRenderers[i].material.GetColor("_Color");
                _origEmissions[i] = _bodyRenderers[i].material.GetColor("_EmissionColor");
            }
        }

        public void SetParachuteActive(bool active)
        {
            if (_parachute != null) _parachute.gameObject.SetActive(active);
        }

        public void SetWeaponAccent(Color color, WeaponType type = WeaponType.AssaultRifle)
        {
            if (_gunAccentRenderer != null)
            {
                _gunAccentRenderer.material.SetColor("_Color", color);
                _gunAccentRenderer.material.SetColor("_BaseColor", color);
                _gunAccentRenderer.material.SetColor("_EmissionColor", color * 0.3f);
            }
            if (_weaponScope != null)
                _weaponScope.localScale = type == WeaponType.Sniper ? new Vector3(0.065f, 0.19f, 0.065f) : new Vector3(0.045f, 0.10f, 0.045f);
        }

        public void TriggerRecoil() => _recoilKick = 1f;

        public void TriggerHitFlash() => _flashTimer = 0.12f;

        public void Animate(float speedNormalized, bool isCrouching, bool isGrounded, float dt, float aimPitchDeg = 0f)
        {
            if (BodyPivot == null) return;

            _idleTime += dt;
            float targetY = isCrouching ? -0.34f : 0f;
            Vector3 bp = BodyPivot.localPosition;
            bp.y = Mathf.Lerp(bp.y, targetY, dt * 12f);
            BodyPivot.localPosition = bp;

            if (speedNormalized > 0.05f && isGrounded)
            {
                _walkPhase += dt * Mathf.Lerp(8.5f, 14.5f, speedNormalized);
                float swing = Mathf.Sin(_walkPhase) * 42f * Mathf.Clamp01(speedNormalized);
                float kneeL = Mathf.Max(0f, -Mathf.Sin(_walkPhase)) * 45f;
                float kneeR = Mathf.Max(0f, Mathf.Sin(_walkPhase)) * 45f;

                if (_leftThigh != null) _leftThigh.localRotation = Quaternion.Euler(swing, 0f, 0f);
                if (_rightThigh != null) _rightThigh.localRotation = Quaternion.Euler(-swing, 0f, 0f);
                if (_leftShin != null) _leftShin.localRotation = Quaternion.Euler(kneeL, 0f, 0f);
                if (_rightShin != null) _rightShin.localRotation = Quaternion.Euler(kneeR, 0f, 0f);

                if (_upperBody != null)
                    _upperBody.localRotation = Quaternion.Euler(speedNormalized * 10f + aimPitchDeg * 0.35f, Mathf.Cos(_walkPhase) * 4f, 0f);
            }
            else
            {
                float breath = Mathf.Sin(_idleTime * 2.2f) * 1.5f;
                if (_leftThigh != null) _leftThigh.localRotation = Quaternion.Lerp(_leftThigh.localRotation, Quaternion.Euler(isCrouching ? -42f : 0f, 0f, 0f), dt * 10f);
                if (_rightThigh != null) _rightThigh.localRotation = Quaternion.Lerp(_rightThigh.localRotation, Quaternion.Euler(isCrouching ? -42f : 0f, 0f, 0f), dt * 10f);
                if (_leftShin != null) _leftShin.localRotation = Quaternion.Lerp(_leftShin.localRotation, Quaternion.Euler(isCrouching ? 75f : 0f, 0f, 0f), dt * 10f);
                if (_rightShin != null) _rightShin.localRotation = Quaternion.Lerp(_rightShin.localRotation, Quaternion.Euler(isCrouching ? 75f : 0f, 0f, 0f), dt * 10f);

                if (_upperBody != null)
                    _upperBody.localRotation = Quaternion.Lerp(_upperBody.localRotation, Quaternion.Euler(breath + aimPitchDeg * 0.45f, 0f, 0f), dt * 10f);
            }

            _recoilKick = Mathf.MoveTowards(_recoilKick, 0f, dt * 7f);
            if (_rightArm != null)
                _rightArm.localRotation = Quaternion.Euler(68f - _recoilKick * 15f, -8f, 0f);

            if (_flashTimer > 0f)
            {
                _flashTimer -= dt;
                bool flashOn = _flashTimer > 0f;
                for (int i = 0; i < _bodyRenderers.Length; i++)
                {
                    if (_bodyRenderers[i] == null) continue;
                    _bodyRenderers[i].material.SetColor("_Color", flashOn ? Color.white : _origColors[i]);
                    _bodyRenderers[i].material.SetColor("_EmissionColor", flashOn ? Color.red * 0.9f : _origEmissions[i]);
                }
            }
        }

        private Transform CreatePart(string name, PrimitiveType type, Transform parent, Vector3 localPos, Vector3 localScale, Color baseCol, Color emitCol, bool keepCollider)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            if (!keepCollider)
            {
                Collider col = go.GetComponent<Collider>();
                if (col != null) Destroy(col);
            }
            BRMaterials.ApplyRendererColor(go.GetComponent<Renderer>(), baseCol, emitCol);
            return go.transform;
        }

        private Transform CreateTexturedPart(string name, PrimitiveType type, Transform parent, Vector3 localPos, Vector3 localScale, Texture2D tex, Color tint, float smoothness, bool keepCollider)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            if (!keepCollider)
            {
                Collider col = go.GetComponent<Collider>();
                if (col != null) Destroy(col);
            }
            Renderer r = go.GetComponent<Renderer>();
            r.material = new Material(BRMaterials.GetRealisticShader());
            r.material.SetColor("_Color", tint);
            r.material.SetColor("_BaseColor", tint);
            r.material.SetTexture("_MainTex", tex);
            r.material.SetFloat("_Smoothness", smoothness);
            return go.transform;
        }
    }
}