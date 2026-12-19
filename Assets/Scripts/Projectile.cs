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

        private float _lifeTime;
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

            if (Velocity > 0.0f)
            {
                transform.Translate(Vector3.forward * Velocity * dt, Space.Self);
            }

            _lifeTime += dt;
            if (_lifeTime > MaxLifeTime)
            {
                Destroy(gameObject);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            WorldEntity entity = other.GetComponentInParent<WorldEntity>();
            if (entity != null)
            {
                Transform entityTransform = entity.transform;
                if (entityTransform == Owner)
                {
                    return;
                }

                Vector3 hitNormal = (entityTransform.position - transform.position).normalized;
                Car victim = entity as Car;
                if (victim != null)
                {
                    Car attacker = Owner != null ? Owner.GetComponent<Car>() : null;
                    victim.NoteHit(attacker);
                }

                entity.ApplyDamage(DamageType.Projectile, hitNormal, (int)Damage);
            }

            // TODO: Spawn impact sprite.
            Destroy(gameObject);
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
