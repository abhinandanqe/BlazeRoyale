using UnityEngine;

namespace BlazeRoyale
{
    public class BRIslandGenerator : MonoBehaviour
    {
        public Transform WorldRoot { get; private set; }

        private static readonly Vector2[] CompoundCenters =
        {
            new Vector2(0f, 44f),     // Peak Citadel
            new Vector2(0f, -44f),    // Clockwork Plaza
            new Vector2(-58f, 10f),   // Factory Hangar
            new Vector2(58f, -10f),   // Bimasakti Strip
            new Vector2(-68f, 68f),
            new Vector2(68f, 68f),
            new Vector2(-68f, -68f),
            new Vector2(68f, -68f)
        };

        public static float GetTerrainHeight(float x, float z)
        {
            float distCenter = Mathf.Sqrt(x * x + z * z);
            float islandMask = 1f - Mathf.SmoothStep(92f, 128f, distCenter);

            float h1 = Mathf.PerlinNoise((x + 400f) * 0.018f, (z + 400f) * 0.018f) * 10.5f;
            float h2 = Mathf.PerlinNoise((x + 900f) * 0.048f, (z + 900f) * 0.048f) * 2.4f;
            float baseH = (h1 + h2) * islandMask - (1f - islandMask) * 3.8f;

            // Central Peak elevation
            float peakDist = Vector2.Distance(new Vector2(x, z), new Vector2(0f, 44f));
            baseH += (1f - Mathf.SmoothStep(14f, 42f, peakDist)) * 5.2f;

            // Flatten roads gently
            float roadDist = Mathf.Min(Mathf.Abs(x), Mathf.Abs(z));
            float roadBlend = 1f - Mathf.SmoothStep(4.5f, 11f, roadDist);
            float roadH = Mathf.Lerp(baseH, Mathf.Clamp(baseH, 0.8f, 3.2f), roadBlend * 0.7f);

            // Flatten building compound pads cleanly
            float finalH = roadH;
            for (int i = 0; i < CompoundCenters.Length; i++)
            {
                float d = Vector2.Distance(new Vector2(x, z), CompoundCenters[i]);
                if (d < 24f)
                {
                    float padH = i == 0 ? 7.2f : 2.1f;
                    float w = 1f - Mathf.SmoothStep(13f, 24f, d);
                    finalH = Mathf.Lerp(finalH, padH, w);
                }
            }
            return finalH;
        }

