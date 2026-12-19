using System.Collections.Generic;
using Assets.Scripts.Menus;
using UnityEngine;

namespace Assets.Scripts.System
{
    public static class GameAudioSettings
    {
        private const string MusicKey = "Open76.MusicLevel";
        private const string SfxKey = "Open76.SfxLevel";
        private const string VoiceKey = "Open76.VoiceLevel";
        private const int MaxLevel = 10;

        private static readonly Dictionary<AudioSource, float> SfxBaseVolumes = new Dictionary<AudioSource, float>();
        private static bool _loaded;
        private static float _musicBaseVolume = -1f;

        public static int MusicLevel { get; private set; }
        public static int SfxLevel { get; private set; }
        public static int VoiceLevel { get; private set; }

        public static float MusicVolume
        {
            get
            {
                EnsureLoaded();
                return MusicLevel / (float)MaxLevel;
            }
        }

        public static float SfxVolume
        {
            get
            {
                EnsureLoaded();
                return SfxLevel / (float)MaxLevel;
            }
        }

        public static float VoiceVolume
        {
            get
            {
                EnsureLoaded();
                return VoiceLevel / (float)MaxLevel;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            EnsureLoaded();
        }

        public static void EnsureLoaded()
        {
            if (_loaded)
            {
                return;
            }

            MusicLevel = Mathf.Clamp(PlayerPrefs.GetInt(MusicKey, MaxLevel), 0, MaxLevel);
            SfxLevel = Mathf.Clamp(PlayerPrefs.GetInt(SfxKey, MaxLevel), 0, MaxLevel);
            VoiceLevel = Mathf.Clamp(PlayerPrefs.GetInt(VoiceKey, MaxLevel), 0, MaxLevel);
            _loaded = true;
        }

        public static string FormatLevel(int level)
        {
            return level.ToString("0.00");
        }

        public static void CycleMusic()
        {
            EnsureLoaded();
            MusicLevel = (MusicLevel + 1) % (MaxLevel + 1);
            Save();
            Apply();
        }

        public static void CycleSfx()
        {
            EnsureLoaded();
            SfxLevel = (SfxLevel + 1) % (MaxLevel + 1);
            Save();
            Apply();
        }

        public static void CycleVoice()
        {
            EnsureLoaded();
            VoiceLevel = (VoiceLevel + 1) % (MaxLevel + 1);
            Save();
            Apply();
        }

        public static void SetSfxVolume(AudioSource source, float baseVolume)
        {
            if (source == null)
            {
                return;
            }

            EnsureLoaded();
            SfxBaseVolumes[source] = baseVolume;
            source.volume = baseVolume * SfxVolume;
        }

        public static float ScaleSfx(float baseVolume)
        {
            return baseVolume * SfxVolume;
        }

        public static void Apply()
        {
            EnsureLoaded();
            ApplyMusic();
            ApplyVoice();
            ApplySfx();
        }

        private static void Save()
        {
            PlayerPrefs.SetInt(MusicKey, MusicLevel);
            PlayerPrefs.SetInt(SfxKey, SfxLevel);
            PlayerPrefs.SetInt(VoiceKey, VoiceLevel);
            PlayerPrefs.Save();
        }

        private static void ApplyMusic()
        {
            SceneRoot sceneRoot = Object.FindFirstObjectByType<SceneRoot>();
            if (sceneRoot == null)
            {
                return;
            }

            AudioSource musicSource = sceneRoot.GetComponent<AudioSource>();
            if (musicSource == null)
            {
                return;
            }

            if (_musicBaseVolume < 0f)
            {
                _musicBaseVolume = musicSource.volume > 0f ? musicSource.volume : 1f;
            }

            musicSource.volume = _musicBaseVolume * MusicVolume;
        }

        private static void ApplyVoice()
        {
            GameObject world = GameObject.Find("World");
            if (world == null)
            {
                return;
            }

            RadioManager radioManager = world.GetComponent<RadioManager>();
            if (radioManager == null)
            {
                return;
            }

            AudioSource radioSource = radioManager.GetComponent<AudioSource>();
            if (radioSource != null)
            {
                radioSource.volume = 0.4f * VoiceVolume;
            }
        }

        private static void ApplySfx()
        {
            List<AudioSource> staleSources = null;
            foreach (KeyValuePair<AudioSource, float> pair in SfxBaseVolumes)
            {
                if (pair.Key == null)
                {
                    if (staleSources == null)
                    {
                        staleSources = new List<AudioSource>();
                    }

                    staleSources.Add(pair.Key);
                    continue;
                }

                pair.Key.volume = pair.Value * SfxVolume;
            }

            if (staleSources == null)
            {
                return;
            }

            for (int i = 0; i < staleSources.Count; ++i)
            {
                SfxBaseVolumes.Remove(staleSources[i]);
            }
        }
    }
}
