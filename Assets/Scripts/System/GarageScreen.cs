using System.Collections;
using System.Collections.Generic;
using Assets.Scripts.System.Fileparsers;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Scripts.System
{
    public class GarageScreen : MonoBehaviour
    {
        private static GarageScreen _instance;

        private bool _done;
        private bool _repairMode;
        private bool _saving;
        private string _missionFile;
        private string _resumeMission;
        private Font _font;
        private RectTransform _vanRoot;
        private RectTransform _carRoot;
        private Text _status;
        private Text _repairLabel;
        private Text _repairButtonLabel;

        public static IEnumerator Show(string missionFile, string resumeMission)
        {
            if (_instance != null)
            {
                Destroy(_instance.gameObject);
                _instance = null;
            }

            GameObject canvasObject = new GameObject("GarageCanvas");
            Canvas canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 610;
            CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(640f, 480f);
            canvasObject.AddComponent<GraphicRaycaster>();

            GarageScreen screen = canvasObject.AddComponent<GarageScreen>();
            screen._missionFile = missionFile;
            screen._resumeMission = resumeMission;
            screen.Build();
            GameplayTime.Pause();

            while (!screen._done)
            {
                if (!screen._saving && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space)))
                {
                    screen.Finish();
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
                background = Mw2Parser.GetBackground(Mw2Parser.Background.BuildRepair);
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

            CreateLabel("Title", "BUILD AND REPAIR", 18, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.94f), new Vector2(400f, 28f));
            CreateLabel("VanHeader", "Van / Repair", 14, TextAnchor.MiddleLeft, new Vector2(0.27f, 0.86f), new Vector2(260f, 22f));
            CreateLabel("CarHeader", "Piranha", 14, TextAnchor.MiddleLeft, new Vector2(0.73f, 0.86f), new Vector2(260f, 22f));
            _vanRoot = CreateList("VanList", new Vector2(0.27f, 0.50f), new Vector2(280f, 280f));
            _carRoot = CreateList("CarList", new Vector2(0.73f, 0.50f), new Vector2(280f, 280f));
            _repairLabel = CreateLabel("RepairTime", "", 12, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.16f), new Vector2(520f, 20f));
            _status = CreateLabel("Status", "", 12, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.12f), new Vector2(560f, 28f));

            CreateButton("Repair", "Repair", new Vector2(0.22f, 0.05f), ToggleRepair, out _repairButtonLabel);
            CreateButton("Save", "Save Bookmark", new Vector2(0.50f, 0.05f), SaveBookmark, out _);
            CreateButton("Done", "Done", new Vector2(0.78f, 0.05f), Finish, out _);
            Refresh();
        }

        private void Refresh()
        {
            ClearChildren(_vanRoot);
            ClearChildren(_carRoot);

            IList<SalvagePart> van = SalvageInventory.VanParts;
            for (int i = 0; i < van.Count; ++i)
            {
                int index = i;
                AddPartRow(_vanRoot, van[i], "V", delegate { ClickVan(index); });
            }

            IList<SalvagePart> repairs = TripGarage.RepairParts;
            for (int i = 0; i < repairs.Count; ++i)
            {
                int index = i;
                AddPartRow(_vanRoot, repairs[i], "R", delegate { TripGarage.CancelRepair(index); Refresh(); });
            }

            if (van.Count == 0 && repairs.Count == 0)
            {
                AddStaticRow(_vanRoot, "Van is empty.");
            }

            IList<GarageSlot> slots = TripGarage.CarSlots;
            for (int i = 0; i < slots.Count; ++i)
            {
                int index = i;
                GarageSlot slot = slots[i];
                string label = slot.Part == null
                    ? slot.Label + ": empty"
                    : slot.Label + ": " + FormatPart(slot.Part, "C");
                AddTextRow(_carRoot, label, slot.Part, delegate { ClickSlot(index); });
            }

            if (_repairLabel != null)
            {
                _repairLabel.text = "Repair time  " + TripGarage.RepairLeft + " / " + TripGarage.RepairBudgetMax;
            }

            if (_repairButtonLabel != null)
            {
                _repairButtonLabel.text = _repairMode ? "Fitting" : "Repair";
            }

            if (_status != null)
            {
                _status.text = _repairMode
                    ? "Repair mode: click a damaged van or car part. Click an (R) part to take it back."
                    : TripGarage.Status;
            }
        }

        private void ClickVan(int index)
        {
            if (_repairMode)
            {
                TripGarage.RepairVanPart(index);
            }
            else
            {
                TripGarage.FitVanPart(index);
            }

            Refresh();
        }

        private void ClickSlot(int index)
        {
            if (_repairMode)
            {
                TripGarage.RepairSlot(index);
            }
            else
            {
                TripGarage.RemoveSlot(index);
            }

            Refresh();
        }

        private void ToggleRepair()
        {
            _repairMode = !_repairMode;
            Refresh();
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

        private void Finish()
        {
            if (TripGarage.Commit())
            {
                _done = true;
                return;
            }

            Refresh();
        }

        private void AddPartRow(RectTransform parent, SalvagePart part, string mark, UnityEngine.Events.UnityAction onClick)
        {
            AddTextRow(parent, FormatPart(part, mark), part, onClick);
        }

        private void AddTextRow(RectTransform parent, string label, SalvagePart part, UnityEngine.Events.UnityAction onClick)
        {
            GameObject row = new GameObject("Part", typeof(RectTransform));
            row.transform.SetParent(parent, false);
            row.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 18f);
            row.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.35f);
            row.AddComponent<Button>().onClick.AddListener(onClick);
            Text text = CreateChildText(row.transform, label, 12, TextAnchor.MiddleLeft);
            if (part != null)
            {
                text.color = SalvageInventory.ConditionColor(part);
            }

            Stretch(text.rectTransform);
            text.rectTransform.offsetMin = new Vector2(6f, 0f);
        }

        private void AddStaticRow(RectTransform parent, string label)
        {
            GameObject row = new GameObject("Info", typeof(RectTransform));
            row.transform.SetParent(parent, false);
            row.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 18f);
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
            scrollObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.45f);
            ScrollRect scroll = scrollObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;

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

        private void CreateButton(string name, string label, Vector2 position, UnityEngine.Events.UnityAction onClick, out Text labelText)
        {
            GameObject buttonObject = new GameObject(name, typeof(RectTransform));
            buttonObject.transform.SetParent(transform, false);
            RectTransform buttonTransform = buttonObject.GetComponent<RectTransform>();
            buttonTransform.anchorMin = position;
            buttonTransform.anchorMax = position;
            buttonTransform.sizeDelta = new Vector2(150f, 28f);
            buttonObject.AddComponent<Image>().color = new Color(0.2f, 0.18f, 0.12f, 0.95f);
            buttonObject.AddComponent<Button>().onClick.AddListener(onClick);
            labelText = CreateChildText(buttonObject.transform, label, 14, TextAnchor.MiddleCenter);
            Stretch(labelText.rectTransform);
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
