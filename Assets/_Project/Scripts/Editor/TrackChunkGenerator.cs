using System.IO;
using UnityEditor;
using UnityEngine;
using Game.Gameplay;

namespace Game.EditorTools
{
    public static class TrackChunkGenerator
    {
        private const float ChunkLength = 30f;
        private const float TrackWidth = 10f;
        private const float LaneDistance = 3f;
        private const float ObstacleWidth = 2.4f;
        private const float BlockerHeight = 0.8f;
        private const float WagonHeight = 3f;
        private const float WagonLength = 8f;
        private const float FrontTriggerDepth = 0.4f;
        private const float CoinHeight = 1f;   // centre height of ground coins = centre of the player capsule
        private const float CoinSpacing = 2f;
        private const float ArcHalfSpan = 4f;
        private const float ArcRise = 1.2f;
        private const string PrefabFolder = "Assets/_Project/Prefabs/Chunks";
        private const string EffectsFolder = "Assets/_Project/Prefabs";
        private const string MaterialFolder = "Assets/_Project/Art/Materials";

        private enum Kind { Blocker, Car, Train }

        private struct Item
        {
            public Kind Kind;
            public int Lane; // -1, 0, 1
            public float Z;  // position of the front face (the one facing the player) inside the chunk
        }

        private struct CoinGroup
        {
            public bool IsArc;
            public int Lane;
            public float From; // line: start z; arc: centre z
            public float To;   // line: end z
        }

        private struct Layout
        {
            public string Name;
            public int Difficulty;
            public Item[] Items;
            public CoinGroup[] Coins;
        }

        private static readonly Item[] NoItems = new Item[0];

        private static Item I(Kind kind, int lane, float z) => new Item { Kind = kind, Lane = lane, Z = z };

        private static CoinGroup Line(int lane, float from, float to)
            => new CoinGroup { Lane = lane, From = from, To = to };

        private static CoinGroup Arc(int lane, float centerZ)
            => new CoinGroup { IsArc = true, Lane = lane, From = centerZ };

        private static Layout L(string name, int difficulty, Item[] items, params CoinGroup[] coins)
            => new Layout { Name = name, Difficulty = difficulty, Items = items, Coins = coins };

        [MenuItem("Tools/Track/Create Sample Chunks")]
        public static void CreateSampleChunks()
        {
            EnsureFolder(PrefabFolder);
            EnsureFolder(MaterialFolder);

            Material floorMat = GetMaterial("Track_Floor", new Color(0.25f, 0.27f, 0.30f));
            Material coinMat = GetMaterial("Track_Coin", new Color(1f, 0.8f, 0.1f));
            // Same order as the Kind enum: Blocker, Car, Train
            Material[] obstacleMats =
            {
                GetMaterial("Track_Obstacle", new Color(0.9f, 0.3f, 0.2f)),
                GetMaterial("Track_Car", new Color(0.2f, 0.5f, 0.55f)),
                GetMaterial("Track_Train", new Color(0.95f, 0.8f, 0.2f)),
            };

            // Fairness rules used by every layout:
            // - static items stay between z = 6 and z = 24, so neighbouring chunks never stack obstacles in one lane
            // - every row leaves at least one lane free of cars and trains
            // - rows are at least 8 m apart
            // - in a train chunk, other items start at z >= 16 (after the point where the player dodges the train)
            // Coins: straight lines only in lanes that are free of obstacles, arcs over blockers.
            Layout[] layouts =
            {
                L("Chunk_Empty", 0, NoItems,
                    Line(0, 4, 26)),
                L("Chunk_A", 1, new[] { I(Kind.Blocker, 0, 14) },
                    Arc(0, 14.5f), Line(1, 4, 26)),
                L("Chunk_B", 1, new[] { I(Kind.Blocker, -1, 10), I(Kind.Blocker, 1, 22) },
                    Arc(-1, 10.5f), Arc(1, 22.5f), Line(0, 4, 26)),
                L("Chunk_C", 2, new[] { I(Kind.Car, 0, 6), I(Kind.Blocker, -1, 22), I(Kind.Blocker, 1, 22) },
                    Line(0, 16, 28), Arc(-1, 22.5f), Arc(1, 22.5f)),
                L("Chunk_D", 2, new[] { I(Kind.Car, -1, 6), I(Kind.Car, 1, 14) },
                    Line(0, 2, 28)),
                L("Chunk_E", 3, new[] { I(Kind.Train, 0, 22), I(Kind.Blocker, -1, 16) },
                    Line(1, 4, 28), Arc(-1, 16.5f)),
            };

            foreach (Layout layout in layouts)
                BuildChunk(layout, floorMat, obstacleMats, coinMat);

            CreateCoinSplashPrefab();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"Created {layouts.Length} sample chunks in {PrefabFolder} and the CoinSplash prefab in {EffectsFolder}");
        }

