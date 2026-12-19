using Assets.Scripts.CarSystems;
using Assets.Scripts.Entities;
using UnityEngine;

namespace Assets.Scripts.System
{
    public class DebugTimeControl : MonoBehaviour
    {
        private static readonly float[] PowerScales = { 1f, 2f, 3f, 4f, 6f, 8f };

        private float _powerScale = 1f;
        private float _baseEngineForce = 1000f;
        private CarPhysics _playerPhysics;

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Equals) || Input.GetKeyDown(KeyCode.KeypadPlus))
            {
                GameplayTime.Step(1);
                Debug.Log("Gameplay time scale: " + GameplayTime.Scale + "x");
            }
            else if (Input.GetKeyDown(KeyCode.Minus) || Input.GetKeyDown(KeyCode.KeypadMinus))
            {
                GameplayTime.Step(-1);
                Debug.Log("Gameplay time scale: " + GameplayTime.Scale + "x");
            }
            else if (Input.GetKeyDown(KeyCode.Backspace))
            {
                GameplayTime.SetScale(1f);
                Debug.Log("Gameplay time scale: 1x");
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

            ApplyPower(false);
        }

        private void OnGUI()
        {
            if (!Mathf.Approximately(GameplayTime.Scale, 1f))
            {
                GUI.Label(new Rect(12f, 12f, 220f, 24f), "Time scale " + GameplayTime.Scale + "x");
            }

            if (!Mathf.Approximately(_powerScale, 1f))
            {
                GUI.Label(new Rect(12f, 32f, 220f, 24f), "Player power " + _powerScale + "x");
            }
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
