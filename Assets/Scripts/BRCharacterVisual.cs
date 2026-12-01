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

        private Transform _leftLeg;
        private Transform _rightLeg;
        private Transform _leftArm;
        private Transform _rightArm;
        private Transform _parachute;
        private Renderer _gunBarrelRenderer;
        private Renderer[] _bodyRenderers;
        private Color[] _origColors;
        private Color[] _origEmissions;
        private float _flashTimer;
        private float _walkPhase;
        private float _recoilKick;

        public void BuildRig(bool isPlayer, Color primaryColor, Color accentColor, bool hasCollider = true)
        {
            BodyPivot = new GameObject("BodyRig").transform;
            BodyPivot.SetParent(transform, false);

            // Legs
            _leftLeg = CreatePart("LeftLeg", PrimitiveType.Cube, BodyPivot, new Vector3(-0.15f, 0.42f, 0f), new Vector3(0.20f, 0.78f, 0.22f), new Color(0.14f, 0.16f, 0.20f), Color.black, false);
            _rightLeg = CreatePart("RightLeg", PrimitiveType.Cube, BodyPivot, new Vector3(0.15f, 0.42f, 0f), new Vector3(0.20f, 0.78f, 0.22f), new Color(0.14f, 0.16f, 0.20f), Color.black, false);

            // Torso + Tactical Vest
            Transform torso = CreatePart("Torso", PrimitiveType.Cube, BodyPivot, new Vector3(0f, 1.06f, 0f), new Vector3(0.52f, 0.62f, 0.30f), primaryColor, accentColor * 0.18f, hasCollider);
            if (hasCollider) BodyCollider = torso.GetComponent<Collider>();

            CreatePart("TacticalVest", PrimitiveType.Cube, torso, new Vector3(0f, 0.04f, 0f), new Vector3(1.08f, 0.76f, 1.15f), new Color(0.16f, 0.18f, 0.22f), accentColor * 0.25f, false);
            CreatePart("Backpack", PrimitiveType.Cube, torso, new Vector3(0f, 0.04f, -0.68f), new Vector3(0.68f, 0.72f, 0.45f), new Color(0.22f, 0.20f, 0.16f), Color.black, false);

            // Head + Helmet + Visor
            HeadPivot = CreatePart("Head", PrimitiveType.Sphere, BodyPivot, new Vector3(0f, 1.56f, 0f), new Vector3(0.36f, 0.38f, 0.36f), new Color(0.86f, 0.68f, 0.56f), Color.black, hasCollider);
            if (hasCollider) HeadCollider = HeadPivot.GetComponent<Collider>();

            CreatePart("Helmet", PrimitiveType.Sphere, HeadPivot, new Vector3(0f, 0.12f, 0f), new Vector3(1.12f, 0.85f, 1.12f), new Color(0.18f, 0.20f, 0.24f), accentColor * 0.3f, false);
            CreatePart("Visor", PrimitiveType.Cube, HeadPivot, new Vector3(0f, 0.03f, 0.42f), new Vector3(0.68f, 0.24f, 0.28f), accentColor, accentColor * 0.9f, false);

            // Arms + Weapon
            _leftArm = CreatePart("LeftArm", PrimitiveType.Cube, BodyPivot, new Vector3(-0.34f, 1.10f, 0.18f), new Vector3(0.16f, 0.52f, 0.16f), primaryColor, Color.black, false);
            _leftArm.localRotation = Quaternion.Euler(52f, 18f, 0f);

            _rightArm = CreatePart("RightArm", PrimitiveType.Cube, BodyPivot, new Vector3(0.34f, 1.12f, 0.22f), new Vector3(0.16f, 0.52f, 0.16f), primaryColor, Color.black, false);
            _rightArm.localRotation = Quaternion.Euler(78f, -6f, 0f);

            Transform gunBody = CreatePart("WeaponBody", PrimitiveType.Cube, _rightArm, new Vector3(-0.18f, -0.35f, 0.25f), new Vector3(0.55f, 0.95f, 2.5f), new Color(0.12f, 0.13f, 0.15f), Color.black, false);
            Transform barrel = CreatePart("WeaponAccent", PrimitiveType.Cube, gunBody, new Vector3(0f, 0.35f, 0.45f), new Vector3(0.62f, 0.45f, 0.72f), accentColor, accentColor * 0.85f, false);
            _gunBarrelRenderer = barrel.GetComponent<Renderer>();

            GameObject muzzle = new GameObject("MuzzlePoint");
            muzzle.transform.SetParent(gunBody, false);
            muzzle.transform.localPosition = new Vector3(0f, 0.2f, 0.65f);
            MuzzlePoint = muzzle.transform;

            // Parachute (only active during drop)
            GameObject chute = new GameObject("Parachute");
            chute.transform.SetParent(BodyPivot, false);
            chute.transform.localPosition = new Vector3(0f, 3.2f, 0f);
            CreatePart("Canopy", PrimitiveType.Sphere, chute.transform, Vector3.zero, new Vector3(3.4f, 1.1f, 3.4f), accentColor, accentColor * 0.45f, false);
            chute.SetActive(false);
            _parachute = chute.transform;

            _bodyRenderers = BodyPivot.GetComponentsInChildren<Renderer>(true);
            _origColors = new Color[_bodyRenderers.Length];
            _origEmissions = new Color[_bodyRenderers.Length];
            for (int i = 0; i < _bodyRenderers.Length; i++)
            {
                _origColors[i] = _bodyRenderers[i].material.GetColor("_BaseColor");
                _origEmissions[i] = _bodyRenderers[i].material.GetColor("_EmissionColor");
            }
        }

        public void SetParachuteActive(bool active)
        {
            if (_parachute != null) _parachute.gameObject.SetActive(active);
        }

        public void SetWeaponAccent(Color color)
        {
            if (_gunBarrelRenderer != null)
            {
                _gunBarrelRenderer.material.SetColor("_BaseColor", color);
                _gunBarrelRenderer.material.SetColor("_EmissionColor", color * 0.9f);
            }
        }

        public void TriggerRecoil() => _recoilKick = 1f;

        public void TriggerHitFlash() => _flashTimer = 0.12f;

        public void Animate(float speedNormalized, bool isCrouching, bool isGrounded, float dt)
        {
            if (BodyPivot == null) return;

            float targetY = isCrouching ? -0.35f : 0f;
            Vector3 bp = BodyPivot.localPosition;
            bp.y = Mathf.Lerp(bp.y, targetY, dt * 12f);
            BodyPivot.localPosition = bp;

            if (speedNormalized > 0.05f && isGrounded)
            {
                _walkPhase += dt * Mathf.Lerp(7f, 13f, speedNormalized);
                float swing = Mathf.Sin(_walkPhase) * 34f * Mathf.Clamp01(speedNormalized);
                if (_leftLeg != null) _leftLeg.localRotation = Quaternion.Euler(swing, 0f, 0f);
                if (_rightLeg != null) _rightLeg.localRotation = Quaternion.Euler(-swing, 0f, 0f);
            }
            else
            {
                if (_leftLeg != null) _leftLeg.localRotation = Quaternion.Lerp(_leftLeg.localRotation, Quaternion.identity, dt * 10f);
                if (_rightLeg != null) _rightLeg.localRotation = Quaternion.Lerp(_rightLeg.localRotation, Quaternion.identity, dt * 10f);
            }

            _recoilKick = Mathf.MoveTowards(_recoilKick, 0f, dt * 7f);
            if (_rightArm != null)
                _rightArm.localRotation = Quaternion.Euler(78f - _recoilKick * 16f, -6f, 0f);

            if (_flashTimer > 0f)
            {
                _flashTimer -= dt;
                bool flashOn = _flashTimer > 0f;
                for (int i = 0; i < _bodyRenderers.Length; i++)
                {
                    if (_bodyRenderers[i] == null) continue;
                    _bodyRenderers[i].material.SetColor("_BaseColor", flashOn ? Color.white : _origColors[i]);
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
    }
}