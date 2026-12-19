using System;
using System.Collections;
using Assets.Scripts.Camera;
using Assets.Scripts.CarSystems;
using Assets.Scripts.Entities;
using Assets.Scripts.System;
using Assets.Scripts.System.Fileparsers;
using UnityEngine;

namespace Assets.Scripts
{
    public class SceneRoot : MonoBehaviour
    {
        public string GamePath;
        public string MissionFile;
        public string VcfToLoad;

        private IEnumerator Start()
        {
#if UNITY_EDITOR
            try
            {
                gameObject.AddComponent<SceneViewAudioHelper>();
            }
            catch (Exception ex)
            {
                Debug.LogWarning("Scene view audio helper failed: " + ex.Message);
            }
#endif

            if (!string.IsNullOrEmpty(Game.Instance.LevelName))
            {
                MissionFile = Game.Instance.LevelName;
            }

            string configuredPath = string.IsNullOrEmpty(Game.Instance.GamePath) ? GamePath : Game.Instance.GamePath;
            Game.Instance.GamePath = Game.ResolveGamePath(configuredPath);

            CameraManager.Instance.Destroy();
            GameplayTime.Reset();
            if (GetComponent<DebugTimeControl>() == null)
            {
                gameObject.AddComponent<DebugTimeControl>();
            }

            MissionFlow missionFlow = GetComponent<MissionFlow>();
            if (missionFlow == null)
            {
                missionFlow = gameObject.AddComponent<MissionFlow>();
            }

            yield return missionFlow.PlayIntro(MissionFile);
            yield return LevelLoader.Instance.LoadLevel(MissionFile);
            
            if (MissionFile.ToLower().StartsWith("m"))
            {
                CacheManager cacheManager = CacheManager.Instance;
                GameObject importedVcf = cacheManager.ImportVcf(VcfToLoad, true, out Vdf unused);
                importedVcf.AddComponent<CarInput>();
                Rigidbody playerBody = importedVcf.GetComponent<Rigidbody>();
                if (playerBody != null)
                {
                    playerBody.isKinematic = true;
                }

                GameObject[] spawnPoints = GameObject.FindGameObjectsWithTag("Spawn");
                if (spawnPoints.Length > 0)
                {
                    importedVcf.transform.position = spawnPoints[0].transform.position;
                    importedVcf.transform.rotation = spawnPoints[0].transform.rotation;
                }

                LevelLoader.SnapCarToGround(importedVcf);
                if (playerBody != null)
                {
                    playerBody.isKinematic = false;
                    playerBody.linearVelocity = Vector3.zero;
                    playerBody.angularVelocity = Vector3.zero;
                }

                if (CameraManager.Instance.MainCamera != null)
                {
                    CameraManager.Instance.MainCamera.GetComponent<SmoothFollow>().Target = importedVcf.transform;
                }
            }

            var musicAudioSource = GetComponent<AudioSource>();
            if (musicAudioSource != null)
            {
                try
                {
                    AudioClip clip = VirtualFilesystem.Instance.GetMusicClip(UnityEngine.Random.Range(2, 18));
                    if (clip != null)
                    {
                        musicAudioSource.clip = clip;
                        musicAudioSource.Play();
                    }

                    GameAudioSettings.Apply();
                }
                catch (Exception ex)
                {
                    Debug.LogWarning("Music playback failed: " + ex.Message);
                }
            }
        }

        private void LateUpdate()
        {
            if (CameraManager.Instance.MainCamera != null)
            {
                CameraManager.Instance.EnforceSingleListener();
            }
        }
    }
}