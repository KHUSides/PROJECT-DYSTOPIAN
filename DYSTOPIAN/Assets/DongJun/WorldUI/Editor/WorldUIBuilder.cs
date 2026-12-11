using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Dystopian.UI.Editor
{
    // Coordinates below use only the 1920x1080 game viewport in the non-Legacy Figma frames.
    public static class WorldUIBuilder
    {
        public const string Folder = "Assets/DongJun/WorldUI";
        public const string PrefabPath = Folder + "/Prefabs/WorldUI.prefab";
        public const string ScenePath = Folder + "/Scenes/WorldUI_Test.unity";
        private static TMP_FontAsset font, headingFont;
        private static Sprite circle;
        private static readonly Color Blue = new Color(.24f, .48f, .70f);
        private static readonly Color Green = new Color(.26f, .62f, .43f);
        private static readonly Color Orange = new Color(.74f, .40f, .24f);
        private static readonly Color Purple = new Color(.43f, .35f, .62f);
        private static readonly Vector2 TopCenter = new Vector2(.5f, 1f);

        [MenuItem("Dystopian/World UI/Build Prefab and Test Scene")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) throw new System.InvalidOperationException("Stop Play mode before building UI.");
            var openTest = SceneManager.GetSceneByPath(ScenePath);
            if (openTest.IsValid() && openTest.isDirty)
                throw new System.InvalidOperationException("Save the WorldUI test scene before regenerating it.");
            EnsureFolder(Folder + "/Prefabs");
            EnsureFolder(Folder + "/Scenes");
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/DongJun/Fonts/DenkiChipHangul SDF_New.asset");
            if (font == null) font = TMP_Settings.defaultFontAsset;
            headingFont = TMP_Settings.defaultFontAsset;
            circle = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            Scene previous = SceneManager.GetActiveScene();
            bool replaceActiveTest = previous.path == ScenePath;
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            var root = CreateUI();
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            root = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath), scene);
            CreateDemo(root.GetComponent<WorldUIManager>());
            var camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camera.tag = "MainCamera";
            camera.transform.position = new Vector3(0f, 0f, -10f);
            camera.GetComponent<Camera>().clearFlags = CameraClearFlags.SolidColor;
            camera.GetComponent<Camera>().backgroundColor = new Color(.12f, .16f, .20f);
            new GameObject("Directional Light", typeof(Light)).GetComponent<Light>().type = LightType.Directional;
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            if (openTest.IsValid()) EditorSceneManager.CloseScene(openTest, true);
            EditorSceneManager.SaveScene(scene, ScenePath);
            if (!replaceActiveTest && previous.IsValid())
            {
                EditorSceneManager.CloseScene(scene, true);
                SceneManager.SetActiveScene(previous);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[WorldUI] Built Figma viewport layout and game-over presentation: " + ScenePath);
        }
        private static GameObject CanvasRoot(string name, int order)
        {
            var root = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = order;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f); scaler.matchWidthOrHeight = .5f;
            return root;
        }
        private static GameObject CreateUI()
        {
            var root = CanvasRoot("World UI", 100);
            var manager = root.AddComponent<WorldUIManager>();
            // Existing project compatibility only; Figma's Legacy section is not used.
            root.AddComponent<WorldUILegacyPauseGuard>();
            manager.screenUI = root.AddComponent<ScreenUI>();
            manager.pauseUI = root.AddComponent<PauseUI>();
            manager.movieUI = root.AddComponent<MovieUI>();
            manager.popUpUI = root.AddComponent<PopUpUI>();
            manager.gameOverUI = root.AddComponent<GameOverUI>();
            manager.audioController = root.AddComponent<WorldUIAudio>();
            manager.audioController.countdownSource = root.AddComponent<AudioSource>();
            manager.audioController.countdownSource.playOnAwake = false;
            manager.audioController.countdownSource.ignoreListenerPause = true;
            // Standalone UI can reveal itself; async game flow disables this and calls RevealGameOver later.
            manager.autoRevealGameOver = true;
            CreateScreen(root.transform, manager.screenUI);
            CreateMovie(root.transform, manager);
            CreatePause(root.transform, manager.pauseUI);
            CreatePopup(root.transform, manager.popUpUI);
            CreateGameOver(root.transform, manager.gameOverUI);
            return root;
        }
        private static void CreateScreen(Transform parent, ScreenUI screen)
        {
            var root = Rect("Screen UI", parent, Vector2.zero, Vector2.zero); Stretch(root);
            screen.miniMap = Panel("MiniMap Image", root, new Vector2(176f, -174f), new Vector2(240f, 240f), new Color(.045f, .065f, .09f, .96f));
            Anchor(screen.miniMap, new Vector2(0f, 1f));
            screen.miniMap.gameObject.AddComponent<RectMask2D>();
            ConfigureMiniMap(screen);
            screen.currentMap = Rect("Current Map", root, new Vector2(176f, -325f), new Vector2(350f, 45f));
            Anchor(screen.currentMap, new Vector2(0f, 1f));
            screen.currentMapText = Text("Map Name", screen.currentMap, "로비", Vector2.zero, new Vector2(340f, 45f), 28f);
            screen.indicator = Disk("Indicator Image", root, new Vector2(-160.5f, 143.5f), 195f, Orange);
            Anchor(screen.indicator, new Vector2(1f, 0f));
            Text("Direction", screen.indicator, "→", Vector2.zero, new Vector2(170f, 140f), 105f);

            var lobby = Disk("Lobby Gold Image", root, new Vector2(160.5f, 143.5f), 195f, Green);
            Anchor(lobby, Vector2.zero);
            Disk("Gold Coin Image", lobby, new Vector2(-42f, 0f), 30f, new Color(.95f, .76f, .2f));
            Text("Gold Value", lobby, "0", new Vector2(20f, 0f), new Vector2(100f, 80f), 42f);
            screen.lobbyHud = lobby.gameObject;
            var gameplay = Rect("Gameplay Health", root, new Vector2(160.5f, 143.5f), new Vector2(195f, 195f));
            Anchor(gameplay, Vector2.zero); screen.gameplayHud = gameplay.gameObject;
            var health = Disk("Health Frame Image", gameplay, Vector2.zero, 195f, Green);
            var healthInner = Disk("Health Fill Image", health, Vector2.zero, 171f, new Color(.1f, .23f, .22f));
            Text("Health Value", healthInner, "0", Vector2.zero, new Vector2(150f, 90f), 40f);
            screen.additionalHud = new[] { lobby, gameplay };

            screen.mapNotice = Rect("Map Notice", root, new Vector2(0f, -335f), new Vector2(1000f, 230f));
            Anchor(screen.mapNotice, TopCenter);
            screen.mapNoticeGroup = screen.mapNotice.gameObject.AddComponent<CanvasGroup>();
            screen.mapNoticeText = Text("Stage Name", screen.mapNotice, "", Vector2.zero, new Vector2(1000f, 180f), 110f);
            Panel("Upper Rule Image", screen.mapNotice, new Vector2(0f, 110f), new Vector2(760f, 2f), new Color(.65f, .7f, .8f));
            Panel("Lower Rule Image", screen.mapNotice, new Vector2(0f, -110f), new Vector2(620f, 2f), new Color(.65f, .7f, .8f));
            screen.mapNotice.gameObject.SetActive(false);
            screen.hiddenOffset = new Vector2(0f, 650f);
        }
        internal static LiveMiniMap ConfigureMiniMap(ScreenUI screen, Transform worldRoot = null)
        {
            var map = screen.GetComponent<LiveMiniMap>();
            if (map == null) map = screen.gameObject.AddComponent<LiveMiniMap>();
            var label = screen.miniMap.Find("Label"); if (label != null) Object.DestroyImmediate(label.gameObject);
            screen.miniMap.GetComponent<Image>().color = new Color(.045f, .065f, .09f, .96f);
            if (screen.miniMap.GetComponent<RectMask2D>() == null) screen.miniMap.gameObject.AddComponent<RectMask2D>();
            map.viewport = screen.miniMap; map.worldRoot = worldRoot; map.autoTick = true;
            if (map.markerSprite == null) map.markerSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            RemoveAutomaticMapTick(screen);
            EditorUtility.SetDirty(map); return map;
        }
        // LiveMiniMap owns its LateUpdate. Keep the public event for external listeners.
        internal static void RemoveAutomaticMapTick(ScreenUI screen)
        {
            for (int i = screen.onMiniMapTick.GetPersistentEventCount() - 1; i >= 0; i--)
                if (screen.onMiniMapTick.GetPersistentTarget(i) is LiveMiniMap && screen.onMiniMapTick.GetPersistentMethodName(i) == "Tick")
                    UnityEditor.Events.UnityEventTools.RemovePersistentListener(screen.onMiniMapTick, i);
            EditorUtility.SetDirty(screen);
        }
        private static void CreateMovie(Transform parent, WorldUIManager manager)
        {
            var movie = manager.movieUI;
            var root = Rect("Movie UI", parent, Vector2.zero, Vector2.zero); Stretch(root);
            movie.movieCover_Upper = Panel("Upper Cover Image", root, new Vector2(0f, 98.5f), new Vector2(0f, 197f), Color.black);
            movie.movieCover_Upper.anchorMin = new Vector2(0f, 1f); movie.movieCover_Upper.anchorMax = Vector2.one;
            movie.movieCover_Below = Panel("Lower Cover Image", root, new Vector2(0f, -98.5f), new Vector2(0f, 197f), Color.black);
            movie.movieCover_Below.anchorMin = Vector2.zero; movie.movieCover_Below.anchorMax = new Vector2(1f, 0f);
            manager.movieDistance = 197f;
            movie.movieLyrics = Text("Lyrics", root, "", new Vector2(0f, 98.5f), new Vector2(1500f, 100f), 36f);
            Anchor(movie.movieLyrics.rectTransform, new Vector2(.5f, 0f));
            movie.movieLyrics.gameObject.SetActive(false);
        }
        private static void CreatePause(Transform parent, PauseUI pause)
        {
            var root = Rect("Pause UI", parent, Vector2.zero, Vector2.zero); Stretch(root);
            var dim = Panel("Backdrop Image", root, Vector2.zero, Vector2.zero, new Color(.05f, .07f, .12f, .22f), true); Stretch(dim);
            pause.bgFader = dim.gameObject.AddComponent<CanvasGroup>();
            pause.backdropButton = dim.gameObject.AddComponent<Button>(); pause.backdropButton.transition = Selectable.Transition.None;
            pause.menuGroup = Group("Initial Buttons", root, new Vector2(0f, 0f), new Vector2(900f, 450f));
            Anchor((RectTransform)pause.menuGroup.transform, TopCenter);
            pause.settingsButton = DiskButton("Settings Image", pause.menuGroup.transform, "설정", pause.foldedPosition, 175f, Blue);
            pause.resumeButton = DiskButton("Resume Image", pause.menuGroup.transform, "재개", pause.foldedPosition, 175f, Green);
            pause.offButton = DiskButton("Off Image", pause.menuGroup.transform, "종료", pause.foldedPosition, 175f, Orange);
            pause.outButton = DiskButton("Out Image", pause.menuGroup.transform, "나가기", pause.foldedPosition, 175f, Orange);
            pause.hubButton = DiskButton("Pause Hub Image", root, "", Vector2.zero, 323f, Purple);
            pause.pauseHub = pause.hubButton.GetComponent<RectTransform>(); Anchor(pause.pauseHub, TopCenter);
            pause.hubGroup = pause.pauseHub.gameObject.AddComponent<CanvasGroup>();
            pause.hubIcon = Text("Hub Pause Icon", pause.pauseHub, "II", new Vector2(0f, -75f), new Vector2(220f, 115f), 80f);
            pause.countDownUI = Text("Countdown", pause.pauseHub, "3", new Vector2(0f, -75f), new Vector2(240f, 130f), 110f);
            pause.pauseButton = Button("Corner Pause Image", root, "II", new Vector2(-43f, -43f), new Vector2(48f, 48f), Purple, 28f);
            Anchor(pause.pauseButton.GetComponent<RectTransform>(), Vector2.one);
            pause.pauseButtonGroup = pause.pauseButton.gameObject.AddComponent<CanvasGroup>();

            pause.settingsButtonChild = Group("Settings Flyout", root, new Vector2(-390f, -205.5f), new Vector2(210f, 210f));
            Anchor((RectTransform)pause.settingsButtonChild.transform, TopCenter);
            pause.syncButton = Button("Sync Image", pause.settingsButtonChild.transform, "싱크 조정", new Vector2(0f, 68f), new Vector2(176f, 50f), Blue, 24f);
            pause.gameSettingsButton = Button("Game Settings Image", pause.settingsButtonChild.transform, "게임 설정", Vector2.zero, new Vector2(176f, 50f), Blue, 24f);
            pause.keySettingsButton = Button("Key Settings Image", pause.settingsButtonChild.transform, "키 설정", new Vector2(12f, -68f), new Vector2(160f, 50f), Blue, 24f);
            pause.settingsBack = Button("Close Settings", pause.settingsButtonChild.transform, "×", new Vector2(-115f, 68f), new Vector2(28f, 28f), Blue, 24f);
            pause.offOrOutButtonChild = Group("Exit Flyout", root, new Vector2(450f, -205.5f), new Vector2(360f, 210f));
            Anchor((RectTransform)pause.offOrOutButtonChild.transform, TopCenter);
            var hint = Panel("Exit Hint Image", pause.offOrOutButtonChild.transform, new Vector2(0f, 68f), new Vector2(328f, 50f), Orange);
            pause.exitHintText = Text("Exit Hint", hint, "", Vector2.zero, new Vector2(320f, 46f), 23f);
            pause.exitYes = Button("Exit Yes Image", pause.offOrOutButtonChild.transform, "예", new Vector2(-55f, 0f), new Vector2(176f, 50f), Orange, 24f);
            pause.exitNo = Button("Exit No Image", pause.offOrOutButtonChild.transform, "아니오", new Vector2(-65f, -68f), new Vector2(176f, 50f), Orange, 24f);

            pause.confirmationPanel = Modal("Exit Confirmation", root, new Vector2(587f, 273f), new Color(.35f, .26f, .22f));
            pause.confirmationBackdrop = pause.confirmationPanel.transform.Find("Backdrop Image").GetComponent<Button>();
            Text("Warning", pause.confirmationPanel.transform, "!", new Vector2(0f, 65f), new Vector2(80f, 80f), 50f);
            pause.confirmationText = Text("Message", pause.confirmationPanel.transform, "", new Vector2(0f, -5f), new Vector2(550f, 70f), 28f);
            pause.confirmationAgree = Button("Agree Image", pause.confirmationPanel.transform, "확인", new Vector2(-145f, -105f), new Vector2(265f, 34f), Orange, 22f);
            pause.confirmationCancel = Button("Cancel Image", pause.confirmationPanel.transform, "취소", new Vector2(145f, -105f), new Vector2(265f, 34f), Blue, 22f);
            pause.syncAdjustChild = SettingsPage("Sync Adjustment", root, "싱크 조정");
            pause.syncOffsetLabel = Text("Offset", pause.syncAdjustChild.transform, "0 ms", new Vector2(0f, 30f), new Vector2(500f, 70f), 45f);
            var slider = Panel("Sync Slider Image", pause.syncAdjustChild.transform, new Vector2(0f, -60f), new Vector2(750f, 25f), new Color(.12f, .17f, .22f), true);
            var handle = Panel("Handle Image", slider, Vector2.zero, new Vector2(28f, 55f), Color.white, true);
            pause.syncOffset = slider.gameObject.AddComponent<Slider>(); pause.syncOffset.minValue = -250f; pause.syncOffset.maxValue = 250f;
            pause.syncOffset.wholeNumbers = true; pause.syncOffset.handleRect = handle; pause.syncOffset.targetGraphic = handle.GetComponent<Image>();
            pause.syncBack = PageBack(pause.syncAdjustChild.transform);
            pause.gameSettingsChild = SettingsPage("Game Settings", root, "게임 설정");
            var settingsTabs = new[] { "디스플레이", "그래픽", "소리", "언어" };
            for (int i = 0; i < settingsTabs.Length; i++)
                Text("Settings Tab " + i, pause.gameSettingsChild.transform, settingsTabs[i], new Vector2(-480f + i * 130f, 180f), new Vector2(120f, 40f), 23f);
            pause.gameSettingsBack = PageBack(pause.gameSettingsChild.transform);
            pause.keySettingsChild = SettingsPage("Key Settings", root, "키 설정");
            pause.keySettingsBack = PageBack(pause.keySettingsChild.transform);
            foreach (var group in new[] { pause.menuGroup, pause.hubGroup, pause.bgFader, pause.settingsButtonChild, pause.offOrOutButtonChild,
                pause.syncAdjustChild, pause.gameSettingsChild, pause.keySettingsChild, pause.confirmationPanel }) group.gameObject.SetActive(false);
            pause.countDownUI.gameObject.SetActive(false);
        }
        private static CanvasGroup SettingsPage(string name, Transform parent, string title)
        {
            var page = Group(name, parent, new Vector2(0f, -105f), new Vector2(1154f, 446f));
            Panel("Panel Image", page.transform, Vector2.zero, new Vector2(1154f, 446f), new Color(.30f, .27f, .34f), true);
            Text("Title", page.transform, title, new Vector2(0f, 140f), new Vector2(800f, 65f), 38f);
            return page;
        }
        private static Button PageBack(Transform parent) => Button("Back Image", parent, "닫기", new Vector2(0f, -170f), new Vector2(170f, 55f), Blue, 26f);
        private static void CreatePopup(Transform parent, PopUpUI popup)
        {
            popup.panel = Modal("Popup", parent, new Vector2(587f, 273f), new Color(.30f, .28f, .38f));
            popup.backdropButton = popup.panel.transform.Find("Backdrop Image").GetComponent<Button>();
            popup.kindImage = Disk("Kind Image", popup.panel.transform, new Vector2(0f, 75f), 55f, Orange).GetComponent<Image>();
            Text("Warning", popup.kindImage.transform, "!", Vector2.zero, new Vector2(50f, 50f), 35f);
            popup.messageText = Text("Message", popup.panel.transform, "", new Vector2(0f, -5f), new Vector2(540f, 80f), 28f);
            popup.agreeButton = Button("Agree Image", popup.panel.transform, "확인", new Vector2(-145f, -105f), new Vector2(265f, 34f), Green, 22f);
            popup.cancelButton = Button("Cancel Image", popup.panel.transform, "취소", new Vector2(145f, -105f), new Vector2(265f, 34f), Blue, 22f);
            popup.agreeText = popup.agreeButton.GetComponentInChildren<TMP_Text>();
            popup.cancelText = popup.cancelButton.GetComponentInChildren<TMP_Text>();
        }
        private static void CreateGameOver(Transform parent, GameOverUI over)
        {
            var panel = Panel("GameOver Presentation", parent, Vector2.zero, Vector2.zero, Color.clear, true); Stretch(panel);
            over.panel = panel.gameObject.AddComponent<CanvasGroup>();
            var results = Rect("Result Overlay", panel, Vector2.zero, Vector2.zero); Stretch(results);
            over.resultsGroup = results.gameObject.AddComponent<CanvasGroup>();
            over.title = LargeTitle("GAME", results, new Vector2(392.5f, -421.5f), 683f);
            over.overTitle = LargeTitle("OVER", results, new Vector2(1514f, -421.5f), 712f);
            over.stageValue = Stat(results, "스테이지 도달", 165.5f, "—");
            over.progressValue = Stat(results, "진행도", 392.5f, "0.0%");
            over.comboValue = Stat(results, "최고 콤보", 1553f, "0");
            over.damageValue = Stat(results, "입힌 피해량", 1780.5f, "0");
            over.result = Text("Additional Result", results, "", new Vector2(0f, -280f), new Vector2(1000f, 60f), 28f);
            var dialogue = Rect("NPC Dialogue", panel, Vector2.zero, Vector2.zero); Stretch(dialogue);
            over.dialogueGroup = dialogue.gameObject.AddComponent<CanvasGroup>();
            var bubble = Panel("Dialogue Bubble Image", dialogue, new Vector2(709f, -717f), new Vector2(400f, 65f), Blue);
            Anchor(bubble, new Vector2(0f, 1f));
            over.dialogueText = Text("Dialogue", bubble, "", Vector2.zero, new Vector2(385f, 60f), 28f);
            over.continuePrompt = Text("Continue Prompt", dialogue, "아무 키나 눌러 계속", new Vector2(0f, -280f), new Vector2(700f, 50f), 23f);
            over.upperCover = Panel("Upper Blackout Image", panel, Vector2.zero, new Vector2(0f, 540f), Color.black);
            over.upperCover.anchorMin = new Vector2(0f, 1f); over.upperCover.anchorMax = Vector2.one; over.upperCover.pivot = new Vector2(.5f, 1f);
            over.lowerCover = Panel("Lower Blackout Image", panel, Vector2.zero, new Vector2(0f, 540f), Color.black);
            over.lowerCover.anchorMin = Vector2.zero; over.lowerCover.anchorMax = new Vector2(1f, 0f); over.lowerCover.pivot = new Vector2(.5f, 0f);
            over.panel.gameObject.SetActive(false);
        }
        private static TMP_Text LargeTitle(string title, Transform parent, Vector2 position, float width)
        {
            var label = Text(title, parent, title, position, new Vector2(1400f, 539f), 450f);
            Anchor(label.rectTransform, new Vector2(0f, 1f));
            label.font = headingFont; label.rectTransform.localScale = new Vector3(width / 1400f, 1f, 1f);
            label.overflowMode = TextOverflowModes.Overflow;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            return label;
        }
        private static TMP_Text Stat(Transform parent, string category, float x, string value)
        {
            var label = Text(category, parent, category, new Vector2(x, -638f), new Vector2(210f, 40f), 29f);
            Anchor(label.rectTransform, new Vector2(0f, 1f));
            var content = Text(category + " Value", parent, value, new Vector2(x, -687f), new Vector2(200f, 40f), 32f);
            Anchor(content.rectTransform, new Vector2(0f, 1f)); return content;
        }
        private static void CreateDemo(WorldUIManager manager)
        {
            var backdrop = CanvasRoot("Test Lobby Background", 0);
            var column = Panel("Central Structure Image", backdrop.transform, new Vector2(0f, 65f), new Vector2(270f, 570f), new Color(.10f, .13f, .17f));
            Panel("Structure Base Image", backdrop.transform, new Vector2(0f, -250f), new Vector2(440f, 70f), new Color(.13f, .18f, .23f));
            Panel("Player Image", backdrop.transform, new Vector2(-10f, -240f), new Vector2(65f, 95f), Green);
            Panel("NPC Image", backdrop.transform, new Vector2(-235f, -278f), new Vector2(100f, 70f), Orange);
            var go = CanvasRoot("World UI Test Controls", 110);
            var demo = go.AddComponent<WorldUIDemo>(); demo.manager = manager;
            demo.status = Text("Status", go.transform, "", new Vector2(0f, 0f), new Vector2(1350f, 45f), 25f);
            Anchor(demo.status.rectTransform, TopCenter); demo.status.rectTransform.anchoredPosition = new Vector2(0f, -440f);
            demo.movingMarker = Panel("Scaled Time Marker Image", backdrop.transform, new Vector2(0f, 150f), new Vector2(35f, 35f), Green);
            demo.movie = DemoButton(go.transform, "영화", -600f);
            demo.map = DemoButton(go.transform, "맵 알림", -400f);
            demo.popup = DemoButton(go.transform, "팝업", -200f);
            demo.gameOver = DemoButton(go.transform, "게임오버", 0f);
            demo.result = DemoButton(go.transform, "결과 갱신", 200f);
            demo.reset = DemoButton(go.transform, "초기화", 400f);
            demo.lobby = DemoButton(go.transform, "로비/인게임", 600f);
        }
        private static Button DemoButton(Transform parent, string label, float x)
        {
            var button = Button(label, parent, label, new Vector2(x, 25f), new Vector2(180f, 42f), new Color(.18f, .22f, .28f), 23f);
            Anchor(button.GetComponent<RectTransform>(), new Vector2(.5f, 0f)); return button;
        }
        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int split = path.LastIndexOf('/');
            string parent = path.Substring(0, split); EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, path.Substring(split + 1));
        }
        private static RectTransform Rect(string name, Transform parent, Vector2 position, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false); rect.sizeDelta = size; rect.anchoredPosition = position; return rect;
        }
        private static void Anchor(RectTransform rect, Vector2 anchor) { rect.anchorMin = anchor; rect.anchorMax = anchor; }
        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
        }
        private static RectTransform Panel(string name, Transform parent, Vector2 position, Vector2 size, Color color, bool raycast = false)
        {
            var rect = Rect(name, parent, position, size);
            var image = rect.gameObject.AddComponent<Image>(); image.color = color; image.raycastTarget = raycast; return rect;
        }
        private static RectTransform Disk(string name, Transform parent, Vector2 position, float diameter, Color color)
        {
            var rect = Panel(name, parent, position, new Vector2(diameter, diameter), color);
            rect.GetComponent<Image>().sprite = circle; return rect;
        }
        private static Button DiskButton(string name, Transform parent, string label, Vector2 position, float diameter, Color color)
        {
            var button = Button(name, parent, label, position, new Vector2(diameter, diameter), color, 33f);
            button.GetComponent<Image>().sprite = circle; return button;
        }
        private static CanvasGroup Group(string name, Transform parent, Vector2 pos, Vector2 size) => Rect(name, parent, pos, size).gameObject.AddComponent<CanvasGroup>();
        private static CanvasGroup Modal(string name, Transform parent, Vector2 size, Color color)
        {
            var blocker = Panel(name, parent, Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, .42f), true); Stretch(blocker);
            var backdrop = Panel("Backdrop Image", blocker, Vector2.zero, Vector2.zero, Color.clear, true); Stretch(backdrop);
            backdrop.gameObject.AddComponent<Button>().transition = Selectable.Transition.None;
            Panel("Content Image", blocker, Vector2.zero, size, color, true);
            var group = blocker.gameObject.AddComponent<CanvasGroup>(); blocker.gameObject.SetActive(false); return group;
        }
        private static TMP_Text Text(string name, Transform parent, string text, Vector2 position, Vector2 size, float fontSize = 30f)
        {
            var rect = Rect(name, parent, position, size);
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.font = font; label.text = text; label.fontSize = fontSize;
            label.alignment = TextAlignmentOptions.Center; label.raycastTarget = false; label.color = Color.white; return label;
        }
        private static Button Button(string name, Transform parent, string text, Vector2 position, Vector2 size, Color color, float fontSize = 30f)
        {
            var rect = Panel(name, parent, position, size, color, true);
            var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = rect.GetComponent<Image>();
            Text("Label", rect, text, Vector2.zero, size - new Vector2(8f, 8f), fontSize); return button;
        }
    }
}
