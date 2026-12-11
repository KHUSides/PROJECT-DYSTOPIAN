using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dystopian.UI
{
    // Suppress the old auto-created overlay only while this UI exists. No legacy source edits.
    [DefaultExecutionOrder(-600)]
    public sealed class WorldUILegacyPauseGuard : MonoBehaviour
    {
        private readonly Dictionary<PauseMenuController, bool> controllers = new Dictionary<PauseMenuController, bool>();
        private readonly Dictionary<GameObject, bool> roots = new Dictionary<GameObject, bool>();
        private void OnEnable()
        {
            SceneManager.sceneLoaded += SceneLoaded;
            Suppress();
        }
        // The legacy overlay may be auto-created after scene Awake/OnEnable.
        private IEnumerator Start() { yield return null; Suppress(); }
        private void SceneLoaded(Scene scene, LoadSceneMode mode) => Suppress();
        private void Suppress()
        {
            foreach (var legacy in FindObjectsByType<PauseMenuController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!controllers.ContainsKey(legacy)) controllers.Add(legacy, legacy.enabled);
                legacy.enabled = false;
                for (int i = 0; i < legacy.transform.childCount; i++)
                {
                    var root = legacy.transform.GetChild(i).gameObject;
                    if (!roots.ContainsKey(root)) roots.Add(root, root.activeSelf);
                    root.SetActive(false);
                }
            }
        }
        private void OnDisable()
        {
            StopAllCoroutines();
            SceneManager.sceneLoaded -= SceneLoaded;
            foreach (var entry in controllers) if (entry.Key != null) entry.Key.enabled = entry.Value;
            foreach (var entry in roots) if (entry.Key != null) entry.Key.SetActive(entry.Value);
            controllers.Clear(); roots.Clear();
        }
    }
}