        public void BuildIsland()
        {
            if (WorldRoot != null) Destroy(WorldRoot.gameObject);
            GameObject root = new GameObject("IslandWorld");
            WorldRoot = root.transform;

            SetupAtmosphere();
            BuildTerrainMesh();
            BuildOcean();

            // 1. Peak Citadel (2-story enterable fort)
            BuildEnterableHouse(new Vector3(0f, GetTerrainHeight(0f, 44f), 44f), new Color(0.76f, 0.56f, 0.42f), true);

            // 2. Clockwork Plaza (Tall landmark tower + cover)
            BuildClockTower(new Vector3(0f, GetTerrainHeight(0f, -44f), -44f));

            // 3. Factory Hangar (Industrial warehouse + shipping containers)
            BuildWarehouse(new Vector3(-58f, GetTerrainHeight(-58f, 10f), 10f));

            // 4. Bimasakti Strip (2-story tactical compound)
            BuildEnterableHouse(new Vector3(58f, GetTerrainHeight(58f, -10f), -10f), new Color(0.66f, 0.60f, 0.52f), true);

            // 5. Corner Military Outposts
            BuildWatchtower(new Vector3(-68f, GetTerrainHeight(-68f, 68f), 68f));
            BuildWatchtower(new Vector3(68f, GetTerrainHeight(68f, 68f), 68f));
            BuildWatchtower(new Vector3(-68f, GetTerrainHeight(-68f, -68f), -68f));
            BuildWatchtower(new Vector3(68f, GetTerrainHeight(68f, -68f), -68f));

            // 6. Drivable Battle Royale Jeeps along roads
            BRVehicle.Spawn(new Vector3(4.5f, GetTerrainHeight(4.5f, 14f) + 0.3f, 14f), 15f, new Color(0.22f, 0.38f, 0.24f));
            BRVehicle.Spawn(new Vector3(-22f, GetTerrainHeight(-22f, -4f) + 0.3f, -4f), 90f, new Color(0.82f, 0.48f, 0.14f));
            BRVehicle.Spawn(new Vector3(28f, GetTerrainHeight(28f, 4f) + 0.3f, 4f), -85f, new Color(0.18f, 0.35f, 0.62f));
            BRVehicle.Spawn(new Vector3(-4.5f, GetTerrainHeight(-4.5f, -20f) + 0.3f, -20f), 175f, new Color(0.68f, 0.18f, 0.16f));

            // 7. Realistic Trees, Rocks, Crates & Explosive Barrels seated on terrain height
            Random.InitState(77123);
            for (int i = 0; i < 64; i++)
            {
                Vector3 pos = RandomIslandPos(16f, 94f);
                if (pos.y > 0.35f) BuildRealisticTree(pos);
            }
            for (int i = 0; i < 42; i++)
            {
                Vector3 pos = RandomIslandPos(10f, 90f);
                if (pos.y > 0.25f) BuildCrateOrBoulder(pos, i % 2 == 0);
            }
            for (int i = 0; i < 18; i++)
            {
                Vector3 pos = RandomIslandPos(12f, 84f);
                if (pos.y > 0.25f) BuildExplosiveBarrel(pos);
            }

            // 8. Scatter Weapons, Vests, Medkits & Gloo Walls
            WeaponType[] weapons = { WeaponType.AssaultRifle, WeaponType.Shotgun, WeaponType.Sniper };
            for (int i = 0; i < 26; i++)
            {
                Vector3 p = RandomIslandPos(8f, 84f);
                if (p.y > 0.2f) BRLootPickup.Spawn(p + Vector3.up * 0.25f, LootType.Weapon, weapons[i % weapons.Length]);
            }
            for (int i = 0; i < 28; i++)
            {
                Vector3 p = RandomIslandPos(6f, 86f);
                if (p.y > 0.2f)
                {
                    LootType lt = (i % 4 == 0) ? LootType.Armor : (i % 4 == 1 ? LootType.GlooWall : (i % 4 == 2 ? LootType.Medkit : LootType.Ammo));
                    BRLootPickup.Spawn(p + Vector3.up * 0.25f, lt);
                }
            }
        }

        private void SetupAtmosphere()
        {
            Color horizonCol = new Color(0.62f, 0.78f, 0.92f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = horizonCol;
            RenderSettings.fogDensity = 0.0038f;
            RenderSettings.ambientLight = new Color(0.45f, 0.50f, 0.58f);

            Camera cam = Camera.main;
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = horizonCol;
                cam.farClipPlane = 450f;
            }

            // Glowing Sun Disc in sky
            GameObject sun = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(sun.GetComponent<Collider>());
            sun.name = "SunDisc";
            sun.transform.SetParent(WorldRoot, false);
            sun.transform.position = new Vector3(140f, 220f, 110f);
            sun.transform.localScale = Vector3.one * 24f;
            BRMaterials.ApplyRendererColor(sun.GetComponent<Renderer>(), new Color(1f, 0.96f, 0.85f), new Color(1f, 0.92f, 0.72f) * 2.2f);
        }

