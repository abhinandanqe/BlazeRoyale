using UnityEngine;

namespace BlazeRoyale
{
    public class BRIslandGenerator : MonoBehaviour
    {
        public Transform WorldRoot { get; private set; }

        public void BuildIsland()
        {
            if (WorldRoot != null) Destroy(WorldRoot.gameObject);
            GameObject root = new GameObject("IslandWorld");
            WorldRoot = root.transform;

            // Ocean surrounding island
            CreateBox("Ocean", new Vector3(0f, -1.6f, 0f), new Vector3(520f, 1f, 520f),
                new Color(0.05f, 0.28f, 0.55f), new Color(0.02f, 0.14f, 0.30f), 0.12f);

            // Sand beach base
            CreateBox("BeachBase", new Vector3(0f, -0.7f, 0f), new Vector3(236f, 1f, 236f),
                new Color(0.76f, 0.68f, 0.48f), Color.black);

            // Main green Battle Royale island ground
            CreateBox("IslandGrass", new Vector3(0f, -0.48f, 0f), new Vector3(205f, 1f, 205f),
                new Color(0.24f, 0.44f, 0.22f), Color.black, 0.03f);

            // Crossroad asphalt strips
            CreateBox("RoadNS", new Vector3(0f, -0.42f, 0f), new Vector3(8f, 0.9f, 195f),
                new Color(0.18f, 0.19f, 0.22f), Color.black);
            CreateBox("RoadEW", new Vector3(0f, -0.42f, 0f), new Vector3(195f, 0.9f, 8f),
                new Color(0.18f, 0.19f, 0.22f), Color.black);

            // 1. Peak Citadel (Center North)
            BuildCompound(new Vector3(0f, 0f, 38f), new Color(0.74f, 0.48f, 0.32f), true);

            // 2. Clockwork Plaza (Center South)
            BuildTowerCompound(new Vector3(0f, 0f, -42f), new Color(0.65f, 0.62f, 0.56f));

            // 3. Factory Hangar (West)
            BuildWarehouse(new Vector3(-56f, 0f, 8f), new Color(0.32f, 0.38f, 0.46f));

            // 4. Bimasakti Strip (East)
            BuildCompound(new Vector3(56f, 0f, -6f), new Color(0.58f, 0.50f, 0.42f), false);

            // 5. Outposts in 4 corners
            BuildWatchtower(new Vector3(-68f, 0f, 68f));
            BuildWatchtower(new Vector3(68f, 0f, 68f));
            BuildWatchtower(new Vector3(-68f, 0f, -68f));
            BuildWatchtower(new Vector3(68f, 0f, -68f));

            // Scatter Trees, Rocks, Cover Crates & Explosive Red Barrels
            Random.InitState(42069);
            for (int i = 0; i < 48; i++)
            {
                Vector3 pos = RandomIslandPos(16f, 92f);
                BuildTree(pos);
            }
            for (int i = 0; i < 36; i++)
            {
                Vector3 pos = RandomIslandPos(10f, 88f);
                BuildCrateOrRock(pos, i % 2 == 0);
            }
            for (int i = 0; i < 16; i++)
            {
                Vector3 pos = RandomIslandPos(12f, 82f);
                BuildExplosiveBarrel(pos);
            }

            // Scatter Loot across island
            WeaponType[] weapons = { WeaponType.AssaultRifle, WeaponType.Shotgun, WeaponType.Sniper };
            for (int i = 0; i < 24; i++)
            {
                Vector3 p = RandomIslandPos(8f, 82f) + Vector3.up * 0.25f;
                BRLootPickup.Spawn(p, LootType.Weapon, weapons[i % weapons.Length]);
            }
            for (int i = 0; i < 26; i++)
            {
                Vector3 p = RandomIslandPos(6f, 85f) + Vector3.up * 0.25f;
                LootType lt = (i % 4 == 0) ? LootType.Armor : (i % 4 == 1 ? LootType.GlooWall : (i % 4 == 2 ? LootType.Medkit : LootType.Ammo));
                BRLootPickup.Spawn(p, lt);
            }
        }

        private Vector3 RandomIslandPos(float minR, float maxR)
        {
            for (int t = 0; t < 12; t++)
            {
                float x = Random.Range(-maxR, maxR);
                float z = Random.Range(-maxR, maxR);
                if (Mathf.Abs(x) > minR || Mathf.Abs(z) > minR)
                    return new Vector3(x, 0f, z);
            }
            return new Vector3(Random.Range(-maxR, maxR), 0f, Random.Range(-maxR, maxR));
        }

