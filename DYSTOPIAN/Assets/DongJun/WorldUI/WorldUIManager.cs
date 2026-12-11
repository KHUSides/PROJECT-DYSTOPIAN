using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

namespace Dystopian.UI
{
    public enum WorldUIState { Playing, Paused, CountingDown, GameOver }

    [DefaultExecutionOrder(-500)]
    public sealed class WorldUIManager : MonoBehaviour
    {
        public PauseUI pauseUI;
        public MovieUI movieUI;
        public ScreenUI screenUI;
        public PopUpUI popUpUI;
        public GameOverUI gameOverUI;
        public WorldUIAudio audioController;
        [Min(1f)] public float fallbackBpm = 120f;
        [Min(0f)] public float movieDuration = .35f;
        [Min(0f)] public float movieDistance = 110f;
        [Range(0f, 1f)] public float moviePauseAlpha = .25f;
        public bool isLobby = true;
        public UnityEvent onReturnToLobby = new UnityEvent();
        public UnityEvent onPause = new UnityEvent();
        public UnityEvent onResume = new UnityEvent();
        public UnityEvent onGameOverCovered = new UnityEvent();
        public UnityEvent onGameOverStarted = new UnityEvent();
        public UnityEvent onGameOverControlAvailable = new UnityEvent();
        public UnityEvent onGameOverDismissed = new UnityEvent();
        [Tooltip("Disable when game flow calls RevealGameOver after returning to the lobby.")]
        public bool autoRevealGameOver = true;
        public GameOverResult lastResult = new GameOverResult();

        public WorldUIState State { get; private set; }
        public bool IsMoviePlaying { get; private set; }
        public bool CanPause => isActiveAndEnabled && !IsMoviePlaying && State != WorldUIState.GameOver;
        public float CurrentBpm => audioController != null ? audioController.Bpm : Mathf.Max(1f, fallbackBpm);
        private Sequence resetCountdown;
        private float savedTimeScale = 1f;
        private bool ownsPause;
        private bool exitingToLobby;

        private void Awake()
        {
            pauseUI.Initialize(this);
            screenUI.Initialize();
            movieUI.Initialize();
            popUpUI.HideImmediate();
            gameOverUI.HideImmediate();
            gameOverUI.onCovered.AddListener(HandleGameOverCovered);
            gameOverUI.onControlAvailable.AddListener(() => onGameOverControlAvailable.Invoke());
            gameOverUI.onDismissed.AddListener(HandleGameOverDismissed);
            SetLobby(isLobby);
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
                TogglePause();
            if (State == WorldUIState.Playing) screenUI.Tick();
        }

        public void TogglePause()
        {
            if (!CanPause) return;
            if (popUpUI.IsOpen) popUpUI.Cancel();
            else if (State == WorldUIState.CountingDown) Repause();
            else if (State == WorldUIState.Paused && pauseUI.HasOpenChild) pauseUI.Back();
            else if (State == WorldUIState.Paused) Resume();
            else Pause();
        }

        public void SetLobby(bool value)
        {
            isLobby = value;
            pauseUI.SetLobby(value);
            screenUI.SetLobby(value);
        }

        public void Pause()
        {
            if (!CanPause) return;
            if (State == WorldUIState.CountingDown) { Repause(); return; }
            if (State != WorldUIState.Playing) return;
            savedTimeScale = Time.timeScale;
            ownsPause = true;
            Time.timeScale = 0f;
            State = WorldUIState.Paused;
            audioController?.PauseBgm();
            onPause.Invoke();
            pauseUI.Pause();
        }

        public void Resume()
        {
            if (!CanPause || State != WorldUIState.Paused || pauseUI.HasOpenChild || popUpUI.IsOpen) return;
            if (isLobby)
            {
                StopCountdown();
                State = WorldUIState.Playing;
                ReleasePause();
                pauseUI.ResumeWithoutCountdown();
                return;
            }
            State = WorldUIState.CountingDown;
            TMP_Text label = pauseUI.Resume();
            resetCountdown?.Kill();
            resetCountdown = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
            float beatSeconds = 60f / Mathf.Max(1f, CurrentBpm);
            // Four whole beats: 3, 2, 1, 0. Gameplay resumes after zero's beat.
            for (int number = 3; number >= 0; number--)
            {
                int displayedNumber = number;
                resetCountdown.AppendCallback(() =>
                {
                    label.text = displayedNumber.ToString();
                    pauseUI.PulseCountdown();
                    audioController?.PlayCountdown(displayedNumber);
                });
                resetCountdown.AppendInterval(beatSeconds);
            }
            resetCountdown.OnComplete(() =>
            {
                resetCountdown = null;
                State = WorldUIState.Playing;
                ReleasePause();
                pauseUI.ResumeComplete();
            });
        }

        public void Repause()
        {
            if (State != WorldUIState.CountingDown || IsMoviePlaying) return;
            StopCountdown();
            State = WorldUIState.Paused;
            pauseUI.Pause();
        }

