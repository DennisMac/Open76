using Assets.Scripts.CarSystems;
using Assets.Scripts.Entities;
using UnityEngine;

namespace Assets.Scripts.System
{
    public class DebugTimeControl : MonoBehaviour
    {
        private static readonly float[] PowerScales = BuildPowerScales();
        private const float OverlayHoldSeconds = 1.25f;
        private const float OverlayFadeSeconds = 0.75f;

        public static bool PreventDestruction = true;

        public static bool PlayerAutopilotActive
        {
            get { return !Mathf.Approximately(GameplayTime.Scale, 1f); }
        }

        private static DebugTimeControl _instance;
        private static string _pendingOverlay;

        private float _powerScale = 1f;
        private float _baseEngineForce = 1000f;
        private CarPhysics _playerPhysics;
        private string _overlayText;
        private float _overlayAge;
        private GUIStyle _overlayStyle;

        private void Awake()
        {
            _instance = this;
            if (!string.IsNullOrEmpty(_pendingOverlay))
            {
                ShowOverlay(_pendingOverlay);
                _pendingOverlay = null;
            }
        }

        public static void ShowDebugMessage(string text)
        {
            Debug.Log(text);
            if (_instance != null)
            {
                _instance.ShowOverlay(text);
            }
            else
            {
                _pendingOverlay = text;
            }
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Equals) || Input.GetKeyDown(KeyCode.KeypadPlus))
            {
                GameplayTime.Step(1);
                ShowTimeScale();
            }
            else if (Input.GetKeyDown(KeyCode.Minus) || Input.GetKeyDown(KeyCode.KeypadMinus))
            {
                GameplayTime.Step(-1);
                ShowTimeScale();
            }
            else if (Input.GetKeyDown(KeyCode.Backspace))
            {
                GameplayTime.SetScale(1f);
                ShowTimeScale();
            }

            if (Input.GetKeyDown(KeyCode.RightBracket))
            {
                StepPower(1);
            }
            else if (Input.GetKeyDown(KeyCode.LeftBracket))
            {
                StepPower(-1);
            }
            else if (Input.GetKeyDown(KeyCode.Backslash))
            {
                _powerScale = 1f;
                ApplyPower(true);
            }

            if (Input.GetKeyDown(KeyCode.F8))
            {
                string skipResult = MissionDebugSkip.SkipCurrentObjective();
                Debug.Log("Mission skip: " + skipResult);
                ShowOverlay(skipResult);
            }

            if (Input.GetKeyDown(KeyCode.F9))
            {
                PreventDestruction = !PreventDestruction;
                string protectionText = PreventDestruction
                    ? "Destruction protection on"
                    : "Destruction protection off";
                Debug.Log(protectionText);
                ShowOverlay(protectionText);
            }

            ApplyPower(false);
            MissionDebugSkip.Tick();

            if (!string.IsNullOrEmpty(_overlayText))
            {
                _overlayAge += Time.unscaledDeltaTime;
            }
        }

        private void OnGUI()
        {
            if (string.IsNullOrEmpty(_overlayText))
            {
                return;
            }

            float fadeStart = OverlayHoldSeconds;
            float fadeEnd = OverlayHoldSeconds + OverlayFadeSeconds;
            if (_overlayAge >= fadeEnd)
            {
                _overlayText = null;
                return;
            }

            float alpha = 1f;
            if (_overlayAge > fadeStart)
            {
                alpha = 1f - ((_overlayAge - fadeStart) / OverlayFadeSeconds);
            }

            if (_overlayStyle == null)
            {
                _overlayStyle = new GUIStyle(GUI.skin.label);
                _overlayStyle.fontSize = 22;
                _overlayStyle.fontStyle = FontStyle.Bold;
                _overlayStyle.alignment = TextAnchor.UpperLeft;
            }

            Color previous = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.Label(new Rect(16f, 16f, 520f, 32f), _overlayText, _overlayStyle);
            GUI.color = previous;
        }

        private void ShowOverlay(string text)
        {
            _overlayText = text;
            _overlayAge = 0f;
        }

        private void ShowTimeScale()
        {
            Debug.Log("Gameplay time scale: " + GameplayTime.Scale + "x");
            if (PlayerAutopilotActive)
            {
                ShowOverlay("Time scale " + GameplayTime.Scale + "x, following Taurus");
            }
            else
            {
                ShowOverlay("Time scale " + GameplayTime.Scale + "x");
            }
        }

        private static float[] BuildPowerScales()
        {
            const float minScale = 1f;
            const float maxScale = 8f;
            const float step = 0.25f;
            int count = Mathf.RoundToInt((maxScale - minScale) / step) + 1;
            float[] scales = new float[count];
            for (int i = 0; i < count; ++i)
            {
                scales[i] = minScale + (i * step);
            }

            return scales;
        }

        private void StepPower(int direction)
        {
            int index = 0;
            for (int i = 0; i < PowerScales.Length; ++i)
            {
                if (Mathf.Approximately(PowerScales[i], _powerScale))
                {
                    index = i;
                    break;
                }
            }

            index = Mathf.Clamp(index + direction, 0, PowerScales.Length - 1);
            _powerScale = PowerScales[index];
            ApplyPower(true);
        }

        private void ApplyPower(bool logResult)
        {
            CarPhysics physics = FindPlayerPhysics();
            if (physics == null)
            {
                if (logResult)
                {
                    Debug.Log("Player power: player vehicle is not ready yet.");
                    ShowOverlay("Player power: vehicle not ready");
                }

                return;
            }

            if (_playerPhysics != physics)
            {
                _playerPhysics = physics;
                _baseEngineForce = physics.EngineForce > 0f ? physics.EngineForce : 1000f;
            }

            physics.EngineForce = _baseEngineForce * _powerScale;
            if (logResult)
            {
                Debug.Log("Player power: " + _powerScale + "x (EngineForce " + physics.EngineForce + ")");
                ShowOverlay("Player power " + _powerScale.ToString("0.00") + "x");
            }
        }

        private static CarPhysics FindPlayerPhysics()
        {
            foreach (Car car in EntityManager.Instance.Cars)
            {
                if (car == null)
                {
                    continue;
                }

                if (car.IsPlayer || car.GetComponent<CarInput>() != null)
                {
                    return car.GetComponent<CarPhysics>();
                }
            }

            return null;
        }
    }
}
