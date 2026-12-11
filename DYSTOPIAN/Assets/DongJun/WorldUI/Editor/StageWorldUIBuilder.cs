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
    public static class StageWorldUIBuilder
    {
        public const string CorePath = "Assets/DongJun/Scenes/AddtiveScenes/Core.unity";
        public const string FirstStagePath = "Assets/DongJun/Scenes/AddtiveScenes/Stage_Test/Stage_Test.unity";
        [MenuItem("Dystopian/World UI/Connect Stage HUD")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode first.");
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("Save open scenes before connecting stage HUD.");
            EnsureEnemyTag();
            var core = EditorSceneManager.OpenScene(CorePath, OpenSceneMode.Single);
            var maps = UnityEngine.Object.FindFirstObjectByType<AdditiveMapFlow>();
            var camera = UnityEngine.Object.FindFirstObjectByType<SideViewCameraFollow>();
            var manager = UnityEngine.Object.FindFirstObjectByType<WorldUIManager>();
            if (manager == null)
                manager = ((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(WorldUIBuilder.PrefabPath), core)).GetComponent<WorldUIManager>();
            var bridge = manager.GetComponent<StageWorldUIBridge>();
            if (bridge == null) bridge = manager.gameObject.AddComponent<StageWorldUIBridge>();
            bridge.manager = manager; bridge.maps = maps; bridge.cameraController = camera;
            bridge.miniMap = WorldUIBuilder.ConfigureMiniMap(manager.screenUI);
            bridge.miniMap.worldRoot = null; bridge.miniMap.projectionRoot = null;
            bridge.indicator = ConfigureIndicator(manager);
            ConfigureOffscreenIndicators(bridge);
            var preview = manager.GetComponent<StageUIPreviewControls>();
            if (preview == null) preview = manager.gameObject.AddComponent<StageUIPreviewControls>();
            preview.bridge = bridge;
            var gameplay = manager.screenUI.gameplayHud.transform;
            bridge.healthFill = gameplay.Find("Health Frame Image").GetComponent<Image>();
            bridge.healthFill.type = Image.Type.Filled; bridge.healthFill.fillMethod = Image.FillMethod.Radial360;
            bridge.healthFill.fillOrigin = 2; bridge.healthFill.fillClockwise = true;
            bridge.healthValue = gameplay.GetComponentInChildren<TMP_Text>(true);
            var health = maps.Player.GetComponent<PlayerHealth>();
            int playerLayer = LayerMask.NameToLayer("Player");
            if (playerLayer >= 0) maps.Player.gameObject.layer = playerLayer;
            if (health != null && health.IsEmpty)
            {
                health.SetHealth(health.MaxHealth); EditorUtility.SetDirty(health);
            }
            bridge.healthValue.text = health != null ? health.CurrentHealth.ToString() : "";
            var view = UnityEngine.Object.FindFirstObjectByType<Camera>();
            view.clearFlags = CameraClearFlags.SolidColor; view.backgroundColor = new Color(.08f, .11f, .15f);
            manager.isLobby = true;
            PrefabUtility.RecordPrefabInstancePropertyModifications(manager);
            PrefabUtility.RecordPrefabInstancePropertyModifications(bridge.miniMap);
            PrefabUtility.RecordPrefabInstancePropertyModifications(bridge.healthFill);
            PrefabUtility.RecordPrefabInstancePropertyModifications(bridge.healthValue);
            EditorSceneManager.MarkSceneDirty(core); EditorSceneManager.SaveScene(core);
            PlaceFirstStageEnemies(maps.Player.transform);
            SceneManager.SetActiveScene(core);
            AssetDatabase.SaveAssets();
            Debug.Log("[StageWorldUI] Core connected to actual stage camera, live map, health and indicator; first stage has 4 real enemies.");
        }
        [MenuItem("Dystopian/World UI/Connect Offscreen Enemy Indicators")]
        public static void ConnectOffscreenIndicators()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode first.");
            var scene = SceneManager.GetActiveScene();
            if (scene.path != CorePath || scene.isDirty) throw new InvalidOperationException("Open and save Core first.");
            var bridge = UnityEngine.Object.FindFirstObjectByType<StageWorldUIBridge>();
            if (bridge == null) throw new InvalidOperationException("Connect the stage HUD first.");
            EnsureEnemyTag();
            ConfigureOffscreenIndicators(bridge);
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            PlaceFirstStageEnemies(bridge.maps.Player.transform);
            SceneManager.SetActiveScene(scene);
        }
        internal static void EnsureEnemyTag()
        {
            var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var tags = settings.FindProperty("tags");
            for (int i = 0; i < tags.arraySize; i++) if (tags.GetArrayElementAtIndex(i).stringValue == MiniMapTarget.EnemyTag) return;
            tags.InsertArrayElementAtIndex(tags.arraySize);
            tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = MiniMapTarget.EnemyTag;
            settings.ApplyModifiedProperties(); AssetDatabase.SaveAssets();
        }
        private static void ConfigureOffscreenIndicators(StageWorldUIBridge bridge)
        {
            var parent = bridge.manager.screenUI.indicator.parent;
            var root = parent.Find("Offscreen Enemy Indicators") as RectTransform;
            if (root == null)
            {
                root = Rect("Offscreen Enemy Indicators", parent, Vector2.zero);
                root.anchorMin = Vector2.zero; root.anchorMax = Vector2.one;
                root.offsetMin = root.offsetMax = Vector2.zero;
                root.SetAsFirstSibling();
            }
            var view = root.GetComponent<OffscreenEnemyUI>();
            if (view == null) view = root.gameObject.AddComponent<OffscreenEnemyUI>();
            view.bridge = bridge; view.font = bridge.manager.screenUI.currentMapText.font;
            view.arrowSprite = bridge.indicator.arrow.GetComponent<Image>().sprite;
            EditorUtility.SetDirty(view);
        }
        private static IndicatorUI ConfigureIndicator(WorldUIManager manager)
        {
            var root = manager.screenUI.indicator;
            var existing = root.GetComponent<IndicatorUI>(); if (existing != null) return existing;
            var old = root.Find("Direction"); if (old != null) old.gameObject.SetActive(false);
            var widget = root.gameObject.AddComponent<IndicatorUI>();
            var font = manager.screenUI.currentMapText.font;
            var circle = root.GetComponent<Image>().sprite;
            widget.arrow = Rect("Direction Arrow", root, new Vector2(105f, 105f));
            var image = widget.arrow.gameObject.AddComponent<Image>();
            image.sprite = ArrowSprite(); image.raycastTarget = false; image.color = Color.white;
            widget.arrowGroup = widget.arrow.gameObject.AddComponent<CanvasGroup>();
            widget.information = Rect("Indicator Information", root, new Vector2(165f, 150f));
            widget.informationGroup = widget.information.gameObject.AddComponent<CanvasGroup>();
            widget.caption = Label("Caption", widget.information, font, 27f, new Vector2(0f, 37f), new Vector2(165f, 40f));
            widget.value = Label("Value", widget.information, font, 68f, new Vector2(0f, -12f), new Vector2(155f, 95f));
            var ring = Rect("Boss Pattern Fill Image", root, new Vector2(195f, 195f));
            ring.SetAsFirstSibling();
            widget.patternFill = ring.gameObject.AddComponent<Image>(); widget.patternFill.sprite = circle;
            widget.patternFill.type = Image.Type.Filled; widget.patternFill.fillMethod = Image.FillMethod.Radial360;
            widget.patternFill.fillOrigin = 2; widget.patternFill.fillClockwise = true;
            widget.patternFill.color = new Color(1f, .85f, .35f); widget.patternFill.raycastTarget = false;
            var center = Rect("Indicator Inner Image", root, new Vector2(171f, 171f)); center.SetSiblingIndex(1);
            var inner = center.gameObject.AddComponent<Image>(); inner.sprite = circle; inner.color = new Color(.2f, .105f, .07f); inner.raycastTarget = false;
            root.GetComponent<Image>().color = new Color(.74f, .4f, .24f);
            widget.patternFill.gameObject.SetActive(false);
            return widget;
        }
        private static RectTransform Rect(string name, Transform parent, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false); rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * .5f;
            rect.sizeDelta = size; return rect;
        }
        private static TMP_Text Label(string name, Transform parent, TMP_FontAsset font, float size, Vector2 pos, Vector2 rectSize)
        {
            var rect = Rect(name, parent, rectSize); rect.anchoredPosition = pos;
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>(); text.font = font; text.fontSize = size;
            text.alignment = TextAlignmentOptions.Center; text.raycastTarget = false; text.text = ""; return text;
        }
        private static Sprite ArrowSprite()
        {
            string path = WorldUIBuilder.Folder + "/Materials/IndicatorArrow.png";
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path); if (sprite != null) return sprite;
            var texture = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            var pixels = new Color[4096];
            for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++)
            {
                bool shaft = x >= 8 && x <= 36 && y >= 25 && y <= 38;
                bool head = x >= 29 && x <= 57 && Mathf.Abs(y - 31.5f) <= (57 - x);
                pixels[y * 64 + x] = shaft || head ? Color.white : Color.clear;
            }
            texture.SetPixels(pixels); texture.Apply(); File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture); AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
            importer.filterMode = FilterMode.Point; importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency = true; importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
        private static void PlaceFirstStageEnemies(Transform player)
        {
            var scene = SceneManager.GetSceneByPath(FirstStagePath);
            if (!scene.isLoaded) scene = EditorSceneManager.OpenScene(FirstStagePath, OpenSceneMode.Additive);
            if (!scene.GetRootGameObjects().Any(g => g.name == "Stage UI Test Enemies"))
            {
                var root = new GameObject("Stage UI Test Enemies"); SceneManager.MoveGameObjectToScene(root, scene);
                for (int i = 0; i < 4; i++)
                {
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/JiSeon/Prefabs/Enemies/ArmoredGuard_Melee.prefab");
                    var enemy = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene); enemy.name = "Stage Guard " + (i + 1);
                    enemy.transform.SetParent(root.transform); var body = enemy.GetComponent<CharacterController>();
                    enemy.transform.position = new Vector3(30f + 5f * i, body.height * .5f - body.center.y + .05f, 0f);
                    foreach (var behaviour in enemy.GetComponents<MonoBehaviour>())
                    {
                        var settings = new SerializedObject(behaviour);
                        foreach (var name in new[] { "logStateChanges", "logHealthChanges", "logAttacks", "showChaseRange", "showStateLabel", "showHealthBar" })
                        { var property = settings.FindProperty(name); if (property != null) property.boolValue = false; }
                        // Target is in Core; resolve at runtime through the existing enemy target search.
                        var target = settings.FindProperty("target"); if (target != null) target.objectReferenceValue = null;
                        settings.ApplyModifiedPropertiesWithoutUndo(); PrefabUtility.RecordPrefabInstancePropertyModifications(behaviour);
                    }
                    PrefabUtility.RecordPrefabInstancePropertyModifications(enemy.transform);
                    var marker = enemy.AddComponent<MiniMapTarget>(); marker.kind = MiniMapTargetKind.Enemy; marker.contributesToBounds = false;
                }
            }
            var section = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<AdditiveMapSection>(true)).First();
            var guards = scene.GetRootGameObjects().First(g => g.name == "Stage UI Test Enemies");
            foreach (Transform guard in guards.transform)
            {
                guard.gameObject.tag = MiniMapTarget.EnemyTag;
                PrefabUtility.RecordPrefabInstancePropertyModifications(guard.gameObject);
            }
            var toggle = new SerializedObject(section.GetComponent<SubstageBattleToggle>());
            toggle.FindProperty("battleEnabled").boolValue = true; toggle.ApplyModifiedPropertiesWithoutUndo();
            section.GetComponent<SubstageBattle>().enabled = true;
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        }
    }
}
