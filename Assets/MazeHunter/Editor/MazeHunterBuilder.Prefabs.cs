using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace MazeHunter.EditorTools
{
    /// <summary>Part 3 of the builder: prefabs for the player, enemies, pickups, door, effects and systems.</summary>
    public static partial class MazeHunterBuilder
    {
        static GameObject prefabPlayer, prefabEnemy, prefabCoin, prefabKey, prefabDoor;
        static GameObject fxCoin, fxKey, fxEnemyDeath;

        static void BuildPrefabs()
        {
            fxCoin = BuildBurstEffect("FX_CoinPickup", new Color(1f, 0.9f, 0.3f), new Color(1f, 0.6f, 0.1f), 18, 0.25f);
            fxKey = BuildBurstEffect("FX_KeyPickup", new Color(1f, 0.95f, 0.5f), new Color(1f, 0.5f, 0.1f), 40, 0.4f);
            fxEnemyDeath = BuildBurstEffect("FX_EnemyEliminated", new Color(0.85f, 0.4f, 1f), new Color(1f, 0.2f, 0.3f), 55, 0.45f);

            prefabCoin = BuildCoin();
            prefabKey = BuildKey();
            prefabDoor = BuildDoor();
            prefabPlayer = BuildPlayer();
            prefabEnemy = BuildEnemy();
            BuildSystemsPrefab();
        }

        // ------------------------------------------------------------------ effects

        static GameObject BuildBurstEffect(string name, Color a, Color b, int count, float size)
        {
            GameObject go = new GameObject(name);
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = ps.main;
            main.duration = 0.8f;
            main.loop = false;
            main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 5.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.5f, size);
            main.startColor = new ParticleSystem.MinMaxGradient(a, b);
            main.gravityModifier = 0.6f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.stopAction = ParticleSystemStopAction.Destroy;   // the effect removes itself when finished
            main.maxParticles = count;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.25f;

            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                         new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            col.color = fade;

            ParticleSystem.SizeOverLifetimeModule sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));

            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = matParticle;
            return SavePrefab(go, name);
        }

        static ParticleSystem BuildSpeedTrail(Transform parent)
        {
            GameObject go = Child("SpeedTrail", parent, new Vector3(0f, 0.4f, 0f));
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.startLifetime = 0.45f;
            main.startSpeed = 0.2f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.15f, 0.3f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.3f, 0.9f, 1f), new Color(0.6f, 1f, 1f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 60;
            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = 40f;
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.3f;
            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                         new[] { new GradientAlphaKey(0.8f, 0f), new GradientAlphaKey(0f, 1f) });
            col.color = fade;
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = matParticle;
            return ps;
        }

        // ------------------------------------------------------------------ pickups

        static GameObject BuildCoin()
        {
            GameObject root = new GameObject("Coin");
            SphereCollider trigger = root.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = 0.7f;
            trigger.center = new Vector3(0f, 0.8f, 0f);

            GameObject visual = Child("Visual", root.transform, new Vector3(0f, 0.8f, 0f));
            visual.transform.localEulerAngles = new Vector3(30f, 0f, 0f);   // almost flat, so the top-down camera sees the face while it spins
            Primitive(PrimitiveType.Cylinder, "Disc", visual.transform, Vector3.zero, new Vector3(0.8f, 0.06f, 0.8f), matCoin);

            Animator animator = root.AddComponent<Animator>();
            animator.runtimeAnimatorController = animCoin;
            animator.cullingMode = AnimatorCullingMode.CullCompletely;   // skip animating coins off-screen

            CoinPickup coin = root.AddComponent<CoinPickup>();
            Set(coin, "collectEffect", fxCoin);
            SetEnum(coin, "collectSound", (int)SoundId.Coin);
            return SavePrefab(root, "Coin");
        }

        static GameObject BuildKey()
        {
            GameObject root = new GameObject("Key");
            SphereCollider trigger = root.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = 0.9f;
            trigger.center = new Vector3(0f, 1f, 0f);

            GameObject visual = Child("Visual", root.transform, new Vector3(0f, 1f, 0f));
            visual.transform.localScale = Vector3.one * 1.5f;
            GameObject head = Primitive(PrimitiveType.Cylinder, "Head", visual.transform, new Vector3(-0.35f, 0f, 0f), new Vector3(0.45f, 0.06f, 0.45f), matKey);
            head.transform.localEulerAngles = new Vector3(90f, 0f, 0f);
            Primitive(PrimitiveType.Cube, "Shaft", visual.transform, new Vector3(0.15f, 0f, 0f), new Vector3(0.65f, 0.11f, 0.11f), matKey);
            Primitive(PrimitiveType.Cube, "Tooth1", visual.transform, new Vector3(0.3f, -0.12f, 0f), new Vector3(0.08f, 0.16f, 0.1f), matKey);
            Primitive(PrimitiveType.Cube, "Tooth2", visual.transform, new Vector3(0.43f, -0.12f, 0f), new Vector3(0.08f, 0.16f, 0.1f), matKey);

            GameObject lightGo = Child("Glow", root.transform, new Vector3(0f, 1.3f, 0f));
            Light glow = lightGo.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = new Color(1f, 0.75f, 0.2f);
            glow.range = 4f;
            glow.intensity = 2f;
            glow.shadows = LightShadows.None;

            Animator animator = root.AddComponent<Animator>();
            animator.runtimeAnimatorController = animKey;

            KeyPickup key = root.AddComponent<KeyPickup>();
            Set(key, "collectEffect", fxKey);
            SetEnum(key, "collectSound", (int)SoundId.Key);
            return SavePrefab(root, "Key");
        }

        // ------------------------------------------------------------------ door

        static GameObject BuildDoor()
        {
            // The door's forward (+Z) points out of the maze.
            GameObject root = new GameObject("ExitDoor");
            float half = Tile / 2f;

            GameObject panel = Primitive(PrimitiveType.Cube, "Panel", root.transform, new Vector3(0f, WallHeight / 2f, 0f),
                new Vector3(Tile - 0.1f, WallHeight, 0.45f), matDoor, true);
            BoxCollider blocking = panel.GetComponent<BoxCollider>();

            Primitive(PrimitiveType.Cube, "FrameLeft", root.transform, new Vector3(-half + 0.1f, WallHeight / 2f + 0.1f, 0f), new Vector3(0.3f, WallHeight + 0.2f, 0.7f), matDoorFrame);
            Primitive(PrimitiveType.Cube, "FrameRight", root.transform, new Vector3(half - 0.1f, WallHeight / 2f + 0.1f, 0f), new Vector3(0.3f, WallHeight + 0.2f, 0.7f), matDoorFrame);
            Primitive(PrimitiveType.Cube, "FrameTop", root.transform, new Vector3(0f, WallHeight + 0.15f, 0f), new Vector3(Tile, 0.3f, 0.7f), matDoorFrame);

            GameObject lightGo = Child("DoorLight", root.transform, new Vector3(0f, WallHeight + 0.6f, -0.6f));
            Light doorLight = lightGo.AddComponent<Light>();
            doorLight.type = LightType.Point;
            doorLight.range = 6f;
            doorLight.intensity = 3f;
            doorLight.shadows = LightShadows.None;

            // Exit pad and trigger just outside the door.
            Primitive(PrimitiveType.Cube, "ExitPad", root.transform, new Vector3(0f, -0.04f, Tile), new Vector3(Tile, 0.1f, Tile), matExitPad, true);
            GameObject exit = Child("ExitTrigger", root.transform, new Vector3(0f, 1f, Tile));
            BoxCollider exitCollider = exit.AddComponent<BoxCollider>();
            exitCollider.isTrigger = true;
            exitCollider.size = new Vector3(Tile, 2f, Tile * 0.8f);
            exit.AddComponent<ExitTrigger>();

            Animator animator = root.AddComponent<Animator>();
            animator.runtimeAnimatorController = animDoor;

            ExitDoor door = root.AddComponent<ExitDoor>();
            Set(door, "animator", animator);
            Set(door, "blockingCollider", blocking);
            Set(door, "doorLight", doorLight);
            return SavePrefab(root, "ExitDoor");
        }

        // ------------------------------------------------------------------ player

        static GameObject BuildPlayer()
        {
            GameObject root = new GameObject("Player");
            root.tag = "Player";

            CharacterController cc = root.AddComponent<CharacterController>();
            cc.height = 1.6f;
            cc.radius = 0.4f;
            cc.center = new Vector3(0f, 0.82f, 0f);
            cc.stepOffset = 0.3f;
            cc.skinWidth = 0.05f;

            GameObject body = Child("Body", root.transform, Vector3.zero);
            GameObject capsule = Primitive(PrimitiveType.Capsule, "Capsule", body.transform, new Vector3(0f, 0.8f, 0f), new Vector3(0.8f, 0.8f, 0.8f), matPlayer);
            GameObject visor = Primitive(PrimitiveType.Cube, "Visor", body.transform, new Vector3(0f, 1.15f, 0.3f), new Vector3(0.55f, 0.18f, 0.25f), matVisor);
            Primitive(PrimitiveType.Sphere, "Backpack", body.transform, new Vector3(0f, 0.85f, -0.35f), new Vector3(0.45f, 0.5f, 0.25f), matVisor);

            GameObject lightGo = Child("PlayerLight", root.transform, new Vector3(0f, 2.2f, 0f));
            Light pl = lightGo.AddComponent<Light>();
            pl.type = LightType.Point;
            pl.color = new Color(0.75f, 0.9f, 1f);
            pl.range = 7f;
            pl.intensity = 1.5f;
            pl.shadows = LightShadows.None;

            ParticleSystem trail = BuildSpeedTrail(root.transform);

            Animator animator = root.AddComponent<Animator>();
            animator.runtimeAnimatorController = animPlayer;
            animator.applyRootMotion = false;

            PlayerController controller = root.AddComponent<PlayerController>();
            Set(controller, "animator", animator);
            Set(controller, "speedTrail", trail);

            PlayerHealth health = root.AddComponent<PlayerHealth>();
            SetArray(health, "blinkRenderers", new Object[] { capsule.GetComponent<Renderer>(), visor.GetComponent<Renderer>() });

            AbilitySystem abilities = root.AddComponent<AbilitySystem>();
            SetArray(abilities, "abilities", abilityDefinitions);
            Set(abilities, "movement", controller);
            Set(abilities, "health", health);

            return SavePrefab(root, "Player");
        }

        // ------------------------------------------------------------------ enemy

        static GameObject BuildEnemy()
        {
            GameObject root = new GameObject("Enemy");

            NavMeshAgent agent = root.AddComponent<NavMeshAgent>();
            agent.radius = 0.45f;
            agent.height = 1.6f;
            agent.acceleration = 24f;
            agent.angularSpeed = 540f;
            agent.stoppingDistance = 0f;
            agent.autoBraking = true;

            Rigidbody rb = root.AddComponent<Rigidbody>();
            rb.isKinematic = true;            // needed for reliable trigger events, physics does not move it
            rb.useGravity = false;

            SphereCollider touch = root.AddComponent<SphereCollider>();
            touch.isTrigger = true;
            touch.radius = 0.6f;
            touch.center = new Vector3(0f, 0.8f, 0f);

            GameObject body = Child("Body", root.transform, Vector3.zero);
            GameObject blob = Primitive(PrimitiveType.Sphere, "Blob", body.transform, new Vector3(0f, 0.75f, 0f), new Vector3(1.1f, 1.1f, 1.1f), matEnemy);
            Primitive(PrimitiveType.Sphere, "EyeLeft", body.transform, new Vector3(-0.2f, 0.95f, 0.45f), new Vector3(0.22f, 0.26f, 0.12f), matEnemyEye);
            Primitive(PrimitiveType.Sphere, "EyeRight", body.transform, new Vector3(0.2f, 0.95f, 0.45f), new Vector3(0.22f, 0.26f, 0.12f), matEnemyEye);
            Primitive(PrimitiveType.Cube, "HornLeft", body.transform, new Vector3(-0.3f, 1.35f, 0f), new Vector3(0.12f, 0.35f, 0.12f), matEnemy).transform.localEulerAngles = new Vector3(0f, 0f, 20f);
            Primitive(PrimitiveType.Cube, "HornRight", body.transform, new Vector3(0.3f, 1.35f, 0f), new Vector3(0.12f, 0.35f, 0.12f), matEnemy).transform.localEulerAngles = new Vector3(0f, 0f, -20f);

            Animator animator = root.AddComponent<Animator>();
            animator.runtimeAnimatorController = animEnemy;

            EnemyAI ai = root.AddComponent<EnemyAI>();
            Set(ai, "animator", animator);
            Set(ai, "bodyRenderer", blob.GetComponent<Renderer>());
            Set(ai, "eliminateEffect", fxEnemyDeath);
            SetInt(ai, "wallMask", 1 << WallLayer);

            return SavePrefab(root, "Enemy");
        }

        // ------------------------------------------------------------------ persistent systems

        static void BuildSystemsPrefab()
        {
            GameObject root = new GameObject("MazeHunterSystems");

            GameObject canvasGo = Child("FadeCanvas", root.transform, Vector3.zero);
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;
            canvasGo.AddComponent<CanvasScaler>();
            canvasGo.AddComponent<GraphicRaycaster>();
            CanvasGroup group = canvasGo.AddComponent<CanvasGroup>();
            GameObject black = new GameObject("Black", typeof(RectTransform));
            black.transform.SetParent(canvasGo.transform, false);
            Stretch(black.GetComponent<RectTransform>());
            black.AddComponent<Image>().color = Color.black;

            SceneLoader loader = root.AddComponent<SceneLoader>();
            Set(loader, "fadeGroup", group);

            AudioManager audio = root.AddComponent<AudioManager>();
            Set(audio, "library", soundLibrary);
            Set(audio, "mixer", mixer);
            Set(audio, "musicGroup", musicGroup);
            Set(audio, "sfxGroup", sfxGroup);

            string path = $"{ResourcesDir}/MazeHunterSystems.prefab";
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }
    }
}
