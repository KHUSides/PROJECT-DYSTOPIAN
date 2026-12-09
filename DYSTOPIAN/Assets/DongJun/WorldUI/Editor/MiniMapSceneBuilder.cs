using System;
using System.IO;
using System.Linq;
using Dystopian.EnemyTest;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Dystopian.UI.Editor
{
    [InitializeOnLoad]
    public static class MiniMapSceneBuilder
    {
        private const string RootName = "Live Minimap World";
        private const string VerifyKey = "Dystopian.LiveMiniMap.Verify";
        static MiniMapSceneBuilder() => EditorApplication.playModeStateChanged += OnPlayMode;
        private static void OnPlayMode(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(VerifyKey, false)) return;
            SessionState.SetBool(VerifyKey, false);
            EditorApplication.delayCall += () =>
            {
                var demo = UnityEngine.Object.FindFirstObjectByType<MiniMapTestWorld>();
                if (demo == null) throw new InvalidOperationException("Live minimap test world missing");
                demo.StartCoroutine(demo.Verify());
            };
        }
        [MenuItem("Dystopian/World UI/Build Live Minimap Test")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode before placing enemies.");
            StageWorldUIBuilder.EnsureEnemyTag();
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != WorldUIBuilder.ScenePath) throw new InvalidOperationException("Open WorldUI_Test before building this test world.");
            var manager = UnityEngine.Object.FindFirstObjectByType<WorldUIManager>();
            if (manager == null) throw new InvalidOperationException("World UI missing");
            var existing = scene.GetRootGameObjects().FirstOrDefault(g => g.name == RootName);
            if (existing != null)
            {
                Debug.Log("[LiveMiniMap] Test world already exists; using existing placed enemies.");
                WorldUIBuilder.ConfigureMiniMap(manager.screenUI, existing.transform);
                RefreshGuardSpawns(existing.transform);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                return;
            }
            var prefab = PrefabUtility.LoadPrefabContents(WorldUIBuilder.PrefabPath);
            try
            {
                WorldUIBuilder.ConfigureMiniMap(prefab.GetComponent<ScreenUI>());
                PrefabUtility.SaveAsPrefabAsset(prefab, WorldUIBuilder.PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(prefab); }
            Undo.IncrementCurrentGroup(); int undoGroup = Undo.GetCurrentGroup();
            var world = new GameObject(RootName); Undo.RegisterCreatedObjectUndo(world, "Build live minimap world");
            int environment = LayerMask.NameToLayer("Environment");
            var floor = Platform(world.transform, "Main Floor", new Vector3(0f, -.5f, 0f), new Vector3(45f, 1f, 5f), environment);
            Platform(world.transform, "Left Wall", new Vector3(-23f, 5f, 0f), new Vector3(1f, 11f, 5f), environment);
            Platform(world.transform, "Right Wall", new Vector3(23f, 5f, 0f), new Vector3(1f, 11f, 5f), environment);
            var left = Platform(world.transform, "West Platform", new Vector3(-13f, 2.5f, 0f), new Vector3(9f, .6f, 4f), environment);
            var center = Platform(world.transform, "Middle Platform", new Vector3(-3f, 5.1f, 0f), new Vector3(8f, .6f, 4f), environment);
            var upper = Platform(world.transform, "Upper East Platform", new Vector3(9f, 7.7f, 0f), new Vector3(9f, .6f, 4f), environment);
            var east = Platform(world.transform, "East Platform", new Vector3(18f, 2.5f, 0f), new Vector3(6f, .6f, 4f), environment);
            Physics.SyncTransforms();
            var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/JiSeon/Prefabs/DummyPlayer.prefab");
            var player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab, scene);
            player.name = "Minimap Player"; player.transform.SetParent(world.transform);
            PlaceOn(player, -19f, 0f);
            var playerTarget = player.AddComponent<MiniMapTarget>(); playerTarget.kind = MiniMapTargetKind.Player;
            playerTarget.contributesToBounds = false; playerTarget.markerSize = 12f;
            var melee = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/JiSeon/Prefabs/Enemies/ArmoredGuard_Melee.prefab");
            var ranged = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/JiSeon/Prefabs/Enemies/ArmoredGuard_Ranged.prefab");
            var enemies = new EnemyHealth[4];
            enemies[0] = Enemy(world.transform, melee, "West Guard", -12f, left.bounds.max.y, player.transform);
            enemies[1] = Enemy(world.transform, melee, "Ground Guard", -6f, 0f, player.transform);
            enemies[2] = Enemy(world.transform, ranged, "Upper Guard", 9f, upper.bounds.max.y, player.transform);
            enemies[3] = Enemy(world.transform, melee, "East Guard", 18f, east.bounds.max.y, player.transform);
            var goal = GameObject.CreatePrimitive(PrimitiveType.Cube);
            goal.name = "Exit Beacon"; goal.transform.SetParent(world.transform);
            goal.transform.position = new Vector3(21f, .8f, 1f); goal.transform.localScale = new Vector3(.6f, 1.6f, .6f);
            goal.GetComponent<Renderer>().sharedMaterial = Material("Exit", new Color(.25f, .65f, 1f));
            goal.GetComponent<Collider>().enabled = false;
            var goalTarget = goal.AddComponent<MiniMapTarget>(); goalTarget.kind = MiniMapTargetKind.Goal; goalTarget.contributesToBounds = false;

            var map = WorldUIBuilder.ConfigureMiniMap(manager.screenUI, world.transform);
            manager.isLobby = false; manager.screenUI.currentMapText.text = "미니맵 테스트 구역";
            manager.screenUI.miniMap.gameObject.SetActive(true);
            manager.screenUI.gameplayHud.SetActive(true); manager.screenUI.lobbyHud.SetActive(false);
            PrefabUtility.RecordPrefabInstancePropertyModifications(manager);
            PrefabUtility.RecordPrefabInstancePropertyModifications(map);
            PrefabUtility.RecordPrefabInstancePropertyModifications(manager.screenUI.currentMapText);
            var fakeBackground = GameObject.Find("Test Lobby Background");
            if (fakeBackground != null) fakeBackground.GetComponent<Canvas>().enabled = false;
            var camera = Camera.main;
            camera.orthographic = true; camera.orthographicSize = 14f;
            camera.transform.SetPositionAndRotation(new Vector3(0f, 5.5f, -38f), Quaternion.identity);
            camera.backgroundColor = new Color(.08f, .11f, .15f);
            var light = UnityEngine.Object.FindFirstObjectByType<Light>();
            if (light != null) { light.intensity = 1.5f; light.transform.rotation = Quaternion.Euler(35f, -25f, 0f); }
            var demo = world.AddComponent<MiniMapTestWorld>();
            demo.manager = manager; demo.map = map; demo.player = player.GetComponent<DummyPlayerController>();
            demo.playerMarker = playerTarget; demo.enemies = enemies;
            AddInstructions();
            Physics.SyncTransforms(); map.Tick();
            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
            Directory.CreateDirectory("Captures/WorldUI");
            File.WriteAllText("Captures/WorldUI/live-minimap-build.txt", "Built 4 real enemy prefab instances, a real player, 7 collider-based map surfaces, and live minimap.\n" + scene.path);
            Debug.Log("[LiveMiniMap] Real test world saved: 4 enemies, player, collider geometry, and live map.");
        }
        private static BoxCollider Platform(Transform parent, string name, Vector3 position, Vector3 size, int layer)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube); go.name = name;
            go.transform.SetParent(parent); go.transform.position = position; go.transform.localScale = size;
            if (layer >= 0) go.layer = layer;
            go.GetComponent<Renderer>().sharedMaterial = Material("Platform", new Color(.27f, .37f, .45f));
            var marker = go.AddComponent<MiniMapTarget>(); marker.kind = MiniMapTargetKind.Geometry; marker.shape = go.GetComponent<BoxCollider>();
            return go.GetComponent<BoxCollider>();
        }
        private static Material Material(string name, Color color)
        {
            string folder = WorldUIBuilder.Folder + "/Materials";
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(WorldUIBuilder.Folder, "Materials");
            string path = folder + "/Minimap" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path); if (material != null) return material;
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            material = new Material(shader); material.color = color; AssetDatabase.CreateAsset(material, path); return material;
        }
        private static void PlaceOn(GameObject go, float x, float top)
        {
            var body = go.GetComponent<CharacterController>();
            go.transform.position = new Vector3(x, top + body.height * .5f - body.center.y + .05f, 0f);
        }
        private static void RefreshGuardSpawns(Transform root)
        {
            Physics.SyncTransforms();
            var names = new[] { "West Guard", "Ground Guard", "Upper Guard", "East Guard" };
            var platforms = new[] { "West Platform", "Main Floor", "Upper East Platform", "East Platform" };
            var x = new[] { -12f, -6f, 9f, 18f };
            for (int i = 0; i < names.Length; i++)
            {
                var enemy = root.Find(names[i]); var platform = root.Find(platforms[i]);
                if (enemy == null || platform == null) continue;
                enemy.gameObject.tag = MiniMapTarget.EnemyTag;
                PrefabUtility.RecordPrefabInstancePropertyModifications(enemy.gameObject);
                PlaceOn(enemy.gameObject, x[i], platform.GetComponent<BoxCollider>().bounds.max.y);
                PrefabUtility.RecordPrefabInstancePropertyModifications(enemy);
            }
        }
        private static EnemyHealth Enemy(Transform parent, GameObject prefab, string name, float x, float top, Transform player)
        {
            var enemy = (GameObject)PrefabUtility.InstantiatePrefab(prefab); enemy.name = name; enemy.transform.SetParent(parent);
            enemy.tag = MiniMapTarget.EnemyTag;
            PlaceOn(enemy, x, top);
            var controller = enemy.GetComponent<EnemyController>();
            var settings = new SerializedObject(controller);
            settings.FindProperty("target").objectReferenceValue = player;
            settings.FindProperty("detectionRange").floatValue = 4f;
            settings.FindProperty("logStateChanges").boolValue = false;
            settings.FindProperty("listenToDebugNoteEvents").boolValue = false;
            settings.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.RecordPrefabInstancePropertyModifications(controller);
            var debug = enemy.GetComponent<EnemyDebugOverlay>();
            if (debug != null)
            {
                var debugSettings = new SerializedObject(debug);
                foreach (var property in new[] { "showChaseRange", "showStateLabel", "showHealthBar" })
                    debugSettings.FindProperty(property).boolValue = false;
                debugSettings.ApplyModifiedPropertiesWithoutUndo(); PrefabUtility.RecordPrefabInstancePropertyModifications(debug);
            }
            var marker = enemy.AddComponent<MiniMapTarget>(); marker.kind = MiniMapTargetKind.Enemy;
            marker.contributesToBounds = false; marker.markerSize = 10f;
            return enemy.GetComponent<EnemyHealth>();
        }
        private static void AddInstructions()
        {
            var root = GameObject.Find("World UI Test Controls"); if (root == null) return;
            var go = new GameObject("Minimap Test Instructions", typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(root.transform, false);
            var rect = go.GetComponent<RectTransform>(); rect.anchorMin = rect.anchorMax = new Vector2(.5f, 0f);
            rect.anchoredPosition = new Vector2(0f, 80f); rect.sizeDelta = new Vector2(1400f, 45f);
            var text = go.GetComponent<TextMeshProUGUI>(); text.font = TMP_Settings.defaultFontAsset;
            text.fontSize = 24f; text.alignment = TextAlignmentOptions.Center; text.raycastTarget = false;
            text.text = "ARROWS: MOVE / UP: JUMP / J: ATTACK / K: DEFEAT NEAREST / R: RESPAWN    |    GREEN: PLAYER / RED: ENEMIES";
        }
        [MenuItem("Dystopian/World UI/Verify Live Minimap")]
        public static void Verify()
        {
            if (SceneManager.GetActiveScene().path != WorldUIBuilder.ScenePath) throw new InvalidOperationException("Open WorldUI_Test.");
            if (EditorApplication.isPlaying)
            {
                var demo = UnityEngine.Object.FindFirstObjectByType<MiniMapTestWorld>(); demo.StartCoroutine(demo.Verify());
            }
            else { SessionState.SetBool(VerifyKey, true); EditorApplication.isPlaying = true; }
        }
    }
}