        private void BuildTerrainMesh()
        {
            int res = 104;
            float size = 260f;
            float half = size * 0.5f;

            Vector3[] verts = new Vector3[(res + 1) * (res + 1)];
            Vector2[] uvs = new Vector2[verts.Length];
            Color[] colors = new Color[verts.Length];

            for (int z = 0; z <= res; z++)
            {
                for (int x = 0; x <= res; x++)
                {
                    int idx = z * (res + 1) + x;
                    float wx = (x / (float)res) * size - half;
                    float wz = (z / (float)res) * size - half;
                    float wy = GetTerrainHeight(wx, wz);

                    verts[idx] = new Vector3(wx, wy, wz);
                    uvs[idx] = new Vector2(wx * 0.08f, wz * 0.08f);

                    // Natural biome blending: beach sand -> lush grass -> mountain rock -> asphalt road
                    bool onRoad = (Mathf.Abs(wx) < 3.8f && Mathf.Abs(wz) < 92f) || (Mathf.Abs(wz) < 3.8f && Mathf.Abs(wx) < 92f);
                    if (onRoad)
                    {
                        bool centerLine = (Mathf.Abs(wx) < 0.25f && Mathf.Abs(wz) % 6f < 3f) || (Mathf.Abs(wz) < 0.25f && Mathf.Abs(wx) % 6f < 3f);
                        colors[idx] = centerLine ? new Color(0.86f, 0.78f, 0.35f) : new Color(0.22f, 0.23f, 0.25f);
                    }
                    else if (wy < 0.55f)
                    {
                        colors[idx] = new Color(0.82f, 0.74f, 0.52f); // Warm beach sand
                    }
                    else if (wy > 6.2f)
                    {
                        colors[idx] = Color.Lerp(new Color(0.32f, 0.50f, 0.22f), new Color(0.46f, 0.44f, 0.40f), Mathf.Clamp01((wy - 6.2f) / 4f));
                    }
                    else
                    {
                        float patch = Mathf.PerlinNoise((wx + 50f) * 0.06f, (wz + 50f) * 0.06f);
                        colors[idx] = Color.Lerp(new Color(0.22f, 0.45f, 0.18f), new Color(0.32f, 0.52f, 0.22f), patch);
                    }
                }
            }

            int[] tris = new int[res * res * 6];
            int t = 0;
            for (int z = 0; z < res; z++)
            {
                for (int x = 0; x < res; x++)
                {
                    int a = z * (res + 1) + x;
                    int b = a + 1;
                    int c = a + (res + 1);
                    int d = c + 1;
                    tris[t++] = a; tris[t++] = c; tris[t++] = b;
                    tris[t++] = b; tris[t++] = c; tris[t++] = d;
                }
            }

            Mesh mesh = new Mesh();
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.colors = colors;
            mesh.triangles = tris;
            mesh.RecalculateNormals();

            GameObject terrainGo = new GameObject("IslandTerrain");
            terrainGo.transform.SetParent(WorldRoot, false);
            MeshFilter mf = terrainGo.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            MeshRenderer mr = terrainGo.AddComponent<MeshRenderer>();
            Texture2D groundTex = BRMaterials.GetProceduralTexture("grass", new Color(0.85f, 0.88f, 0.82f), new Color(0.68f, 0.72f, 0.65f), 14f, 128);
            mr.sharedMaterial = BRMaterials.MakeRealistic("terrain_mat", Color.white, groundTex, 0.12f, 1f, 1f, 1f);
            MeshCollider mc = terrainGo.AddComponent<MeshCollider>();
            mc.sharedMesh = mesh;
        }

        private void BuildOcean()
        {
            GameObject ocean = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ocean.name = "Ocean";
            ocean.transform.SetParent(WorldRoot, false);
            ocean.transform.position = new Vector3(0f, -0.55f, 0f);
            ocean.transform.localScale = new Vector3(680f, 0.6f, 680f);
            Texture2D waterTex = BRMaterials.GetProceduralTexture("water", new Color(0.10f, 0.42f, 0.68f), new Color(0.16f, 0.56f, 0.80f), 10f, 128);
            BRMaterials.ApplyTextured(ocean.GetComponent<Renderer>(), "ocean_mat", Color.white, waterTex, 0.82f, 22f, 22f);
        }

        private Vector3 RandomIslandPos(float minR, float maxR)
        {
            for (int t = 0; t < 15; t++)
            {
                float x = Random.Range(-maxR, maxR);
                float z = Random.Range(-maxR, maxR);
                if ((Mathf.Abs(x) > minR || Mathf.Abs(z) > minR) && Mathf.Abs(x) > 5.5f && Mathf.Abs(z) > 5.5f)
                {
                    float y = GetTerrainHeight(x, z);
                    return new Vector3(x, y, z);
                }
            }
            float fx = Random.Range(-maxR, maxR);
            float fz = Random.Range(-maxR, maxR);
            return new Vector3(fx, GetTerrainHeight(fx, fz), fz);
        }

