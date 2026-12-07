using System.Collections.Generic;
using Dystopian.EnemyTest;
using UnityEngine;

namespace Dystopian.UI
{
    public enum MiniMapTargetKind { Geometry, Structure, Goal, Enemy, Player }

    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class MiniMapTarget : MonoBehaviour
    {
        public const string EnemyTag = "Enemy";
        public MiniMapTargetKind kind;
        public Collider shape;
        public Vector3 pointOffset;
        public bool contributesToBounds = true;
        public bool hideWhenDefeated = true;
        [Min(1f)] public float markerSize = 10f;
        private EnemyHealth enemyHealth;
        private EnemyHealthDummy dummyHealth;
        private BossHealth bossHealth;
        internal static readonly HashSet<MiniMapTarget> Active = new HashSet<MiniMapTarget>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRegistry() => Active.Clear();
        private void OnEnable()
        {
            if (!gameObject.scene.IsValid()) return;
            if (shape == null) shape = GetComponent<Collider>() ?? GetComponentInChildren<Collider>();
            enemyHealth = GetComponentInParent<EnemyHealth>();
            dummyHealth = GetComponentInParent<EnemyHealthDummy>();
            bossHealth = GetComponentInParent<BossHealth>();
            Active.Add(this);
        }
        private void OnDisable() => Active.Remove(this);
        private void OnDestroy() => Active.Remove(this);
        public Vector3 WorldPosition => transform.TransformPoint(pointOffset);
        internal Bounds WorldBounds => shape != null ? shape.bounds : new Bounds(WorldPosition, Vector3.zero);
        internal bool IsArea => kind == MiniMapTargetKind.Geometry || kind == MiniMapTargetKind.Structure;
        internal bool IsAlive => (enemyHealth == null || enemyHealth.IsAlive) && (dummyHealth == null || dummyHealth.IsAlive) && (bossHealth == null || bossHealth.IsAlive);
        internal bool IsLivingEnemyIn(int sceneHandle) => kind == MiniMapTargetKind.Enemy && gameObject.scene.handle == sceneHandle &&
            isActiveAndEnabled && IsTrackedEnemy && IsAlive;
        internal bool IsTrackedEnemy
        {
            get
            {
                if (!CompareTag(EnemyTag)) return false;
                for (var parent = transform.parent; parent != null; parent = parent.parent)
                    if (parent.CompareTag(EnemyTag)) return false;
                return true;
            }
        }
        public bool IsVisible
        {
            get
            {
                if (!isActiveAndEnabled || !gameObject.activeInHierarchy) return false;
                if (kind == MiniMapTargetKind.Enemy && !IsTrackedEnemy) return false;
                if (IsArea && shape != null && !shape.enabled) return false;
                return !Application.isPlaying || !hideWhenDefeated || IsAlive;
            }
        }
        internal Rect ProjectedBounds(LiveMiniMap map)
        {
            Vector2 min = Vector2.positiveInfinity, max = Vector2.negativeInfinity;
            if (shape != null && IsArea)
            {
                Bounds bounds = shape.bounds;
                for (int x = -1; x <= 1; x += 2)
                    for (int y = -1; y <= 1; y += 2)
                        for (int z = -1; z <= 1; z += 2)
                        {
                            Vector3 corner = bounds.center + Vector3.Scale(bounds.extents, new Vector3(x, y, z));
                            Vector2 point = map.Project(corner);
                            min = Vector2.Min(min, point); max = Vector2.Max(max, point);
                        }
            }
            else
            {
                min = max = map.Project(WorldPosition);
            }
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }
    }
}
