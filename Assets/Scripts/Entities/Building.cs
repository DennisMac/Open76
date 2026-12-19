using System;
using System.Collections.Generic;
using Assets.Scripts.System;
using Assets.Scripts.System.Fileparsers;
using UnityEngine;

namespace Assets.Scripts.Entities
{
    public class Building : WorldEntity
    {
        private const uint StructureClass = 2;

        private readonly Dictionary<string, PartState> _parts = new Dictionary<string, PartState>(StringComparer.OrdinalIgnoreCase);
        private PartState _primaryPart;
        private Sdf _sdf;
        private GameObject _wreckedObject;
        private bool _destroyed;

        public override bool Alive
        {
            get { return !_destroyed; }
        }

        public override int HealthPercent
        {
            get
            {
                if (_primaryPart == null || _primaryPart.MaxHealth <= 0)
                {
                    return Alive ? 100 : 0;
                }

                return Mathf.Clamp(_primaryPart.Health * 100 / _primaryPart.MaxHealth, 0, 100);
            }
        }

        public void Initialise(Sdf sdf, GameObject wreckedObject)
        {
            _sdf = sdf;
            _wreckedObject = wreckedObject;
            _destroyed = false;
            _parts.Clear();
            _primaryPart = null;

            if (sdf.Parts != null)
            {
                foreach (SdfPart sdfPart in sdf.Parts)
                {
                    if (sdfPart == null || string.IsNullOrEmpty(sdfPart.Name))
                    {
                        continue;
                    }

                    PartState part = new PartState
                    {
                        Name = sdfPart.Name,
                        ParentName = sdfPart.ParentName,
                        ClassId = sdfPart.ClassId,
                        Health = sdfPart.Health,
                        MaxHealth = sdfPart.Health,
                        Transform = FindPart(sdfPart.Name)
                    };
                    _parts[sdfPart.Name] = part;
                }
            }

            _primaryPart = ChoosePrimaryPart(sdf);
            if (_primaryPart == null)
            {
                int fallbackHealth = sdf.Health > 0 ? (int)sdf.Health : 1;
                _primaryPart = new PartState
                {
                    Name = sdf.Name,
                    Health = fallbackHealth,
                    MaxHealth = fallbackHealth
                };
            }
        }

        public void ApplyHit(Transform hitTransform, Vector3 hitNormal, int damage)
        {
            if (_destroyed || damage <= 0)
            {
                return;
            }

            PartState part = FindHitPart(hitTransform);
            while (part != null && (part.Destroyed || part.MaxHealth <= 0))
            {
                part = FindParentPart(part);
            }

            if (part == null)
            {
                part = _primaryPart;
            }

            DamagePart(part, damage);
        }

        public override void ApplyDamage(DamageType damageType, Vector3 hitNormal, int damage)
        {
            if (_destroyed || damage <= 0 || _primaryPart == null)
            {
                return;
            }

            DamagePart(_primaryPart, damage);
        }

        private void DamagePart(PartState part, int damage)
        {
            if (part == null || part.Destroyed)
            {
                return;
            }

            part.Health -= damage;
            if (part.Health > 0)
            {
                return;
            }

            part.Health = 0;
            part.Destroyed = true;

            if (part == _primaryPart)
            {
                DestroyBuilding();
                return;
            }

            DisablePartColliders(part);
        }

        private void DestroyBuilding()
        {
            _destroyed = true;

            if (_sdf != null && _sdf.Xdf != null)
            {
                // TODO: Perform effect.
            }

            if (_sdf != null && !string.IsNullOrEmpty(_sdf.DestroySoundName))
            {
                AudioSource source = CacheManager.Instance.GetAudioSource(gameObject, _sdf.DestroySoundName);
                if (source != null)
                {
                    source.Play();
                }
            }

            if (_wreckedObject != null)
            {
                foreach (Transform child in transform)
                {
                    child.gameObject.SetActive(false);
                }

                _wreckedObject.SetActive(true);
            }
        }

        private PartState ChoosePrimaryPart(Sdf sdf)
        {
            PartState bestStructure = null;
            PartState bestAny = null;

            foreach (PartState part in _parts.Values)
            {
                if (part.MaxHealth <= 0)
                {
                    continue;
                }

                if (bestAny == null || part.MaxHealth > bestAny.MaxHealth)
                {
                    bestAny = part;
                }

                if (part.ClassId != StructureClass)
                {
                    continue;
                }

                if (bestStructure == null ||
                    part.MaxHealth > bestStructure.MaxHealth ||
                    (part.MaxHealth == bestStructure.MaxHealth && IsWorldChild(part) && !IsWorldChild(bestStructure)))
                {
                    bestStructure = part;
                }
            }

            return bestStructure ?? bestAny;
        }

        private PartState FindParentPart(PartState part)
        {
            if (part == null || string.IsNullOrEmpty(part.ParentName))
            {
                return null;
            }

            PartState parent;
            return _parts.TryGetValue(part.ParentName, out parent) ? parent : null;
        }

        private static void DisablePartColliders(PartState part)
        {
            if (part.Transform == null)
            {
                return;
            }

            Collider[] colliders = part.Transform.GetComponents<Collider>();
            for (int i = 0; i < colliders.Length; ++i)
            {
                colliders[i].enabled = false;
            }
        }

        private PartState FindHitPart(Transform hitTransform)
        {
            Transform current = hitTransform;
            while (current != null && current != transform)
            {
                PartState part;
                if (_parts.TryGetValue(current.name, out part))
                {
                    return part;
                }

                current = current.parent;
            }

            return null;
        }

        private Transform FindPart(string partName)
        {
            foreach (Transform child in GetComponentsInChildren<Transform>(true))
            {
                if (child != transform && string.Equals(child.name, partName, StringComparison.OrdinalIgnoreCase))
                {
                    return child;
                }
            }

            return null;
        }

        private static bool IsWorldChild(PartState part)
        {
            return string.Equals(part.ParentName, "WORLD", StringComparison.OrdinalIgnoreCase);
        }

        private class PartState
        {
            public string Name;
            public string ParentName;
            public uint ClassId;
            public int Health;
            public int MaxHealth;
            public Transform Transform;
            public bool Destroyed;
        }
    }
}