        private void BuildEnterableHouse(Vector3 c, Color wallCol, bool twoStory)
        {
            Texture2D brickTex = BRMaterials.GetProceduralTexture("brick", wallCol, wallCol * 0.78f, 10f, 128);
            Texture2D concTex = BRMaterials.GetProceduralTexture("concrete", new Color(0.45f, 0.46f, 0.48f), new Color(0.36f, 0.37f, 0.39f), 10f, 128);

            // Ground floor slab
            CreateTexturedBox("Floor1", c + new Vector3(0f, 0.1f, 0f), new Vector3(16f, 0.3f, 16f), concTex, Color.white, 3f, 3f);

            // Walls with front doorway & side windows
            CreateTexturedBox("WallN", c + new Vector3(0f, 2.1f, 7.6f), new Vector3(16f, 4.0f, 0.6f), brickTex, Color.white, 3f, 1f);
            CreateTexturedBox("WallFrontL", c + new Vector3(-5.0f, 2.1f, -7.6f), new Vector3(6.0f, 4.0f, 0.6f), brickTex, Color.white, 1.5f, 1f);
            CreateTexturedBox("WallFrontR", c + new Vector3(5.0f, 2.1f, -7.6f), new Vector3(6.0f, 4.0f, 0.6f), brickTex, Color.white, 1.5f, 1f);
            CreateTexturedBox("WallFrontTop", c + new Vector3(0f, 3.45f, -7.6f), new Vector3(4.0f, 1.3f, 0.6f), brickTex, Color.white, 1f, 0.4f);

            // West & East walls with window gap
            CreateTexturedBox("WallWLow", c + new Vector3(-7.6f, 0.75f, 0f), new Vector3(0.6f, 1.3f, 15.2f), brickTex, Color.white, 3f, 0.5f);
            CreateTexturedBox("WallWTop", c + new Vector3(-7.6f, 3.45f, 0f), new Vector3(0.6f, 1.3f, 15.2f), brickTex, Color.white, 3f, 0.5f);
            CreateTexturedBox("WallELow", c + new Vector3(7.6f, 0.75f, 0f), new Vector3(0.6f, 1.3f, 15.2f), brickTex, Color.white, 3f, 0.5f);
            CreateTexturedBox("WallETop", c + new Vector3(7.6f, 3.45f, 0f), new Vector3(0.6f, 1.3f, 15.2f), brickTex, Color.white, 3f, 0.5f);

            if (twoStory)
            {
                // 2nd Floor / Roof Deck + Exterior Stair Ramp
                CreateTexturedBox("RoofDeck", c + new Vector3(0f, 4.2f, 0f), new Vector3(16.4f, 0.35f, 16.4f), concTex, Color.white, 3f, 3f);
                // Rooftop Parapet cover walls
                CreateTexturedBox("ParapetN", c + new Vector3(0f, 4.9f, 7.8f), new Vector3(16.4f, 1.1f, 0.45f), brickTex, Color.white, 3f, 0.4f);
                CreateTexturedBox("ParapetS", c + new Vector3(0f, 4.9f, -7.8f), new Vector3(16.4f, 1.1f, 0.45f), brickTex, Color.white, 3f, 0.4f);
                CreateTexturedBox("ParapetW", c + new Vector3(-7.8f, 4.9f, 0f), new Vector3(0.45f, 1.1f, 15.6f), brickTex, Color.white, 3f, 0.4f);

                GameObject ramp = CreateTexturedBox("StairRamp", c + new Vector3(9.8f, 2.1f, 0f), new Vector3(3.4f, 0.35f, 11.5f), concTex, Color.white, 1f, 3f);
                ramp.transform.rotation = Quaternion.Euler(21f, 0f, 0f);

                BRLootPickup.Spawn(c + new Vector3(0f, 4.7f, 0f), LootType.Weapon, WeaponType.Sniper);
                BRLootPickup.Spawn(c + new Vector3(-3f, 4.7f, 2f), LootType.GlooWall);
            }

            BRLootPickup.Spawn(c + new Vector3(-2.5f, 0.45f, 1.5f), LootType.Armor);
            BRLootPickup.Spawn(c + new Vector3(2.5f, 0.45f, -1.5f), LootType.Medkit);
        }

