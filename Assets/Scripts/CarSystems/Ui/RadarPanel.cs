using System.Collections.Generic;
using System.Linq;
using Assets.Scripts.Entities;
using Assets.Scripts.System;
using UnityEngine;

namespace Assets.Scripts.CarSystems.Ui
{
    public class RadarPanel : Panel
    {
        private const int SpriteFrames = 30;
        private const float RadarSweepFullRotationTime = 5f;
        private const float FrameTime = RadarSweepFullRotationTime / SpriteFrames;
        private const float DegreesPerSweep = 360f / SpriteFrames;
        private const float ShortRangeRadius = 100f;
        private const float LongRangeRadius = 600f;
        private const float ContactSearchRadius = 600f;
        private static readonly Vector2Int RadarCentre = new Vector2Int(99, 65);
        private const float RadarTextureRadius = 51f;
        private static readonly Color32 RadarContactNewColour = new Color32(82, 155, 82, 255);
        private static readonly Color32 RadarContactOldColour = new Color32(0, 66, 0, 255);
        private static readonly Color32 DebugTrackColour = new Color32(255, 32, 32, 255);
        private bool _longRange;
        private Car _target;
        private int _targetIndex;
        private readonly AudioSource _radarAudio;
        private readonly AudioClip _newContact;
        private readonly AudioClip _sweepContact;

        private readonly Car _car;
        private readonly Dictionary<Car, RadarContact> _radarContacts;
        private readonly Color32[] _blipPixels;
        private readonly List<Car> _staleContacts = new List<Car>();

        private readonly I76Sprite[] _sweepSprites;
        private readonly I76Sprite[] _targetSprites;
        private readonly I76Sprite[] _rangeSprites;
        private readonly I76Sprite[] _ledSprites;

        private class RadarContact
        {
            public float TimeSinceSweep;
            public float Distance;
            public Vector2 WorldOffset;
        }

        private int _radarImageIndex;
        private float _sweepTick;

        public void ToggleRange()
        {
            _longRange = !_longRange;
        }

        public void TargetNearest()
        {
            if (_radarContacts.Count == 0)
            {
                return;
            }

            float nearest = float.MaxValue;
            foreach (KeyValuePair<Car, RadarContact> contacts in _radarContacts)
            {
                if (contacts.Value.Distance < nearest)
                {
                    _target = contacts.Key;
                    nearest = contacts.Value.Distance;
                }
            }
        }

        public void CycleTarget()
        {
            if (_radarContacts.Count == 0)
            {
                return;
            }

            _targetIndex = ++_targetIndex % _radarContacts.Count;
            _target = _radarContacts.ElementAt(_targetIndex).Key;
        }

        public void ClearTarget()
        {
            _target = null;
        }

        public RadarPanel(Car car, Transform firstPersonTransform) : base(firstPersonTransform, "RAD", "zrad.map")
        {
            if (ReferenceImage == null)
            {
                return;
            }

            _blipPixels = new Color32[4];
            for (int i = 0; i < 4; ++i)
            {
                _blipPixels[i] = Color.yellow;
            }

            _longRange = true;
            _car = car;
            _radarContacts = new Dictionary<Car, RadarContact>();
            _radarAudio = _car.gameObject.AddComponent<AudioSource>();
            _radarAudio.playOnAwake = false;
            GameAudioSettings.SetSfxVolume(_radarAudio, 0.2f);

            CacheManager cacheManager = CacheManager.Instance;

            _newContact = cacheManager.GetAudioClip("cgrowl.gpw");
            _sweepContact = cacheManager.GetAudioClip("cradar.gpw");

            _rangeSprites = new I76Sprite[3];
            for (int i = 0; i < 3; ++i)
            {
                _rangeSprites[i] = SpriteManager.GetSprite("zrge.map", "range_" + (i + 1));
            }

            _ledSprites = new I76Sprite[2];
            for (int i = 0; i < 2; ++i)
            {
                _ledSprites[i] = SpriteManager.GetSprite("ztge.map", "radled_" + (i + 1));
            }

            _sweepSprites = new I76Sprite[SpriteFrames];
            _targetSprites = new I76Sprite[SpriteFrames];
            for (int i = 0; i < SpriteFrames; ++i)
            {
                string numberString = string.Format("{0:00}", i);
                Texture2D sweepTexture = cacheManager.GetTexture("zradf0" + numberString);
                Texture2D targetTexture = cacheManager.GetTexture("zradb0" + numberString);
                if (sweepTexture == null || targetTexture == null)
                {
                    Debug.LogWarning("Radar sweep textures failed to load.");
                    return;
                }

                _sweepSprites[i] = CreateSprite(sweepTexture);
                _targetSprites[i] = CreateSprite(targetTexture);
            }

            BindRadarCanvas();
        }

