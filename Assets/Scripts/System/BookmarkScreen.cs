using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Scripts.System
{
    public class BookmarkScreen : MonoBehaviour
    {
        private static BookmarkScreen _instance;

        private bool _closed;
        private BookmarkData _loaded;
        private Font _font;
        private RectTransform _listRoot;
        private Text _status;

        public static IEnumerator ShowSave(string missionFile, string resumeMission)
        {
            BookmarkData data = TripGarage.IsOpen
                ? TripGarage.CaptureBookmark(missionFile, resumeMission)
                : CaptureLive(missionFile, resumeMission);
            string stamp = resumeMission ?? missionFile ?? "trip";
            data.name = "After " + ShortName(missionFile) + " " + global::System.DateTime.Now.ToString("yyyy-MM-dd HH:mm");
            if (BookmarkStore.Save(data))
            {
                Debug.Log("Bookmark saved for " + stamp + ".");
            }

            yield break;
        }

        public static IEnumerator ShowLoad(global::System.Action<BookmarkData> onLoaded)
        {
            if (_instance != null)
            {
                Destroy(_instance.gameObject);
                _instance = null;
            }

            GameObject canvasObject = CreateCanvas("BookmarkCanvas", 700);
            BookmarkScreen screen = canvasObject.AddComponent<BookmarkScreen>();
            screen.BuildLoad();

            while (!screen._closed)
            {
                if (Input.GetKeyDown(KeyCode.Escape))
                {
                    screen._closed = true;
                }

                yield return null;
            }

            BookmarkData loaded = screen._loaded;
            Destroy(canvasObject);
            _instance = null;
            if (loaded != null && onLoaded != null)
            {
                onLoaded(loaded);
            }
        }

        public static BookmarkData CaptureLive(string missionFile, string resumeMission)
        {
            CarCapture(missionFile);
            return TripGarage.CaptureBookmark(missionFile, resumeMission);
        }

        private static void CarCapture(string missionFile)
        {
            if (TripGarage.IsOpen)
            {
                return;
            }

            Assets.Scripts.Entities.Car car = PlayerCarState.FindPlayerCar();
            if (car != null)
            {
                TripGarage.OpenFromCar(car);
            }
        }

        private void Awake()
        {
            _instance = this;
            _font = Resources.Load<Font>("Fonts/LEE_____");
            if (_font == null)
            {
                _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }

            if (_font == null)
            {
                _font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            }
        }

        private void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
            }
        }

        private void BuildLoad()
        {
            AddBackdrop(Mw2Background());
            CreateLabel("Title", "LOAD BOOKMARK", 18, new Vector2(0.5f, 0.92f), new Vector2(400f, 28f));
            _listRoot = CreateList(new Vector2(0.5f, 0.52f), new Vector2(420f, 300f));
            _status = CreateLabel("Status", "Choose a saved Trip position.", 12, new Vector2(0.5f, 0.14f), new Vector2(520f, 28f));
            CreateButton("Cancel", "Cancel", new Vector2(0.5f, 0.06f), delegate { _closed = true; });

            List<BookmarkData> bookmarks = BookmarkStore.List();
            for (int i = 0; i < bookmarks.Count; ++i)
            {
                BookmarkData bookmark = bookmarks[i];
                AddRow(bookmark.name + "  " + ShortName(bookmark.resumeMission), delegate
                {
                    _loaded = bookmark;
                    _closed = true;
                });
            }

            if (bookmarks.Count == 0)
            {
                AddStatic("No bookmarks saved yet.");
            }
        }

        private static GameObject CreateCanvas(string name, int order)
        {
            GameObject canvasObject = new GameObject(name);
            Canvas canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(640f, 480f);
            canvasObject.AddComponent<GraphicRaycaster>();
            return canvasObject;
        }

        private void AddBackdrop(Texture2D background)
        {
            GameObject backdropObject = new GameObject("Backdrop", typeof(RectTransform));
            backdropObject.transform.SetParent(transform, false);
            RawImage backdrop = backdropObject.AddComponent<RawImage>();
            Stretch(backdrop.rectTransform);
            if (background != null)
            {
                backdrop.texture = background;
                backdrop.uvRect = new Rect(0f, 1f, 1f, -1f);
                backdrop.color = Color.white;
            }
            else
            {
                backdrop.color = new Color(0.08f, 0.08f, 0.1f, 0.96f);
            }
        }

        private static Texture2D Mw2Background()
        {
            try
            {
                return Assets.Scripts.System.Fileparsers.Mw2Parser.GetBackground(Assets.Scripts.System.Fileparsers.Mw2Parser.Background.LoadBookmark);
            }
            catch
            {
                return null;
            }
        }

        private void AddRow(string label, UnityEngine.Events.UnityAction onClick)
        {
            GameObject row = new GameObject("Bookmark", typeof(RectTransform));
            row.transform.SetParent(_listRoot, false);
            row.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 22f);
            Image image = row.AddComponent<Image>();
            image.color = new Color(0f, 0f, 0f, 0.35f);
            Button button = row.AddComponent<Button>();
            button.onClick.AddListener(onClick);
            Text text = CreateChildText(row.transform, label, 13);
            Stretch(text.rectTransform);
            text.rectTransform.offsetMin = new Vector2(6f, 0f);
        }

        private void AddStatic(string label)
        {
            GameObject row = new GameObject("Info", typeof(RectTransform));
            row.transform.SetParent(_listRoot, false);
            row.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 22f);
            Text text = CreateChildText(row.transform, label, 13);
            Stretch(text.rectTransform);
        }

        private RectTransform CreateList(Vector2 anchor, Vector2 size)
        {
            GameObject scrollObject = new GameObject("List", typeof(RectTransform));
            scrollObject.transform.SetParent(transform, false);
            RectTransform scrollTransform = scrollObject.GetComponent<RectTransform>();
            scrollTransform.anchorMin = anchor;
            scrollTransform.anchorMax = anchor;
            scrollTransform.sizeDelta = size;
            scrollObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.45f);
            ScrollRect scroll = scrollObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;

            GameObject viewportObject = new GameObject("Viewport", typeof(RectTransform));
            viewportObject.transform.SetParent(scrollObject.transform, false);
            RectTransform viewport = viewportObject.GetComponent<RectTransform>();
            Stretch(viewport);
            viewportObject.AddComponent<RectMask2D>();
            viewportObject.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.01f);

            GameObject contentObject = new GameObject("Content", typeof(RectTransform));
            contentObject.transform.SetParent(viewportObject.transform, false);
            RectTransform content = contentObject.GetComponent<RectTransform>();
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = new Vector2(0f, size.y);
            VerticalLayoutGroup layout = contentObject.AddComponent<VerticalLayoutGroup>();
            layout.childControlHeight = false;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = true;
            layout.spacing = 2f;
            ContentSizeFitter fitter = contentObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = viewport;
            scroll.content = content;
            return content;
        }

        private Text CreateLabel(string name, string text, int size, Vector2 position, Vector2 dimensions)
        {
            GameObject labelObject = new GameObject(name, typeof(RectTransform));
            labelObject.transform.SetParent(transform, false);
            RectTransform labelTransform = labelObject.GetComponent<RectTransform>();
            labelTransform.anchorMin = position;
            labelTransform.anchorMax = position;
            labelTransform.sizeDelta = dimensions;
            Text label = labelObject.AddComponent<Text>();
            label.font = _font;
            label.fontSize = size;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = Color.white;
            label.text = text;
            label.raycastTarget = false;
            return label;
        }

        private void CreateButton(string name, string label, Vector2 position, UnityEngine.Events.UnityAction onClick)
        {
            GameObject buttonObject = new GameObject(name, typeof(RectTransform));
            buttonObject.transform.SetParent(transform, false);
            RectTransform buttonTransform = buttonObject.GetComponent<RectTransform>();
            buttonTransform.anchorMin = position;
            buttonTransform.anchorMax = position;
            buttonTransform.sizeDelta = new Vector2(160f, 28f);
            buttonObject.AddComponent<Image>().color = new Color(0.2f, 0.18f, 0.12f, 0.95f);
            buttonObject.AddComponent<Button>().onClick.AddListener(onClick);
            Text text = CreateChildText(buttonObject.transform, label, 14);
            Stretch(text.rectTransform);
        }

        private Text CreateChildText(Transform parent, string text, int size)
        {
            GameObject textObject = new GameObject("Text", typeof(RectTransform));
            textObject.transform.SetParent(parent, false);
            Text label = textObject.AddComponent<Text>();
            label.font = _font;
            label.fontSize = size;
            label.alignment = TextAnchor.MiddleLeft;
            label.color = Color.white;
            label.text = text;
            label.raycastTarget = false;
            return label;
        }

        private static void Stretch(RectTransform transform)
        {
            transform.anchorMin = Vector2.zero;
            transform.anchorMax = Vector2.one;
            transform.offsetMin = Vector2.zero;
            transform.offsetMax = Vector2.zero;
        }

        private static string ShortName(string missionFile)
        {
            if (string.IsNullOrEmpty(missionFile))
            {
                return "Trip";
            }

            string name = missionFile.Replace('\\', '/');
            int slash = name.LastIndexOf('/');
            if (slash >= 0)
            {
                name = name.Substring(slash + 1);
            }

            return name.ToUpperInvariant();
        }
    }
}
