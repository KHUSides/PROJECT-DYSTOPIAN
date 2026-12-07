using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Dystopian.UI
{
    public enum MiniMapProjection { XY, XZ }

    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class LiveMiniMap : MonoBehaviour
    {
        public RectTransform viewport;
        public Transform worldRoot, projectionRoot;
        public MiniMapProjection projection = MiniMapProjection.XY;
        public Sprite markerSprite;
        public bool autoTick = true;
        [System.NonSerialized] public int sceneHandleFilter = -1;
        public bool fitGeometry = true;
        public Vector2 center = new Vector2(0f, 5f);
        public Vector2 worldSize = new Vector2(48f, 20f);
        [Min(0f)] public float worldPadding = 2f;
        [Min(0f)] public float pixelPadding = 10f;
        public Color geometryColor = new Color(.37f, .48f, .59f, 1f);
        public Color structureColor = new Color(.98f, .72f, .25f, 1f);
        public Color enemyColor = new Color(1f, .23f, .23f, 1f);
        public Color playerColor = new Color(.25f, 1f, .65f, 1f);
        public Color goalColor = new Color(.35f, .7f, 1f, 1f);
        private RectTransform drawing;
        private sealed class Marker
        {
            public Image image;
            public Rect bounds;
            public bool visible;
        }
        private readonly Dictionary<MiniMapTarget, Marker> icons = new Dictionary<MiniMapTarget, Marker>();
        private readonly HashSet<MiniMapTarget> snapshot = new HashSet<MiniMapTarget>();
        private readonly List<MiniMapTarget> stale = new List<MiniMapTarget>();
        private Vector2 fittedMin, fittedSize;
        private float pixelsPerUnit;
        public int VisibleEnemies { get; private set; }
        public int VisiblePlayers { get; private set; }
        public int VisibleGeometry { get; private set; }

        public Vector2 Project(Vector3 worldPosition)
        {
            Vector3 p = projectionRoot != null ? projectionRoot.InverseTransformPoint(worldPosition) : worldPosition;
            return projection == MiniMapProjection.XY ? new Vector2(p.x, p.y) : new Vector2(p.x, p.z);
        }
        private void OnEnable()
        {
            // Repopulate after subsystem reset when Enter Play Mode skips scene/domain reload.
            foreach (var target in FindObjectsByType<MiniMapTarget>(FindObjectsSortMode.None)) MiniMapTarget.Active.Add(target);
            Tick();
        }
        private void LateUpdate() { if (!Application.isPlaying || autoTick) Tick(); }
        private bool Accepts(MiniMapTarget target) => target != null && target.gameObject.scene.IsValid() &&
            (sceneHandleFilter == -1 || target.kind == MiniMapTargetKind.Player || target.gameObject.scene.handle == sceneHandleFilter) &&
            (worldRoot == null || target.transform == worldRoot || target.transform.IsChildOf(worldRoot));
        private void EnsureDrawing()
        {
            if (drawing != null || viewport == null) return;
            var go = new GameObject("Live Map Drawing", typeof(RectTransform));
            go.hideFlags = HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild;
            drawing = go.GetComponent<RectTransform>();
            drawing.SetParent(viewport, false);
            drawing.anchorMin = Vector2.zero; drawing.anchorMax = Vector2.one;
            drawing.offsetMin = Vector2.zero; drawing.offsetMax = Vector2.zero;
        }
        public void Tick()
        {
            if (viewport == null || !viewport.gameObject.activeInHierarchy) return;
            EnsureDrawing();
            snapshot.Clear();
            foreach (var target in MiniMapTarget.Active)
            {
                if (!Accepts(target)) continue;
                snapshot.Add(target);
                if (!icons.TryGetValue(target, out var marker) || marker.image == null)
                {
                    var go = new GameObject(target.name + " Marker", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                    go.hideFlags = HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild;
                    go.transform.SetParent(drawing, false);
                    var icon = go.GetComponent<Image>(); icon.raycastTarget = false;
                    icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = Vector2.one * .5f;
                    marker = new Marker { image = icon }; icons[target] = marker;
                }
                marker.visible = target.IsVisible;
                if (marker.visible && target.IsArea) marker.bounds = target.ProjectedBounds(this);
            }
            Fit();
            VisibleEnemies = VisiblePlayers = VisibleGeometry = 0;
            foreach (var target in snapshot)
            {
                var marker = icons[target];
                var icon = marker.image;
                icon.gameObject.SetActive(marker.visible);
                if (!marker.visible) continue;
                var rect = icon.rectTransform;
                if (target.IsArea)
                {
                    rect.anchoredPosition = ToMap(marker.bounds.center);
                    Vector2 size = marker.bounds.size * pixelsPerUnit;
                    rect.sizeDelta = new Vector2(Mathf.Max(2f, size.x), Mathf.Max(2f, size.y));
                    icon.sprite = null;
                    rect.SetAsFirstSibling();
                    VisibleGeometry++;
                }
                else
                {
                    rect.anchoredPosition = ToMap(Project(target.WorldPosition));
                    rect.sizeDelta = Vector2.one * target.markerSize;
                    icon.sprite = markerSprite;
                    rect.SetAsLastSibling();
                    if (target.kind == MiniMapTargetKind.Enemy) VisibleEnemies++;
                    if (target.kind == MiniMapTargetKind.Player) VisiblePlayers++;
                }
                icon.color = ColorFor(target.kind);
            }
            stale.Clear();
            foreach (var pair in icons) if (pair.Key == null || !snapshot.Contains(pair.Key)) stale.Add(pair.Key);
            foreach (var target in stale)
            {
                var icon = icons[target].image;
                if (icon != null) Dispose(icon.gameObject);
                icons.Remove(target);
            }
        }
        private void Fit()
        {
            Vector2 min = Vector2.positiveInfinity, max = Vector2.negativeInfinity;
            if (fitGeometry)
                foreach (var target in snapshot)
                    if (icons[target].visible && target.contributesToBounds && target.IsArea)
                    {
                        Rect bounds = icons[target].bounds;
                        min = Vector2.Min(min, bounds.min); max = Vector2.Max(max, bounds.max);
                    }
            if (float.IsInfinity(min.x)) { min = center - worldSize * .5f; max = center + worldSize * .5f; }
            min -= Vector2.one * worldPadding; max += Vector2.one * worldPadding;
            fittedMin = min;
            fittedSize = new Vector2(Mathf.Max(1f, max.x - min.x), Mathf.Max(1f, max.y - min.y));
            Vector2 size = viewport.rect.size - Vector2.one * (pixelPadding * 2f);
            pixelsPerUnit = Mathf.Max(.001f, Mathf.Min(Mathf.Max(1f, size.x) / fittedSize.x, Mathf.Max(1f, size.y) / fittedSize.y));
        }
        private Vector2 ToMap(Vector2 position) => (position - fittedMin - fittedSize * .5f) * pixelsPerUnit;
        public bool TryGetMarkerPosition(MiniMapTarget target, out Vector2 position)
        {
            if (icons.TryGetValue(target, out var marker) && marker.image != null && marker.image.gameObject.activeSelf)
            { position = marker.image.rectTransform.anchoredPosition; return true; }
            position = Vector2.zero; return false;
        }
        private Color ColorFor(MiniMapTargetKind kind)
        {
            switch (kind)
            {
                case MiniMapTargetKind.Enemy: return enemyColor;
                case MiniMapTargetKind.Player: return playerColor;
                case MiniMapTargetKind.Structure: return structureColor;
                case MiniMapTargetKind.Goal: return goalColor;
                default: return geometryColor;
            }
        }
        private static void Dispose(GameObject go) { if (Application.isPlaying) Destroy(go); else DestroyImmediate(go); }
        private void OnDisable()
        {
            icons.Clear();
            if (drawing != null) Dispose(drawing.gameObject);
            drawing = null;
        }
    }
}
