using System;
using System.Collections;
using System.IO;
using Dystopian.EnemyTest;
using UnityEngine;

namespace Dystopian.UI
{
    // Only used by WorldUI_Test. Real enemy/player controllers remain unchanged.
    public sealed class MiniMapTestWorld : MonoBehaviour
    {
        public WorldUIManager manager;
        public LiveMiniMap map;
        public DummyPlayerController player;
        public MiniMapTarget playerMarker;
        public EnemyHealth[] enemies;
        private Vector3[] startingPositions;
        private void Start()
        {
            startingPositions = new Vector3[enemies.Length];
            for (int i = 0; i < enemies.Length; i++) startingPositions[i] = enemies[i].transform.position;
            manager.SetLobby(false);
            manager.RefreshCurrentMap("미니맵 테스트 구역");
        }
        private void Update()
        {
            player.enabled = manager.State == WorldUIState.Playing && !manager.IsMoviePlaying;
            if (!player.enabled || Time.timeScale == 0f) return;
            if (Input.GetKeyDown(KeyCode.K)) DefeatNearest();
            if (Input.GetKeyDown(KeyCode.R)) ResetEnemies();
        }
        private void DefeatNearest()
        {
            EnemyHealth nearest = null; float distance = float.PositiveInfinity;
            foreach (var enemy in enemies)
            {
                if (enemy == null || !enemy.IsAlive) continue;
                float square = (enemy.transform.position - player.transform.position).sqrMagnitude;
                if (square < distance) { nearest = enemy; distance = square; }
            }
            if (nearest != null) nearest.Kill();
        }
        public void ResetEnemies()
        {
            for (int i = 0; i < enemies.Length; i++)
            {
                var enemy = enemies[i];
                var controller = enemy.GetComponent<CharacterController>();
                if (controller != null) controller.enabled = false;
                enemy.transform.position = startingPositions[i];
                enemy.ResetHealth();
                if (controller != null) controller.enabled = true;
            }
        }
#if UNITY_EDITOR
        public IEnumerator Verify()
        {
            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "../Captures/WorldUI"));
            Directory.CreateDirectory(folder);
            string report = Path.Combine(folder, "live-minimap-verification.txt");
            int count = 0;
            Action<bool, string> check = (condition, message) =>
            {
                count++;
                if (!condition)
                {
                    File.WriteAllText(report, "FAIL: " + message);
                    throw new InvalidOperationException(message);
                }
            };
            yield return new WaitForSecondsRealtime(.5f);
            manager.SetLobby(false); map.Tick();
            check(map.VisibleEnemies == enemies.Length, "All real enemies registered");
            check(map.VisiblePlayers == 1, "Real player registered");
            check(map.VisibleGeometry >= 6, "Actual floor and platforms drawn");
            check(map.viewport.GetComponent<UnityEngine.UI.RectMask2D>() != null, "Minimap clipped to viewport");
            check(map.TryGetMarkerPosition(playerMarker, out var before), "Player marker exists");
            var body = player.GetComponent<CharacterController>();
            Vector3 position = player.transform.position;
            body.enabled = false;
            player.transform.position += Vector3.right * 4f;
            map.Tick();
            check(map.TryGetMarkerPosition(playerMarker, out var after), "Moved player marker exists");
            check(after.x > before.x + 1f, "Marker follows actual player world movement");
            player.transform.position = position;
            body.enabled = true;

            var enemyTarget = enemies[0].GetComponent<MiniMapTarget>();
            map.TryGetMarkerPosition(enemyTarget, out var enemyBefore);
            var enemyBody = enemies[0].GetComponent<CharacterController>();
            Vector3 enemyPosition = enemies[0].transform.position;
            enemyBody.enabled = false;
            enemies[0].transform.position += Vector3.right * 2f;
            map.Tick(); map.TryGetMarkerPosition(enemyTarget, out var enemyAfter);
            check(enemyAfter.x > enemyBefore.x + 1f, "Marker follows actual enemy world movement");
            enemies[0].transform.position = enemyPosition; enemyBody.enabled = true;
            enemies[0].gameObject.SetActive(false); map.Tick();
            check(map.VisibleEnemies == enemies.Length - 1, "Inactive enemy marker removed");
            enemies[0].gameObject.SetActive(true); map.Tick();
            check(map.VisibleEnemies == enemies.Length, "Re-enabled enemy marker returns");
            enemies[0].Kill(); map.Tick();
            check(map.VisibleEnemies == enemies.Length - 1, "Defeated enemy marker hidden before delayed despawn");
            enemies[0].ResetHealth(); map.Tick();
            check(map.VisibleEnemies == enemies.Length, "Respawned enemy marker returns");
            manager.SetLobby(true);
            check(!map.viewport.gameObject.activeInHierarchy, "Lobby hides minimap");
            manager.SetLobby(false); map.Tick();
            check(map.viewport.gameObject.activeInHierarchy && map.VisibleEnemies == enemies.Length, "In-game restores live minimap");
            manager.Pause();
            var frozenPosition = enemies[1].transform.position;
            yield return new WaitForSecondsRealtime(.3f);
            check(Vector3.Distance(frozenPosition, enemies[1].transform.position) < .02f, "Enemies stop while paused");
            // Release the UI-owned pause without waiting for a musical count-in during validation.
            manager.enabled = false; manager.enabled = true;
            check(Time.timeScale == 1f, "Pause cleanup restores simulation");
            ResetEnemies(); map.Tick();
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, "live-minimap.png"));
            yield return null; yield return null;
            File.WriteAllText(report, "PASS: " + count + " assertions\n" +
                "Real enemy instances: " + enemies.Length + "\nLive map geometry: " + map.VisibleGeometry +
                "\nPlayer and enemy movement, death/despawn/respawn, clipping, lobby visibility, and pause verified.");
            Debug.Log("[LiveMiniMap] PASS: " + count + " assertions");
            UnityEditor.EditorApplication.isPlaying = false;
        }
#endif
    }
}
