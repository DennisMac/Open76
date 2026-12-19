using System.Collections;
using System.Collections.Generic;
using Assets.Scripts.Entities;
using Assets.Scripts.System.Fileparsers;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Scripts.System
{
    public class SalvageScreen : MonoBehaviour
    {
        private static SalvageScreen _instance;

        private bool _accepted;
        private Font _font;
        private RectTransform _fieldRoot;
        private RectTransform _inventoryRoot;
        private Text _status;

        private string _missionFile;
        private string _resumeMission;
        private bool _saving;

        public static IEnumerator Show()
        {
            yield return Show(null, null);
        }

        public static IEnumerator Show(string missionFile, string resumeMission)
        {
            if (_instance != null)
            {
                Destroy(_instance.gameObject);
                _instance = null;
            }

            GameObject canvasObject = new GameObject("SalvageCanvas");
            Canvas canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 600;
            CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(640f, 480f);
            canvasObject.AddComponent<GraphicRaycaster>();

            SalvageScreen screen = canvasObject.AddComponent<SalvageScreen>();
            screen._missionFile = missionFile;
            screen._resumeMission = resumeMission;
            screen.Build();
            GameplayTime.Pause();

            while (!screen._accepted)
            {
                if (!screen._saving && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space)))
                {
                    screen.Accept();
                }

                yield return null;
            }

            GameplayTime.Resume();
            Destroy(canvasObject);
            _instance = null;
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

        private void Build()
        {
            GameObject backdropObject = new GameObject("Backdrop", typeof(RectTransform));
            backdropObject.transform.SetParent(transform, false);
            RawImage backdrop = backdropObject.AddComponent<RawImage>();
            Stretch(backdrop.rectTransform);
            Texture2D background = null;
            try
            {
                background = Mw2Parser.GetBackground(Mw2Parser.Background.Inventory);
            }
            catch
            {
                background = null;
            }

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

            CreateLabel("Title", "FIELD SALVAGE", 18, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.94f), new Vector2(400f, 28f));
            CreateLabel("FieldHeader", "Skeeter's salvage", 14, TextAnchor.MiddleLeft, new Vector2(0.27f, 0.86f), new Vector2(260f, 22f));
            CreateLabel("VanHeader", "Car / Van inventory", 14, TextAnchor.MiddleLeft, new Vector2(0.73f, 0.86f), new Vector2(260f, 22f));

            _fieldRoot = CreateList("FieldList", new Vector2(0.27f, 0.48f), new Vector2(280f, 300f));
            _inventoryRoot = CreateList("InventoryList", new Vector2(0.73f, 0.48f), new Vector2(280f, 300f));

            _status = CreateLabel("Status", "Click a salvage part to put it in the van. Click a van part to put it back.", 12, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.12f), new Vector2(560f, 36f));

            GameObject buttonObject = new GameObject("Accept", typeof(RectTransform));
            buttonObject.transform.SetParent(transform, false);
            RectTransform buttonTransform = buttonObject.GetComponent<RectTransform>();
            buttonTransform.anchorMin = new Vector2(0.38f, 0.05f);
            buttonTransform.anchorMax = new Vector2(0.38f, 0.05f);
            buttonTransform.sizeDelta = new Vector2(180f, 28f);
            Image buttonImage = buttonObject.AddComponent<Image>();
            buttonImage.color = new Color(0.2f, 0.18f, 0.12f, 0.95f);
            Button button = buttonObject.AddComponent<Button>();
            button.onClick.AddListener(Accept);
            Text buttonText = CreateChildText(buttonObject.transform, "Accept salvage", 14, TextAnchor.MiddleCenter);
            Stretch(buttonText.rectTransform);

            GameObject saveObject = new GameObject("SaveBookmark", typeof(RectTransform));
            saveObject.transform.SetParent(transform, false);
            RectTransform saveTransform = saveObject.GetComponent<RectTransform>();
            saveTransform.anchorMin = new Vector2(0.68f, 0.05f);
            saveTransform.anchorMax = new Vector2(0.68f, 0.05f);
            saveTransform.sizeDelta = new Vector2(180f, 28f);
            saveObject.AddComponent<Image>().color = new Color(0.2f, 0.18f, 0.12f, 0.95f);
            saveObject.AddComponent<Button>().onClick.AddListener(SaveBookmark);
            Text saveText = CreateChildText(saveObject.transform, "Save Bookmark", 14, TextAnchor.MiddleCenter);
            Stretch(saveText.rectTransform);

            Refresh();
        }

        private void Refresh()
        {
            ClearChildren(_fieldRoot);
            ClearChildren(_inventoryRoot);

            IList<SalvagePart> field = SalvageInventory.FieldParts;
            for (int i = 0; i < field.Count; ++i)
            {
                int index = i;
                AddRow(_fieldRoot, field[i], "", delegate { SalvageInventory.TakeFieldPart(index); Refresh(); });
            }

            if (field.Count == 0)
            {
                AddStaticRow(_fieldRoot, "No parts left in the field.");
            }

            Car player = PlayerCarState.FindPlayerCar();
            List<SalvagePart> mounted = SalvageInventory.DescribeCar(player);
            for (int i = 0; i < mounted.Count; ++i)
            {
                AddStaticRow(_inventoryRoot, FormatPart(mounted[i], "C"));
            }

            IList<SalvagePart> van = SalvageInventory.VanParts;
            for (int i = 0; i < van.Count; ++i)
            {
                int index = i;
                AddRow(_inventoryRoot, van[i], "V", delegate { SalvageInventory.ReturnVanPart(index); Refresh(); });
            }

            if (_status != null)
            {
                _status.text = "Field " + field.Count + "    Van " + van.Count + "    Click salvage to keep it, then Accept.";
            }
        }

        private void Accept()
        {
            SalvageInventory.AcceptRemaining();
            _accepted = true;
        }

        private void SaveBookmark()
        {
            if (_saving)
            {
                return;
            }

            StartCoroutine(SaveBookmarkRoutine());
        }

        private IEnumerator SaveBookmarkRoutine()
        {
            _saving = true;
            yield return BookmarkScreen.ShowSave(_missionFile, _resumeMission);
            if (_status != null)
            {
                _status.text = "Bookmark saved.";
            }

            _saving = false;
        }

        private void AddRow(RectTransform parent, SalvagePart part, string mark, UnityEngine.Events.UnityAction onClick)
        {
            GameObject row = new GameObject("Part", typeof(RectTransform));
            row.transform.SetParent(parent, false);
            RectTransform rowTransform = row.GetComponent<RectTransform>();
            rowTransform.sizeDelta = new Vector2(0f, 18f);
            Image image = row.AddComponent<Image>();
            image.color = new Color(0f, 0f, 0f, 0.35f);
            Button button = row.AddComponent<Button>();
            button.onClick.AddListener(onClick);
            Text text = CreateChildText(row.transform, FormatPart(part, mark), 12, TextAnchor.MiddleLeft);
            text.color = SalvageInventory.ConditionColor(part);
            Stretch(text.rectTransform);
            text.rectTransform.offsetMin = new Vector2(6f, 0f);
        }

        private void AddStaticRow(RectTransform parent, string label)
        {
            GameObject row = new GameObject("Info", typeof(RectTransform));
            row.transform.SetParent(parent, false);
            RectTransform rowTransform = row.GetComponent<RectTransform>();
            rowTransform.sizeDelta = new Vector2(0f, 18f);
            Text text = CreateChildText(row.transform, label, 12, TextAnchor.MiddleLeft);
            Stretch(text.rectTransform);
            text.rectTransform.offsetMin = new Vector2(6f, 0f);
        }

        private static string FormatPart(SalvagePart part, string mark)
        {
            string prefix = string.IsNullOrEmpty(mark) ? "" : "(" + mark + ") ";
            if (part.Kind == SalvageKind.Special || part.MaxHealth <= 0)
            {
                return prefix + part.DisplayName;
            }

            int percent = Mathf.Clamp(part.Health * 100 / part.MaxHealth, 0, 100);
            return prefix + part.DisplayName + "  " + percent + "%";
        }

        private RectTransform CreateList(string name, Vector2 anchor, Vector2 size)
        {
            GameObject scrollObject = new GameObject(name, typeof(RectTransform));
            scrollObject.transform.SetParent(transform, false);
            RectTransform scrollTransform = scrollObject.GetComponent<RectTransform>();
            scrollTransform.anchorMin = anchor;
            scrollTransform.anchorMax = anchor;
            scrollTransform.sizeDelta = size;
            Image background = scrollObject.AddComponent<Image>();
            background.color = new Color(0f, 0f, 0f, 0.45f);
            ScrollRect scroll = scrollObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;

            GameObject viewportObject = new GameObject("Viewport", typeof(RectTransform));
            viewportObject.transform.SetParent(scrollObject.transform, false);
            RectTransform viewport = viewportObject.GetComponent<RectTransform>();
            Stretch(viewport);
            viewportObject.AddComponent<RectMask2D>();
            Image viewportImage = viewportObject.AddComponent<Image>();
            viewportImage.color = new Color(1f, 1f, 1f, 0.01f);

            GameObject contentObject = new GameObject("Content", typeof(RectTransform));
            contentObject.transform.SetParent(viewportObject.transform, false);
            RectTransform content = contentObject.GetComponent<RectTransform>();
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(0f, size.y);
            VerticalLayoutGroup layout = contentObject.AddComponent<VerticalLayoutGroup>();
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlHeight = false;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = true;
            layout.spacing = 2f;
            layout.padding = new RectOffset(4, 4, 4, 4);
            ContentSizeFitter fitter = contentObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll.viewport = viewport;
            scroll.content = content;
            return content;
        }

        private Text CreateLabel(string name, string text, int size, TextAnchor anchor, Vector2 position, Vector2 dimensions)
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
            label.alignment = anchor;
            label.color = Color.white;
            label.text = text;
            label.raycastTarget = false;
            return label;
        }

        private Text CreateChildText(Transform parent, string text, int size, TextAnchor anchor)
        {
            GameObject textObject = new GameObject("Text", typeof(RectTransform));
            textObject.transform.SetParent(parent, false);
            Text label = textObject.AddComponent<Text>();
            label.font = _font;
            label.fontSize = size;
            label.alignment = anchor;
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

        private static void ClearChildren(RectTransform root)
        {
            for (int i = root.childCount - 1; i >= 0; --i)
            {
                Destroy(root.GetChild(i).gameObject);
            }
        }
    }
}
