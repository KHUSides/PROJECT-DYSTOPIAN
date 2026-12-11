using System.Collections;
using System.Collections.Generic;
using Dystopian.EnemyTest;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Dystopian.UI
{
    // Reads existing map/combat APIs; does not replace their camera or movement rules.
    [DefaultExecutionOrder(600)]
    public sealed class StageWorldUIBridge : MonoBehaviour
    {
        public WorldUIManager manager;
        public AdditiveMapFlow maps;
        public SideViewCameraFollow cameraController;
        public LiveMiniMap miniMap;
        public IndicatorUI indicator;
        public Image healthFill;
        public TMP_Text healthValue;
        [Min(1)] public int merlinPatternInterval = 2;
        public bool completeEmptyEncounters = true;
        public bool hidePrototypeLabels = true;
        public AdditiveMapSection Section { get; private set; }
        public int RemainingEnemies { get; private set; }
        public int StageNumber { get; private set; }
        private PlayerHealth health;
        private bool battleHadLivingEnemies;
        private float nextScan;
        private MerlinBossCombat bossCombat;
        private MiniMapTarget bossTarget;
        private bool lobbyReturning;
        private bool hadLobbyHandler;
        private readonly List<GameObject> hiddenDebugObjects = new List<GameObject>();

        private void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            manager.onReturnToLobby.AddListener(ReturnToLobby);
            hadLobbyHandler = manager.HasLobbyHandler;
            manager.HasLobbyHandler = true;
            for (int i = 0; i < SceneManager.sceneCount; i++) PrepareScene(SceneManager.GetSceneAt(i));
            health = maps.Player.GetComponent<PlayerHealth>();
            AddMarker(maps.Player.gameObject, MiniMapTargetKind.Player);
            AddDamageAdapter(maps.Player.gameObject);
        }
        private void Start()
        {
            if (hidePrototypeLabels)
                foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                {
                    var status = canvas.transform.Find("ReinforceStatus");
                    if (status != null) HideDebugObject(status.gameObject);
                }
        }
        private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => PrepareScene(scene);
        private void PrepareScene(Scene scene)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name == "PrototypeMap")
                {
                    foreach (var collider in root.GetComponentsInChildren<BoxCollider>(true))
                        if (!collider.isTrigger && collider.GetComponent<Renderer>() != null)
                            AddMarker(collider.gameObject, MiniMapTargetKind.Geometry).shape = collider;
                    if (hidePrototypeLabels)
                    {
                        var background = root.transform.Find("Background");
                        if (background != null) HideDebugObject(background.gameObject);
                        foreach (var label in root.GetComponentsInChildren<TMPro.TextMeshPro>(true))
                            if (label.name == "SectionLabel" || label.name == "Section Name" || label.name == "Label") HideDebugObject(label.gameObject);
                        foreach (var label in root.GetComponentsInChildren<TextMesh>(true))
                            if (label.name == "RoomLabel") HideDebugObject(label.gameObject);
                    }
                }
                ConnectDamageAdapters(root);
            }
        }
        private static void ConnectDamageAdapters(GameObject root)
        {
            foreach (var enemy in root.GetComponentsInChildren<EnemyHealth>(true)) AddDamageAdapter(enemy.gameObject);
            foreach (var boss in root.GetComponentsInChildren<BossHealth>(true)) AddDamageAdapter(boss.gameObject);
        }
        private static void AddDamageAdapter(GameObject go)
        {
            if (go.GetComponent<StageDamageAdapter>() == null) go.AddComponent<StageDamageAdapter>();
        }
        private void HideDebugObject(GameObject go)
        {
            if (!go.activeSelf) return;
            hiddenDebugObjects.Add(go); go.SetActive(false);
        }
        private static MiniMapTarget AddMarker(GameObject go, MiniMapTargetKind kind)
        {
            var marker = go.GetComponent<MiniMapTarget>();
            if (marker == null) marker = go.AddComponent<MiniMapTarget>();
            marker.kind = kind; marker.contributesToBounds = kind == MiniMapTargetKind.Geometry;
            if (kind == MiniMapTargetKind.Player) marker.markerSize = 12f;
            return marker;
        }
        private void LateUpdate()
        {
            if (maps == null || !maps.IsReady || maps.CurrentSection == null) return;
            if (Section != maps.CurrentSection)
            {
                Section = maps.CurrentSection;
                battleHadLivingEnemies = false;
                StageNumber = GetStageNumber(Section.gameObject.scene.name);
                manager.SetLobby(maps.CurrentIndex == 0);
                manager.RefreshCurrentMap(DisplayName(Section.gameObject.scene.name));
                miniMap.sceneHandleFilter = Section.gameObject.scene.handle;
                miniMap.projectionRoot = Section.movementPlane;
                miniMap.worldRoot = null;
                RefreshTargets();
            }
            if (Time.unscaledTime >= nextScan) RefreshTargets();
            RemainingEnemies = 0;
            int sceneHandle = Section.gameObject.scene.handle;
            foreach (var enemy in MiniMapTarget.Active)
                if (enemy != null && enemy.IsLivingEnemyIn(sceneHandle)) RemainingEnemies++;
            var battle = SubstageBattle.Active;
            if (battle != null && battle.Section == Section && RemainingEnemies > 0) battleHadLivingEnemies = true;
            if (completeEmptyEncounters && battleHadLivingEnemies && RemainingEnemies == 0 && battle != null && battle.Section == Section)
                battle.CompleteBattle();
            if (health != null)
            {
                healthValue.SetText("{0}", health.CurrentHealth);
                healthFill.fillAmount = health.HealthRate;
            }
            TickIndicator();
        }
        public void RefreshTargets()
        {
            if (Section == null) return;
            foreach (var root in Section.gameObject.scene.GetRootGameObjects()) ConnectDamageAdapters(root);
            bossCombat = null; bossTarget = null;
            // Unity's tag index avoids walking every Transform in the loaded maps.
            foreach (var actor in GameObject.FindGameObjectsWithTag(MiniMapTarget.EnemyTag))
            {
                var marker = AddMarker(actor, MiniMapTargetKind.Enemy);
                if (actor.scene != Section.gameObject.scene || !marker.IsTrackedEnemy || bossCombat != null) continue;
                bossCombat = actor.GetComponentInParent<MerlinBossCombat>();
                if (bossCombat != null) bossTarget = marker;
            }
            nextScan = Time.unscaledTime + .5f;
        }
        public void TickIndicator()
        {
            if (Section == null || cameraController == null || maps.Player == null) return;
            if (bossCombat != null && bossTarget != null && bossTarget.IsLivingEnemyIn(Section.gameObject.scene.handle))
                indicator.ShowBossAttacks(bossCombat.SingleNoteCounter, merlinPatternInterval);
            else if (SubstageBattle.Active != null && SubstageBattle.Active.Section == Section && SubstageBattle.Active.IsRunning)
                indicator.ShowRemaining(RemainingEnemies);
            else if (StageNumber >= 5) indicator.ShowUnknown();
            else if (Section.nextGate != null)
                indicator.PointTo(maps.Player.transform, Section.nextGate.transform.TransformPoint(Section.nextGate.center), cameraController.ControlledCamera);
            else indicator.Hide();
        }
        public void ReturnToLobby() { if (!lobbyReturning) StartCoroutine(ReturnRoutine()); }
        private IEnumerator ReturnRoutine()
        {
            lobbyReturning = true;
            yield return maps.TeleportTo(0, new Vector3(2f, .08f, 0f));
            lobbyReturning = false;
        }
        public static int GetStageNumber(string sceneName)
        {
            if (sceneName == "Stage_Test") return 1;
            if (sceneName.StartsWith("Stage") && sceneName.Length > 5 && char.IsDigit(sceneName[5])) return sceneName[5] - '0';
            return 0;
        }
        private static string DisplayName(string name)
        {
            if (name == "Lobby_Test") return "로비";
            if (name == "Stage_Test") return "부서진 왕궁 (1) - 1";
            return name.Replace("_Sub", " - ").Replace("_BossRoom", " 보스").Replace("Stage", "스테이지 ");
        }
        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            foreach (var go in hiddenDebugObjects) if (go != null) go.SetActive(true);
            hiddenDebugObjects.Clear();
            if (manager == null) return;
            manager.onReturnToLobby.RemoveListener(ReturnToLobby);
            manager.HasLobbyHandler = hadLobbyHandler;
        }
    }
}
