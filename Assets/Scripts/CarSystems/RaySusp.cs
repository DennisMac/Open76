using UnityEngine;

namespace Assets.Scripts.CarSystems
{
    public class RaySusp : MonoBehaviour
    {
        private const float RayPad = 1.0f;
        private static readonly RaycastHit[] Hits = new RaycastHit[12];

        public float SpringLength;
        public bool Grounded;
        public float SpringConstant;
        public float Damping;
        public float WheelRadius;
        private float _lastSpringLength;
        private Rigidbody _rigidbody;
        private Transform _wheelGraphic;

        public float TargetAngle;

        // Use this for initialization
        private void Start()
        {
            _rigidbody = GetComponentInParent<Rigidbody>();
            _wheelGraphic = transform.Find("Mesh");
        }

        // Update is called once per frame
        private void FixedUpdate()
        {
            SpringPhysics();

            Vector3 euler = _wheelGraphic.localRotation.eulerAngles;
            euler.y = TargetAngle; // Mathf.Lerp(euler.y, TargetAngle, Time.deltaTime * 2);
            _wheelGraphic.localRotation = Quaternion.Euler(euler);
        }


        private void SpringPhysics()
        {
            if (_rigidbody == null)
            {
                _rigidbody = GetComponentInParent<Rigidbody>();
            }

            if (_rigidbody == null || _wheelGraphic == null)
            {
                return;
            }

            float springNow = SpringLength;
            Grounded = false;

            Vector3 origin = transform.position + transform.up * RayPad;
            float maxDistance = SpringLength + RayPad;
            int hitCount = Physics.RaycastNonAlloc(origin, -transform.up, Hits, maxDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float bestDistance = float.MaxValue;
            for (int i = 0; i < hitCount; ++i)
            {
                RaycastHit hit = Hits[i];
                if (hit.rigidbody == _rigidbody)
                {
                    continue;
                }

                if (hit.distance < bestDistance)
                {
                    bestDistance = hit.distance;
                }
            }

            if (bestDistance < float.MaxValue)
            {
                springNow = Mathf.Max(0.0f, bestDistance - RayPad);
                if (springNow <= SpringLength)
                {
                    Grounded = true;
                }
                else
                {
                    springNow = SpringLength;
                }
            }

            // Mathf.Max(0, springNow * (1.0f - Pressure));

            float displacement = SpringLength - springNow;
            Vector3 force = transform.up * SpringConstant * displacement;

            float springVel = springNow - _lastSpringLength;
            Vector3 wheelVel = springVel * transform.up;
            //Debug.DrawLine(transform.position, transform.position + wheelVel * 10, Color.yellow);
            Vector3 damper = -Damping * wheelVel;
            force += damper;

            _rigidbody.AddForceAtPosition(force, transform.position, ForceMode.Force);
            //Debug.DrawLine(transform.position, transform.position + force, Color.red);
            _lastSpringLength = springNow;

            Vector3 pos = _wheelGraphic.localPosition;
            pos.y = -_lastSpringLength + WheelRadius;
            _wheelGraphic.localPosition = pos;
        }

        public void SetWheelVisibile(bool visible)
        {
            _wheelGraphic.gameObject.SetActive(visible);
        }
    }
}
