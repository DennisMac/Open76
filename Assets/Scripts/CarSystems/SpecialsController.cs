using System.Collections.Generic;
using Assets.Scripts.CarSystems.Components;
using Assets.Scripts.CarSystems.Ui;
using Assets.Scripts.System.Fileparsers;
using UnityEngine;

namespace Assets.Scripts.CarSystems
{
    public class SpecialsController
    {
        public const int MaxSpecials = 3;

        private int _activeSpecial;
        private readonly Special[] _specials;
        private readonly SpecialsPanel _panel;

        public SpecialsController(Vcf vcf, Transform firstPersonTransform)
        {
            int specialsCount = vcf.Specials.Count;
            _specials = new Special[specialsCount];

            List<SpecialType> specialsList = vcf.Specials;
            for (int i = 0; i < specialsCount; ++i)
            {
                _specials[i] = new Special(specialsList[i]);
            }

            if (firstPersonTransform != null)
            {
                _panel = new SpecialsPanel(firstPersonTransform);

                for (int i = 0; i < MaxSpecials; ++i)
                {
                    if (i < specialsCount)
                    {
                        _panel.TryGetSpecialSprites(specialsList[i], out _specials[i].OnSprite, out _specials[i].OffSprite);
                        _panel.SetSpecialHealthGroup(i, 0);
                        _panel.SetSpecialAmmoCount(i, _specials[i].Ammo);
                    }
                    else
                    {
                        _panel.SetSpecialHealthGroup(i, 0);
                    }
                }

                _panel.SetActiveSpecial(_activeSpecial, _specials);
            }
        }

        public int SpecialCount
        {
            get { return _specials.Length; }
        }

        public int GetAmmo(int index)
        {
            return index >= 0 && index < _specials.Length ? _specials[index].Ammo : 0;
        }

        public int GetHealth(int index)
        {
            return index >= 0 && index < _specials.Length ? _specials[index].Health : 0;
        }

        public void SetSpecialState(int index, int ammo, int health)
        {
            if (index < 0 || index >= _specials.Length)
            {
                return;
            }

            Special special = _specials[index];
            special.Ammo = ammo < 0 ? 0 : ammo;
            special.Health = health < 0 ? 0 : health;
            if (_panel != null)
            {
                _panel.SetSpecialAmmoCount(index, special.Ammo);
            }
        }

        public void CycleSpecial()
        {
            if (_specials.Length < 2)
            {
                return;
            }

            _activeSpecial = ++_activeSpecial % _specials.Length;

            if (_panel != null)
            {
                _panel.SetActiveSpecial(_activeSpecial, _specials);
            }
        }

        public void Fire(int specialIndex)
        {
            if (specialIndex == -1)
            {
                specialIndex = _activeSpecial;
            }

            if (_specials.Length <= specialIndex)
            {
                return;
            }

            Special special = _specials[specialIndex];

            if (special.Health <= 0)
            {
                return;
            }

            if (special.Ammo == 0)
            {
                return;
            }

            float currentTime = Time.time;
            if (currentTime - special.LastUseTime < special.FireRate)
            {
                return;
            }

            special.LastUseTime = currentTime;
            --special.Ammo;

            if (_panel != null)
            {
                _panel.SetSpecialAmmoCount(specialIndex, special.Ammo);
            }
        }
    }
}
