using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TrainingTrack7
{
    [RequireComponent(typeof(Rigidbody))]
    public sealed class PilotMotor : MonoBehaviour
    {
        [SerializeField] private LevelController level;
        [SerializeField] private float maximumSpeed = 5f; // Метры в секунду.
        [SerializeField] private float acceleration = 15f; // Метры в секунду за секунду.
        private Rigidbody body;
        private Vector2 move;
        public event Action BarrierHit;
        public Vector2 Move { get { return move; } }
        public float HorizontalSpeed
        {
            get
            {
                if (body == null) return 0f;
                Vector3 v = body.linearVelocity;
                return new Vector2(v.x, v.z).magnitude;
            }
        }

        private void Awake() { body = GetComponent<Rigidbody>(); }
        private void Update()
        {
            move = level != null && level.CanMove ? ReadMoveInput() : Vector2.zero;
        }

        private Vector2 ReadMoveInput()
        {
            var k = Keyboard.current;
            if (k == null) return Vector2.zero;
            var input = Vector2.zero;
            if (k.wKey.isPressed || k.upArrowKey.isPressed) input.y++;
            if (k.sKey.isPressed || k.downArrowKey.isPressed) input.y--;
            if (k.aKey.isPressed || k.leftArrowKey.isPressed) input.x--;
            if (k.dKey.isPressed || k.rightArrowKey.isPressed) input.x++;
            return Vector2.ClampMagnitude(input, 1f);
        }

        private void FixedUpdate()
        {
            if (body == null || level == null || !level.CanMove) return;
            ApplyMovement(move);
        }

        private void ApplyMovement(Vector2 direction)
        {
            var target = new Vector3(direction.x, 0, direction.y) * maximumSpeed;
            var velocity = body.linearVelocity;
            velocity.y = 0;
            var change = (target - velocity) / Time.fixedDeltaTime;
            body.AddForce(Vector3.ClampMagnitude(change, acceleration), ForceMode.Acceleration);
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (level != null && level.CanMove && collision.collider.GetComponentInParent<Barrier>() != null)
                BarrierHit?.Invoke();
        }

        public void StopMotion()
        {
            move = Vector2.zero;
            if (body == null) return;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
        }

        private void OnApplicationFocus(bool focused) { if (!focused) move = Vector2.zero; }
        private void OnDisable() { move = Vector2.zero; }
    }
}
