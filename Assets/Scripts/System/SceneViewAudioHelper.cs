#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;

namespace Assets.Scripts.System
{
    // Unity's Scene View camera also has an AudioListener. Keep exactly one listener enabled.
    [ExecuteInEditMode]
    [DefaultExecutionOrder(1000)]
    public class SceneViewAudioHelper : MonoBehaviour
    {
        private void Awake()
        {
            EnforceSingleListener();
        }

        private void LateUpdate()
        {
            EnforceSingleListener();
        }

        private void OnDestroy()
        {
            SetSceneListenersEnabled(false);
        }

        public static void EnforceSingleListener()
        {
            bool sceneViewFocused = EditorWindow.focusedWindow is SceneView;
            AudioListener[] listeners = Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            AudioListener gameKeep = ChooseGameListener(listeners);

            for (int i = 0; i < listeners.Length; i++)
            {
                AudioListener listener = listeners[i];
                if (listener == null)
                {
                    continue;
                }

                if (IsSceneListener(listener))
                {
                    listener.enabled = sceneViewFocused;
                }
                else
                {
                    listener.enabled = !sceneViewFocused && listener == gameKeep;
                }
            }
        }

        private static AudioListener ChooseGameListener(AudioListener[] listeners)
        {
            AudioListener fallback = null;
            for (int i = 0; i < listeners.Length; i++)
            {
                AudioListener listener = listeners[i];
                if (listener == null || IsSceneListener(listener))
                {
                    continue;
                }

                UnityEngine.Camera camera = listener.GetComponent<UnityEngine.Camera>();
                if (camera != null && camera.CompareTag("MainCamera"))
                {
                    return listener;
                }

                if (fallback == null && camera != null)
                {
                    fallback = listener;
                }
                else if (fallback == null)
                {
                    fallback = listener;
                }
            }

            return fallback;
        }

        private static bool IsSceneListener(AudioListener listener)
        {
            UnityEngine.Camera camera = listener.GetComponent<UnityEngine.Camera>();
            return camera != null && camera.cameraType == CameraType.SceneView;
        }

        private static void SetSceneListenersEnabled(bool enabled)
        {
            AudioListener[] listeners = Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < listeners.Length; i++)
            {
                if (listeners[i] != null && IsSceneListener(listeners[i]))
                {
                    listeners[i].enabled = enabled;
                }
            }
        }
    }
}
#endif
