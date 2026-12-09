using Dystopian.EnemyTest;
using UnityEngine;

namespace Dystopian.UI
{
    // Optional test input. Remove this component once the rhythm/game director owns combat.
    public sealed class StageUIPreviewControls : MonoBehaviour
    {
        public StageWorldUIBridge bridge;
        private bool fallbackAttack;
        private void Start()
        {
            fallbackAttack = FindFirstObjectByType<PlayerRhythmAttackBridge>() == null &&
                FindFirstObjectByType<Dystopian.FreeRhythm.FreeRhythmPlayerBridge>() == null;
        }
        private void Update()
        {
            if (!bridge.maps.IsReady || bridge.manager.State != WorldUIState.Playing ||
                bridge.manager.IsMoviePlaying || bridge.manager.popUpUI.IsOpen || Time.timeScale <= 0f) return;
            var player = bridge.maps.Player;
            if (!player.enabled) return;
            if (fallbackAttack)
            {
                if (Input.GetKeyDown(KeyCode.A)) player.PerformNormalAttack();
                if (Input.GetKeyDown(KeyCode.D)) player.BeginChargedAttack();
                if (Input.GetKeyUp(KeyCode.D)) player.ReleaseChargedAttack();
            }
            if (!Input.GetKeyDown(KeyCode.K) || bridge.Section == null) return;
            EnemyHealth nearest = null; float distance = float.PositiveInfinity;
            foreach (var root in bridge.Section.gameObject.scene.GetRootGameObjects())
                foreach (var enemy in root.GetComponentsInChildren<EnemyHealth>())
                {
                    if (!enemy.IsAlive) continue;
                    float square = (enemy.transform.position - player.transform.position).sqrMagnitude;
                    if (square < distance) { nearest = enemy; distance = square; }
                }
            if (nearest != null) nearest.Kill();
        }
    }
}
