using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Dystopian.UI
{
    // Four reusable edge markers share the minimap's registered targets.
    [DefaultExecutionOrder(700), DisallowMultipleComponent]
    public sealed class OffscreenEnemyUI : MonoBehaviour
    {
        public StageWorldUIBridge bridge;
        public Sprite arrowSprite;
        public TMP_FontAsset font;
        public Color arrowColor = new Color(1f, .25f, .2f);
        [Min(1f)] public float arrowSize = 36f;
        [Min(0f)] public float edgeInset = 56f;
        [Min(0f)] public float fadeSeconds = .12f;
        public bool showCounts = true;
        public int VisibleEnemyCount { get; private set; }
        public int VisibleMarkerCount { get; private set; }
        private static readonly Vector2[] Directions = { Vector2.left, Vector2.right, Vector2.up, Vector2.down };
        private static readonly string[] EdgeNames = { "Left", "Right", "Top", "Bottom" };
        private sealed class Marker
        {
            public CanvasGroup group;
            public TMP_Text label;
            public Tween fade;
            public int count;
        }
        private readonly int[] counts = new int[4];
        private readonly Plane[] frustum = new Plane[6];
        private readonly Marker[] markers = new Marker[4];

        private void LateUpdate() => Tick();
        public int CountAtEdge(int edge) => edge >= 0 && edge < counts.Length ? counts[edge] : 0;
        public void Tick()
        {
            System.Array.Clear(counts, 0, counts.Length);
            VisibleEnemyCount = VisibleMarkerCount = 0;
            if (CanShow())
            {
                var camera = bridge.cameraController.ControlledCamera;
                GeometryUtility.CalculateFrustumPlanes(camera, frustum);
                int scene = bridge.Section.gameObject.scene.handle;
                foreach (var target in MiniMapTarget.Active)
                {
                    if (target == null || !target.IsLivingEnemyIn(scene)) continue;
                    Bounds bounds = target.WorldBounds;
                    if (GeometryUtility.TestPlanesAABB(frustum, bounds)) continue;
                    Vector3 projected = camera.WorldToViewportPoint(bounds.center);
                    Vector2 delta = new Vector2(projected.x - .5f, projected.y - .5f);
                    if (!camera.orthographic && projected.z < 0f) delta = -delta;
                    if (delta.sqrMagnitude < .0001f) delta = Vector2.down;
                    int edge = Mathf.Abs(delta.x) >= Mathf.Abs(delta.y) ? (delta.x < 0f ? 0 : 1) : (delta.y > 0f ? 2 : 3);
                    counts[edge]++; VisibleEnemyCount++;
                }
            }
            for (int i = 0; i < counts.Length; i++)
            {
                bool visible = counts[i] > 0;
                var marker = markers[i];
                if (marker != null && marker.group == null)
                {
                    marker.fade?.Kill(); marker = markers[i] = null;
                }
                if (visible && marker == null) marker = markers[i] = CreateMarker(i);
                if (marker == null) continue;
                if (visible)
                {
                    VisibleMarkerCount++;
                    if (marker.label.gameObject.activeSelf != showCounts) marker.label.gameObject.SetActive(showCounts);
                    if (marker.count != counts[i]) marker.label.SetText("{0}", counts[i]);
                }
                bool changed = (marker.count > 0) != visible;
                marker.count = counts[i];
                if (!changed) continue;
                marker.fade?.Kill();
                marker.fade = marker.group.DOFade(visible ? 1f : 0f, fadeSeconds).SetUpdate(true).SetLink(gameObject);
            }
        }
        private bool CanShow() => bridge != null && bridge.isActiveAndEnabled && bridge.Section != null &&
            bridge.manager.isActiveAndEnabled && !bridge.manager.isLobby && !bridge.manager.IsMoviePlaying &&
            bridge.manager.State == WorldUIState.Playing && bridge.manager.screenUI.IsShown &&
            bridge.cameraController != null && bridge.cameraController.ControlledCamera != null && bridge.cameraController.ControlledCamera.enabled;

        private Marker CreateMarker(int edge)
        {
            var root = Rect(EdgeNames[edge] + " Enemy Indicator", transform, Vector2.one * arrowSize);
            root.anchorMin = root.anchorMax = Vector2.one * .5f + Directions[edge] * .5f;
            root.anchoredPosition = -Directions[edge] * (edgeInset + arrowSize * .5f);
            var group = root.gameObject.AddComponent<CanvasGroup>(); group.alpha = 0f;
            group.interactable = group.blocksRaycasts = false;
            var arrow = Rect("Arrow Image", root, Vector2.one * arrowSize);
            arrow.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(Directions[edge].y, Directions[edge].x) * Mathf.Rad2Deg);
            var image = arrow.gameObject.AddComponent<Image>(); image.sprite = arrowSprite; image.color = arrowColor;
            image.preserveAspect = true; image.raycastTarget = false;
            var label = Rect("Enemy Count", root, new Vector2(80f, 38f));
            label.anchoredPosition = -Directions[edge] * (arrowSize + 9f);
            var text = label.gameObject.AddComponent<TextMeshProUGUI>(); text.font = font;
            text.fontSize = 28f; text.alignment = TextAlignmentOptions.Center; text.raycastTarget = false;
            text.color = Color.white;
            return new Marker { group = group, label = text };
        }
        private static RectTransform Rect(string name, Transform parent, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false); rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * .5f;
            rect.sizeDelta = size; return rect;
        }
        private void OnDisable()
        {
            VisibleEnemyCount = VisibleMarkerCount = 0;
            System.Array.Clear(counts, 0, counts.Length);
            foreach (var marker in markers)
            {
                if (marker == null) continue;
                marker.fade?.Kill(); marker.count = 0;
                if (marker.group != null) marker.group.alpha = 0f;
            }
        }
    }
}
