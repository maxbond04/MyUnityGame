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
        private const string PrefabFolder = "Assets/_Project/Prefabs/Chunks";
        private const string MaterialFolder = "Assets/_Project/Art/Materials";

        private enum Kind { Blocker, Car, Train }

        private struct Item
        {
            public Kind Kind;
            public int Lane; // -1, 0, 1
            public float Z;  // position of the front face (the one facing the player) inside the chunk
        }

        private struct Layout
        {
            public string Name;
            public int Difficulty;
            public Item[] Items;
        }

        private static Item I(Kind kind, int lane, float z) => new Item { Kind = kind, Lane = lane, Z = z };

        private static Layout L(string name, int difficulty, params Item[] items)
            => new Layout { Name = name, Difficulty = difficulty, Items = items };

        [MenuItem("Tools/Track/Create Sample Chunks")]
        public static void CreateSampleChunks()
        {
            EnsureFolder(PrefabFolder);
            EnsureFolder(MaterialFolder);

            Material floorMat = GetMaterial("Track_Floor", new Color(0.25f, 0.27f, 0.30f));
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
            Layout[] layouts =
            {
                L("Chunk_Empty", 0),
                L("Chunk_A", 1, I(Kind.Blocker, 0, 14)),
                L("Chunk_B", 1, I(Kind.Blocker, -1, 10), I(Kind.Blocker, 1, 22)),
                L("Chunk_C", 2, I(Kind.Car, 0, 6), I(Kind.Blocker, -1, 22), I(Kind.Blocker, 1, 22)),
                L("Chunk_D", 2, I(Kind.Car, -1, 6), I(Kind.Car, 1, 14)),
                L("Chunk_E", 3, I(Kind.Train, 0, 22), I(Kind.Blocker, -1, 16)),
            };

            foreach (Layout layout in layouts)
                BuildChunk(layout, floorMat, obstacleMats);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"Created {layouts.Length} sample chunks in {PrefabFolder}");
        }

        private static void BuildChunk(Layout layout, Material floorMat, Material[] obstacleMats)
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

        private static Material GetMaterial(string name, Color color)
        {
            string path = $"{MaterialFolder}/{name}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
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