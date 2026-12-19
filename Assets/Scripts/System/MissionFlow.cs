using System.Collections;
using Assets.Scripts.Camera;
using Assets.Scripts.CarSystems.Ui;
using Assets.Scripts.Entities;
using Assets.Scripts.System.Fileparsers;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Assets.Scripts.System
{
    public class MissionFlow : MonoBehaviour
    {
        private const float SuccessHoldSeconds = 2f;

        public static bool BlocksInput { get; private set; }

        private string _missionFile;
        private string _outroMovie;
        private bool _missionLoaded;
        private bool _finishing;
        private float _successHold;

        private void OnDestroy()
        {
            if (BlocksInput)
            {
                BlocksInput = false;
            }
        }

        public IEnumerator PlayIntro(string missionFile)
        {
            _missionFile = missionFile;
            _missionLoaded = false;
            _finishing = false;
            MissionObjectives.Reset();

            if (!TripCampaign.UsesMissionShell(missionFile))
            {
                yield break;
            }

            if (CacheManager.Instance.Palette == null)
            {
                yield break;
            }

            string introMovie;
            string outroMovie;
            MsnMissionParser.ReadMovies(missionFile, out introMovie, out outroMovie);
            _outroMovie = outroMovie;

            BlocksInput = true;
            yield return MissionMovie.Play(introMovie);
            BlocksInput = false;
        }

        public void NotifyMissionLoaded(string missionFile, string outroMovie)
        {
            _missionFile = missionFile;
            _outroMovie = outroMovie;
            _missionLoaded = true;
            _finishing = false;
            _successHold = 0f;
        }

        private void Update()
        {
            if (!_missionLoaded || _finishing || !MissionObjectives.Ended)
            {
                return;
            }

            if (!TripCampaign.UsesMissionShell(_missionFile))
            {
                return;
            }

            if (!MissionObjectives.Succeeded)
            {
                BlocksInput = true;
                if (Input.GetKeyDown(KeyCode.R))
                {
                    StartCoroutine(RetryMission());
                }

                return;
            }

            _successHold += Time.unscaledDeltaTime;
            if (_successHold >= SuccessHoldSeconds || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))
            {
                StartCoroutine(FinishSuccess());
            }
        }

        public bool HandleEscape()
        {
            if (_missionLoaded && MissionObjectives.Ended && !MissionObjectives.Succeeded)
            {
                if (!_finishing)
                {
                    StartCoroutine(ReturnToMenu());
                }

                return true;
            }

            return BlocksInput;
        }

        private IEnumerator FinishSuccess()
        {
            _finishing = true;
            BlocksInput = true;
            MissionHud.HideResult();
            GameplayTime.Reset();
            StopLevelMusic();

            yield return MissionMovie.Play(_outroMovie);

            string nextMission = TripCampaign.NextMission(_missionFile);
            string resumeMission = string.IsNullOrEmpty(nextMission) ? _missionFile : nextMission;

            if (TripCampaign.IsTripMission(_missionFile))
            {
                TripGarage.CompleteRepairs();
            }

            if (SalvageInventory.ShowsSalvageScreen(_missionFile))
            {
                SalvageInventory.PrepareOffer(_missionFile);
                yield return SalvageScreen.Show(_missionFile, resumeMission);
            }
            else
            {
                SalvageInventory.PrepareOffer(_missionFile);
            }

            if (TripCampaign.IsTripMission(_missionFile))
            {
                Car player = PlayerCarState.FindPlayerCar();
                TripGarage.OpenFromCar(player);
                yield return GarageScreen.Show(_missionFile, resumeMission);
            }

            if (!string.IsNullOrEmpty(nextMission))
            {
                if (!TripCampaign.IsTripMission(_missionFile))
                {
                    PlayerCarState.CaptureForNextMission(PlayerCarState.FindPlayerCar());
                }

                yield return LoadMission(nextMission);
                yield break;
            }

            PlayerCarState.Clear();
            SalvageInventory.Clear();
            TripGarage.Clear();

            yield return LeaveToMenu();
        }

        private IEnumerator RetryMission()
        {
            _finishing = true;
            BlocksInput = true;
            PlayerCarState.PrepareRetry();
            SalvageInventory.PrepareRetry();
            TripGarage.PrepareRetry();
            yield return LoadMission(_missionFile);
        }

        private IEnumerator ReturnToMenu()
        {
            if (_finishing)
            {
                yield break;
            }

            _finishing = true;
            yield return LeaveToMenu();
        }

        private IEnumerator LeaveToMenu()
        {
            BlocksInput = true;
            PlayerCarState.Clear();
            SalvageInventory.Clear();
            TripGarage.Clear();
            LeaveLevel();
            Game.Instance.LevelName = null;
            SceneManager.LoadScene("MainMenu");
            yield break;
        }

        private IEnumerator LoadMission(string missionFile)
        {
            LeaveLevel();
            Game.Instance.LevelName = missionFile;
            SceneManager.LoadScene("Level");
            yield break;
        }

        public static void LeaveLevel()
        {
            GameplayTime.Reset();
            MissionObjectives.Reset();
            CameraManager.Instance.Destroy();
            RoadManager.Reset();
            SpriteManager.Reset();
            EntityManager.Instance.Clear();
            CacheManager.Instance.ClearCache();
        }

        private void StopLevelMusic()
        {
            AudioSource music = GetComponent<AudioSource>();
            if (music != null)
            {
                music.Stop();
            }
        }
    }
}
