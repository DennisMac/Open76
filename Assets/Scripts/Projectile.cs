using Assets.Scripts.Entities;
using UnityEngine;
using UnityEngine.Rendering;

namespace Assets.Scripts
{
    public class Projectile : MonoBehaviour
    {
        public float Velocity { get; set; }
        public float Damage { get; set; }
        public Transform Owner { get; set; }

        private const float MaxLifeTime = 10.0f;
        private const float TracerLength = 12.0f;

        private const float HitRadius = 0.08f;

        private float _lifeTime;
        private bool _spent;
        private TrailRenderer _trail;
        private static Material _trailMaterial;

        private void Awake()
        {
            _trail = GetComponent<TrailRenderer>();
            if (_trail == null)
            {
                _trail = gameObject.AddComponent<TrailRenderer>();
            }

            ConfigureTrail();
        }

        private void OnEnable()
        {
            _spent = false;
            _lifeTime = 0f;

            if (_trail == null)
            {
                return;
            }

            _trail.Clear();
            bool emit = Velocity > 0.0f;
            _trail.emitting = emit;
            if (emit)
            {
                _trail.time = Mathf.Clamp(TracerLength / Velocity, 0.04f, 0.2f);
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            Vector3 from = transform.position;
            if (Velocity > 0.0f)
            {
                transform.Translate(Vector3.forward * Velocity * dt, Space.Self);
            }

            SweepHit(from, transform.position);

            _lifeTime += dt;
            if (!_spent && _lifeTime > MaxLifeTime)
            {
                Destroy(gameObject);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            TryHit(other, transform.position, -transform.forward);
        }

        private void SweepHit(Vector3 from, Vector3 to)
        {
            if (_spent)
            {
                return;
            }

            Vector3 delta = to - from;
            float distance = delta.magnitude;
            if (distance < 0.001f)
            {
                return;
            }

            Vector3 direction = delta / distance;
            RaycastHit[] hits = Physics.SphereCastAll(from, HitRadius, direction, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            int bestIndex = -1;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < hits.Length; ++i)
            {
                Collider hitCollider = hits[i].collider;
                if (hitCollider == null || IsOwnerCollider(hitCollider))
                {
                    continue;
                }

                if (hits[i].distance < bestDistance)
                {
                    bestDistance = hits[i].distance;
                    bestIndex = i;
                }
            }

            if (bestIndex >= 0)
            {
                TryHit(hits[bestIndex].collider, hits[bestIndex].point, hits[bestIndex].normal);
            }
        }

        private void TryHit(Collider other, Vector3 hitPoint, Vector3 hitNormal)
        {
            if (_spent || other == null || IsOwnerCollider(other))
            {
                return;
            }

            _spent = true;

            WorldEntity entity = other.GetComponentInParent<WorldEntity>();
            if (entity != null && CanDamage(entity))
            {
                if (hitNormal.sqrMagnitude < 0.001f)
                {
                    hitNormal = (entity.transform.position - hitPoint).normalized;
                }

                Car victim = entity as Car;
                if (victim != null)
                {
                    Car attacker = Owner != null ? Owner.GetComponent<Car>() : null;
                    victim.NoteHit(attacker);
                }

                Building building = entity as Building;
                if (building != null)
                {
                    building.ApplyHit(other.transform, hitNormal, (int)Damage);
                }
                else
                {
                    entity.ApplyDamage(DamageType.Projectile, hitNormal, (int)Damage);
                }
            }

            // TODO: Spawn impact sprite.
            Destroy(gameObject);
        }

        private bool CanDamage(WorldEntity entity)
        {
            Car attacker = Owner != null ? Owner.GetComponent<Car>() : null;
            if (attacker == null || attacker.IsPlayer || attacker.AI == null)
            {
                return true;
            }

            return attacker.AI.FighterInEngageRange();
        }

        private bool IsOwnerCollider(Collider other)
        {
            if (Owner == null)
            {
                return false;
            }

            Transform hitTransform = other.transform;
            return hitTransform == Owner || hitTransform.IsChildOf(Owner);
        }

        private void ConfigureTrail()
        {
            _trail.sharedMaterial = GetTrailMaterial();
            _trail.time = 0.08f;
            _trail.minVertexDistance = 0.15f;
            _trail.startWidth = 0.12f;
            _trail.endWidth = 0.02f;
            _trail.startColor = new Color(1.0f, 0.92f, 0.45f, 1.0f);
            _trail.endColor = new Color(1.0f, 0.35f, 0.05f, 0.0f);
            _trail.numCapVertices = 2;
            _trail.alignment = LineAlignment.View;
            _trail.textureMode = LineTextureMode.Stretch;
            _trail.shadowCastingMode = ShadowCastingMode.Off;
            _trail.receiveShadows = false;
            _trail.autodestruct = false;
            _trail.emitting = false;
        }

        private static Material GetTrailMaterial()
        {
            if (_trailMaterial != null)
            {
                return _trailMaterial;
            }

            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null)
            {
                shader = Shader.Find("Unlit/Color");
            }

            _trailMaterial = new Material(shader)
            {
                name = "TracerTrail",
                color = Color.white
            };
            return _trailMaterial;
        }
    }
}