        private void BuildClockTower(Vector3 c)
        {
            Texture2D concTex = BRMaterials.GetProceduralTexture("concrete", new Color(0.55f, 0.54f, 0.50f), new Color(0.40f, 0.40f, 0.38f), 10f, 128);
            CreateTexturedBox("PlazaFloor", c + new Vector3(0f, 0.1f, 0f), new Vector3(16f, 0.3f, 16f), concTex, Color.white, 3f, 3f);
            CreateTexturedBox("TowerShaft", c + new Vector3(0f, 6.5f, 0f), new Vector3(5.2f, 13f, 5.2f), concTex, Color.white, 1f, 3f);
            CreateTexturedBox("TowerCap", c + new Vector3(0f, 13.4f, 0f), new Vector3(6.4f, 1.1f, 6.4f), concTex, new Color(0.48f, 0.25f, 0.18f), 1f, 1f);
            // Sandbag covers around plaza
            CreateBox("Sandbag1", c + new Vector3(-5.8f, 0.7f, 4f), new Vector3(3.2f, 1.2f, 1.0f), new Color(0.62f, 0.54f, 0.36f), Color.black);
            CreateBox("Sandbag2", c + new Vector3(5.8f, 0.7f, -4f), new Vector3(3.2f, 1.2f, 1.0f), new Color(0.62f, 0.54f, 0.36f), Color.black);
            BRLootPickup.Spawn(c + new Vector3(4f, 0.45f, 4f), LootType.Weapon, WeaponType.AssaultRifle);
        }

        private void BuildWarehouse(Vector3 c)
        {
            Texture2D metalTex = BRMaterials.GetProceduralTexture("concrete", new Color(0.32f, 0.38f, 0.45f), new Color(0.24f, 0.28f, 0.34f), 14f, 128);
            CreateTexturedBox("HangarFloor", c + new Vector3(0f, 0.1f, 0f), new Vector3(22f, 0.3f, 26f), metalTex, Color.white, 4f, 4f);
            CreateTexturedBox("HangarW", c + new Vector3(-10.5f, 3.2f, 0f), new Vector3(0.7f, 6.4f, 26f), metalTex, Color.white, 4f, 1f);
            CreateTexturedBox("HangarE", c + new Vector3(10.5f, 3.2f, 0f), new Vector3(0.7f, 6.4f, 26f), metalTex, Color.white, 4f, 1f);
            CreateTexturedBox("HangarRoof", c + new Vector3(0f, 6.4f, 0f), new Vector3(22.4f, 0.45f, 26.4f), metalTex, new Color(0.85f, 0.85f, 0.85f), 4f, 4f);
            CreateBox("ContainerRed", c + new Vector3(-3.8f, 1.5f, 4f), new Vector3(3.0f, 2.8f, 7.2f), new Color(0.78f, 0.24f, 0.16f), Color.black);
            CreateBox("ContainerBlue", c + new Vector3(4.0f, 1.5f, -4f), new Vector3(3.0f, 2.8f, 7.2f), new Color(0.18f, 0.44f, 0.72f), Color.black);
            BRLootPickup.Spawn(c + new Vector3(0f, 0.45f, 0f), LootType.Weapon, WeaponType.Shotgun);
            BRLootPickup.Spawn(c + new Vector3(0f, 0.45f, 3.2f), LootType.GlooWall);
        }

        private void BuildWatchtower(Vector3 c)
        {
            Texture2D woodTex = BRMaterials.GetProceduralTexture("wood", new Color(0.54f, 0.38f, 0.22f), new Color(0.38f, 0.26f, 0.14f), 8f, 128);
            CreateTexturedBox("Post1", c + new Vector3(-2.1f, 2.2f, -2.1f), new Vector3(0.45f, 4.4f, 0.45f), woodTex, Color.white, 1f, 2f);
            CreateTexturedBox("Post2", c + new Vector3(2.1f, 2.2f, -2.1f), new Vector3(0.45f, 4.4f, 0.45f), woodTex, Color.white, 1f, 2f);
            CreateTexturedBox("Post3", c + new Vector3(-2.1f, 2.2f, 2.1f), new Vector3(0.45f, 4.4f, 0.45f), woodTex, Color.white, 1f, 2f);
            CreateTexturedBox("Post4", c + new Vector3(2.1f, 2.2f, 2.1f), new Vector3(0.45f, 4.4f, 0.45f), woodTex, Color.white, 1f, 2f);
            CreateTexturedBox("Deck", c + new Vector3(0f, 4.4f, 0f), new Vector3(5.4f, 0.35f, 5.4f), woodTex, Color.white, 2f, 2f);
            GameObject ramp = CreateTexturedBox("TowerRamp", c + new Vector3(4.5f, 2.2f, 0f), new Vector3(2.2f, 0.35f, 9.2f), woodTex, Color.white, 1f, 3f);
            ramp.transform.rotation = Quaternion.Euler(28f, 0f, 0f);
            BRLootPickup.Spawn(c + new Vector3(0f, 4.8f, 0f), LootType.Armor);
        }

