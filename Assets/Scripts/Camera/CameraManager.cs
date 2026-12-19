using System.Collections.Generic;
using UnityEngine;

namespace Assets.Scripts.Camera
{
    public class CameraManager
    {
        private readonly Stack<FSMCamera> _cameraStack;
        private readonly GameObject _mainCameraObject;
        private bool _audioEnabled;

        public UnityEngine.Camera MainCamera
        {
            get { return _mainCameraObject != null ? _mainCameraObject.GetComponent<UnityEngine.Camera>() : null; }
        }

        public FSMCamera ActiveCamera
        {
            get
            {
                if (_cameraStack.Count > 0)
                {
                    return _cameraStack.Peek();
                }

                return null;
            }
        }

        private static CameraManager _instance;

        public static CameraManager Instance
        {
            get
            {
                if (_instance != null && _instance._mainCameraObject == null)
                {
                    _instance = null;
                }

                return _instance ?? (_instance = new CameraManager());
            }
        }

        public bool AudioEnabled
        {
            get { return _audioEnabled; }
            set
            {
                if (_audioEnabled == value)
                {
                    return;
                }

                _audioEnabled = value;
                EnforceSingleListener();
            }
        }

        public bool IsMainCameraActive
        {
            get
            {
                return MainCamera != null && ActiveCamera != null && MainCamera.gameObject == ActiveCamera.gameObject;
            }
        }

        private CameraManager()
        {
            _cameraStack = new Stack<FSMCamera>();
            FSMCamera mainCamera = FindOrCreateMainCamera();
            _mainCameraObject = mainCamera != null ? mainCamera.gameObject : null;
            if (mainCamera != null)
            {
                EnsureAudioListener(_mainCameraObject);
                _cameraStack.Push(mainCamera);
            }
            _audioEnabled = true;
            SyncCameras();
        }

        private static FSMCamera FindOrCreateMainCamera()
        {
            GameObject taggedCamera = GameObject.FindGameObjectWithTag("MainCamera");
            if (taggedCamera != null)
            {
                FSMCamera taggedFsmCamera = taggedCamera.GetComponent<FSMCamera>();
                if (taggedFsmCamera == null)
                {
                    taggedFsmCamera = taggedCamera.AddComponent<FSMCamera>();
                }

                return taggedFsmCamera;
            }

            FSMCamera fsmCamera = Object.FindFirstObjectByType<FSMCamera>();
            if (fsmCamera != null)
            {
                return fsmCamera;
            }

            UnityEngine.Camera unityCamera = UnityEngine.Camera.main;
            if (unityCamera == null)
            {
                Debug.LogError("CameraManager could not find a camera in the scene.");
                return null;
            }

            fsmCamera = unityCamera.GetComponent<FSMCamera>();
            if (fsmCamera == null)
            {
                fsmCamera = unityCamera.gameObject.AddComponent<FSMCamera>();
            }

            return fsmCamera;
        }
        
        public void PushCamera()
        {
            UnityEngine.Camera sourceCamera = null;
            if (_cameraStack.Count > 0)
            {
                var camera = _cameraStack.Peek();
                sourceCamera = camera.GetComponent<UnityEngine.Camera>();
                SetCameraEnabled(camera.gameObject, false);
            }

            GameObject newCameraObject = new GameObject("Stack Camera " + _cameraStack.Count);
            UnityEngine.Camera newUnityCamera = newCameraObject.AddComponent<UnityEngine.Camera>();
            if (sourceCamera != null)
            {
                newUnityCamera.CopyFrom(sourceCamera);
            }

            var newCamera = newCameraObject.AddComponent<FSMCamera>();
            _cameraStack.Push(newCamera);
            SyncCameras();
        }

        public void PopCamera()
        {
            if (_cameraStack.Count == 0)
            {
                RestoreMainCamera();
                return;
            }

            var stackCamera = _cameraStack.Peek();
            bool isMainCamera = _mainCameraObject != null && stackCamera.gameObject == _mainCameraObject;
            if (isMainCamera || _cameraStack.Count == 1)
            {
                RestoreMainCamera();
                return;
            }

            _cameraStack.Pop();
            SetCameraEnabled(stackCamera.gameObject, false);
            Object.Destroy(stackCamera.gameObject);

            if (_cameraStack.Count > 0)
            {
                var camera = _cameraStack.Peek();
                camera.gameObject.SetActive(true);
                SyncCameras();
            }
            else
            {
                RestoreMainCamera();
            }
        }

        public void Destroy()
        {
            while (_cameraStack.Count > 0)
            {
                var stackCamera = _cameraStack.Pop();
                if (_mainCameraObject != null && stackCamera.gameObject == _mainCameraObject)
                {
                    stackCamera.gameObject.SetActive(true);
                    continue;
                }

                SetCameraEnabled(stackCamera.gameObject, false);
                Object.Destroy(stackCamera.gameObject);
            }

            RestoreMainCamera();
            _instance = null;
        }

        public void EnforceSingleListener()
        {
            AudioListener keep = null;
            if (_audioEnabled && _mainCameraObject != null)
            {
                keep = EnsureAudioListener(_mainCameraObject);
            }

            AudioListener[] listeners = Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < listeners.Length; i++)
            {
                AudioListener listener = listeners[i];
                if (listener == null)
                {
                    continue;
                }

                if (IsEditorSceneListener(listener))
                {
                    if (_audioEnabled)
                    {
                        listener.enabled = false;
                    }
                    continue;
                }

                listener.enabled = keep != null && listener == keep;
            }

            if (keep != null)
            {
                keep.enabled = _audioEnabled;
            }
        }

        private void RestoreMainCamera()
        {
            if (_mainCameraObject != null)
            {
                _mainCameraObject.SetActive(true);
                FSMCamera mainCamera = _mainCameraObject.GetComponent<FSMCamera>();
                if (mainCamera != null && (_cameraStack.Count == 0 || _cameraStack.Peek() != mainCamera))
                {
                    _cameraStack.Clear();
                    _cameraStack.Push(mainCamera);
                }
            }

            SyncCameras();
        }

        private void SyncCameras()
        {
            FSMCamera activeCamera = ActiveCamera;
            foreach (FSMCamera camera in _cameraStack)
            {
                SetCameraEnabled(camera.gameObject, camera == activeCamera);
            }

            if (_mainCameraObject != null)
            {
                bool mainIsActive = activeCamera != null && activeCamera.gameObject == _mainCameraObject;
                SetCameraEnabled(_mainCameraObject, mainIsActive);
            }

            EnforceSingleListener();
        }

        private static void SetCameraEnabled(GameObject cameraObject, bool enabled)
        {
            if (cameraObject == null)
            {
                return;
            }

            UnityEngine.Camera unityCamera = cameraObject.GetComponent<UnityEngine.Camera>();
            if (unityCamera != null)
            {
                unityCamera.enabled = enabled;
            }
        }

        private static AudioListener EnsureAudioListener(GameObject cameraObject)
        {
            if (cameraObject == null)
            {
                return null;
            }

            AudioListener listener = cameraObject.GetComponent<AudioListener>();
            if (listener == null)
            {
                listener = cameraObject.AddComponent<AudioListener>();
            }

            return listener;
        }

        private static bool IsEditorSceneListener(AudioListener listener)
        {
            UnityEngine.Camera camera = listener.GetComponent<UnityEngine.Camera>();
            return camera != null && camera.cameraType == CameraType.SceneView;
        }
    }
}
