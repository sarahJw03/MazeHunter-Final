using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MazeHunter.EditorTools
{
    /// <summary>
    /// Editor-only tool that generates the whole game content from code:
    /// sounds, icons, materials, animations, prefabs, the four scenes,
    /// the NavMesh and the Build Settings. Run it from the menu
    /// "Maze Hunter > Build Everything". Running it again rebuilds the
    /// content from scratch, so the project can always be regenerated.
    /// This script is in an Editor folder, so it is not part of the game build.
    /// </summary>
    public static partial class MazeHunterBuilder
    {
        const string Root = "Assets/MazeHunter";
        const string MaterialsDir = Root + "/Art/Materials";
        const string TexturesDir = Root + "/Art/Textures";
        const string IconsDir = Root + "/Art/Icons";
        const string AudioDir = Root + "/Audio";
        const string AnimDir = Root + "/Animations";
        const string PrefabDir = Root + "/Prefabs";
        const string DataDir = Root + "/Data";
        const string ResourcesDir = Root + "/Resources";
        const string ScenesDir = Root + "/Scenes";

        const float Tile = 2.5f;          // size of one maze tile in metres
        const float WallHeight = 1.8f;
        const string WallLayerName = "Walls";

        [MenuItem("Maze Hunter/Build Everything")]
        public static void BuildEverything()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogError("Stop Play Mode before building.");
                return;
            }

            try
            {
                EditorUtility.DisplayProgressBar("Maze Hunter", "Preparing folders", 0.05f);
                EnsureFolders();
                EnsureWallLayer();

                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

                EditorUtility.DisplayProgressBar("Maze Hunter", "Sounds", 0.1f);
                BuildAudio();
                EditorUtility.DisplayProgressBar("Maze Hunter", "Icons and textures", 0.2f);
                BuildTexturesAndIcons();
                EditorUtility.DisplayProgressBar("Maze Hunter", "Materials", 0.3f);
                BuildMaterials();
                EditorUtility.DisplayProgressBar("Maze Hunter", "Animations", 0.35f);
                BuildAnimations();
                EditorUtility.DisplayProgressBar("Maze Hunter", "Data", 0.4f);
                BuildData();
                EditorUtility.DisplayProgressBar("Maze Hunter", "Prefabs", 0.5f);
                BuildPrefabs();

                EditorUtility.DisplayProgressBar("Maze Hunter", "Main menu", 0.6f);
                BuildMainMenuScene();
                for (int i = 0; i < Levels.Length; i++)
                {
                    EditorUtility.DisplayProgressBar("Maze Hunter", "Level " + Levels[i].number, 0.65f + i * 0.1f);
                    BuildLevelScene(Levels[i]);
                }

                ConfigureBuildSettings();
                AssetDatabase.SaveAssets();
                EditorSceneManager.OpenScene(ScenePath(SceneNames.MainMenu));
                Debug.Log("Maze Hunter: everything was built successfully.");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        // ------------------------------------------------------------------ setup

        static void EnsureFolders()
        {
            foreach (string dir in new[] { MaterialsDir, TexturesDir, IconsDir, AudioDir, AnimDir, PrefabDir, DataDir, ResourcesDir, ScenesDir })
            {
                string[] parts = dir.Split('/');
                string current = parts[0];
                for (int i = 1; i < parts.Length; i++)
                {
                    string next = current + "/" + parts[i];
                    if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
                    current = next;
                }
            }
        }

        static void EnsureWallLayer()
        {
            if (LayerMask.NameToLayer(WallLayerName) != -1) return;
            SerializedObject tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            SerializedProperty layers = tagManager.FindProperty("layers");
            for (int i = 8; i < layers.arraySize; i++)
            {
                SerializedProperty layer = layers.GetArrayElementAtIndex(i);
                if (string.IsNullOrEmpty(layer.stringValue))
                {
                    layer.stringValue = WallLayerName;
                    tagManager.ApplyModifiedPropertiesWithoutUndo();
                    return;
                }
            }
            Debug.LogError("No free layer for 'Walls'.");
        }

        static int WallLayer => LayerMask.NameToLayer(WallLayerName);

        static string ScenePath(string sceneName) => $"{ScenesDir}/{sceneName}.unity";

        static void ConfigureBuildSettings()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath(SceneNames.MainMenu), true),
                new EditorBuildSettingsScene(ScenePath(SceneNames.Level1), true),
                new EditorBuildSettingsScene(ScenePath(SceneNames.Level2), true),
                new EditorBuildSettingsScene(ScenePath(SceneNames.Level3), true),
            };
            PlayerSettings.productName = "Maze Hunter";
        }

        // ------------------------------------------------------------------ serialized field helpers
        // The game scripts keep their fields private with [SerializeField], so the builder
        // fills them through SerializedObject, exactly like dragging in the Inspector.

        static void Set(Object target, string property, Object value)
        {
            SerializedObject so = new SerializedObject(target);
            SerializedProperty p = Find(so, target, property);
            if (p == null) return;
            p.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void Set(Object target, string property, float value)
        {
            SerializedObject so = new SerializedObject(target);
            SerializedProperty p = Find(so, target, property);
            if (p == null) return;
            p.floatValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetInt(Object target, string property, int value)
        {
            SerializedObject so = new SerializedObject(target);
            SerializedProperty p = Find(so, target, property);
            if (p == null) return;
            p.intValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void Set(Object target, string property, string value)
        {
            SerializedObject so = new SerializedObject(target);
            SerializedProperty p = Find(so, target, property);
            if (p == null) return;
            p.stringValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetEnum(Object target, string property, int enumIndex)
        {
            SerializedObject so = new SerializedObject(target);
            SerializedProperty p = Find(so, target, property);
            if (p == null) return;
            p.enumValueIndex = enumIndex;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetArray(Object target, string property, Object[] values)
        {
            SerializedObject so = new SerializedObject(target);
            SerializedProperty p = Find(so, target, property);
            if (p == null) return;
            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static SerializedProperty Find(SerializedObject so, Object target, string property)
        {
            SerializedProperty p = so.FindProperty(property);
            if (p == null) Debug.LogError($"Builder: property '{property}' not found on {target.GetType().Name}");
            return p;
        }

        // ------------------------------------------------------------------ small object helpers

        static GameObject Primitive(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 localScale, Material mat, bool keepCollider = false)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
            if (!keepCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        static GameObject Child(string name, Transform parent, Vector3 localPos)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            return go;
        }

        static GameObject SavePrefab(GameObject go, string name)
        {
            string path = $"{PrefabDir}/{name}.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        static void WriteAsset(Object asset, string path)
        {
            if (AssetDatabase.LoadAssetAtPath<Object>(path) != null) AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(asset, path);
        }
    }
}