        public void MovieStart() => MovieStart(movieDuration, movieDistance);
        public void MovieStart(float duration, float distance)
        {
            if (State != WorldUIState.Playing || popUpUI.IsOpen) return;
            IsMoviePlaying = true;
            pauseUI.SetPauseInteractable(false);
            screenUI.Out(duration);
            pauseUI.FadeOut(moviePauseAlpha, duration);
            movieUI.MovieStart(duration, distance);
        }

        public void MovieEnd() => MovieEnd(movieDuration, movieDistance);
        public void MovieEnd(float duration, float distance)
        {
            if (!IsMoviePlaying) return;
            screenUI.In(duration);
            pauseUI.FadeIn(1f, duration);
            // Keep pause locked until the outgoing cover animation has finished.
            movieUI.MovieEnd(duration, distance).OnComplete(() =>
            {
                IsMoviePlaying = false;
                pauseUI.SetPauseInteractable(true);
            });
        }

        public void LyricsEnable() => movieUI.LyricsEnable();
        public void SetLyrics(string lyrics) => movieUI.SetLyrics(lyrics);
        public void LyricsDisable() => movieUI.LyricsDisable();
        public void LyricsFadeIn(float duration = .3f) => movieUI.LyricsFadeIn(duration);
        public void LyricsFadeOut(float duration = .3f) => movieUI.LyricsFadeOut(duration);
        public void ShowCurrentMap() => screenUI.ShowCurrentMap();
        public void RefreshCurrentMap(string mapName) => screenUI.RefreshCurrentMap(mapName);
        public void HideCurrentMap() => screenUI.HideCurrentMap();
        public void NoticeMap(string mapName, float holdSeconds) => screenUI.NoticeMap(mapName, holdSeconds);
        public void PopUp(PopUpKind kind, string message, string agree, string cancel,
            UnityAction onAgree = null, UnityAction onCancel = null)
        {
            if (!IsMoviePlaying) popUpUI.ShowPopUp(kind, message, agree, cancel, onAgree, onCancel);
        }

        public void GameOver()
        {
            StopCountdown();
            ReleasePause();
            State = WorldUIState.GameOver;
            onGameOverStarted.Invoke();
            IsMoviePlaying = false;
            movieUI.ResetImmediate();
            pauseUI.HideImmediate();
            pauseUI.SetPauseInteractable(false);
            popUpUI.HideImmediate();
            screenUI.Out(movieDuration);
            gameOverUI.GameOver();
        }
        public void ShowResult(string result) => gameOverUI.ShowResult(result);
        public void ShowResult(GameOverResult result)
        {
            lastResult = result ?? new GameOverResult();
            gameOverUI.SetResult(lastResult);
        }
        private void HandleGameOverCovered()
        {
            onGameOverCovered.Invoke();
            if (autoRevealGameOver) RevealGameOver();
        }
        public void RevealGameOver()
        {
            if (State != WorldUIState.GameOver) return;
            SetLobby(true);
            gameOverUI.Reveal(lastResult);
        }
        private void HandleGameOverDismissed()
        {
            State = WorldUIState.Playing;
            pauseUI.SetPauseInteractable(true);
            screenUI.In(movieDuration);
            onGameOverDismissed.Invoke();
        }

        public void RequestOff() => RequestExit(false);
        public void RequestOut() => RequestExit(true);
        private void RequestExit(bool toLobby)
        {
            if (State != WorldUIState.Paused || isLobby == toLobby) return;
            exitingToLobby = toLobby;
            pauseUI.ShowOffOrOutButtonChild(toLobby ? "로비로 돌아갈까요?" : "게임을 종료할까요?");
        }
        public void ConfirmExit()
        {
            if (State != WorldUIState.Paused || !pauseUI.HasOpenChild) return;
            if (!exitingToLobby) { Application.Quit(); return; }
            // Navigation is owned by the game flow; never hardcode a scene here.
            if (onReturnToLobby.GetPersistentEventCount() == 0 && !HasLobbyHandler)
            {
                Debug.LogWarning("[WorldUI] Connect onReturnToLobby before using Out.", this);
                pauseUI.HideChildren();
                return;
            }
            pauseUI.HideImmediate();
            State = WorldUIState.Playing;
            ReleasePause();
            onReturnToLobby.Invoke();
        }
        // Runtime integrations can explicitly declare that they handle the event.
        public bool HasLobbyHandler { get; set; }

        private void ReleasePause()
        {
            if (!ownsPause) return;
            ownsPause = false;
            Time.timeScale = savedTimeScale;
            audioController?.ResumeBgm();
            onResume.Invoke();
        }

        private void OnDisable()
        {
            StopCountdown();
            ReleasePause();
            if (pauseUI != null) pauseUI.HideImmediate();
            if (movieUI != null) movieUI.ResetImmediate();
            if (gameOverUI != null) gameOverUI.HideImmediate();
            IsMoviePlaying = false;
            State = WorldUIState.Playing;
        }
        private void StopCountdown()
        {
            resetCountdown?.Kill();
            resetCountdown = null;
        }
    }
}