        private void BuildCompound(Vector3 c, Color wallCol, bool hasRoofAccess)
        {
            CreateBox("Floor", c + new Vector3(0f, 0.05f, 0f), new Vector3(18f, 0.2f, 18f), new Color(0.42f, 0.42f, 0.45f), Color.black);
            CreateBox("WallN", c + new Vector3(0f, 2.2f, 8.6f), new Vector3(18f, 4.4f, 0.7f), wallCol, Color.black);
            CreateBox("WallW", c + new Vector3(-8.6f, 2.2f, 0f), new Vector3(0.7f, 4.4f, 18f), wallCol, Color.black);
            CreateBox("WallE", c + new Vector3(8.6f, 2.2f, 0f), new Vector3(0.7f, 4.4f, 18f), wallCol, Color.black);
            CreateBox("WallSL", c + new Vector3(-5.5f, 2.2f, -8.6f), new Vector3(7f, 4.4f, 0.7f), wallCol, Color.black);
            CreateBox("WallSR", c + new Vector3(5.5f, 2.2f, -8.6f), new Vector3(7f, 4.4f, 0.7f), wallCol, Color.black);

            if (hasRoofAccess)
            {
                CreateBox("Roof", c + new Vector3(0f, 4.5f, 0f), new Vector3(18.4f, 0.4f, 18.4f), new Color(0.35f, 0.36f, 0.4f), Color.black);
                GameObject ramp = CreateBox("Ramp", c + new Vector3(11.2f, 2.2f, 0f), new Vector3(4f, 0.4f, 12f), new Color(0.55f, 0.42f, 0.28f), Color.black);
                ramp.transform.rotation = Quaternion.Euler(22f, 0f, 0f);
                BRLootPickup.Spawn(c + new Vector3(0f, 5.0f, 0f), LootType.Weapon, WeaponType.Sniper);
            }

            BRLootPickup.Spawn(c + new Vector3(-3f, 0.3f, 2f), LootType.Armor);
            BRLootPickup.Spawn(c + new Vector3(3f, 0.3f, -1f), LootType.Medkit);
        }

        private void BuildTowerCompound(Vector3 c, Color col)
        {
            CreateBox("PlazaBase", c + new Vector3(0f, 0.1f, 0f), new Vector3(14f, 0.3f, 14f), new Color(0.35f, 0.35f, 0.38f), Color.black);
            CreateBox("TowerCore", c + new Vector3(0f, 5.5f, 0f), new Vector3(5.5f, 11f, 5.5f), col, new Color(0.15f, 0.12f, 0.08f));
            CreateBox("Cover1", c + new Vector3(-6f, 0.8f, 4f), new Vector3(3.2f, 1.6f, 1.1f), new Color(0.45f, 0.38f, 0.28f), Color.black);
            CreateBox("Cover2", c + new Vector3(6f, 0.8f, -4f), new Vector3(3.2f, 1.6f, 1.1f), new Color(0.45f, 0.38f, 0.28f), Color.black);
            BRLootPickup.Spawn(c + new Vector3(4.5f, 0.35f, 4.5f), LootType.Weapon, WeaponType.AssaultRifle);
        }

        private void BuildWarehouse(Vector3 c, Color col)
        {
            CreateBox("HangarFloor", c + new Vector3(0f, 0.06f, 0f), new Vector3(22f, 0.2f, 26f), new Color(0.28f, 0.30f, 0.33f), Color.black);
            CreateBox("HangarW", c + new Vector3(-10.5f, 3f, 0f), new Vector3(0.8f, 6f, 26f), col, Color.black);
            CreateBox("HangarE", c + new Vector3(10.5f, 3f, 0f), new Vector3(0.8f, 6f, 26f), col, Color.black);
            CreateBox("HangarRoof", c + new Vector3(0f, 6.1f, 0f), new Vector3(22.2f, 0.5f, 26.2f), new Color(0.24f, 0.27f, 0.32f), Color.black);
            CreateBox("ContainerA", c + new Vector3(-3.5f, 1.4f, 4f), new Vector3(3.2f, 2.8f, 7f), new Color(0.82f, 0.32f, 0.18f), Color.black);
            CreateBox("ContainerB", c + new Vector3(4.0f, 1.4f, -4f), new Vector3(3.2f, 2.8f, 7f), new Color(0.18f, 0.48f, 0.78f), Color.black);
            BRLootPickup.Spawn(c + new Vector3(0f, 0.35f, 0f), LootType.Weapon, WeaponType.Shotgun);
            BRLootPickup.Spawn(c + new Vector3(0f, 0.35f, 3f), LootType.GlooWall);
        }

