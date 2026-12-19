using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Scripts.System
{
    public static class MissionMovie
    {
        public static IEnumerator Play(string movieName)
        {
            if (string.IsNullOrEmpty(movieName) || !MovieExists(movieName))
            {
                if (!string.IsNullOrEmpty(movieName))
                {
                    Debug.LogWarning("Mission movie '" + movieName + "' was not found.");
                }

                yield break;
            }

            GameObject canvasObject = new GameObject("MissionMovieCanvas");
            Canvas canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;
            canvasObject.AddComponent<CanvasScaler>();
            canvasObject.AddComponent<GraphicRaycaster>();

            GameObject backdropObject = new GameObject("Backdrop");
            backdropObject.transform.SetParent(canvasObject.transform, false);
            Image backdrop = backdropObject.AddComponent<Image>();
            backdrop.color = Color.black;
            RectTransform backdropTransform = backdrop.rectTransform;
            backdropTransform.anchorMin = Vector2.zero;
            backdropTransform.anchorMax = Vector2.one;
            backdropTransform.offsetMin = Vector2.zero;
            backdropTransform.offsetMax = Vector2.zero;

            GameObject imageObject = new GameObject("Movie");
            imageObject.transform.SetParent(canvasObject.transform, false);
            RawImage image = imageObject.AddComponent<RawImage>();
            RectTransform imageTransform = image.rectTransform;
            imageTransform.anchorMin = Vector2.zero;
            imageTransform.anchorMax = Vector2.one;
            imageTransform.pivot = new Vector2(0.5f, 0.5f);
            imageTransform.anchoredPosition = Vector2.zero;
            imageTransform.sizeDelta = Vector2.zero;

            using (VideoPlayer videoPlayer = new VideoPlayer(movieName))
            {
                videoPlayer.OutputImage = image;
                yield return videoPlayer.PlayVideo();
            }

            Object.Destroy(canvasObject);
        }

        private static bool MovieExists(string movieName)
        {
            if (Game.Instance == null || string.IsNullOrEmpty(Game.Instance.GamePath))
            {
                return false;
            }

            string cutscenePath = Path.Combine(Game.Instance.GamePath, "CUTSCENE", movieName);
            if (File.Exists(cutscenePath))
            {
                return true;
            }

            string smkPath = Path.Combine(Game.Instance.GamePath, "smk", movieName);
            return File.Exists(smkPath);
        }
    }
}