        private void BuildRealisticTree(Vector3 pos)
        {
            GameObject trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            trunk.name = "TreeTrunk";
            trunk.transform.SetParent(WorldRoot, false);
            trunk.transform.position = pos + new Vector3(0f, 2.3f, 0f);
            float w = Random.Range(0.55f, 0.85f);
            trunk.transform.localScale = new Vector3(w, 2.5f, w);
            Texture2D bark = BRMaterials.GetProceduralTexture("wood", new Color(0.36f, 0.24f, 0.14f), new Color(0.24f, 0.15f, 0.08f), 10f, 64);
            BRMaterials.ApplyTextured(trunk.GetComponent<Renderer>(), "bark_mat", Color.white, bark, 0.08f, 1f, 3f);

            // Multi-layered lush foliage clusters
            Vector3[] offsets = { new Vector3(0f, 1.0f, 0f), new Vector3(0.75f, 0.85f, 0.4f), new Vector3(-0.7f, 0.9f, -0.45f), new Vector3(0f, 1.45f, 0f) };
            float[] radii = { 3.6f, 2.6f, 2.7f, 2.4f };
            for (int i = 0; i < offsets.Length; i++)
            {
                GameObject leaf = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(leaf.GetComponent<Collider>());
                leaf.transform.SetParent(trunk.transform, false);
                leaf.transform.localPosition = offsets[i];
                leaf.transform.localScale = new Vector3(radii[i], radii[i] * 0.68f, radii[i]);
                BRMaterials.ApplyRendererColor(leaf.GetComponent<Renderer>(), new Color(0.14f, 0.42f + i * 0.03f, 0.16f), Color.black, 0f, "tree_leaf_" + i);
            }
        }

        private void BuildCrateOrBoulder(Vector3 pos, bool isCrate)
        {
            if (isCrate)
            {
                float s = Random.Range(1.3f, 2.1f);
                Texture2D woodTex = BRMaterials.GetProceduralTexture("wood", new Color(0.60f, 0.42f, 0.22f), new Color(0.42f, 0.28f, 0.14f), 6f, 64);
                CreateTexturedBox("SupplyCrate", pos + new Vector3(0f, s * 0.45f, 0f), new Vector3(s, s, s), woodTex, Color.white, 1f, 1f);
            }
            else
            {
                GameObject rock = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                rock.name = "Boulder";
                rock.transform.SetParent(WorldRoot, false);
                float sx = Random.Range(2.4f, 4.4f);
                float sy = Random.Range(1.4f, 2.4f);
                rock.transform.position = pos + new Vector3(0f, sy * 0.35f, 0f);
                rock.transform.localScale = new Vector3(sx, sy, sx * 0.85f);
                rock.transform.rotation = Quaternion.Euler(Random.Range(-8f, 8f), Random.Range(0f, 360f), Random.Range(-8f, 8f));
                BRMaterials.ApplyRendererColor(rock.GetComponent<Renderer>(), new Color(0.44f, 0.45f, 0.47f), Color.black, 0f, "boulder");
            }
        }

        private void BuildExplosiveBarrel(Vector3 pos)
        {
            GameObject barrel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            barrel.name = "ExplosiveBarrel";
            barrel.transform.SetParent(WorldRoot, false);
            barrel.transform.position = pos + new Vector3(0f, 0.82f, 0f);
            barrel.transform.localScale = new Vector3(0.90f, 0.82f, 0.90f);
            BRMaterials.ApplyRendererColor(barrel.GetComponent<Renderer>(), new Color(0.86f, 0.14f, 0.10f), new Color(0.25f, 0.02f, 0.02f));
            barrel.AddComponent<BRExplosiveBarrel>();
        }

        private GameObject CreateBox(string name, Vector3 pos, Vector3 scale, Color baseCol, Color emitCol)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(WorldRoot, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            BRMaterials.ApplyRendererColor(go.GetComponent<Renderer>(), baseCol, emitCol);
            return go;
        }

        private GameObject CreateTexturedBox(string name, Vector3 pos, Vector3 scale, Texture2D tex, Color tint, float tileX, float tileY)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(WorldRoot, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            BRMaterials.ApplyTextured(go.GetComponent<Renderer>(), $"tex_{name}_{tex.GetInstanceID()}", tint, tex, 0.22f, tileX, tileY);
            return go;
        }
    }
}