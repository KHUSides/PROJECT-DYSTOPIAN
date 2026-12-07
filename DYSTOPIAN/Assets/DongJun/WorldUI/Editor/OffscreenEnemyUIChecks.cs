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
    public static class OffscreenEnemyUIChecks
    {
        public static string Result { get; private set; } = "Not run";
        private static int assertions;
        public static void StartChecks()
        {
            var view = UnityEngine.Object.FindFirstObjectByType<OffscreenEnemyUI>();
            if (!Application.isPlaying || view == null) throw new InvalidOperationException("Play Core with offscreen indicators connected.");
            Result = "RUNNING"; assertions = 0; view.StartCoroutine(Guard(Checks(view)));
        }
        private static IEnumerator Guard(IEnumerator checks)
        {
            string folder = Path.GetFullPath("Captures/WorldUI"); Directory.CreateDirectory(folder);
            while (true)
            {
                object next; bool more;
                try { more = checks.MoveNext(); next = more ? checks.Current : null; }
                catch (Exception e)
                {
                    Result = "FAIL: " + e; File.WriteAllText(Path.Combine(folder, "offscreen-enemy-verification.txt"), Result);
                    Debug.LogError("[OffscreenEnemyUI] " + Result); yield break;
                }
                if (!more) break;
                yield return next;
            }
            Result = "PASS: " + assertions + " assertions\nEnemy tag discovery, generic tagged objects, nested tags, tag removal, current-scene scope, four edges, grouped counts, partial visibility, death/respawn, pause/movie/lobby and marker reuse verified.";
            File.WriteAllText(Path.Combine(folder, "offscreen-enemy-verification.txt"), Result);
            Debug.Log("[OffscreenEnemyUI] " + Result); EditorApplication.isPlaying = false;
        }
        private static void Check(bool condition, string message) { assertions++; if (!condition) throw new InvalidOperationException(message); }
        private static void Place(EnemyHealth enemy, Camera camera, float x, float y)
        {
            var body = enemy.GetComponent<CharacterController>(); body.enabled = false;
            enemy.transform.position = camera.ViewportToWorldPoint(new Vector3(x, y, 18f)) - enemy.transform.TransformVector(body.center);
            body.enabled = true; Physics.SyncTransforms();
        }
        private static IEnumerator Checks(OffscreenEnemyUI view)
        {
            var b = view.bridge;
            float deadline = Time.realtimeSinceStartup + 20f;
            while (!b.maps.IsReady && Time.realtimeSinceStartup < deadline) yield return null;
            Check(b.maps.IsReady, "Map initialized");
            view.Tick(); Check(view.VisibleEnemyCount == 0, "Lobby suppresses indicators");
            yield return b.maps.TeleportTo(1, new Vector3(28f, .08f, 0f)); yield return new WaitForSecondsRealtime(.2f);
            b.maps.Player.enabled = false;
            var enemies = b.Section.gameObject.scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<EnemyHealth>()).ToArray();
            foreach (var enemy in enemies) enemy.GetComponent<EnemyController>().enabled = false;
            Check(enemies.Length == 4 && enemies.All(e => e.CompareTag(MiniMapTarget.EnemyTag)), "Placed guards use Enemy tag");
            yield return b.cameraController.MoveTo(new Vector3(36f, 3.9f, -18f), Quaternion.identity, 0f, 6f);
            var camera = b.cameraController.ControlledCamera;
            for (int i = 0; i < enemies.Length; i++) Place(enemies[i], camera, .35f + .1f * i, .5f);
            view.Tick(); Check(view.VisibleEnemyCount == 0, "Visible enemies need no edge indicator");
            Place(enemies[0], camera, -.25f, .5f); view.Tick();
            Check(view.CountAtEdge(0) == 1 && view.VisibleMarkerCount == 1, "Enemy to the left");
            Place(enemies[1], camera, 1.25f, .5f); Place(enemies[2], camera, 1.5f, .5f); view.Tick();
            Check(view.CountAtEdge(1) == 2 && view.VisibleMarkerCount == 2, "Same-edge enemies grouped");
            Place(enemies[3], camera, .5f, 1.3f); view.Tick();
            Check(view.CountAtEdge(2) == 1, "Enemy above screen");
            Place(enemies[3], camera, .5f, -.3f); view.Tick();
            Check(view.CountAtEdge(3) == 1 && view.CountAtEdge(2) == 0, "Enemy below screen");
            Place(enemies[0], camera, 0f, .5f); view.Tick();
            Check(view.CountAtEdge(0) == 0, "Partially visible body is not offscreen");
            Place(enemies[0], camera, .2f, .5f); view.Tick();
            Check(view.VisibleEnemyCount == 3, "Re-entering screen removes marker");
            enemies[1].Kill(); view.Tick(); Check(view.CountAtEdge(1) == 1, "Dead enemy removed immediately");
            enemies[1].ResetHealth(); view.Tick(); Check(view.CountAtEdge(1) == 2, "Respawn restored");
            enemies[2].gameObject.SetActive(false); view.Tick(); Check(view.CountAtEdge(1) == 1, "Inactive enemy removed");
            enemies[2].gameObject.SetActive(true); view.Tick(); Check(view.CountAtEdge(1) == 2, "Reactivated enemy restored");

            var generic = new GameObject("Tagged Enemy Without Health"); generic.tag = MiniMapTarget.EnemyTag;
            SceneManager.MoveGameObjectToScene(generic, b.Section.gameObject.scene);
            generic.transform.position = camera.ViewportToWorldPoint(new Vector3(1.3f, .5f, 18f));
            var child = new GameObject("Nested Enemy Tag"); child.tag = MiniMapTarget.EnemyTag; child.transform.SetParent(generic.transform, false);
            b.RefreshTargets(); yield return null; yield return null; b.miniMap.Tick(); view.Tick();
            Check(b.RemainingEnemies == 5 && b.indicator.DisplayedCount == 5, "Tag-only enemy counted by remaining indicator");
            Check(b.miniMap.VisibleEnemies == 5 && view.CountAtEdge(1) == 3, "All indicators share Enemy tag discovery; nested tags not duplicated");
            generic.SetActive(false); yield return new WaitForSecondsRealtime(.6f); view.Tick();
            Check(b.RemainingEnemies == 4 && view.CountAtEdge(1) == 2, "Inactive tag-only enemy removed across discovery refresh");
            generic.SetActive(true); yield return null; yield return null; view.Tick();
            Check(b.RemainingEnemies == 5 && view.CountAtEdge(1) == 3, "Known tag-only enemy reactivates without waiting for discovery");
            child.tag = "Untagged"; generic.tag = "Untagged"; yield return null; yield return null; b.miniMap.Tick(); view.Tick();
            Check(b.RemainingEnemies == 4 && b.miniMap.VisibleEnemies == 4 && view.CountAtEdge(1) == 2, "Removing tag stops all tracking");
            var healthOnly = new GameObject("Health Without Enemy Tag"); SceneManager.MoveGameObjectToScene(healthOnly, b.Section.gameObject.scene);
            healthOnly.AddComponent<EnemyHealth>(); b.RefreshTargets(); yield return null; yield return null; view.Tick();
            Check(b.RemainingEnemies == 4, "Health component alone does not identify an enemy");
            var neighbor = new GameObject("Other Scene Tagged Enemy"); neighbor.tag = MiniMapTarget.EnemyTag;
            neighbor.transform.position = generic.transform.position; var marker = neighbor.AddComponent<MiniMapTarget>(); marker.kind = MiniMapTargetKind.Enemy;
            SceneManager.MoveGameObjectToScene(neighbor, b.gameObject.scene); view.Tick();
            Check(view.VisibleEnemyCount == 3, "Neighbor/Core scene targets excluded");
            UnityEngine.Object.Destroy(generic); UnityEngine.Object.Destroy(healthOnly); UnityEngine.Object.Destroy(neighbor);

            b.manager.Pause(); view.Tick(); Check(view.VisibleMarkerCount == 0, "Pause hides edge markers");
            b.manager.Resume(); view.Tick(); Check(view.VisibleMarkerCount == 0, "Count-in hides edge markers");
            yield return new WaitForSecondsRealtime(240f / b.manager.CurrentBpm + .15f); view.Tick();
            Check(view.VisibleEnemyCount == 3, "Resume restores markers");
            b.manager.MovieStart(.02f, 110f); view.Tick(); Check(view.VisibleMarkerCount == 0, "Movie hides edge markers");
            b.manager.MovieEnd(.02f, 110f); yield return new WaitForSecondsRealtime(.1f); view.Tick();
            Check(view.VisibleEnemyCount == 3, "Movie completion restores markers");
            b.manager.SetLobby(true); view.Tick(); Check(view.VisibleMarkerCount == 0, "Lobby state hides edge markers");
            b.manager.SetLobby(false); view.Tick();
            int children = view.transform.childCount; view.enabled = false; view.enabled = true; view.Tick();
            Check(view.VisibleEnemyCount == 3 && view.transform.childCount == children && children <= 4, "Re-enable reuses four markers");
            yield return new WaitForSecondsRealtime(.2f);
            yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot(Path.GetFullPath("Captures/WorldUI/offscreen-enemies.png")); yield return null; yield return null;
            b.maps.Player.enabled = true;
        }
    }
}
