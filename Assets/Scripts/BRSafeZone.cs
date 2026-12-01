using UnityEngine;

namespace BlazeRoyale
{
    public class BRSafeZone : MonoBehaviour
    {
        public static BRSafeZone Instance { get; private set; }

        public Vector3 Center { get; private set; }
        public float CurrentRadius { get; private set; } = 110f;
        public Vector3 NextCenter { get; private set; }
        public float NextRadius { get; private set; } = 75f;
        public float PhaseTimer { get; private set; } = 32f;
        public int PhaseIndex { get; private set; } = 1;
        public bool IsShrinking { get; private set; }
        public float CurrentDps => 4f + PhaseIndex * 4.5f;

        private LineRenderer _zoneRing;
        private Vector3 _startCenter;
        private float _startRadius;
        private float _shrinkDuration = 18f;
        private float _shrinkProgress;

        private void Awake()
        {
            Instance = this;
            CreateZoneVisual();
        }

        public void ResetZone()
        {
            Center = Vector3.zero;
            CurrentRadius = 108f;
            NextCenter = new Vector3(Random.Range(-18f, 18f), 0f, Random.Range(-18f, 18f));
            NextRadius = 68f;
            PhaseIndex = 1;
            PhaseTimer = 28f;
            IsShrinking = false;
            UpdateRingMesh();
        }

        public bool IsInsideZone(Vector3 pos)
        {
            float dx = pos.x - Center.x;
            float dz = pos.z - Center.z;
            return (dx * dx + dz * dz) <= (CurrentRadius * CurrentRadius);
        }

        private void Update()
        {
            if (BRGameManager.Instance == null || BRGameManager.Instance.CurrentState != GameState.Playing)
                return;

            float dt = Time.deltaTime;
            if (!IsShrinking)
            {
                PhaseTimer -= dt;
                if (PhaseTimer <= 0f)
                {
                    IsShrinking = true;
                    _startCenter = Center;
                    _startRadius = CurrentRadius;
                    _shrinkProgress = 0f;
                    if (BRMobileHUD.Instance != null)
                        BRMobileHUD.Instance.ShowAnnouncement("SAFE ZONE IS SHRINKING!", new Color(0.25f, 0.78f, 1f));
                }
            }
            else
            {
                _shrinkProgress += dt / _shrinkDuration;
                float t = Mathf.Clamp01(_shrinkProgress);
                Center = Vector3.Lerp(_startCenter, NextCenter, t);
                CurrentRadius = Mathf.Lerp(_startRadius, NextRadius, t);

                if (t >= 1f)
                {
                    IsShrinking = false;
                    PhaseIndex++;
                    PhaseTimer = 24f;
                    float nextR = Mathf.Max(12f, CurrentRadius * 0.55f);
                    Vector2 offset = Random.insideUnitCircle * Mathf.Max(0f, CurrentRadius - nextR) * 0.65f;
                    NextCenter = Center + new Vector3(offset.x, 0f, offset.y);
                    NextRadius = nextR;
                }
            }

            UpdateRingMesh();
        }

        private void CreateZoneVisual()
        {
            GameObject go = new GameObject("SafeZoneRing");
            go.transform.SetParent(transform, false);
            _zoneRing = go.AddComponent<LineRenderer>();
            _zoneRing.loop = true;
            _zoneRing.useWorldSpace = true;
            _zoneRing.positionCount = 72;
            _zoneRing.startWidth = 1.6f;
            _zoneRing.endWidth = 1.6f;
            _zoneRing.material = BRMaterials.MakeTransparent("zone_blue", new Color(0.15f, 0.62f, 1f, 0.75f));
            _zoneRing.startColor = new Color(0.15f, 0.72f, 1f, 0.85f);
            _zoneRing.endColor = new Color(0.15f, 0.72f, 1f, 0.85f);
        }

        private void UpdateRingMesh()
        {
            if (_zoneRing == null) return;
            int segs = _zoneRing.positionCount;
            for (int i = 0; i < segs; i++)
            {
                float a = (i / (float)segs) * Mathf.PI * 2f;
                float x = Center.x + Mathf.Cos(a) * CurrentRadius;
                float z = Center.z + Mathf.Sin(a) * CurrentRadius;
                _zoneRing.SetPosition(i, new Vector3(x, 2.8f, z));
            }
        }
    }
}