        public void Update()
        {
            if (ReferenceImage == null || ReferenceImage.MainTexture == null || _sweepSprites == null || _sweepSprites[0] == null)
            {
                return;
            }

            float radarRange = _longRange ? LongRangeRadius : ShortRangeRadius;
            Vector3 pos = _car.transform.position;

            List<Car> cars = EntityManager.Instance.Cars;
            int carCount = cars.Count;
            for (int i = 0; i < carCount; ++i)
            {
                Car car = cars[i];
                if (car == null || car == _car || !car.Alive)
                {
                    continue;
                }

                Vector3 carPos = car.transform.position;
                Vector2 worldOffset;
                worldOffset.x = carPos.x - pos.x;
                worldOffset.y = carPos.z - pos.z;
                float distance = worldOffset.magnitude;
                if (distance < ContactSearchRadius)
                {
                    if (!_radarContacts.TryGetValue(car, out RadarContact contact))
                    {
                        if (_radarAudio != null && (!_radarAudio.isPlaying || _radarAudio.clip != _newContact))
                        {
                            _radarAudio.clip = _newContact;
                            _radarAudio.Play();
                        }

                        contact = new RadarContact
                        {
                            TimeSinceSweep = 0f,
                            Distance = distance,
                            WorldOffset = worldOffset
                        };
                        _radarContacts.Add(car, contact);
                    }
                    else
                    {
                        contact.Distance = distance;
                        contact.WorldOffset = worldOffset;
                    }
                }
                else
                {
                    if (_target == car)
                    {
                        _target = null;
                    }

                    _radarContacts.Remove(car);
                }
            }

            RemoveMissingContacts();

            if (_target == null)
            {
                _sweepTick += Time.deltaTime;
                if (_sweepTick > FrameTime)
                {
                    _radarImageIndex = ++_radarImageIndex % SpriteFrames;
                    _sweepTick -= FrameTime;
                }

                ReferenceImage.ApplySprite(null, _sweepSprites[_radarImageIndex], false);
            }
            else if (_targetSprites[_radarImageIndex] != null)
            {
                ReferenceImage.ApplySprite(null, _targetSprites[Mathf.Clamp(_radarImageIndex, 0, _targetSprites.Length - 1)], false);
            }

            Texture2D radarTexture = ReferenceImage.MainTexture;
            float pixelFactor = RadarTextureRadius / radarRange;
            Vector3 carForward = _car.transform.forward;
            Vector3 carRight = _car.transform.right;
            carForward.y = 0f;
            carRight.y = 0f;
            carForward = carForward.sqrMagnitude > 0.0001f ? carForward.normalized : Vector3.forward;
            carRight = carRight.sqrMagnitude > 0.0001f ? carRight.normalized : Vector3.right;

            float deltaTime = Time.deltaTime;
            foreach (KeyValuePair<Car, RadarContact> radarContact in _radarContacts)
            {
                RadarContact contact = radarContact.Value;
                if (contact.Distance > radarRange)
                {
                    continue;
                }

                Vector3 worldOffset = new Vector3(contact.WorldOffset.x, 0f, contact.WorldOffset.y);
                float localX = Vector3.Dot(worldOffset, carRight);
                float localZ = Vector3.Dot(worldOffset, carForward);

                int blipX = Mathf.Clamp(Mathf.RoundToInt(RadarCentre.x + localX * pixelFactor), 0, radarTexture.width - 2);
                int blipY = Mathf.Clamp(Mathf.RoundToInt(RadarCentre.y + localZ * pixelFactor), 0, radarTexture.height - 2);

                float angle = Mathf.Atan2(localX, localZ) * Mathf.Rad2Deg;
                if (angle < 0f)
                {
                    angle += 360f;
                }

                int sweepIndex = Mathf.Clamp(Mathf.CeilToInt(angle / DegreesPerSweep), 0, _targetSprites.Length - 1);

                if (_target == radarContact.Key)
                {
                    ReferenceImage.ApplySprite(null, _targetSprites[sweepIndex], false);
                }

                if (_target == null)
                {
                    if (sweepIndex == _radarImageIndex)
                    {
                        if (_radarAudio != null)
                        {
                            _radarAudio.PlayIfNotAlreadyPlaying(_sweepContact);
                        }

                        contact.TimeSinceSweep = 0f;
                    }
                    else
                    {
                        contact.TimeSinceSweep += deltaTime;
                    }
                }
                else
                {
                    contact.TimeSinceSweep = 0f;
                }

                Color32 radarColour = Color32.Lerp(RadarContactNewColour, RadarContactOldColour, contact.TimeSinceSweep / 5f);
                if (radarContact.Key != null && radarContact.Key.name.StartsWith("t01js01"))
                {
                    radarColour = DebugTrackColour;
                }

                for (int i = 0; i < 4; ++i)
                {
                    _blipPixels[i] = radarColour;
                }

                radarTexture.SetPixels32(blipX, blipY, 2, 2, _blipPixels);
            }

            bool hasRadarContacts = _radarContacts.Count > 0;
            ReferenceImage.ApplySprite("range_pos", _rangeSprites[_longRange ? 2 : 0], false);
            ReferenceImage.ApplySprite("led_pos", _ledSprites[hasRadarContacts ? 0 : 1], true);
        }

        private void BindRadarCanvas()
        {
            Texture2D source = _sweepSprites[0] != null ? CacheManager.Instance.GetTexture("zradf000") : null;
            if (source == null)
            {
                return;
            }

            Texture2D canvas = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            canvas.SetPixels32(source.GetPixels32());
            canvas.Apply();
            SetTexture(canvas);
            ReferenceImage.ApplySprite(null, _sweepSprites[0], true);
        }

        private static I76Sprite CreateSprite(Texture2D texture)
        {
            return new I76Sprite
            {
                Width = texture.width,
                Height = texture.height,
                Pixels = texture.GetPixels32()
            };
        }

        private void RemoveMissingContacts()
        {
            _staleContacts.Clear();
            foreach (KeyValuePair<Car, RadarContact> contact in _radarContacts)
            {
                if (contact.Key == null || !contact.Key.Alive)
                {
                    _staleContacts.Add(contact.Key);
                }
            }

            for (int i = 0; i < _staleContacts.Count; ++i)
            {
                if (_target == _staleContacts[i])
                {
                    _target = null;
                }

                _radarContacts.Remove(_staleContacts[i]);
            }
        }
    }
}
