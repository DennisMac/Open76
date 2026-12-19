using UnityEngine;

namespace Assets.Scripts.System
{
    public static class GameplayTime
    {
        public static readonly float[] Scales = { 1f, 2f, 4f, 8f };

        public static float Scale { get; private set; } = 1f;

        public static void Reset()
        {
            Scale = 1f;
            Time.timeScale = 1f;
        }

        public static void Pause()
        {
            Time.timeScale = 0f;
        }

        public static void Resume()
        {
            Time.timeScale = Scale;
        }

        public static void SetScale(float scale)
        {
            Scale = Mathf.Clamp(scale, Scales[0], Scales[Scales.Length - 1]);
            if (Time.timeScale > 0f)
            {
                Time.timeScale = Scale;
            }
        }

        public static void Step(int direction)
        {
            int index = 0;
            for (int i = 0; i < Scales.Length; ++i)
            {
                if (Mathf.Approximately(Scales[i], Scale))
                {
                    index = i;
                    break;
                }
            }

            index = Mathf.Clamp(index + direction, 0, Scales.Length - 1);
            SetScale(Scales[index]);
        }
    }
}
