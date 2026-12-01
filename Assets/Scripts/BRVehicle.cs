using System.Collections.Generic;
using UnityEngine;

namespace BlazeRoyale
{
    public class BRVehicle : MonoBehaviour
    {
        public static readonly List<BRVehicle> AllVehicles = new List<BRVehicle>();

        public float maxSpeed = 24f;
        public float turnRate = 95f;
        public bool HasDriver { get; private set; }
        public float CurrentSpeed { get; private set; }

        private Transform[] _wheels = new Transform[4];
        private CharacterController _cc;
        private Vector3 _velocity;

        private void OnEnable() => AllVehicles.Add(this);
        private void OnDisable() => AllVehicles.Remove(this);

        public static BRVehicle Spawn(Vector3 pos, float yawDeg, Color paintColor)
        {
            GameObject go = new GameObject("OffroadJeep");
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
            BRVehicle v = go.AddComponent<BRVehicle>();
            v.BuildJeep(paintColor);
            return v;
        }

        private void BuildJeep(Color paintColor)
        {
            _cc = gameObject.AddComponent<CharacterController>();
            _cc.radius = 1.45f;
            _cc.height = 1.9f;
            _cc.center = new Vector3(0f, 1.05f, 0f);

            Color darkMetal = new Color(0.14f, 0.15f, 0.17f);
            Color tireRubber = new Color(0.08f, 0.08f, 0.09f);

            // Chassis & Body
            Part("Chassis", PrimitiveType.Cube, new Vector3(0f, 0.65f, 0f), new Vector3(2.0f, 0.45f, 4.1f), paintColor, Color.black);
            Part("Hood", PrimitiveType.Cube, new Vector3(0f, 0.98f, 1.25f), new Vector3(1.88f, 0.34f, 1.45f), paintColor, Color.black);
            Part("RearBed", PrimitiveType.Cube, new Vector3(0f, 1.02f, -1.15f), new Vector3(1.90f, 0.42f, 1.55f), paintColor * 0.85f, Color.black);
            Part("FrontBumper", PrimitiveType.Cube, new Vector3(0f, 0.52f, 2.12f), new Vector3(2.08f, 0.25f, 0.22f), darkMetal, Color.black);

            // Headlights & Taillights
            Part("HeadL", PrimitiveType.Sphere, new Vector3(-0.68f, 0.92f, 2.02f), new Vector3(0.24f, 0.20f, 0.12f), Color.white, new Color(1f, 0.95f, 0.75f) * 1.4f);
            Part("HeadR", PrimitiveType.Sphere, new Vector3(0.68f, 0.92f, 2.02f), new Vector3(0.24f, 0.20f, 0.12f), Color.white, new Color(1f, 0.95f, 0.75f) * 1.4f);
            Part("TailL", PrimitiveType.Cube, new Vector3(-0.72f, 0.92f, -2.02f), new Vector3(0.28f, 0.16f, 0.08f), Color.red, Color.red * 0.9f);
            Part("TailR", PrimitiveType.Cube, new Vector3(0.72f, 0.92f, -2.02f), new Vector3(0.28f, 0.16f, 0.08f), Color.red, Color.red * 0.9f);

            // Roll Cage & Windshield Frame
            Part("Windshield", PrimitiveType.Cube, new Vector3(0f, 1.45f, 0.55f), new Vector3(1.84f, 0.65f, 0.08f), new Color(0.45f, 0.72f, 0.88f), Color.black).localRotation = Quaternion.Euler(-16f, 0f, 0f);
            Part("RoofTop", PrimitiveType.Cube, new Vector3(0f, 1.85f, -0.35f), new Vector3(1.82f, 0.08f, 1.95f), darkMetal, Color.black);
            Part("PillarBL", PrimitiveType.Cylinder, new Vector3(-0.85f, 1.42f, -1.25f), new Vector3(0.08f, 0.45f, 0.08f), darkMetal, Color.black);
            Part("PillarBR", PrimitiveType.Cylinder, new Vector3(0.85f, 1.42f, -1.25f), new Vector3(0.08f, 0.45f, 0.08f), darkMetal, Color.black);

            // 4 Wheels
            Vector3[] wPos =
            {
                new Vector3(-1.05f, 0.42f, 1.32f),
                new Vector3(1.05f, 0.42f, 1.32f),
                new Vector3(-1.05f, 0.42f, -1.32f),
                new Vector3(1.05f, 0.42f, -1.32f)
            };
            for (int i = 0; i < 4; i++)
            {
                GameObject wPivot = new GameObject("Wheel_" + i);
                wPivot.transform.SetParent(transform, false);
                wPivot.transform.localPosition = wPos[i];

                Transform tire = Part("Tire", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.82f, 0.24f, 0.82f), tireRubber, Color.black, wPivot.transform);
                tire.localRotation = Quaternion.Euler(0f, 0f, 90f);
                Transform rim = Part("Rim", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.45f, 0.26f, 0.45f), new Color(0.75f, 0.78f, 0.82f), Color.black, wPivot.transform);
                rim.localRotation = Quaternion.Euler(0f, 0f, 90f);

                _wheels[i] = wPivot.transform;
            }
        }

        private Transform Part(string name, PrimitiveType type, Vector3 pos, Vector3 scale, Color col, Color emit, Transform parent = null)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent != null ? parent : transform, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            Collider c = go.GetComponent<Collider>();
            if (c != null) Destroy(c);
            BRMaterials.ApplyRendererColor(go.GetComponent<Renderer>(), col, emit);
            return go.transform;
        }

        public void SetDriver(bool driving)
        {
            HasDriver = driving;
            if (!driving) CurrentSpeed = 0f;
        }

        public void DriveStep(Vector2 input, float dt)
        {
            float targetSpeed = input.y * maxSpeed;
            CurrentSpeed = Mathf.MoveTowards(CurrentSpeed, targetSpeed, (Mathf.Abs(targetSpeed) > 0.1f ? 18f : 14f) * dt);

            if (Mathf.Abs(CurrentSpeed) > 0.5f)
            {
                float steer = input.x * turnRate * (CurrentSpeed >= 0f ? 1f : -1f) * dt;
                transform.Rotate(0f, steer, 0f);
            }

            if (_cc.isGrounded && _velocity.y < 0f) _velocity.y = -3f;
            _velocity.y -= 24f * dt;

            Vector3 move = transform.forward * CurrentSpeed + Vector3.up * _velocity.y;
            _cc.Move(move * dt);

            float spin = CurrentSpeed * 90f * dt;
            for (int i = 0; i < 4; i++)
            {
                if (_wheels[i] != null) _wheels[i].Rotate(spin, 0f, 0f, Space.Self);
            }

            // Vehicle ram damage against enemy bots!
            if (Mathf.Abs(CurrentSpeed) > 10f)
            {
                for (int i = BREnemyBot.AllBots.Count - 1; i >= 0; i--)
                {
                    BREnemyBot bot = BREnemyBot.AllBots[i];
                    if (bot == null || !bot.IsAlive) continue;
                    if ((bot.transform.position - transform.position).sqrMagnitude < 5.5f)
                    {
                        string driver = BRPlayerController.Instance != null ? BRPlayerController.Instance.playerName : "YOU";
                        bot.TakeDamage(150f, false, driver, bot.transform.position);
                        if (BRAudioSynth.Instance != null) BRAudioSynth.Instance.PlayHit(false);
                    }
                }
            }
        }
    }
}