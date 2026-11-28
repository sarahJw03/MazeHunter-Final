using System.Collections.Generic;
using System.Linq;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace MazeHunter.EditorTools
{
    /// <summary>Part 5 of the builder: maze generation and the four scenes.</summary>
    public static partial class MazeHunterBuilder
    {
        /// <summary>Everything that makes one level harder than the previous one.</summary>
        struct LevelConfig
        {
            public int number, cellsX, cellsY, seed, keys, coins, enemies;
            public float braid, patrolSpeed, chaseSpeed, sightRange, hearingRange, loseTargetTime, searchDuration;
            public int safeRadius;   // patrol routes stay at least this many tiles (walking distance) away from the start
            public string next;
        }

        static readonly LevelConfig[] Levels =
        {
            new LevelConfig { number = 1, cellsX = 6, cellsY = 6, seed = 11, keys = 3, coins = 25, enemies = 2, braid = 0.25f, safeRadius = 12,
                patrolSpeed = 2.0f, chaseSpeed = 3.6f, sightRange = 6f, hearingRange = 0f, loseTargetTime = 1.5f, searchDuration = 2f, next = SceneNames.Level2 },
            new LevelConfig { number = 2, cellsX = 8, cellsY = 8, seed = 23, keys = 4, coins = 35, enemies = 4, braid = 0.35f, safeRadius = 9,
                patrolSpeed = 2.6f, chaseSpeed = 4.6f, sightRange = 8f, hearingRange = 2.5f, loseTargetTime = 2.5f, searchDuration = 3f, next = SceneNames.Level3 },
            new LevelConfig { number = 3, cellsX = 10, cellsY = 10, seed = 37, keys = 5, coins = 45, enemies = 6, braid = 0.45f, safeRadius = 7,
                patrolSpeed = 3.2f, chaseSpeed = 5.4f, sightRange = 10f, hearingRange = 4f, loseTargetTime = 3.5f, searchDuration = 4f, next = "" },
        };

        static VolumeProfile postProfile;

        // ================================================================== MAZE GENERATION

        /// <summary>A grid of tiles: true = wall. Cells are the odd tiles, walls sit between them.</summary>
        class Maze
        {
            public int width, height;
            public bool[,] wall;
            public bool Open(int x, int y) => x >= 0 && y >= 0 && x < width && y < height && !wall[x, y];
        }

        static readonly Vector2Int[] Dirs = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };

        /// <summary>Recursive backtracker ("depth-first") maze, then some dead ends are opened (braid) so there are loops to escape enemies.</summary>
        static Maze GenerateMaze(int cellsX, int cellsY, int seed, float braid)
        {
            System.Random rnd = new System.Random(seed);
            Maze m = new Maze { width = cellsX * 2 + 1, height = cellsY * 2 + 1 };
            m.wall = new bool[m.width, m.height];
            for (int x = 0; x < m.width; x++)
                for (int y = 0; y < m.height; y++)
                    m.wall[x, y] = true;

            bool[,] visited = new bool[cellsX, cellsY];
            Stack<Vector2Int> stack = new Stack<Vector2Int>();
            visited[0, 0] = true;
            m.wall[1, 1] = false;
            stack.Push(Vector2Int.zero);

            while (stack.Count > 0)
            {
                Vector2Int c = stack.Peek();
                List<Vector2Int> options = new List<Vector2Int>();
                foreach (Vector2Int d in Dirs)
                {
                    Vector2Int n = c + d;
                    if (n.x >= 0 && n.y >= 0 && n.x < cellsX && n.y < cellsY && !visited[n.x, n.y]) options.Add(d);
                }
                if (options.Count == 0)
                {
                    stack.Pop();
                    continue;
                }
                Vector2Int dir = options[rnd.Next(options.Count)];
                Vector2Int next = c + dir;
                m.wall[c.x * 2 + 1 + dir.x, c.y * 2 + 1 + dir.y] = false;
                m.wall[next.x * 2 + 1, next.y * 2 + 1] = false;
                visited[next.x, next.y] = true;
                stack.Push(next);
            }

            // Braid: open some dead ends.
            for (int cx = 0; cx < cellsX; cx++)
            {
                for (int cy = 0; cy < cellsY; cy++)
                {
                    int tx = cx * 2 + 1, ty = cy * 2 + 1;
                    int openSides = Dirs.Count(d => m.Open(tx + d.x, ty + d.y));
                    if (openSides != 1 || rnd.NextDouble() > braid) continue;
                    List<Vector2Int> closed = Dirs.Where(d =>
                    {
                        int nx = cx + d.x, ny = cy + d.y;
                        return nx >= 0 && ny >= 0 && nx < cellsX && ny < cellsY && m.wall[tx + d.x, ty + d.y];
                    }).ToList();
                    if (closed.Count == 0) continue;
                    Vector2Int pick = closed[rnd.Next(closed.Count)];
                    m.wall[tx + pick.x, ty + pick.y] = false;
                }
            }
            return m;
        }

        static int[,] Distances(Maze m, Vector2Int from)
        {
            int[,] dist = new int[m.width, m.height];
            for (int x = 0; x < m.width; x++)
                for (int y = 0; y < m.height; y++)
                    dist[x, y] = -1;
            Queue<Vector2Int> q = new Queue<Vector2Int>();
            dist[from.x, from.y] = 0;
            q.Enqueue(from);
            while (q.Count > 0)
            {
                Vector2Int c = q.Dequeue();
                foreach (Vector2Int d in Dirs)
                {
                    Vector2Int n = c + d;
                    if (!m.Open(n.x, n.y) || dist[n.x, n.y] >= 0) continue;
                    dist[n.x, n.y] = dist[c.x, c.y] + 1;
                    q.Enqueue(n);
                }
            }
            return dist;
        }

        static Vector3 TileToWorld(int x, int y) => new Vector3(x * Tile, 0f, y * Tile);
        static Vector3 TileToWorld(Vector2Int t) => TileToWorld(t.x, t.y);

        /// <summary>Floor + walls. Neighbouring wall tiles are merged into long blocks to keep the object count low.</summary>
        static GameObject BuildMazeGeometry(Maze m, Material floorMat, string name)
        {
            GameObject root = new GameObject(name);

            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Floor";
            floor.transform.SetParent(root.transform, false);
            floor.transform.localPosition = new Vector3((m.width - 1) * Tile / 2f, -0.05f, (m.height - 1) * Tile / 2f);
            floor.transform.localScale = new Vector3(m.width * Tile, 0.1f, m.height * Tile);
            floor.GetComponent<Renderer>().sharedMaterial = floorMat;
            GameObjectUtility.SetStaticEditorFlags(floor, StaticEditorFlags.BatchingStatic);

            GameObject walls = new GameObject("Walls");
            walls.transform.SetParent(root.transform, false);
            bool[,] used = new bool[m.width, m.height];

            // Horizontal runs of 2+ tiles.
            for (int y = 0; y < m.height; y++)
            {
                int x = 0;
                while (x < m.width)
                {
                    if (!m.wall[x, y]) { x++; continue; }
                    int start = x;
                    while (x < m.width && m.wall[x, y]) x++;
                    int end = x - 1;
                    if (end > start)
                    {
                        for (int i = start; i <= end; i++) used[i, y] = true;
                        WallBlock(walls.transform, start, end, y, y);
                    }
                }
            }
            // Remaining single tiles merged vertically.
            for (int x = 0; x < m.width; x++)
            {
                int y = 0;
                while (y < m.height)
                {
                    if (!m.wall[x, y] || used[x, y]) { y++; continue; }
                    int start = y;
                    while (y < m.height && m.wall[x, y] && !used[x, y]) y++;
                    WallBlock(walls.transform, x, x, start, y - 1);
                }
            }
            return root;
        }

        static void WallBlock(Transform parent, int x0, int x1, int y0, int y1)
        {
            GameObject w = GameObject.CreatePrimitive(PrimitiveType.Cube);
            w.name = "Wall";
            w.layer = WallLayer;
            w.transform.SetParent(parent, false);
            w.transform.localPosition = new Vector3((x0 + x1) / 2f * Tile, WallHeight / 2f, (y0 + y1) / 2f * Tile);
            w.transform.localScale = new Vector3((x1 - x0 + 1) * Tile, WallHeight, (y1 - y0 + 1) * Tile);
            w.GetComponent<Renderer>().sharedMaterial = matWall;
            GameObjectUtility.SetStaticEditorFlags(w, StaticEditorFlags.BatchingStatic);
        }

        // ================================================================== SHARED SCENE PIECES

        static void SetupLighting(Color background)
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.36f, 0.39f, 0.47f);
            RenderSettings.fog = false;

            GameObject sun = new GameObject("Directional Light");
            Light light = sun.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.1f;
            light.color = new Color(1f, 0.96f, 0.9f);
            light.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(55f, -35f, 0f);

            if (postProfile == null) postProfile = BuildPostProfile();
            GameObject volumeGo = new GameObject("Global Volume");
            Volume volume = volumeGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = postProfile;
        }

        static VolumeProfile BuildPostProfile()
        {
            string path = $"{DataDir}/PostProcessing.asset";
            VolumeProfile profile = ScriptableObject.CreateInstance<VolumeProfile>();
            WriteAsset(profile, path);
            Bloom bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(0.9f);
            bloom.intensity.Override(0.7f);
            Vignette vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.28f);
            foreach (VolumeComponent c in profile.components) AssetDatabase.AddObjectToAsset(c, profile);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        static Camera CreateCamera(Vector3 position, Vector3 euler, Color background)
        {
            GameObject go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            Camera cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = background;
            cam.fieldOfView = 50f;
            cam.farClipPlane = 200f;
            go.AddComponent<AudioListener>();
            go.transform.position = position;
            go.transform.eulerAngles = euler;
            UniversalAdditionalCameraData data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            return cam;
        }

        static GameObject Spawn(GameObject prefab, Vector3 position, Transform parent)
        {
            GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            return go;
        }

        static void SaveScene(Scene scene, string sceneName)
        {
            EditorSceneManager.SaveScene(scene, ScenePath(sceneName));
        }

        // ================================================================== MAIN MENU

        static void BuildMainMenuScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Color bg = new Color(0.05f, 0.06f, 0.1f);
            SetupLighting(bg);

            // Decorative maze in the background.
            Maze deco = GenerateMaze(7, 5, 3, 0.3f);
            GameObject backdrop = BuildMazeGeometry(deco, matFloor[0], "BackdropMaze");
            Vector3 centre = new Vector3((deco.width - 1) * Tile / 2f, 0f, (deco.height - 1) * Tile / 2f);
            GameObject props = new GameObject("Props");
            int[] coinTiles = { 1, 3, 5, 7, 9, 11, 13 };
            foreach (int x in coinTiles) Spawn(prefabCoin, TileToWorld(x, 5), props.transform);
            Spawn(prefabKey, TileToWorld(3, 1), props.transform);
            Spawn(prefabKey, TileToWorld(11, 9), props.transform);
            CreateCamera(centre + new Vector3(0f, 22f, -16f), new Vector3(55f, 0f, 0f), bg);

            Canvas canvas = NewCanvas("MenuCanvas", 0);
            Transform c = canvas.transform;
            MainMenuController menu = canvas.gameObject.AddComponent<MainMenuController>();

            Text(c, "Title", "MAZE HUNTER", 130, new Vector2(0.5f, 1f), new Vector2(0f, -60f), new Vector2(1400f, 170f), TextAlignmentOptions.Center, Gold, FontStyles.Bold);
            Text(c, "Subtitle", "Collect the keys. Avoid the hunters. Escape the maze.", 36, new Vector2(0.5f, 1f), new Vector2(0f, -225f), new Vector2(1400f, 60f));

            // Main panel
            RectTransform mainPanel = NewRect("MainPanel", c);
            Place(mainPanel, new Vector2(0.5f, 0.5f), new Vector2(0f, -110f), new Vector2(520f, 600f));
            mainPanel.pivot = new Vector2(0.5f, 0.5f);
            mainPanel.anchoredPosition = new Vector2(0f, -110f);
            Image mainBg = mainPanel.gameObject.AddComponent<Image>();
            mainBg.sprite = panelSprite; mainBg.type = Image.Type.Sliced; mainBg.color = PanelColor;
            Vector2 btn = new Vector2(400f, 86f);
            Btn(mainPanel, "Start Game", new Vector2(0f, 220f), btn, menu, nameof(MainMenuController.StartGame), GoodColor);
            Btn(mainPanel, "How to Play", new Vector2(0f, 115f), btn, menu, nameof(MainMenuController.ShowHowToPlay));
            Btn(mainPanel, "Settings", new Vector2(0f, 10f), btn, menu, nameof(MainMenuController.ShowSettings));
            Btn(mainPanel, "Credits", new Vector2(0f, -95f), btn, menu, nameof(MainMenuController.ShowCredits));
            Btn(mainPanel, "Exit Game", new Vector2(0f, -200f), btn, menu, nameof(MainMenuController.ExitGame), DangerColor);

            // How to play
            GameObject how = Modal(c, "HowToPlayPanel", new Vector2(1300f, 860f), out RectTransform howBox);
            Text(howBox, "Title", "How to Play", 64, new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(1200f, 80f), TextAlignmentOptions.Center, Gold, FontStyles.Bold);
            Text(howBox, "Body",
                "<b>Goal</b>\nCollect every key in the maze. When all keys are collected the exit door opens. Walk through it to finish the level. There are 3 levels and each one is bigger and more dangerous.\n\n" +
                "<b>Enemies</b>\nEnemies patrol the corridors. When one sees you it turns bright red and chases you. If it touches you, you lose a life and go back to the start. With no lives left the game is over.\n\n" +
                "<b>Coins and abilities</b>\nCoins are saved between levels. Open the shop with <b>B</b> and spend coins to unlock abilities, then use them with keys <b>1-4</b>. Every ability needs time to recharge, so choose the right moment.\n" +
                "1 Speed Boost (10)   2 Extra Life (20)   3 Freeze Enemies (30)   4 Eliminate Enemy (40)\n\n" +
                "<b>Controls</b>\nWASD / Arrow keys: move     1-4: use ability     B or Tab: ability shop     Esc or P: pause",
                29, new Vector2(0.5f, 1f), new Vector2(0f, -120f), new Vector2(1180f, 600f), TextAlignmentOptions.TopLeft);
            Btn(howBox, "Back", new Vector2(0f, -360f), new Vector2(320f, 80f), menu, nameof(MainMenuController.ShowMain));

            // Settings
            GameObject settings = BuildSettingsWindow(c, menu, nameof(MainMenuController.ShowMain));

            // Credits
            GameObject credits = Modal(c, "CreditsPanel", new Vector2(1100f, 700f), out RectTransform creditsBox);
            Text(creditsBox, "Title", "Credits", 64, new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(1000f, 80f), TextAlignmentOptions.Center, Gold, FontStyles.Bold);
            Text(creditsBox, "Body",
                "<b>Maze Hunter</b>\nUnity 3D course project\n\n" +
                "<b>Developed by:</b>\n\n\n" +
                "All 3D models, materials, icons, sound effects and music were created for this project inside Unity.\n" +
                "Font: Liberation Sans (TextMesh Pro, SIL Open Font License).\nMade with Unity 6, Universal Render Pipeline and AI Navigation.",
                30, new Vector2(0.5f, 1f), new Vector2(0f, -120f), new Vector2(1000f, 440f), TextAlignmentOptions.Top);
            Btn(creditsBox, "Back", new Vector2(0f, -270f), new Vector2(320f, 80f), menu, nameof(MainMenuController.ShowMain));

            Set(menu, "mainPanel", mainPanel.gameObject);
            Set(menu, "howToPlayPanel", how);
            Set(menu, "settingsPanel", settings);
            Set(menu, "creditsPanel", credits);

            how.SetActive(false);
            settings.SetActive(false);
            credits.SetActive(false);

            CreateEventSystem();
            SaveScene(scene, SceneNames.MainMenu);
        }

        // ================================================================== LEVELS

        static void BuildLevelScene(LevelConfig cfg)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Color bg = new Color(0.04f, 0.05f, 0.08f);
            SetupLighting(bg);

            Maze maze = GenerateMaze(cfg.cellsX, cfg.cellsY, cfg.seed, cfg.braid);
            Vector2Int spawnTile = new Vector2Int(1, 1);
            Vector2Int doorTile = new Vector2Int(maze.width - 2, maze.height - 1);
            maze.wall[doorTile.x, doorTile.y] = false;              // gap in the outer wall for the door

            Material floorMat = matFloor[cfg.number - 1];
            floorMat.SetTextureScale("_BaseMap", new Vector2(maze.width / 2f, maze.height / 2f));
            EditorUtility.SetDirty(floorMat);
            GameObject mazeRoot = BuildMazeGeometry(maze, floorMat, "Maze");

            // ---- NavMesh: baked from the floor and wall colliders only.
            NavMeshSurface surface = mazeRoot.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.BuildNavMesh();
            string navPath = $"{ScenesDir}/Level{cfg.number}_NavMesh.asset";
            WriteAsset(surface.navMeshData, navPath);
            EditorUtility.SetDirty(surface);

            System.Random rnd = new System.Random(cfg.seed * 7 + 1);
            int[,] fromSpawn = Distances(maze, spawnTile);
            List<Vector2Int> cells = new List<Vector2Int>();
            for (int x = 1; x < maze.width; x += 2)
                for (int y = 1; y < maze.height; y += 2)
                    cells.Add(new Vector2Int(x, y));
            HashSet<Vector2Int> taken = new HashSet<Vector2Int> { spawnTile, doorTile, doorTile + Vector2Int.down };

            // ---- Door
            GameObject door = Spawn(prefabDoor, TileToWorld(doorTile), null);
            door.name = "ExitDoor";

            // ---- Player
            GameObject spawnPoint = new GameObject("PlayerSpawn");
            spawnPoint.transform.position = TileToWorld(spawnTile) + Vector3.up * 0.1f;
            GameObject player = Spawn(prefabPlayer, spawnPoint.transform.position, null);
            player.name = "Player";

            // ---- Keys: far away dead ends first, spread over the maze.
            GameObject keysRoot = new GameObject("Keys");
            List<Vector2Int> keyCandidates = cells.Where(c => c != spawnTile).OrderByDescending(c =>
                fromSpawn[c.x, c.y] + (Dirs.Count(d => maze.Open(c.x + d.x, c.y + d.y)) == 1 ? 40 : 0)).ToList();
            List<Vector2Int> keys = PickSpread(keyCandidates, cfg.keys, maze.width / 2 + 1, taken);
            foreach (Vector2Int k in keys) Spawn(prefabKey, TileToWorld(k), keysRoot.transform);

            // ---- Enemies with patrol routes away from the spawn.
            GameObject enemiesRoot = new GameObject("Enemies");
            GameObject waypointsRoot = new GameObject("Waypoints");
            List<Vector2Int> enemyCandidates = cells.Where(c => fromSpawn[c.x, c.y] >= cfg.safeRadius + 4).OrderBy(c => rnd.Next()).ToList();
            List<Vector2Int> enemyTiles = PickSpread(enemyCandidates, cfg.enemies, 5, taken);
            for (int e = 0; e < enemyTiles.Count; e++)
            {
                Vector2Int start = enemyTiles[e];
                int[,] fromEnemy = Distances(maze, start);
                List<Vector2Int> routeOptions = cells.Where(c =>
                    fromEnemy[c.x, c.y] >= 6 && fromEnemy[c.x, c.y] <= 18 && fromSpawn[c.x, c.y] >= cfg.safeRadius).OrderBy(c => rnd.Next()).Take(3).ToList();
                List<Transform> route = new List<Transform>();
                GameObject wpStart = new GameObject($"Enemy{e + 1}_WP0");
                wpStart.transform.SetParent(waypointsRoot.transform, false);
                wpStart.transform.position = TileToWorld(start);
                route.Add(wpStart.transform);
                for (int r = 0; r < routeOptions.Count; r++)
                {
                    GameObject wp = new GameObject($"Enemy{e + 1}_WP{r + 1}");
                    wp.transform.SetParent(waypointsRoot.transform, false);
                    wp.transform.position = TileToWorld(routeOptions[r]);
                    route.Add(wp.transform);
                }

                GameObject enemy = Spawn(prefabEnemy, TileToWorld(start), enemiesRoot.transform);
                enemy.name = $"Enemy{e + 1}";
                EnemyAI ai = enemy.GetComponent<EnemyAI>();
                SetArray(ai, "waypoints", route.Cast<Object>().ToArray());
                Set(ai, "patrolSpeed", cfg.patrolSpeed);
                Set(ai, "chaseSpeed", cfg.chaseSpeed);
                Set(ai, "sightRange", cfg.sightRange);
                Set(ai, "hearingRange", cfg.hearingRange);
                Set(ai, "loseTargetTime", cfg.loseTargetTime);
                Set(ai, "searchDuration", cfg.searchDuration);
                NavMeshAgent agent = enemy.GetComponent<NavMeshAgent>();
                agent.speed = cfg.patrolSpeed;
            }

            // ---- Coins spread over all open tiles.
            GameObject coinsRoot = new GameObject("Coins");
            List<Vector2Int> open = new List<Vector2Int>();
            for (int x = 0; x < maze.width; x++)
                for (int y = 0; y < maze.height; y++)
                    if (maze.Open(x, y) && fromSpawn[x, y] >= 2) open.Add(new Vector2Int(x, y));
            List<Vector2Int> coinTiles = PickSpread(open.OrderBy(c => rnd.Next()).ToList(), cfg.coins, 2, taken);
            foreach (Vector2Int t in coinTiles) Spawn(prefabCoin, TileToWorld(t), coinsRoot.transform);

            // ---- Level manager
            GameObject managerGo = new GameObject("LevelManager");
            LevelManager level = managerGo.AddComponent<LevelManager>();
            SetInt(level, "levelNumber", cfg.number);
            Set(level, "nextSceneName", cfg.next);
            Set(level, "exitDoor", door.GetComponent<ExitDoor>());
            Set(level, "playerSpawn", spawnPoint.transform);

            // ---- Camera
            Camera cam = CreateCamera(player.transform.position + new Vector3(0f, 20f, -6f), new Vector3(73f, 0f, 0f), bg);
            CameraFollow follow = cam.gameObject.AddComponent<CameraFollow>();
            Set(follow, "target", player.transform);

            // ---- UI
            BuildHud(cfg, player);
            BuildGameplayMenus(player);
            CreateEventSystem();

            SaveScene(scene, cfg.number == 1 ? SceneNames.Level1 : cfg.number == 2 ? SceneNames.Level2 : SceneNames.Level3);
        }

        /// <summary>Takes items from the ordered list, skipping ones too close to items already chosen.</summary>
        static List<Vector2Int> PickSpread(List<Vector2Int> ordered, int count, int minDistance, HashSet<Vector2Int> taken)
        {
            List<Vector2Int> result = new List<Vector2Int>();
            for (int pass = minDistance; pass >= 0 && result.Count < count; pass--)
            {
                foreach (Vector2Int c in ordered)
                {
                    if (result.Count >= count) break;
                    if (taken.Contains(c)) continue;
                    if (result.Any(r => Mathf.Abs(r.x - c.x) + Mathf.Abs(r.y - c.y) < pass)) continue;
                    result.Add(c);
                    taken.Add(c);
                }
            }
            return result;
        }

        // ================================================================== HUD

        static void BuildHud(LevelConfig cfg, GameObject player)
        {
            Canvas canvas = NewCanvas("HUD", 0);
            Transform c = canvas.transform;
            HUDController hud = canvas.gameObject.AddComponent<HUDController>();

            // Stats box (top left)
            Image stats = Img(c, "Stats", panelSprite, new Color(0.05f, 0.07f, 0.12f, 0.75f), new Vector2(0f, 1f), new Vector2(30f, -30f), new Vector2(330f, 200f), true);
            Img(stats.transform, "CoinIcon", iconCoin, Color.white, new Vector2(0f, 1f), new Vector2(20f, -15f), new Vector2(52f, 52f));
            TextMeshProUGUI coins = Text(stats.transform, "Coins", "0", 40, new Vector2(0f, 1f), new Vector2(90f, -15f), new Vector2(220f, 52f), TextAlignmentOptions.Left, Gold, FontStyles.Bold);
            Img(stats.transform, "KeyIcon", iconKey, Color.white, new Vector2(0f, 1f), new Vector2(20f, -75f), new Vector2(52f, 52f));
            TextMeshProUGUI keys = Text(stats.transform, "Keys", "0 / 0", 40, new Vector2(0f, 1f), new Vector2(90f, -75f), new Vector2(220f, 52f), TextAlignmentOptions.Left, Color.white, FontStyles.Bold);
            Img(stats.transform, "HeartIcon", iconHeart, Color.white, new Vector2(0f, 1f), new Vector2(20f, -135f), new Vector2(52f, 52f));
            TextMeshProUGUI lives = Text(stats.transform, "Lives", "x 1", 40, new Vector2(0f, 1f), new Vector2(90f, -135f), new Vector2(220f, 52f), TextAlignmentOptions.Left, new Color(1f, 0.55f, 0.6f), FontStyles.Bold);

            // Level and objective (top centre)
            TextMeshProUGUI levelText = Text(c, "Level", $"Level {cfg.number}", 52, new Vector2(0.5f, 1f), new Vector2(0f, -25f), new Vector2(600f, 70f), TextAlignmentOptions.Center, Gold, FontStyles.Bold);
            TextMeshProUGUI objective = Text(c, "Objective", "Collect all keys to open the door", 30, new Vector2(0.5f, 1f), new Vector2(0f, -95f), new Vector2(1000f, 50f));

            // Control hints (top right)
            Text(c, "Hints", "WASD Move\n1-4 Abilities\nB Shop\nEsc Pause", 24, new Vector2(1f, 1f), new Vector2(-30f, -30f), new Vector2(260f, 140f), TextAlignmentOptions.TopRight, new Color(1f, 1f, 1f, 0.75f));

            // Pop-up message
            Image msgBg = Img(c, "Message", panelSprite, new Color(0f, 0f, 0f, 0.6f), new Vector2(0.5f, 0.5f), new Vector2(0f, 250f), new Vector2(1100f, 80f), true);
            msgBg.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            msgBg.rectTransform.anchoredPosition = new Vector2(0f, 250f);
            CanvasGroup msgGroup = msgBg.gameObject.AddComponent<CanvasGroup>();
            msgGroup.blocksRaycasts = false;
            TextMeshProUGUI msg = Text(msgBg.transform, "Text", "", 34, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1060f, 76f), TextAlignmentOptions.Center, Color.white, FontStyles.Bold);
            msg.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            msg.rectTransform.anchoredPosition = Vector2.zero;

            // Ability bar (bottom centre)
            AbilitySlotUI[] slots = new AbilitySlotUI[4];
            for (int i = 0; i < 4; i++) slots[i] = BuildAbilitySlot(c, i, new Vector2(-195f + i * 130f, 30f));
            Text(c, "AbilityHint", "Abilities: keys 1-4 (unlock in the shop with B)", 24, new Vector2(0.5f, 0f), new Vector2(0f, 150f), new Vector2(600f, 36f), TextAlignmentOptions.Center, new Color(1f, 1f, 1f, 0.7f));

            Set(hud, "coinsText", coins);
            Set(hud, "keysText", keys);
            Set(hud, "levelText", levelText);
            Set(hud, "livesText", lives);
            Set(hud, "objectiveText", objective);
            Set(hud, "messageText", msg);
            Set(hud, "messageGroup", msgGroup);
            SetArray(hud, "abilitySlots", slots);
            Set(hud, "playerHealth", player.GetComponent<PlayerHealth>());
            Set(hud, "abilitySystem", player.GetComponent<AbilitySystem>());
        }

        static AbilitySlotUI BuildAbilitySlot(Transform parent, int index, Vector2 position)
        {
            Image frame = Img(parent, $"AbilitySlot{index + 1}", panelSprite, new Color(0.05f, 0.07f, 0.12f, 0.85f), new Vector2(0.5f, 0f), position, new Vector2(110f, 110f), true);
            frame.rectTransform.pivot = new Vector2(0.5f, 0f);
            frame.rectTransform.anchoredPosition = position;
            Transform t = frame.transform;
            Vector2 mid = new Vector2(0.5f, 0.5f);

            Image active = Img(t, "ActiveGlow", panelSprite, new Color(0.3f, 1f, 1f, 0.9f), mid, Vector2.zero, new Vector2(124f, 124f), true);
            Center(active.rectTransform);
            active.enabled = false;
            Image icon = Img(t, "Icon", abilityDefinitions[index].icon, Color.white, mid, Vector2.zero, new Vector2(84f, 84f));
            Center(icon.rectTransform);
            Image cooldown = Img(t, "Cooldown", circleSprite, new Color(0f, 0f, 0f, 0.7f), mid, Vector2.zero, new Vector2(84f, 84f));
            Center(cooldown.rectTransform);
            cooldown.type = Image.Type.Filled;
            cooldown.fillMethod = Image.FillMethod.Radial360;
            cooldown.fillOrigin = (int)Image.Origin360.Top;
            cooldown.fillClockwise = false;
            cooldown.fillAmount = 0f;
            TextMeshProUGUI cdText = Text(t, "CooldownText", "", 36, mid, Vector2.zero, new Vector2(100f, 60f), TextAlignmentOptions.Center, Color.white, FontStyles.Bold);
            Center(cdText.rectTransform);

            GameObject locked = NewRect("Locked", t).gameObject;
            Stretch((RectTransform)locked.transform);
            Image lockBg = locked.AddComponent<Image>();
            lockBg.sprite = panelSprite; lockBg.type = Image.Type.Sliced; lockBg.color = new Color(0f, 0f, 0f, 0.55f);
            lockBg.raycastTarget = false;
            Image lockIcon = Img(locked.transform, "LockIcon", iconLock, Color.white, mid, new Vector2(0f, 14f), new Vector2(46f, 46f));
            Center(lockIcon.rectTransform, new Vector2(0f, 14f));
            TextMeshProUGUI cost = Text(locked.transform, "Cost", "0", 26, mid, new Vector2(0f, -30f), new Vector2(100f, 34f), TextAlignmentOptions.Center, Gold, FontStyles.Bold);
            Center(cost.rectTransform, new Vector2(0f, -30f));

            Image keyBadge = Img(t, "HotkeyBadge", circleSprite, new Color(0.18f, 0.42f, 0.85f), new Vector2(0f, 1f), new Vector2(-10f, 10f), new Vector2(38f, 38f));
            TextMeshProUGUI hotkey = Text(keyBadge.transform, "Hotkey", (index + 1).ToString(), 26, mid, Vector2.zero, new Vector2(38f, 38f), TextAlignmentOptions.Center, Color.white, FontStyles.Bold);
            Center(hotkey.rectTransform);

            AbilitySlotUI slot = frame.gameObject.AddComponent<AbilitySlotUI>();
            Set(slot, "icon", icon);
            Set(slot, "cooldownOverlay", cooldown);
            Set(slot, "lockedOverlay", locked);
            Set(slot, "costText", cost);
            Set(slot, "hotkeyText", hotkey);
            Set(slot, "cooldownText", cdText);
            Set(slot, "activeFrame", active);
            return slot;
        }

        static void Center(RectTransform rt, Vector2? offset = null)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = offset ?? Vector2.zero;
        }

        // ================================================================== IN-LEVEL MENUS

        static void BuildGameplayMenus(GameObject player)
        {
            Canvas canvas = NewCanvas("Menus", 10);
            Transform c = canvas.transform;
            GameplayMenus menus = canvas.gameObject.AddComponent<GameplayMenus>();
            Vector2 btn = new Vector2(420f, 84f);

            // Pause
            GameObject pause = Modal(c, "PausePanel", new Vector2(600f, 640f), out RectTransform pauseBox);
            Text(pauseBox, "Title", "Paused", 70, new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(560f, 90f), TextAlignmentOptions.Center, Gold, FontStyles.Bold);
            Btn(pauseBox, "Resume", new Vector2(0f, 130f), btn, menus, nameof(GameplayMenus.Resume), GoodColor);
            Btn(pauseBox, "Restart", new Vector2(0f, 30f), btn, menus, nameof(GameplayMenus.Restart));
            Btn(pauseBox, "Settings", new Vector2(0f, -70f), btn, menus, nameof(GameplayMenus.OpenSettings));
            Btn(pauseBox, "Exit to Main Menu", new Vector2(0f, -170f), btn, menus, nameof(GameplayMenus.MainMenu), DangerColor);

            GameObject settings = BuildSettingsWindow(c, menus, nameof(GameplayMenus.CloseSettings));

            // Shop
            GameObject shop = Modal(c, "ShopPanel", new Vector2(1250f, 860f), out RectTransform shopBox);
            Text(shopBox, "Title", "Ability Shop", 64, new Vector2(0.5f, 1f), new Vector2(0f, -25f), new Vector2(1000f, 80f), TextAlignmentOptions.Center, Gold, FontStyles.Bold);
            TextMeshProUGUI shopCoins = Text(shopBox, "Coins", "Coins: 0", 36, new Vector2(0.5f, 1f), new Vector2(0f, -105f), new Vector2(600f, 50f), TextAlignmentOptions.Center, Gold, FontStyles.Bold);
            ShopUI shopUI = shop.AddComponent<ShopUI>();
            SerializedObject shopSo = new SerializedObject(shopUI);
            SerializedProperty rows = shopSo.FindProperty("rows");
            rows.arraySize = 4;
            for (int i = 0; i < 4; i++)
            {
                float y = 200f - i * 130f;
                Image rowBg = Img(shopBox, $"Row{i + 1}", panelSprite, new Color(1f, 1f, 1f, 0.06f), new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(1150f, 125f), true);
                Center(rowBg.rectTransform, new Vector2(0f, y));
                Image icon = Img(rowBg.transform, "Icon", abilityDefinitions[i].icon, Color.white, new Vector2(0f, 0.5f), new Vector2(20f, 0f), new Vector2(96f, 96f));
                icon.rectTransform.pivot = new Vector2(0f, 0.5f);
                icon.rectTransform.anchoredPosition = new Vector2(20f, 0f);
                TextMeshProUGUI name = Text(rowBg.transform, "Name", "", 34, new Vector2(0f, 0.5f), new Vector2(135f, 25f), new Vector2(560f, 46f), TextAlignmentOptions.Left, Color.white, FontStyles.Bold);
                name.rectTransform.pivot = new Vector2(0f, 0.5f);
                name.rectTransform.anchoredPosition = new Vector2(135f, 25f);
                TextMeshProUGUI desc = Text(rowBg.transform, "Description", "", 24, new Vector2(0f, 0.5f), new Vector2(135f, -22f), new Vector2(680f, 60f), TextAlignmentOptions.Left, new Color(0.85f, 0.88f, 0.95f));
                desc.rectTransform.pivot = new Vector2(0f, 0.5f);
                desc.rectTransform.anchoredPosition = new Vector2(135f, -22f);
                Button unlock = Btn(rowBg.transform, "Unlock", new Vector2(415f, 0f), new Vector2(280f, 80f), null, null, GoodColor);

                SerializedProperty row = rows.GetArrayElementAtIndex(i);
                row.FindPropertyRelative("icon").objectReferenceValue = icon;
                row.FindPropertyRelative("nameText").objectReferenceValue = name;
                row.FindPropertyRelative("descriptionText").objectReferenceValue = desc;
                row.FindPropertyRelative("unlockButton").objectReferenceValue = unlock;
                row.FindPropertyRelative("buttonText").objectReferenceValue = unlock.GetComponentInChildren<TextMeshProUGUI>();
            }
            shopSo.FindProperty("abilitySystem").objectReferenceValue = player.GetComponent<AbilitySystem>();
            shopSo.FindProperty("coinsText").objectReferenceValue = shopCoins;
            shopSo.ApplyModifiedPropertiesWithoutUndo();
            Text(shopBox, "Hint", "Unlocked abilities stay for the next levels. Use them with keys 1-4.", 26, new Vector2(0.5f, 0f), new Vector2(0f, 100f), new Vector2(1100f, 40f), TextAlignmentOptions.Center, new Color(1f, 1f, 1f, 0.75f));
            Btn(shopBox, "Close", new Vector2(0f, -375f), new Vector2(320f, 80f), menus, nameof(GameplayMenus.CloseShop));

            // Level complete
            GameObject complete = Modal(c, "LevelCompletePanel", new Vector2(700f, 700f), out RectTransform completeBox);
            Text(completeBox, "Title", "Level Complete!", 66, new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(660f, 90f), TextAlignmentOptions.Center, new Color(0.45f, 1f, 0.55f), FontStyles.Bold);
            TextMeshProUGUI completeText = Text(completeBox, "Info", "", 34, new Vector2(0.5f, 1f), new Vector2(0f, -130f), new Vector2(640f, 110f));
            Btn(completeBox, "Next Level", new Vector2(0f, 60f), btn, menus, nameof(GameplayMenus.NextLevel), GoodColor);
            Btn(completeBox, "Play Level Again", new Vector2(0f, -40f), btn, menus, nameof(GameplayMenus.Restart));
            Btn(completeBox, "Main Menu", new Vector2(0f, -140f), btn, menus, nameof(GameplayMenus.MainMenu));
            Btn(completeBox, "Exit Game", new Vector2(0f, -240f), btn, menus, nameof(GameplayMenus.ExitGame), DangerColor);

            // Game over
            GameObject gameOver = Modal(c, "GameOverPanel", new Vector2(700f, 620f), out RectTransform overBox);
            Text(overBox, "Title", "Game Over", 72, new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(660f, 90f), TextAlignmentOptions.Center, new Color(1f, 0.4f, 0.4f), FontStyles.Bold);
            Text(overBox, "Info", "A hunter caught you and you have no lives left.", 32, new Vector2(0.5f, 1f), new Vector2(0f, -130f), new Vector2(620f, 90f));
            Btn(overBox, "Try Again", new Vector2(0f, 20f), btn, menus, nameof(GameplayMenus.Restart), GoodColor);
            Btn(overBox, "Main Menu", new Vector2(0f, -80f), btn, menus, nameof(GameplayMenus.MainMenu));
            Btn(overBox, "Exit Game", new Vector2(0f, -180f), btn, menus, nameof(GameplayMenus.ExitGame), DangerColor);

            // Victory
            GameObject victory = Modal(c, "VictoryPanel", new Vector2(760f, 640f), out RectTransform winBox);
            Text(winBox, "Title", "You Win!", 80, new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(700f, 100f), TextAlignmentOptions.Center, Gold, FontStyles.Bold);
            TextMeshProUGUI victoryText = Text(winBox, "Info", "", 34, new Vector2(0.5f, 1f), new Vector2(0f, -145f), new Vector2(700f, 110f));
            Btn(winBox, "Play Again", new Vector2(0f, 10f), btn, menus, nameof(GameplayMenus.PlayAgain), GoodColor);
            Btn(winBox, "Main Menu", new Vector2(0f, -90f), btn, menus, nameof(GameplayMenus.MainMenu));
            Btn(winBox, "Exit Game", new Vector2(0f, -190f), btn, menus, nameof(GameplayMenus.ExitGame), DangerColor);

            Set(menus, "pausePanel", pause);
            Set(menus, "settingsPanel", settings);
            Set(menus, "shopPanel", shop);
            Set(menus, "levelCompletePanel", complete);
            Set(menus, "gameOverPanel", gameOver);
            Set(menus, "victoryPanel", victory);
            Set(menus, "levelCompleteText", completeText);
            Set(menus, "victoryText", victoryText);

            foreach (GameObject p in new[] { pause, settings, shop, complete, gameOver, victory }) p.SetActive(false);
        }
    }
}
