using Assets.Scripts.System;
using UnityEngine;

namespace Assets.Scripts.CarSystems.Ui
{
    public class Panel
    {
        public ReferenceImage ReferenceImage { get; protected set; }

        protected SpriteManager SpriteManager;
        private static Material _panelMaterialPrefab;
        private MeshRenderer _panelRenderer;

        public Panel(Transform firstPersonTransform, string firstPersonObjectName, string referenceMap)
        {
            SpriteManager = SpriteManager.Instance;
            ReferenceImage = SpriteManager.LoadReferenceImage(referenceMap);

            Transform panelTransform = FindPanelTransform(firstPersonTransform, firstPersonObjectName);
            if (panelTransform == null)
            {
                Debug.LogWarningFormat("Failed to find panel with name '{0}' in vehicle's FirstPerson hierarchy.", firstPersonObjectName);
                return;
            }

            if (_panelMaterialPrefab == null)
            {
                _panelMaterialPrefab = Resources.Load<Material>("Materials/PanelMaterial");
            }

            _panelRenderer = panelTransform.GetComponent<MeshRenderer>();
            Material newMaterial = Object.Instantiate(_panelMaterialPrefab);
            if (ReferenceImage != null && ReferenceImage.MainTexture != null)
            {
                newMaterial.mainTexture = ReferenceImage.MainTexture;
            }
            else if (_panelRenderer != null)
            {
                newMaterial.mainTexture = _panelRenderer.material.mainTexture;
                if (ReferenceImage != null)
                {
                    ReferenceImage.MainTexture = newMaterial.mainTexture as Texture2D;
                }
            }

            if (_panelRenderer != null)
            {
                _panelRenderer.material = newMaterial;
            }
        }

        public void SetTexture(Texture2D texture)
        {
            if (ReferenceImage != null)
            {
                ReferenceImage.MainTexture = texture;
            }

            if (_panelRenderer != null)
            {
                _panelRenderer.material.mainTexture = texture;
            }
        }

        private static Transform FindPanelTransform(Transform root, string namePart)
        {
            if (root == null)
            {
                return null;
            }

            Transform[] children = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < children.Length; ++i)
            {
                if (children[i] != root && children[i].name.Contains(namePart))
                {
                    return children[i];
                }
            }

            return null;
        }
    }
}