        private void BuildWatchtower(Vector3 c)
        {
            CreateBox("PostL1", c + new Vector3(-2f, 2.2f, -2f), new Vector3(0.5f, 4.4f, 0.5f), new Color(0.45f, 0.32f, 0.2f), Color.black);
            CreateBox("PostR1", c + new Vector3(2f, 2.2f, -2f), new Vector3(0.5f, 4.4f, 0.5f), new Color(0.45f, 0.32f, 0.2f), Color.black);
            CreateBox("PostL2", c + new Vector3(-2f, 2.2f, 2f), new Vector3(0.5f, 4.4f, 0.5f), new Color(0.45f, 0.32f, 0.2f), Color.black);
            CreateBox("PostR2", c + new Vector3(2f, 2.2f, 2f), new Vector3(0.5f, 4.4f, 0.5f), new Color(0.45f, 0.32f, 0.2f), Color.black);
            CreateBox("Deck", c + new Vector3(0f, 4.4f, 0f), new Vector3(5.2f, 0.4f, 5.2f), new Color(0.55f, 0.42f, 0.28f), Color.black);
            GameObject ramp = CreateBox("TowerRamp", c + new Vector3(4.5f, 2.2f, 0f), new Vector3(2.2f, 0.35f, 9f), new Color(0.52f, 0.40f, 0.26f), Color.black);
            ramp.transform.rotation = Quaternion.Euler(28f, 0f, 0f);
            BRLootPickup.Spawn(c + new Vector3(0f, 4.8f, 0f), LootType.Armor);
        }

        private void BuildTree(Vector3 pos)
        {
            GameObject trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            trunk.name = "TreeTrunk";
            trunk.transform.SetParent(WorldRoot, false);
            trunk.transform.position = pos + new Vector3(0f, 2.1f, 0f);
            trunk.transform.localScale = new Vector3(0.75f, 2.1f, 0.75f);
            BRMaterials.ApplyRendererColor(trunk.GetComponent<Renderer>(), new Color(0.42f, 0.26f, 0.14f), Color.black, 0f, "tree_trunk");

            GameObject leaves = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(leaves.GetComponent<Collider>());
            leaves.name = "TreeCanopy";
            leaves.transform.SetParent(trunk.transform, false);
            leaves.transform.localPosition = new Vector3(0f, 1.15f, 0f);
            leaves.transform.localScale = new Vector3(4.8f, 2.2f, 4.8f);
            BRMaterials.ApplyRendererColor(leaves.GetComponent<Renderer>(), new Color(0.16f, 0.48f, 0.20f), Color.black, 0f, "tree_leaf");
        }

        private void BuildCrateOrRock(Vector3 pos, bool isCrate)
        {
            if (isCrate)
            {
                float s = Random.Range(1.4f, 2.3f);
                CreateBox("Crate", pos + new Vector3(0f, s * 0.5f, 0f), new Vector3(s, s, s),
                    new Color(0.62f, 0.44f, 0.24f), Color.black);
            }
            else
            {
                GameObject rock = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                rock.name = "Boulder";
                rock.transform.SetParent(WorldRoot, false);
                float sx = Random.Range(2.2f, 4.2f);
                float sy = Random.Range(1.5f, 2.6f);
                rock.transform.position = pos + new Vector3(0f, sy * 0.35f, 0f);
                rock.transform.localScale = new Vector3(sx, sy, sx * 0.9f);
                BRMaterials.ApplyRendererColor(rock.GetComponent<Renderer>(), new Color(0.42f, 0.44f, 0.48f), Color.black, 0f, "boulder");
            }
        }

        private void BuildExplosiveBarrel(Vector3 pos)
        {
            GameObject barrel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            barrel.name = "ExplosiveBarrel";
            barrel.transform.SetParent(WorldRoot, false);
            barrel.transform.position = pos + new Vector3(0f, 0.85f, 0f);
            barrel.transform.localScale = new Vector3(0.95f, 0.85f, 0.95f);
            BRMaterials.ApplyRendererColor(barrel.GetComponent<Renderer>(), new Color(0.92f, 0.16f, 0.12f), new Color(0.65f, 0.08f, 0.05f));
            barrel.AddComponent<BRExplosiveBarrel>();
        }

        private GameObject CreateBox(string name, Vector3 pos, Vector3 scale, Color baseCol, Color emitCol, float grid = 0f)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(WorldRoot, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            BRMaterials.ApplyRendererColor(go.GetComponent<Renderer>(), baseCol, emitCol, grid);
            return go;
        }
    }
}