        private static void BuildChunk(Layout layout, Material floorMat, Material[] obstacleMats, Material coinMat)
        {
            var root = new GameObject(layout.Name);

            var chunk = root.AddComponent<TrackChunk>();
            var so = new SerializedObject(chunk);
            so.FindProperty("length").floatValue = ChunkLength;
            so.FindProperty("difficulty").intValue = layout.Difficulty;
            so.ApplyModifiedPropertiesWithoutUndo();

            // Chunk origin is its start edge: the floor spans z = 0 .. ChunkLength
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Floor";
            floor.transform.SetParent(root.transform, false);
            floor.transform.localPosition = new Vector3(0f, -0.1f, ChunkLength / 2f);
            floor.transform.localScale = new Vector3(TrackWidth, 0.2f, ChunkLength);
            floor.GetComponent<Renderer>().sharedMaterial = floorMat;

            foreach (Item item in layout.Items)
                BuildItem(root.transform, item, obstacleMats[(int)item.Kind]);

            foreach (CoinGroup group in layout.Coins)
                BuildCoinGroup(root.transform, group, coinMat);

            PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabFolder}/{layout.Name}.prefab");
            Object.DestroyImmediate(root);
        }

        private static void BuildItem(Transform chunkRoot, Item item, Material material)
        {
            Vector3 size = item.Kind == Kind.Blocker
                ? new Vector3(ObstacleWidth, BlockerHeight, 1f)
                : new Vector3(ObstacleWidth, WagonHeight, WagonLength);

            var root = new GameObject(item.Kind.ToString());
            root.transform.SetParent(chunkRoot, false);
            root.transform.localPosition = new Vector3(item.Lane * LaneDistance, 0f, item.Z);

            // Solid body: its front face is at local z = 0 and it extends along +Z
            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "Body";
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = new Vector3(0f, size.y / 2f, size.z / 2f);
            body.transform.localScale = size;
            body.GetComponent<Renderer>().sharedMaterial = material;

            // Frontal trigger: a thin slab just in front of the front face, same width and height as the body
            var front = new GameObject("FrontTrigger");
            front.transform.SetParent(root.transform, false);
            var trigger = front.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = new Vector3(size.x, size.y, FrontTriggerDepth);
            trigger.center = new Vector3(0f, size.y / 2f, -0.1f);
            front.AddComponent<ObstacleHit>();

            if (item.Kind == Kind.Train)
            {
                // A moving collider needs a kinematic Rigidbody
                var rb = root.AddComponent<Rigidbody>();
                rb.isKinematic = true;
                rb.useGravity = false;
                root.AddComponent<MovingObstacle>();
            }
        }

        private static void BuildCoinGroup(Transform chunkRoot, CoinGroup group, Material coinMat)
        {
            float x = group.Lane * LaneDistance;

            if (group.IsArc)
            {
                // Five coins over the barrier: the arc follows the shape of a jump
                for (int k = -2; k <= 2; k++)
                {
                    float dz = k * ArcHalfSpan / 2f;
                    float t = dz / ArcHalfSpan;
                    float y = CoinHeight + ArcRise * (1f - t * t);
                    BuildCoin(chunkRoot, new Vector3(x, y, group.From + dz), coinMat);
                }
            }
            else
            {
                int count = Mathf.FloorToInt((group.To - group.From) / CoinSpacing + 0.001f) + 1;
                for (int i = 0; i < count; i++)
                    BuildCoin(chunkRoot, new Vector3(x, CoinHeight, group.From + i * CoinSpacing), coinMat);
            }
        }

        private static void BuildCoin(Transform chunkRoot, Vector3 localPosition, Material material)
        {
            var coin = new GameObject("Coin");
            coin.transform.SetParent(chunkRoot, false);
            coin.transform.localPosition = localPosition;

            var trigger = coin.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = 0.5f;
            coin.AddComponent<Coin>();

            // A flat disc whose face looks along Z; the coin root spins around Y
            GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            visual.name = "Visual";
            visual.transform.SetParent(coin.transform, false);
            visual.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            visual.transform.localScale = new Vector3(0.7f, 0.06f, 0.7f);
            Object.DestroyImmediate(visual.GetComponent<Collider>());
            visual.GetComponent<Renderer>().sharedMaterial = material;
        }

        private static void CreateCoinSplashPrefab()
        {
            var go = new GameObject("CoinSplash");
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = 0.5f;
            main.startLifetime = 0.45f;
            main.startSpeed = 3.5f;
            main.startSize = 0.18f;
            main.startColor = new Color(1f, 0.85f, 0.2f);
            main.gravityModifier = 0.5f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)12) });

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.15f;

            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = GetMaterial(
                "Coin_Splash", new Color(1f, 0.85f, 0.2f),
                "Universal Render Pipeline/Particles/Unlit", "Particles/Standard Unlit", "Sprites/Default");

            PrefabUtility.SaveAsPrefabAsset(go, $"{EffectsFolder}/CoinSplash.prefab");
            Object.DestroyImmediate(go);
        }

        private static Material GetMaterial(string name, Color color, params string[] shaderNames)
        {
            string path = $"{MaterialFolder}/{name}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;

            Shader shader = null;
            if (shaderNames != null)
            {
                foreach (string shaderName in shaderNames)
                {
                    shader = Shader.Find(shaderName);
                    if (shader != null) break;
                }
            }
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");

            var material = new Material(shader) { color = color };
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}