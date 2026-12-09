using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Dystopian.UI
{
    // Test-scene controls only; this component is not included in the production prefab.
    public sealed class WorldUIDemo : MonoBehaviour
    {
        public WorldUIManager manager;
        public Button movie, map, popup, gameOver, result, reset, lobby;
        public TMP_Text status;
        public RectTransform movingMarker;
        private float elapsed;
        private void Start()
        {
            movie.onClick.AddListener(() =>
            {
                if (manager.IsMoviePlaying) manager.MovieEnd();
                else { manager.MovieStart(); manager.SetLyrics("영화 연출 테스트 / ESC 잠금"); manager.LyricsEnable(); }
            });
            map.onClick.AddListener(() => manager.NoticeMap("테스트 맵", 1f));
            popup.onClick.AddListener(() => manager.PopUp(PopUpKind.Confirm, "팝업 테스트", "확인", "취소"));
            gameOver.onClick.AddListener(() =>
            {
                manager.ShowResult(SampleResult());
                manager.GameOver();
            });
            result.onClick.AddListener(() => manager.ShowResult(SampleResult()));
            manager.onGameOverCovered.AddListener(() =>
            {
                manager.RefreshCurrentMap("로비");
                manager.RevealGameOver();
            });
            reset.onClick.AddListener(() =>
            {
                manager.enabled = false;
                manager.gameOverUI.HideImmediate();
                manager.popUpUI.HideImmediate();
                manager.screenUI.In(0f);
                manager.enabled = true;
            });
            lobby.onClick.AddListener(() => manager.SetLobby(!manager.isLobby));
            manager.HasLobbyHandler = true;
            manager.onReturnToLobby.AddListener(() =>
            {
                manager.SetLobby(true);
                manager.RefreshCurrentMap("로비");
                manager.NoticeMap("로비 복귀 이벤트", 1f);
            });
        }
        private void Update()
        {
            elapsed += Time.deltaTime;
            movingMarker.anchoredPosition = new Vector2(Mathf.Sin(elapsed) * 240f, 150f);
            movingMarker.gameObject.SetActive(manager.State != WorldUIState.GameOver);
            status.gameObject.SetActive(manager.State != WorldUIState.GameOver && !manager.IsMoviePlaying);
            status.text = $"{manager.State} / {(manager.isLobby ? "로비 · OFF" : "인게임 · OUT")} / BPM {manager.CurrentBpm:0}";
        }
        private static GameOverResult SampleResult() => new GameOverResult
        {
            reachedStage = "4-2", progressPercent = 57.7f, bestCombo = 123, totalDamage = 10027,
            dialogue = "휴, 너 죽을 뻔했어."
        };
    }
}
