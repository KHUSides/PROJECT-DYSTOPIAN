using Dystopian.EnemyTest;
using UnityEngine;

namespace Dystopian.UI
{
    // Both combat packages enter through the same health routing.
    [DisallowMultipleComponent]
    public sealed class StageDamageAdapter : MonoBehaviour, Dystopian.Combat.IDamageable, Dystopian.EnemyTest.IDamageable
    {
        private PlayerHealth player;
        private EnemyHealth enemy;
        private BossHealth boss;
        private void Awake()
        {
            player = GetComponent<PlayerHealth>();
            enemy = GetComponent<EnemyHealth>();
            boss = GetComponent<BossHealth>();
        }
        // Each package must see exactly the same targets as before consolidation.
        bool Dystopian.Combat.IDamageable.IsAlive => enemy != null ? enemy.IsAlive : boss != null && boss.IsAlive;
        bool Dystopian.EnemyTest.IDamageable.IsAlive => player != null && !player.IsEmpty;
        public void TakeDamage(Dystopian.Combat.DamageInfo hit) => ApplyDamage(hit.Amount, hit.HitPoint, hit.Source);
        public void TakeDamage(Dystopian.EnemyTest.DamageInfo hit) => ApplyDamage(hit.Amount, hit.HitPoint, hit.Source);
        private void ApplyDamage(int amount, Vector3 point, GameObject source)
        {
            if (amount <= 0) return;
            if (player != null)
            {
                // Keep barrier events, and compensate for the existing additive damage API.
                if (player.IsSoundBarrierActive) player.TakeDamage(amount);
                else player.SetHealth(player.CurrentHealth - Mathf.Max(0, amount - player.DarknessResistance));
            }
            else if (enemy != null) enemy.ApplyDamage(amount);
            else if (boss != null) boss.TakeDamage(new Dystopian.EnemyTest.DamageInfo(amount, point, source));
        }
    }
}
