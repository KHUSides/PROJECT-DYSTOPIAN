using System;
using System.Collections;
using System.IO;
using System.Linq;
using Dystopian.EnemyTest;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dystopian.UI.Editor
{
    public static class StageWorldUIChecks
    {
        private static int assertions;
        private static readonly string Folder = Path.GetFullPath("Captures/WorldUI");
        public static string Result { get; private set; }
        public static void StartChecks()
        {
            var bridge = UnityEngine.Object.FindFirstObjectByType<StageWorldUIBridge>();
            if (!Application.isPlaying || bridge == null) throw new InvalidOperationException("Play Core first.");
            Directory.CreateDirectory(Folder); assertions = 0; Result = "RUNNING";
            bridge.StartCoroutine(Guard(Checks(bridge)));
        }
        private static IEnumerator Guard(IEnumerator work)
        {
            while (true)
            {
                object next; bool more;
                try { more = work.MoveNext(); next = more ? work.Current : null; }
                catch (Exception e)
                {
                    Result = "FAIL: " + e; File.WriteAllText(Path.Combine(Folder, "stage-hud-verification.txt"), Result);
                    Debug.LogError("[StageWorldUI Checks] " + Result); yield break;
                }
                if (!more) break;
                yield return next;
            }
            Result = "PASS: " + assertions + " assertions\nActual stage camera, current-scene map, directional indicator, remaining enemies, health, pause/movie, scene streaming, stage-5 unknown direction and real Merlin attack counter verified.";
            File.WriteAllText(Path.Combine(Folder, "stage-hud-verification.txt"), Result);
            Debug.Log("[StageWorldUI Checks] " + Result); EditorApplication.isPlaying = false;
        }
        private static void Check(bool value, string message)
        {
            assertions++; if (!value) throw new InvalidOperationException(message);
        }
        private static IEnumerator Checks(StageWorldUIBridge b)
        {
            float timeout = Time.realtimeSinceStartup + 20f;
            while (!b.maps.IsReady && Time.realtimeSinceStartup < timeout) yield return null;
            Check(b.maps.IsReady, "Core map initialization");
            yield return new WaitForSecondsRealtime(.2f);
            Check(b.manager.isLobby && b.indicator.Mode == IndicatorMode.Direction, "Lobby entrance guidance");
            Check(!b.miniMap.viewport.gameObject.activeInHierarchy, "Lobby map hidden");
            var camera = b.cameraController.ControlledCamera;
            b.indicator.PointTo(b.maps.Player.transform, b.maps.Player.transform.position + camera.transform.up * 5f, camera);
            Check(Mathf.Abs(Mathf.DeltaAngle(b.indicator.DirectionAngle, 90f)) < .1f, "Arrow projects upward in camera coordinates");
            b.indicator.PointTo(b.maps.Player.transform, b.maps.Player.transform.position - camera.transform.right * 5f, camera);
            Check(Mathf.Abs(Mathf.DeltaAngle(b.indicator.DirectionAngle, 180f)) < .1f, "Arrow projects left in camera coordinates");
            yield return b.maps.TeleportTo(1, new Vector3(28f, .08f, 0f));
            yield return new WaitForSecondsRealtime(.5f);
            Check(!b.manager.isLobby && b.Section.routeIndex == 1, "Actual first-stage UI");
            Check(SubstageBattle.Active != null && SubstageBattle.Active.IsRunning, "Actual encounter began");
            Check(b.indicator.Mode == IndicatorMode.RemainingEnemies && b.indicator.DisplayedCount == 4, "Four real enemies counted");
            Check(b.miniMap.VisibleEnemies == 4 && b.miniMap.VisiblePlayers == 1 && b.miniMap.VisibleGeometry >= 4, "Actual current-stage minimap");
            Check(camera.orthographicSize < 8f, "Stage framing replaces whole-room preview");
            var health = b.maps.Player.GetComponent<PlayerHealth>();
            Check(health.CurrentHealth == health.MaxHealth && b.healthValue.text == health.CurrentHealth.ToString(), "Initial player health connected");
            health.SetHealth(75); yield return null; yield return null;
            Check(b.healthValue.text == "75" && Mathf.Abs(b.healthFill.fillAmount - health.HealthRate) < .01f, "Actual health updates HUD");
            health.SetHealth(health.MaxHealth);
            var enemies = b.Section.gameObject.scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<EnemyHealth>()).ToArray();
            Check(enemies.Length == 4, "Four source enemy prefab instances");
            foreach (var enemy in enemies) enemy.GetComponent<EnemyController>().SetExternalMovementLock(true);
            var nearBody = enemies[0].GetComponent<CharacterController>();
            var originalPosition = enemies[0].transform.position;
            nearBody.enabled = false; enemies[0].transform.position = b.maps.Player.transform.position + Vector3.right * 1.2f; nearBody.enabled = true;
            Physics.SyncTransforms(); int enemyHealthBefore = enemies[0].CurrentHealth;
            int playerHealthBefore = health.CurrentHealth;
            b.maps.Player.PerformNormalAttack();
            Check(enemies[0].CurrentHealth < enemyHealthBefore, "Real player attack damages existing enemy through adapter");
            Check(health.CurrentHealth == playerHealthBefore, "Player attack never damages its owner");
            enemies[0].GetComponent<EnemyMeleeCombat>().TrySingleNoteAttack();
            Check(health.CurrentHealth < playerHealthBefore, "Real enemy attack damages existing player through adapter");
            Check(enemies[0].GetComponent<EnemyController>().CurrentTarget == b.maps.Player.transform, "Enemy detects Core player");
            nearBody.enabled = false; enemies[0].transform.position = originalPosition; nearBody.enabled = true;
            enemies[0].ResetHealth(); health.SetHealth(health.MaxHealth);
            float before = camera.transform.position.x;
            var character = b.maps.Player.GetComponent<CharacterController>();
            character.enabled = false; b.maps.Player.transform.position += Vector3.right * 10f; character.enabled = true;
            yield return new WaitForSecondsRealtime(.7f);
            Check(camera.transform.position.x > before + 1f, "Existing camera follows inside battle bounds");
            var extra = new GameObject("Other Scene Enemy");
            extra.tag = MiniMapTarget.EnemyTag;
            SceneManager.MoveGameObjectToScene(extra, b.gameObject.scene);
            extra.AddComponent<EnemyHealth>(); var marker = extra.AddComponent<MiniMapTarget>(); marker.kind = MiniMapTargetKind.Enemy;
            b.miniMap.Tick();
            Check(b.miniMap.VisibleEnemies == 4 && b.RemainingEnemies == 4, "Other-scene enemies excluded");
            UnityEngine.Object.Destroy(extra);
            yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot(Path.Combine(Folder, "stage-combat.png")); yield return null;
            enemies[0].Kill(); yield return null; yield return null;
            Check(b.indicator.DisplayedCount == 3 && b.miniMap.VisibleEnemies == 3, "Death immediately updates count and map");
            enemies[0].ResetHealth(); yield return null; yield return null;
            Check(b.indicator.DisplayedCount == 4 && b.miniMap.VisibleEnemies == 4, "Respawn updates count and map");
            enemies[1].gameObject.SetActive(false); yield return null; yield return null;
            Check(b.indicator.DisplayedCount == 3, "Inactive enemy excluded");
            enemies[1].gameObject.SetActive(true); yield return null; yield return null;
            Check(b.indicator.DisplayedCount == 4, "Reactivated enemy counted");
            b.manager.Pause(); yield return new WaitForSecondsRealtime(.15f);
            Check(Time.timeScale == 0f && b.manager.State == WorldUIState.Paused, "Stage pause");
            b.manager.Resume();
            Check(b.manager.State == WorldUIState.CountingDown, "In-game musical count-in");
            yield return new WaitForSecondsRealtime(60f / b.manager.CurrentBpm * 4f + .15f);
            Check(Time.timeScale == 1f && b.manager.State == WorldUIState.Playing, "Count-in resumes simulation");
            b.manager.MovieStart(.02f, 110f); yield return new WaitForSecondsRealtime(.05f);
            Check(!b.manager.CanPause && !b.manager.screenUI.IsShown, "Movie hides HUD and locks pause");
            b.manager.MovieEnd(.02f, 110f); yield return new WaitForSecondsRealtime(.05f);
            Check(b.manager.CanPause && b.manager.screenUI.IsShown, "Movie restores HUD");
            foreach (var enemy in enemies) enemy.Kill(); yield return null; yield return null;
            Check(SubstageBattle.Active == null && b.maps.HasClearedSection(1), "Last enemy clears encounter");
            Check(b.indicator.Mode == IndicatorMode.Direction && b.miniMap.VisibleEnemies == 0, "Clear returns to guidance");
            yield return new WaitForSecondsRealtime(.25f);
            yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot(Path.Combine(Folder, "stage-guide.png")); yield return null;

            var bossPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/JiSeon/Prefabs/Bosses/Merlin/MerlinBoss.prefab");
            var boss = UnityEngine.Object.Instantiate(bossPrefab, new Vector3(44f, .05f, 0f), Quaternion.identity);
            boss.tag = MiniMapTarget.EnemyTag;
            SceneManager.MoveGameObjectToScene(boss, b.Section.gameObject.scene);
            yield return new WaitForSecondsRealtime(.7f); b.RefreshTargets(); yield return null; yield return null;
            Check(b.indicator.Mode == IndicatorMode.BossAttacks, "Actual Merlin selects boss indicator");
            var combat = boss.GetComponent<MerlinBossCombat>(); boss.GetComponent<BossController>().ForceTarget(b.maps.Player.transform);
            combat.HandleSingleNoteAttack(); yield return null; yield return null;
            Check(combat.SingleNoteCounter == 1 && b.indicator.DisplayedCount == 1, "Actual boss attack counter");
            yield return new WaitForSecondsRealtime(.3f);
            Check(b.indicator.NextAttackIsPattern && b.indicator.patternFill.fillAmount > .99f, "Ring predicts next pattern attack");
            yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot(Path.Combine(Folder, "stage-boss-indicator.png")); yield return null;
            combat.HandleSingleNoteAttack(); yield return null; yield return null;
            yield return new WaitForSecondsRealtime(.3f);
            Check(b.indicator.DisplayedCount == 2 && !b.indicator.NextAttackIsPattern && b.indicator.patternFill.fillAmount < .01f, "Pattern cycle resets");
            boss.GetComponent<BossHealth>().TakeDamage(new DamageInfo(99999, boss.transform.position, b.maps.Player.gameObject));
            yield return null; yield return null;
            Check(b.indicator.Mode == IndicatorMode.Direction, "Boss death restores guidance");
            UnityEngine.Object.Destroy(boss);
            var scenes = new SerializedObject(b.maps).FindProperty("scenes"); int stage5 = -1;
            for (int i = 0; i < scenes.arraySize; i++) if (scenes.GetArrayElementAtIndex(i).stringValue.Contains("Stage5_Sub01")) stage5 = i;
            Check(stage5 > 0, "Stage 5 exists");
            yield return b.maps.TeleportTo(stage5, Vector3.zero); b.maps.Player.enabled = false;
            yield return new WaitForSecondsRealtime(.3f);
            Check(b.StageNumber == 5 && b.indicator.Mode == IndicatorMode.Unknown && b.indicator.value.text == "?", "Stage 5 hides directions");
            Check(b.miniMap.sceneHandleFilter == b.Section.gameObject.scene.handle, "Streamed scene changes map scope");
            b.ReturnToLobby(); timeout = Time.realtimeSinceStartup + 15f;
            while ((b.maps.CurrentIndex != 0 || b.maps.IsBusy) && Time.realtimeSinceStartup < timeout) yield return null;
            yield return new WaitForSecondsRealtime(.25f);
            Check(b.manager.isLobby && b.indicator.Mode == IndicatorMode.Direction, "OUT returns to lobby");
            Check(b.GetComponent<StageUIPreviewControls>() != null, "Optional playable preview controls");
            b.maps.Player.enabled = true;
        }
    }
}
