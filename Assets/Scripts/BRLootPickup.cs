using System.Collections.Generic;
using UnityEngine;

namespace BlazeRoyale
{
    public class BRLootPickup : MonoBehaviour
    {
        public static readonly List<BRLootPickup> AllPickups = new List<BRLootPickup>();

        public LootType lootType;
        public WeaponType weaponType = WeaponType.AssaultRifle;
        public int amount = 1;
        public bool isAirdrop;

        private Transform _visual;
        private float _phase;

        public static BRLootPickup Spawn(Vector3 pos, LootType type, WeaponType wType = WeaponType.AssaultRifle, bool airdrop = false)
        {
            GameObject go = new GameObject("Loot_" + type);
            go.transform.position = pos;
            BRLootPickup p = go.AddComponent<BRLootPickup>();
            p.lootType = type;
            p.weaponType = wType;
            p.isAirdrop = airdrop;
            p.BuildVisual();
            return p;
        }

        private void OnEnable() => AllPickups.Add(this);
        private void OnDisable() => AllPickups.Remove(this);

        private void BuildVisual()
        {
            GameObject vis = GameObject.CreatePrimitive(isAirdrop ? PrimitiveType.Cube : PrimitiveType.Cube);
            Destroy(vis.GetComponent<Collider>());
            vis.transform.SetParent(transform, false);
            _visual = vis.transform;

            Color c;
            if (isAirdrop)
            {
                _visual.localScale = new Vector3(1.5f, 1.3f, 1.5f);
                c = new Color(1f, 0.25f, 0.2f);
                GameObject beam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Destroy(beam.GetComponent<Collider>());
                beam.transform.SetParent(transform, false);
                beam.transform.localPosition = new Vector3(0f, 18f, 0f);
                beam.transform.localScale = new Vector3(0.35f, 18f, 0.35f);
                BRMaterials.ApplyRendererColor(beam.GetComponent<Renderer>(), new Color(1f, 0.85f, 0.15f), new Color(1f, 0.7f, 0.1f) * 1.4f);
            }
            else
            {
                switch (lootType)
                {
                    case LootType.Weapon:
                        _visual.localScale = new Vector3(0.95f, 0.35f, 0.42f);
                        c = WeaponStats.GetPreset(weaponType).accentColor;
                        break;
                    case LootType.Medkit:
                        _visual.localScale = new Vector3(0.55f, 0.42f, 0.55f);
                        c = new Color(0.18f, 0.95f, 0.42f);
                        break;
                    case LootType.Armor:
                        _visual.localScale = new Vector3(0.60f, 0.65f, 0.38f);
                        c = new Color(0.25f, 0.65f, 1f);
                        break;
                    case LootType.GlooWall:
                        _visual.localScale = new Vector3(0.55f, 0.55f, 0.55f);
                        c = new Color(0.25f, 0.92f, 1f);
                        break;
                    default:
                        _visual.localScale = new Vector3(0.50f, 0.36f, 0.42f);
                        c = new Color(1f, 0.78f, 0.18f);
                        break;
                }
            }

            BRMaterials.ApplyRendererColor(vis.GetComponent<Renderer>(), c, c * 0.85f);
            _phase = Random.Range(0f, 6.28f);
        }

        private void Update()
        {
            if (_visual == null || isAirdrop) return;
            _phase += Time.deltaTime * 2.6f;
            _visual.localPosition = new Vector3(0f, 0.45f + Mathf.Sin(_phase) * 0.12f, 0f);
            _visual.Rotate(0f, 95f * Time.deltaTime, 0f, Space.World);
        }
    }
}