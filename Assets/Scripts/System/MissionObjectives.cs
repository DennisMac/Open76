using System.Collections.Generic;
using Assets.Scripts.CarSystems.Ui;
using Assets.Scripts.System.Fileparsers;
using UnityEngine;

namespace Assets.Scripts.System
{
    public static class MissionObjectives
    {
        public static string NotepadFilename { get; private set; }
        public static string MapFilename { get; private set; }
        public static List<NptObjective> Objectives { get; private set; }
        public static List<string> Failures { get; private set; }
        public static bool Ended { get; private set; }
        public static bool Succeeded { get; private set; }
        public static string ResultText { get; private set; }

        private static float _endAt = -1f;
        private static bool _pendingSuccess;
        private static string _pendingText;

        static MissionObjectives()
        {
            Objectives = new List<NptObjective>();
            Failures = new List<string>();
        }

        public static void Load(MsnMissionParser.MissonDefinition mission)
        {
            NotepadFilename = mission.ObjectiveFilePath;
            MapFilename = mission.LevelMapFilePath;

            NptDocument document = NptParser.Read(NotepadFilename);
            Objectives = document.Objectives;
            Failures = document.Failures;
            Reset();
        }

        public static void Reset()
        {
            Ended = false;
            Succeeded = false;
            ResultText = null;
            _endAt = -1f;
            _pendingSuccess = false;
            _pendingText = null;
        }

        public static void Reveal(int number)
        {
            NptObjective objective = Get(number);
            if (objective == null || !objective.Hidden)
            {
                return;
            }

            objective.Hidden = false;
            PlayNote();
        }

        public static void Succeed(int number)
        {
            SetResult(number, true);
        }

        public static void Fail(int number)
        {
            SetResult(number, false);
        }

        public static void SuccessAll(int delaySeconds)
        {
            BeginEnd(true, delaySeconds, "Mission complete");
        }

        public static void FailAll(int delaySeconds, int failureNumber)
        {
            string text = "Mission failed";
            int index = failureNumber - 1;
            if (index >= 0 && index < Failures.Count && !string.IsNullOrEmpty(Failures[index]))
            {
                text = Failures[index];
            }

            BeginEnd(false, delaySeconds, text);
        }

        public static void Tick()
        {
            if (Ended || _endAt < 0f || Time.time < _endAt)
            {
                return;
            }

            Ended = true;
            Succeeded = _pendingSuccess;
            ResultText = _pendingText;
            Debug.Log(Succeeded ? "Mission complete" : "Mission failed: " + ResultText);
            MissionHud.ShowResult(ResultText, Succeeded);
        }

        private static void BeginEnd(bool succeeded, int delaySeconds, string text)
        {
            if (Ended || _endAt >= 0f)
            {
                return;
            }

            _pendingSuccess = succeeded;
            _pendingText = text;
            _endAt = Time.time + Mathf.Max(0, delaySeconds);
        }

        private static void SetResult(int number, bool succeeded)
        {
            NptObjective objective = Get(number);
            if (objective == null || objective.Succeeded || objective.Failed)
            {
                return;
            }

            if (succeeded)
            {
                objective.Succeeded = true;
                PlayNote();
            }
            else
            {
                objective.Failed = true;
            }
        }

        private static NptObjective Get(int number)
        {
            int index = number - 1;
            if (index < 0 || index >= Objectives.Count)
            {
                return null;
            }

            return Objectives[index];
        }

        private static void PlayNote()
        {
            AudioClip clip = CacheManager.Instance.GetAudioClip("cnote");
            if (clip == null)
            {
                return;
            }

            AudioSource.PlayClipAtPoint(clip, Vector3.zero, GameAudioSettings.SfxVolume);
        }
    }
}
