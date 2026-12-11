using System;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using UnityEditor;
using UnityEngine;

namespace Dystopian.UI.Editor
{
    public static class WorldUIValidation
    {
        private static IEnumerator<float> checks;
        private static double resumeAt;
        private static WorldUIManager ui;
        private static int assertions;
        public static string Result { get; private set; } = "Not run";

        public static string ValidatePrefab()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(WorldUIBuilder.PrefabPath);
            if (prefab == null) throw new Exception("WorldUI prefab missing");
            foreach (var component in prefab.GetComponents<MonoBehaviour>())
            {
                if (component == null) throw new Exception("Missing script on prefab");
                var serialized = new SerializedObject(component);
                var property = serialized.GetIterator();
                while (property.NextVisible(true))
                    if (property.propertyType == SerializedPropertyType.ObjectReference &&
                        property.objectReferenceInstanceIDValue != 0 && property.objectReferenceValue == null)
                        throw new Exception("Broken reference: " + component.GetType().Name + "." + property.propertyPath);
            }
            var manager = prefab.GetComponent<WorldUIManager>();
            if (manager.pauseUI == null || manager.movieUI == null || manager.screenUI == null ||
                manager.popUpUI == null || manager.gameOverUI == null || manager.audioController == null)
                throw new Exception("Missing UI component reference");
            return "Prefab references valid; " + prefab.GetComponentsInChildren<UnityEngine.UI.Image>(true).Length + " replaceable Images";
        }

