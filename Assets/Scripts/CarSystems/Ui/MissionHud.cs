using System.IO;
using Assets.Scripts.Menus;
using Assets.Scripts.System;
using Assets.Scripts.System.Fileparsers;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Scripts.CarSystems.Ui
{
    public class MissionHud : MonoBehaviour
    {
        private enum Overlay
        {
            None,
            Notepad,
            Map
        }

        private static MissionHud _instance;

        private Overlay _overlay;
        private GameObject _overlayObject;
        private RawImage _background;
        private RectTransform _textRoot;
        private Font _font;
        private AudioSource _audioSource;
        private MenuController _menuController;
        private GameObject _resultObject;
        private Text _resultText;

        public static bool IsOpen
        {
            get { return _instance != null && _instance._overlay != Overlay.None; }
        }

        public static void Ensure()
        {
            if (_instance != null)
            {
                return;
            }

            GameObject canvasObject = GameObject.Find("Canvas");
            if (canvasObject == null)
            {
                Debug.LogWarning("Mission HUD could not find the Level canvas.");
                return;
            }

            _instance = canvasObject.GetComponent<MissionHud>();
            if (_instance == null)
            {
                _instance = canvasObject.AddComponent<MissionHud>();
            }
        }

        public static bool CloseIfOpen()
        {
            if (!IsOpen)
            {
                return false;
            }

            _instance.Hide();
            return true;
        }

        public static void ShowResult(string text, bool succeeded)
        {
            Ensure();
            if (_instance != null)
            {
                _instance.ShowMissionResult(text, succeeded);
            }
        }

        public static void HideResult()
        {
            if (_instance != null && _instance._resultObject != null)
            {
                _instance._resultObject.SetActive(false);
            }
        }

        private void Awake()
        {
            _instance = this;
            _menuController = GetComponentInChildren<MenuController>(true);
            _font = Resources.Load<Font>("Fonts/LEE_____");
            if (_font == null)
            {
                _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
            if (_font == null)
            {
                _font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            }

            _audioSource = gameObject.AddComponent<AudioSource>();
            _audioSource.playOnAwake = false;
            _audioSource.spatialBlend = 0f;
            GameAudioSettings.SetSfxVolume(_audioSource, 0.8f);

            BuildOverlay();
        }

        private void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
            }
        }

        private void Update()
        {
            if (_menuController != null && _menuController.IsOpen)
            {
                return;
            }

            if (Input.GetKeyDown(KeyCode.N))
            {
                Toggle(Overlay.Notepad);
            }
            else if (Input.GetKeyDown(KeyCode.M))
            {
                Toggle(Overlay.Map);
            }
        }

        private void Toggle(Overlay overlay)
        {
            if (_overlay == overlay)
            {
                Hide();
                return;
            }

            Show(overlay);
        }

        private void Show(Overlay overlay)
        {
            _overlay = overlay;
            _overlayObject.SetActive(true);
            _overlayObject.transform.SetAsLastSibling();

            if (overlay == Overlay.Notepad)
            {
                ShowNotepad();
                PlaySound("cnote");
            }
            else
            {
                ShowMap();
                PlaySound("cmap2");
            }

            GameplayTime.Pause();
        }

        private void Hide()
        {
            _overlay = Overlay.None;
            if (_overlayObject != null)
            {
                _overlayObject.SetActive(false);
            }

            if (_menuController == null || !_menuController.IsOpen)
            {
                GameplayTime.Resume();
            }
        }

        private void ShowNotepad()
        {
            _background.texture = LoadHudTexture("zhpd6n", "zhpd6", "zhpd");
            _background.color = _background.texture != null ? Color.white : new Color(0.86f, 0.80f, 0.62f, 1f);
            RebuildObjectiveText();
            _textRoot.gameObject.SetActive(true);
        }

        private void ShowMap()
        {
            string mapName = string.IsNullOrEmpty(MissionObjectives.MapFilename)
                ? null
                : Path.GetFileNameWithoutExtension(MissionObjectives.MapFilename);
            _background.texture = string.IsNullOrEmpty(mapName) ? null : LoadHudTexture(mapName);
            _background.color = _background.texture != null ? Color.white : Color.black;
            _textRoot.gameObject.SetActive(false);
        }

        private void RebuildObjectiveText()
        {
            foreach (Transform child in _textRoot)
            {
                Destroy(child.gameObject);
            }

            float y = 0f;
            const float lineHeight = 16f;
            const float boxWidth = 448f;

            foreach (NptObjective objective in MissionObjectives.Objectives)
            {
                if (objective.Hidden || string.IsNullOrEmpty(objective.Text))
                {
                    continue;
                }

                GameObject lineObject = new GameObject("Objective", typeof(RectTransform));
                RectTransform lineTransform = lineObject.GetComponent<RectTransform>();
                lineTransform.SetParent(_textRoot, false);
                lineTransform.anchorMin = new Vector2(0f, 1f);
                lineTransform.anchorMax = new Vector2(0f, 1f);
                lineTransform.pivot = new Vector2(0f, 1f);
                lineTransform.anchoredPosition = new Vector2(0f, -y);
                lineTransform.sizeDelta = new Vector2(boxWidth, 80f);

                Text text = lineObject.AddComponent<Text>();
                text.font = _font;
                text.fontSize = 14;
                text.color = objective.Failed ? new Color32(96, 16, 16, 255) : new Color32(16, 16, 16, 255);
                text.alignment = TextAnchor.UpperLeft;
                text.horizontalOverflow = HorizontalWrapMode.Wrap;
                text.verticalOverflow = VerticalWrapMode.Overflow;
                text.text = objective.Text;
                text.raycastTarget = false;

                float height = Mathf.Max(lineHeight, text.preferredHeight);
                lineTransform.sizeDelta = new Vector2(boxWidth, height);

                if (objective.Succeeded)
                {
                    GameObject strikeObject = new GameObject("Strike", typeof(RectTransform));
                    RectTransform strikeTransform = strikeObject.GetComponent<RectTransform>();
                    strikeTransform.SetParent(lineTransform, false);
                    strikeTransform.anchorMin = new Vector2(0f, 1f);
                    strikeTransform.anchorMax = new Vector2(0f, 1f);
                    strikeTransform.pivot = new Vector2(0f, 0.5f);
                    strikeTransform.anchoredPosition = new Vector2(0f, -height * 0.5f);
                    strikeTransform.sizeDelta = new Vector2(Mathf.Min(boxWidth, text.preferredWidth), 1f);
                    Image strike = strikeObject.AddComponent<Image>();
                    strike.color = new Color(0.2f, 0.2f, 0.2f, 1f);
                    strike.raycastTarget = false;
                }

                y += height + lineHeight;
            }
        }

        private void BuildOverlay()
        {
            _overlayObject = new GameObject("MissionOverlay", typeof(RectTransform));
            RectTransform overlayTransform = _overlayObject.GetComponent<RectTransform>();
            overlayTransform.SetParent(transform, false);
            overlayTransform.anchorMin = Vector2.zero;
            overlayTransform.anchorMax = Vector2.one;
            overlayTransform.offsetMin = Vector2.zero;
            overlayTransform.offsetMax = Vector2.zero;

            _background = _overlayObject.AddComponent<RawImage>();
            _background.raycastTarget = true;
            // I76 fullscreen pictures are stored top-down. Unity UI samples textures from the bottom, so flip V.
            _background.uvRect = new Rect(0f, 1f, 1f, -1f);

            GameObject textObject = new GameObject("NotepadText", typeof(RectTransform));
            _textRoot = textObject.GetComponent<RectTransform>();
            _textRoot.SetParent(overlayTransform, false);
            _textRoot.anchorMin = new Vector2(0f, 1f);
            _textRoot.anchorMax = new Vector2(0f, 1f);
            _textRoot.pivot = new Vector2(0f, 1f);
            _textRoot.anchoredPosition = new Vector2(82f, -102f);
            _textRoot.sizeDelta = new Vector2(448f, 317f);

            _overlayObject.SetActive(false);
        }

        private void ShowMissionResult(string text, bool succeeded)
        {
            if (_resultObject == null)
            {
                _resultObject = new GameObject("MissionResult", typeof(RectTransform));
                RectTransform resultTransform = _resultObject.GetComponent<RectTransform>();
                resultTransform.SetParent(transform, false);
                resultTransform.anchorMin = new Vector2(0.5f, 0.82f);
                resultTransform.anchorMax = new Vector2(0.5f, 0.82f);
                resultTransform.pivot = new Vector2(0.5f, 0.5f);
                resultTransform.sizeDelta = new Vector2(640f, 96f);

                _resultText = _resultObject.AddComponent<Text>();
                _resultText.font = _font;
                _resultText.fontSize = 28;
                _resultText.alignment = TextAnchor.MiddleCenter;
                _resultText.horizontalOverflow = HorizontalWrapMode.Wrap;
                _resultText.verticalOverflow = VerticalWrapMode.Overflow;
                _resultText.raycastTarget = false;
            }

            _resultText.color = succeeded ? new Color(0.85f, 0.95f, 0.55f, 1f) : new Color(0.95f, 0.45f, 0.35f, 1f);
            _resultText.text = succeeded ? text : text + "\nR retry    Esc menu";
            _resultObject.SetActive(true);
            _resultObject.transform.SetAsLastSibling();
            GameplayTime.Pause();
        }

        private Texture2D LoadHudTexture(params string[] names)
        {
            foreach (string name in names)
            {
                if (string.IsNullOrEmpty(name))
                {
                    continue;
                }

                string filename = Path.GetFileNameWithoutExtension(name);
                Texture2D texture = CacheManager.Instance.GetTexture(filename);
                if (texture != null)
                {
                    return texture;
                }

                texture = LoadTextureFromStream(filename);
                if (texture != null)
                {
                    return texture;
                }
            }

            return null;
        }

        private static Texture2D LoadTextureFromStream(string filename)
        {
            if (VirtualFilesystem.Instance.GetFileStream(filename + ".vqm") != null)
            {
                return TextureParser.ReadVqmTexture(filename + ".vqm", CacheManager.Instance.Palette);
            }

            if (VirtualFilesystem.Instance.GetFileStream(filename + ".map") != null)
            {
                return TextureParser.ReadMapTexture(filename + ".map", CacheManager.Instance.Palette);
            }

            return null;
        }

        private void PlaySound(string soundName)
        {
            AudioClip clip = CacheManager.Instance.GetAudioClip(soundName);
            if (clip == null || _audioSource == null)
            {
                return;
            }

            GameAudioSettings.SetSfxVolume(_audioSource, 0.8f);
            _audioSource.PlayOneShot(clip);
        }
    }
}
