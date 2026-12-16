using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace FarisCV3D.Editor
{
    /// <summary>
    /// Builds the whole 3D CV scene from the assets already in the project.
    /// Runs once automatically after the scripts first compile; run it again from
    /// the menu: Faris CV > Rebuild 3D CV Scene. Your CV asset is never overwritten.
    /// </summary>
    [InitializeOnLoad]
    public static class CVSceneBuilder
    {
        const string Root = "Assets/FarisCV3D";
        public const string ScenePath = Root + "/Scenes/FarisCV3D.unity";
        public const string DataPath = Root + "/Data/FarisZaidan_CV.asset";
        const string Gen = Root + "/Generated";

        const string NaturePrefabs = "Assets/SimpleNaturePack/Prefabs/";
        const string NatureTexture = "Assets/SimpleNaturePack/Textures/NaturePackLite_Texture_01.png";
        const string AnimalPrefab = "Assets/ithappy/Animals_FREE/Prefabs/Deer_001.prefab";
        const string SkyboxMaterial = "Assets/ithappy/Animals_FREE/Skyboxes/Skybox_5.mat";
        const string SkyboxTexture = "Assets/ithappy/Animals_FREE/Skyboxes/Skybox_Textures/Skybox_5.png";
        const string PixelSheet = "Assets/DEVNIK 2D/2D UI PIXEL BUTTONS/UI SIMPLE PIXEL UNSPLIT.png";

        const float StationRing = 13f;
        const float FlatRadius = 21f;
        const float IslandRadius = 31f;

        static CVSceneBuilder()
        {
            if (Application.isBatchMode || File.Exists(ScenePath)) return;
            if (SessionState.GetBool("FarisCV3D.AutoBuilt", false)) return;
            SessionState.SetBool("FarisCV3D.AutoBuilt", true);
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                Build(enterPlayMode: true);
            };
        }

        [MenuItem("Faris CV/Rebuild 3D CV Scene", priority = 0)]
        static void BuildFromMenu() => Build(false);

        [MenuItem("Faris CV/Edit CV Data", priority = 1)]
        static void SelectData()
        {
            var d = AssetDatabase.LoadAssetAtPath<CVData>(DataPath);
            if (d) { Selection.activeObject = d; EditorGUIUtility.PingObject(d); }
        }

        [MenuItem("Faris CV/Repair Asset Imports", priority = 40)]
        static void RepairImports()
        {
            // Re-imports the models the scene uses, in case an earlier import was cut short (for example by a full disk).
            var paths = new List<string> { AnimalPrefab.Replace("/Prefabs/", "/Meshes/").Replace(".prefab", ".fbx"), NatureTexture, PixelSheet };
            paths.AddRange(Directory.GetFiles("Assets/SimpleNaturePack/Models", "*.fbx").Select(p => p.Replace('\\', '/')));
            foreach (var p in paths)
                AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            Debug.Log("[FarisCV3D] Re-imported " + paths.Count + " assets.");
        }

        [MenuItem("Faris CV/Reset CV Data To Website Defaults", priority = 20)]
        static void ResetData()
        {
            var d = AssetDatabase.LoadAssetAtPath<CVData>(DataPath);
            if (!d) { LoadOrCreateData(); return; }
            if (!EditorUtility.DisplayDialog("Reset CV data?", "Replace every section in the CV asset with the defaults from fariszaidan.site? Your edits will be lost.", "Reset", "Cancel")) return;
            Undo.RecordObject(d, "Reset CV data");
            CVSeed.Fill(d);
            EditorUtility.SetDirty(d);
            AssetDatabase.SaveAssets();
        }

        // =====================================================================

        public static void Build(bool enterPlayMode)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            foreach (var f in new[] { "Data", "Scenes", "Generated", "Generated/Materials", "Generated/Meshes" })
                EnsureFolder(Root + "/" + f);

            var data = LoadOrCreateData();
            var mats = new Mats();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            SetupEnvironment();
            var island = BuildIsland(mats);
            var stations = BuildStations(data, mats);
            ScatterDecorations(mats, stations);
            var goat = BuildGoat(mats, stations.Count > 0 ? stations[0].transform.position : Vector3.forward);
            var cam = BuildCamera(goat.transform);
            BuildPostFx();

            // The UI module gets its default actions at runtime (CVGame.EnsureEventSystem); assigning them
            // here would embed a temporary actions asset in the scene that does not survive saving.
            var es = new GameObject("EventSystem", typeof(EventSystem));
            es.AddComponent<InputSystemUIInputModule>();

            var gameGo = new GameObject("CV Game");
            var game = gameGo.AddComponent<CVGame>();
            game.data = data;
            game.goat = goat;
            game.cameraFollow = cam;
            game.stations = stations;
            game.ringMaterial = mats.ring;
            game.markerMaterial = mats.marker;
            var sprites = AssetDatabase.LoadAllAssetsAtPath(PixelSheet).OfType<Sprite>().ToDictionary(s => s.name);
            game.pixelPanel = Pick(sprites, "BG_BAR2");
            game.pixelBar = Pick(sprites, "BAR1");
            game.pixelPill = Pick(sprites, "BAR4");
            game.pixelSquare = Pick(sprites, "EMPTY_1");

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuildSettings();
            PlayerSettings.companyName = "Faris Zaidan";
            PlayerSettings.productName = "Faris Zaidan - 3D CV";
            PlayerSettings.runInBackground = true;

            BakeEnvironmentLighting();
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            Selection.activeObject = data;
            Debug.Log($"[FarisCV3D] Scene built at {ScenePath}. Edit your CV in {DataPath} (menu: Faris CV > Edit CV Data).");

            if (enterPlayMode) EditorApplication.isPlaying = true;
        }

        static Sprite Pick(Dictionary<string, Sprite> sprites, string name)
        {
            if (sprites.TryGetValue(name, out var s)) return s;
            Debug.LogWarning($"[FarisCV3D] Pixel sprite '{name}' not found in {PixelSheet}.");
            return sprites.Values.FirstOrDefault();
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        static CVData LoadOrCreateData()
        {
            var d = AssetDatabase.LoadAssetAtPath<CVData>(DataPath);
            if (d) return d;
            EnsureFolder(Root + "/Data");
            d = ScriptableObject.CreateInstance<CVData>();
            CVSeed.Fill(d);
            AssetDatabase.CreateAsset(d, DataPath);
            AssetDatabase.SaveAssets();
            return d;
        }

        static void AddToBuildSettings()
        {
            var list = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
            list.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = list.ToArray();
        }

        // ============================================================ materials

        class Mats
        {
            public Material gold, nature, station, grass, dirt, marker, ring;

            public Mats()
            {
                var lit = Shader.Find("Universal Render Pipeline/Lit");
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(NatureTexture);

                gold = Make("CV_Gold", lit, m =>
                {
                    m.SetColor("_BaseColor", new Color(1f, 0.70f, 0.16f));
                    m.SetFloat("_Metallic", 1f);
                    m.SetFloat("_Smoothness", 0.68f);
                    Emission(m, new Color(0.38f, 0.2f, 0.02f));
                });
                nature = Make("CV_Nature", lit, m =>
                {
                    m.SetTexture("_BaseMap", tex);
                    m.mainTexture = tex;
                    m.SetColor("_BaseColor", Color.white);
                    m.SetFloat("_Metallic", 0f);
                    m.SetFloat("_Smoothness", 0.12f);
                });
                station = Make("CV_Nature_Highlight", lit, m =>
                {
                    m.SetTexture("_BaseMap", tex);
                    m.mainTexture = tex;
                    m.SetColor("_BaseColor", Color.white);
                    m.SetFloat("_Metallic", 0f);
                    m.SetFloat("_Smoothness", 0.15f);
                    Emission(m, Color.black);
                });
                grass = Make("CV_Grass", lit, m =>
                {
                    m.SetColor("_BaseColor", new Color32(0x86, 0xC0, 0x55, 0xFF));
                    m.SetFloat("_Metallic", 0f);
                    m.SetFloat("_Smoothness", 0.05f);
                });
                dirt = Make("CV_Dirt", lit, m =>
                {
                    m.SetColor("_BaseColor", new Color32(0x8E, 0x62, 0x42, 0xFF));
                    m.SetFloat("_Metallic", 0f);
                    m.SetFloat("_Smoothness", 0.05f);
                });
                marker = Make("CV_Marker", lit, m =>
                {
                    m.SetColor("_BaseColor", Color.white);
                    m.SetFloat("_Metallic", 0.2f);
                    m.SetFloat("_Smoothness", 0.7f);
                    Emission(m, Color.white);
                });
                ring = Make("CV_Ring", Shader.Find("Sprites/Default"), m => m.color = Color.white);
                AssetDatabase.SaveAssets();
            }

            static void Emission(Material m, Color c)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", c);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }

            static Material Make(string name, Shader shader, System.Action<Material> setup)
            {
                string path = $"{Gen}/Materials/{name}.mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (!m)
                {
                    m = new Material(shader) { name = name };
                    AssetDatabase.CreateAsset(m, path);
                }
                m.shader = shader;
                setup(m);
                EditorUtility.SetDirty(m);
                return m;
            }
        }

        // ========================================================= environment

        static void SetupEnvironment()
        {
            var sky = AssetDatabase.LoadAssetAtPath<Material>(SkyboxMaterial);
            RenderSettings.skybox = sky;
            RenderSettings.ambientMode = AmbientMode.Skybox;
            RenderSettings.ambientIntensity = 1.1f;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            RenderSettings.reflectionIntensity = 1f;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 45f;
            RenderSettings.fogEndDistance = 170f;
            RenderSettings.fogColor = HorizonColor();

            var sunGo = new GameObject("Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.95f, 0.86f);
            sun.intensity = 1.35f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.75f;
            sunGo.transform.rotation = Quaternion.Euler(42f, 55f, 0f);
            RenderSettings.sun = sun;
        }

        /// <summary>Average colour of the skybox around the horizon, used for fog.</summary>
        static Color HorizonColor()
        {
            var fallback = new Color(0.72f, 0.84f, 0.95f);
            try
            {
                var bytes = File.ReadAllBytes(SkyboxTexture);
                var t = new Texture2D(2, 2);
                if (!t.LoadImage(bytes)) return fallback;
                Color sum = Color.black;
                int n = 0;
                for (int y = (int)(t.height * 0.47f); y < t.height * 0.53f; y += 2)
                for (int x = 0; x < t.width; x += 8) { sum += t.GetPixel(x, y); n++; }
                Object.DestroyImmediate(t);
                return n > 0 ? sum / n : fallback;
            }
            catch { return fallback; }
        }

        static void BakeEnvironmentLighting()
        {
            string path = Gen + "/FarisCV3D_Lighting.lighting";
            var ls = AssetDatabase.LoadAssetAtPath<LightingSettings>(path);
            if (!ls)
            {
                ls = new LightingSettings { name = "FarisCV3D_Lighting" };
                AssetDatabase.CreateAsset(ls, path);
            }
            ls.bakedGI = false;
            ls.realtimeGI = false;
            Lightmapping.lightingSettings = ls;
            // Nothing is lightmapped; this only captures the skybox for ambient light and reflections,
            // which is what makes the gold look like metal.
            try { Lightmapping.Bake(); }
            catch (System.Exception e) { Debug.LogWarning("[FarisCV3D] Environment bake skipped: " + e.Message); }
        }

        // ============================================================== island

        static float TerrainHeight(float x, float z)
        {
            float r = Mathf.Sqrt(x * x + z * z);
            if (r <= FlatRadius) return 0f;
            float hills = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(FlatRadius, FlatRadius + 5f, r));
            float h = Mathf.PerlinNoise(x * 0.11f + 3.1f, z * 0.11f + 7.7f) * 1.8f * hills;
            float edge = Mathf.InverseLerp(IslandRadius - 3f, IslandRadius, r);
            return Mathf.Lerp(h, -0.5f, edge);
        }

        static GameObject BuildIsland(Mats mats)
        {
            const int rings = 13, seg = 60;
            var rng = new System.Random(11);
            float J() => (float)rng.NextDouble() - 0.5f;

            var grid = new Vector3[rings + 1][];
            for (int i = 1; i <= rings; i++)
            {
                grid[i] = new Vector3[seg];
                float r = IslandRadius * i / rings;
                for (int j = 0; j < seg; j++)
                {
                    float a = (j + (i % 2) * 0.5f + J() * 0.35f) / seg * Mathf.PI * 2f;
                    float rr = i == rings ? r + J() * 0.6f : r + J() * 0.9f;
                    float x = Mathf.Cos(a) * rr, z = Mathf.Sin(a) * rr;
                    grid[i][j] = new Vector3(x, TerrainHeight(x, z), z);
                }
            }

            var verts = new List<Vector3>();
            var top = new List<int>();
            var under = new List<int>();
            void Tri(List<int> sub, Vector3 a, Vector3 b, Vector3 c)
            {
                sub.Add(verts.Count); verts.Add(a);
                sub.Add(verts.Count); verts.Add(b);
                sub.Add(verts.Count); verts.Add(c);
            }

            // Top surface.
            for (int j = 0; j < seg; j++)
                Tri(top, Vector3.zero, grid[1][(j + 1) % seg], grid[1][j]);
            for (int i = 1; i < rings; i++)
            for (int j = 0; j < seg; j++)
            {
                int n = (j + 1) % seg;
                Vector3 a = grid[i][j], b = grid[i][n], c = grid[i + 1][n], d = grid[i + 1][j];
                Tri(top, a, b, c);
                Tri(top, a, c, d);
            }

            // Rocky underside so it reads as a floating island.
            float[] ur = { 0.96f, 0.82f, 0.6f, 0.34f };
            float[] uy = { -2.2f, -4.8f, -7.4f, -9.6f };
            var prev = grid[rings];
            for (int k = 0; k < ur.Length; k++)
            {
                var ring = new Vector3[seg];
                for (int j = 0; j < seg; j++)
                {
                    float a = (j + J() * 0.4f) / seg * Mathf.PI * 2f;
                    float rr = IslandRadius * ur[k] + J() * 2.2f;
                    ring[j] = new Vector3(Mathf.Cos(a) * rr, uy[k] + J() * 1.2f, Mathf.Sin(a) * rr);
                }
                for (int j = 0; j < seg; j++)
                {
                    int n = (j + 1) % seg;
                    Tri(under, prev[j], prev[n], ring[n]);
                    Tri(under, prev[j], ring[n], ring[j]);
                }
                prev = ring;
            }
            var bottom = new Vector3(0, -12f, 0);
            for (int j = 0; j < seg; j++)
                Tri(under, prev[j], prev[(j + 1) % seg], bottom);

            var mesh = new Mesh { name = "CV_Island", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(verts);
            mesh.subMeshCount = 2;
            mesh.SetTriangles(top, 0);
            mesh.SetTriangles(under, 1);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            string meshPath = Gen + "/Meshes/CV_Island.asset";
            AssetDatabase.DeleteAsset(meshPath);
            AssetDatabase.CreateAsset(mesh, meshPath);

            var go = new GameObject("Island (low poly)");
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = new[] { mats.grass, mats.dirt };
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            return go;
        }

        // ============================================================ stations

        static List<CVStation> BuildStations(CVData data, Mats mats)
        {
            var parent = new GameObject("CV Stops").transform;
            var list = new List<CVStation>();
            int n = data.sections.Count;
            string[] trees = { "Tree_02", "Tree_01", "Tree_04", "Tree_03", "Tree_05" };
            string[] rocks = { "Rock_03", "Rock_01", "Rock_05", "Rock_02", "Rock_04" };
            int ti = 0, ri = 0;

            for (int i = 0; i < n; i++)
            {
                var s = data.sections[i];
                float ang = (90f - i * 360f / n) * Mathf.Deg2Rad;
                var pos = new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang)) * StationRing;

                var root = new GameObject($"Stop {i + 1} - {s.title}");
                root.transform.SetParent(parent, false);
                root.transform.position = pos;
                var st = root.AddComponent<CVStation>();
                st.kind = s.station;
                st.sectionIndex = i;

                bool tree = s.station == StationKind.Tree;
                string prefab = tree ? trees[ti++ % trees.Length] : rocks[ri++ % rocks.Length];
                var model = Place(prefab, root.transform, Vector3.zero, Random.Range(0f, 360f),
                    tree ? 6.8f : 2.4f, !tree, mats.station);
                var b = WorldBounds(model);
                float footprint = Mathf.Max(b.extents.x, b.extents.z);

                st.modelRenderers = model.GetComponentsInChildren<Renderer>();
                st.blockRadius = tree ? 1.0f : Mathf.Clamp(footprint * 0.85f, 0.8f, 2.2f);
                st.approachDistance = st.blockRadius + (tree ? 1.7f : 1.5f);
                st.markerHeight = b.max.y + (tree ? 1.0f : 1.6f);

                var col = root.AddComponent<CapsuleCollider>();
                col.center = new Vector3(0, b.size.y * 0.5f, 0);
                col.height = b.size.y;
                col.radius = Mathf.Max(1f, footprint * 0.8f);
                list.Add(st);
            }
            return list;
        }

        /// <summary>Instantiates a nature prefab, scales it to <paramref name="size"/> (height, or largest side), swaps in URP materials.</summary>
        static GameObject Place(string prefabName, Transform parent, Vector3 pos, float yaw, float size, bool bySide, Material mat)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(NaturePrefabs + prefabName + ".prefab");
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;

            foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                r.sharedMaterials = Enumerable.Repeat(mat, r.sharedMaterials.Length).ToArray();

            var b = WorldBounds(go);
            float current = bySide ? Mathf.Max(b.size.x, b.size.y, b.size.z) : b.size.y;
            if (current > 0.0001f) go.transform.localScale = Vector3.one * (size / current);

            go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            go.transform.position = parent ? parent.TransformPoint(pos) : pos;
            // Sit on the ground: move so the lowest point touches y of the target.
            b = WorldBounds(go);
            go.transform.position += Vector3.up * ((parent ? parent.position.y : 0) + pos.y - b.min.y - 0.05f);
            return go;
        }

        static Bounds WorldBounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.one);
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        // ========================================================= decorations

        static void ScatterDecorations(Mats mats, List<CVStation> stations)
        {
            var parent = new GameObject("Scenery").transform;
            Random.InitState(2026);

            bool Free(Vector3 p, float clearance)
            {
                if (new Vector2(p.x, p.z).magnitude < 3.5f) return false;
                foreach (var s in stations)
                    if (Vector3.Distance(new Vector3(p.x, 0, p.z), s.transform.position) < s.approachDistance + clearance) return false;
                return true;
            }

            void Scatter(string[] names, int count, float rMin, float rMax, float sizeMin, float sizeMax, bool bySide, float clearance)
            {
                int placed = 0, tries = 0;
                while (placed < count && tries++ < count * 30)
                {
                    float a = Random.Range(0f, Mathf.PI * 2f);
                    float r = Mathf.Sqrt(Random.Range(rMin * rMin, rMax * rMax));
                    var p = new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
                    if (!Free(p, clearance)) continue;
                    p.y = TerrainHeight(p.x, p.z);
                    var holder = new GameObject(names[0]).transform;
                    holder.SetParent(parent, false);
                    holder.position = p;
                    var go = Place(names[Random.Range(0, names.Length)], holder, Vector3.zero, Random.Range(0f, 360f),
                        Random.Range(sizeMin, sizeMax), bySide, mats.nature);
                    holder.name = go.name;
                    placed++;
                }
            }

            string[] trees = { "Tree_01", "Tree_02", "Tree_03", "Tree_04", "Tree_05" };
            string[] rocks = { "Rock_01", "Rock_02", "Rock_03", "Rock_04", "Rock_05" };
            string[] bushes = { "Bush_01", "Bush_02", "Bush_03" };
            string[] grass = { "Grass_01", "Grass_02" };
            string[] flowers = { "Flowers_01", "Flowers_02" };
            string[] mushrooms = { "Mushroom_01", "Mushroom_02" };

            Scatter(trees, 16, 22f, 28.5f, 5f, 8f, false, 3f);
            Scatter(rocks, 9, 20f, 28f, 0.9f, 2.2f, true, 2f);
            Scatter(bushes, 18, 18.5f, 28f, 0.9f, 1.5f, false, 2f);
            Scatter(grass, 60, 4f, 28f, 0.35f, 0.6f, false, 0.6f);
            Scatter(flowers, 35, 4f, 27f, 0.35f, 0.6f, false, 0.6f);
            Scatter(mushrooms, 10, 6f, 26f, 0.3f, 0.5f, false, 1f);
            Scatter(new[] { "Stump_01" }, 3, 17f, 26f, 0.6f, 0.9f, false, 2f);
            Scatter(new[] { "Branch_01" }, 4, 8f, 26f, 1f, 1.4f, true, 1.5f);
        }

        // ================================================================ goat

        static GoatController BuildGoat(Mats mats, Vector3 lookAt)
        {
            var root = new GameObject("Golden Goat");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AnimalPrefab);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root.transform);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            model.name = "Model (Deer_001, gold)";

            // Strip the asset's own controller scripts and physics; GoatController drives it instead.
            for (int pass = 0; pass < 3; pass++)
                foreach (var mb in model.GetComponentsInChildren<MonoBehaviour>(true))
                    Object.DestroyImmediate(mb);
            foreach (var c in model.GetComponentsInChildren<CharacterController>(true)) Object.DestroyImmediate(c);
            foreach (var c in model.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            foreach (var rb in model.GetComponentsInChildren<Rigidbody>(true)) Object.DestroyImmediate(rb);

            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
                r.sharedMaterials = Enumerable.Repeat(mats.gold, r.sharedMaterials.Length).ToArray();

            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            var b = WorldBounds(model);
            if (b.size.y > 0.0001f) model.transform.localScale *= 2.1f / b.size.y;
            b = WorldBounds(model);
            model.transform.position += Vector3.up * -b.min.y;

            var anim = model.GetComponentInChildren<Animator>();
            if (anim)
            {
                anim.applyRootMotion = false;
                anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            }

            // A soft golden glow that follows the goat.
            var glow = new GameObject("Gold Glow").AddComponent<Light>();
            glow.transform.SetParent(root.transform, false);
            glow.transform.localPosition = new Vector3(0, 2.2f, -0.6f);
            glow.type = LightType.Point;
            glow.color = new Color(1f, 0.8f, 0.45f);
            glow.range = 5f;
            glow.intensity = 1.2f;
            glow.shadows = LightShadows.None;

            var dir = lookAt - root.transform.position;
            dir.y = 0;
            if (dir.sqrMagnitude > 0.01f) root.transform.rotation = Quaternion.LookRotation(dir);

            var gc = root.AddComponent<GoatController>();
            gc.worldRadius = FlatRadius - 1f;
            return gc;
        }

        // ============================================================== camera

        static CVCameraFollow BuildCamera(Transform target)
        {
            var go = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            go.tag = "MainCamera";
            var cam = go.GetComponent<Camera>();
            cam.fieldOfView = 50f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 400f;
            cam.clearFlags = CameraClearFlags.Skybox;
            var urp = cam.GetUniversalAdditionalCameraData();
            urp.renderPostProcessing = true;
            urp.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;

            var follow = go.AddComponent<CVCameraFollow>();
            follow.target = target;
            follow.yaw = target.eulerAngles.y + 15f;
            follow.pitch = 28f;
            follow.distance = 12f;

            var rot = Quaternion.Euler(follow.pitch, follow.yaw, 0);
            go.transform.SetPositionAndRotation(target.position + Vector3.up * follow.focusHeight - rot * Vector3.forward * follow.distance, rot);
            return follow;
        }

        static void BuildPostFx()
        {
            string path = Gen + "/CV_PostFX.asset";
            AssetDatabase.DeleteAsset(path);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);

            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(0.95f);
            bloom.intensity.Override(0.7f);
            bloom.scatter.Override(0.65f);
            var tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.Neutral);
            var color = profile.Add<ColorAdjustments>(true);
            color.postExposure.Override(0.15f);
            color.saturation.Override(10f);
            color.contrast.Override(6f);
            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.22f);
            vignette.smoothness.Override(0.5f);

            foreach (var c in profile.components)
            {
                c.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(c, profile);
            }
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();

            var go = new GameObject("Post FX");
            var vol = go.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = profile;
        }
    }
}