        public static void StartChecks()
        {
            if (!EditorApplication.isPlaying) throw new Exception("Enter Play mode first");
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().path != WorldUIBuilder.ScenePath)
                throw new Exception("Checks run only in the dedicated WorldUI test scene.");
            if (checks != null) throw new Exception("Checks already running");
            ui = UnityEngine.Object.FindFirstObjectByType<WorldUIManager>();
            if (ui == null) throw new Exception("Open the WorldUI test scene first");
            assertions = 0;
            Result = "Running";
            checks = Run().GetEnumerator();
            resumeAt = 0;
            EditorApplication.update += Tick;
        }

        private static void Tick()
        {
            if (Time.unscaledTimeAsDouble < resumeAt) return;
            try
            {
                if (checks.MoveNext()) resumeAt = Time.unscaledTimeAsDouble + checks.Current;
                else Finish("PASS: " + assertions + " assertions");
            }
            catch (Exception e) { Finish("FAIL: " + e.Message); Debug.LogException(e); }
        }
        private static void Finish(string result)
        {
            checks?.Dispose(); checks = null;
            EditorApplication.update -= Tick;
            Result = result;
            Debug.Log("[WorldUI Checks] " + result);
        }
        private static void Check(bool condition, string message)
        {
            assertions++;
            if (!condition) throw new Exception(message);
        }
        private static IEnumerable<float> Run()
        {
            yield return .2f;
            Check(ui.State == WorldUIState.Playing, "Initial state");
            var legacy = UnityEngine.Object.FindFirstObjectByType<PauseMenuController>(FindObjectsInactive.Include);
            Check(legacy == null || !legacy.enabled, "Legacy ESC handler suppressed");
            ui.SetLobby(true);
            Check(ui.pauseUI.offButton.gameObject.activeSelf && !ui.pauseUI.outButton.gameObject.activeSelf, "Lobby OFF button");
            ui.Pause();
            yield return .5f;
            ui.Resume();
            Check(ui.State == WorldUIState.Playing && Time.timeScale == 1f, "Lobby resumes immediately");
            Check(!ui.pauseUI.countDownUI.gameObject.activeSelf, "Lobby never displays countdown");
            yield return .5f;
            Check(!ui.pauseUI.hubGroup.gameObject.activeSelf, "Lobby hub retracts above screen");
            ui.SetLobby(false);
            Check(!ui.pauseUI.offButton.gameObject.activeSelf && ui.pauseUI.outButton.gameObject.activeSelf, "In-game OUT button");

            ui.audioController.bpm = 240f;
            Time.timeScale = .5f;
            ui.Pause();
            Check(Time.timeScale == 0f && ui.State == WorldUIState.Paused, "Pause owns scaled clock");
            Check(!ui.pauseUI.menuGroup.interactable, "Buttons locked during fan animation");
            yield return .5f;
            Check(ui.pauseUI.menuGroup.interactable, "Fan animation runs while timeScale zero");
            Check(Vector2.Distance(ui.pauseUI.settingsButton.GetComponent<RectTransform>().anchoredPosition, ui.pauseUI.settingsPosition) < 1f, "Fan reaches target");
            Check(Vector2.Distance(ui.pauseUI.pauseHub.anchoredPosition, Vector2.zero) < 1f, "Hub opens at top center");
            Check(ui.pauseUI.pauseHub.anchorMin == new Vector2(.5f, 1f), "Top-center anchor matches Figma");
            ui.pauseUI.ShowSettingsButtonChild();
            ui.Resume();
            Check(ui.State == WorldUIState.Paused, "Settings blocks resume");
            ui.pauseUI.EnterSyncAdjust();
            Check(ui.pauseUI.syncAdjustChild.gameObject.activeSelf, "Sync panel");
            ui.pauseUI.ClosePage();
            ui.pauseUI.EnterGameSettings();
            Check(ui.pauseUI.gameSettingsChild.gameObject.activeSelf, "Game settings panel");
            ui.pauseUI.EnterKeySettings();
            Check(ui.pauseUI.keySettingsChild.gameObject.activeSelf && !ui.pauseUI.gameSettingsChild.gameObject.activeSelf, "Switch settings panels without stacking");
            ui.pauseUI.HideChildren();
            ui.RequestOut();
            Check(ui.pauseUI.offOrOutButtonChild.gameObject.activeSelf, "Exit flyout opens on in-game OUT");
            ui.pauseUI.exitYes.onClick.Invoke();
            Check(ui.pauseUI.confirmationPanel.gameObject.activeSelf, "Exit has a separate final confirmation");
            ui.pauseUI.confirmationBackdrop.onClick.Invoke();
            yield return .25f;
            Check(!ui.pauseUI.confirmationPanel.gameObject.activeSelf, "Confirmation backdrop cancels the modal");
            ui.pauseUI.HideChildren();
            ui.Resume();
            yield return .05f;
            Check(ui.pauseUI.countDownUI.text == "3", "Countdown starts at 3");
            Check(Time.timeScale == 0f && ui.State == WorldUIState.CountingDown, "Gameplay frozen during countdown");
            ui.Repause();
            yield return 1.1f;
            Check(ui.State == WorldUIState.Paused && Time.timeScale == 0f, "Repause cancels pending completion");
            Check(!ui.pauseUI.countDownUI.gameObject.activeSelf, "Repause hides countdown");
            ui.Resume();
            // Drive the independent countdown deterministically; wall-clock stalls cannot skip assertions.
            var field = typeof(WorldUIManager).GetField("resetCountdown", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var countdown = (Sequence)field.GetValue(ui);
            countdown.Pause();
            countdown.GotoWithCallbacks(.01f, false);
            Check(ui.pauseUI.countDownUI.text == "3", "Restart countdown at 3");
            countdown.GotoWithCallbacks(.26f, false);
            Check(ui.pauseUI.countDownUI.text == "2", "Beat 2");
            countdown.GotoWithCallbacks(.51f, false);
            Check(ui.pauseUI.countDownUI.text == "1", "Beat 1");
            countdown.GotoWithCallbacks(.76f, false);
            Check(ui.pauseUI.countDownUI.text == "0" && Time.timeScale == 0f, "Zero holds for a full beat");
            countdown.Complete(true);
            Check(ui.State == WorldUIState.Playing && Time.timeScale == .5f, "Restore original time scale after all four beats");
            Time.timeScale = 1f;
            yield return .3f;
            Check(!ui.pauseUI.bgFader.gameObject.activeSelf, "Dim removed after resume");

            ui.MovieStart(.05f, 170f);
            ui.Pause();
            Check(ui.IsMoviePlaying && ui.State == WorldUIState.Playing && Time.timeScale == 1f, "Movie blocks Pause API");
            Check(!ui.pauseUI.pauseButton.interactable && !ui.screenUI.IsShown, "Movie hides HUD and locks button");
            ui.SetLyrics("테스트 가사"); ui.LyricsEnable();
            Check(ui.movieUI.movieLyrics.gameObject.activeSelf && ui.movieUI.movieLyrics.text == "테스트 가사", "Lyrics");
            yield return .12f;
            Check(Mathf.Abs(ui.movieUI.movieCover_Upper.anchoredPosition.y - (98.5f - 170f)) < 1f, "Movie movement amount");
            ui.MovieEnd(.1f, 170f);
            Check(ui.IsMoviePlaying && !ui.CanPause, "Movie end transition keeps pause locked");
            yield return .2f;
            Check(!ui.IsMoviePlaying && ui.CanPause && ui.screenUI.IsShown, "Movie end unlocks pause and restores HUD");
            Check(Mathf.Abs(ui.movieUI.movieCover_Upper.anchoredPosition.y - 98.5f) < 1f, "Cover returns without drift");

            ui.NoticeMap("첫 맵", .1f); ui.NoticeMap("최신 맵", .1f);
            Check(ui.screenUI.mapNoticeText.text == "최신 맵", "Latest map notice replaces prior tween");
            yield return .8f;
            Check(!ui.screenUI.mapNotice.gameObject.activeSelf, "Map notice fade completes");
            int accepted = 0;
            ui.PopUp(PopUpKind.Confirm, "test", "yes", "no", () => accepted++);
            ui.popUpUI.Agree(); ui.popUpUI.Agree();
            Check(accepted == 1 && !ui.popUpUI.IsOpen, "Popup callback exactly once");
            int cancelled = 0;
            ui.PopUp(PopUpKind.Confirm, "test", "yes", "no", null, () => cancelled++);
            ui.popUpUI.backdropButton.onClick.Invoke();
            Check(cancelled == 1 && !ui.popUpUI.IsOpen, "Popup backdrop invokes cancel once");
            ui.Pause(); yield return .5f;
            ui.Resume(); ui.GameOver();
            Check(ui.gameOverUI.State == GameOverPresentationState.Covering, "Game over starts with full blackout");
            ui.gameOverUI.Dismiss();
            Check(ui.gameOverUI.State == GameOverPresentationState.Covering, "Input cannot skip blackout");
            yield return 1.3f;
            Check(ui.State == WorldUIState.GameOver && Time.timeScale == 1f, "Game over cancels countdown and releases owned pause");
            Check(ui.gameOverUI.panel.gameObject.activeSelf && !ui.CanPause, "Game over presentation");
            Check(ui.gameOverUI.State == GameOverPresentationState.Dialogue, "Results reveal before initial dialogue finishes");
            Check(!ui.gameOverUI.CanDismiss, "Opening dialogue blocks dismissal");
            Check(ui.gameOverUI.title.text == "GAME" && ui.gameOverUI.overTitle.text == "OVER", "Separate GAME and OVER titles");
            ui.ShowResult(new GameOverResult { reachedStage = "4-2", progressPercent = 57.7f, bestCombo = 123, totalDamage = 10027 });
            Check(ui.gameOverUI.stageValue.text == "4-2", "Reached stage field");
            Check(ui.gameOverUI.progressValue.text == "57.7%", "Progress field");
            Check(ui.gameOverUI.comboValue.text == "123", "Best combo field");
            Check(ui.gameOverUI.damageValue.text == "10,027", "Damage field");
            Check(Mathf.Abs(ui.gameOverUI.upperCover.anchoredPosition.y - (540f - 197f)) < 1f, "Game over opens from center to letterbox");
            yield return 1.3f;
            Check(ui.gameOverUI.CanDismiss, "Control available after dialogue lead-in");
            ui.ShowResult("test result");
            Check(ui.gameOverUI.result.text == "test result", "Result presentation");
            ui.gameOverUI.Dismiss();
            yield return .5f;
            Check(ui.State == WorldUIState.Playing && ui.gameOverUI.State == GameOverPresentationState.Hidden, "Dismissal restores gameplay UI state");
            Check(ui.isLobby && ui.CanPause, "Game-over recovery uses lobby pause behavior");
            ui.enabled = false;
            ui.gameOverUI.HideImmediate(); ui.screenUI.In(0f); ui.enabled = true;
            ui.Pause(); yield return .5f;
            ui.enabled = false;
            Check(Time.timeScale == 1f, "Disabling manager restores owned pause");
            ui.enabled = true;
        }
    }
}
