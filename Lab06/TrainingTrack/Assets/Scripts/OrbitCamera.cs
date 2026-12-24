using UnityEngine;
using UnityEngine.InputSystem;

namespace TrainingTrack
{
    [RequireComponent(typeof(Camera))]
    public sealed class OrbitCamera : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private float radius = 28f;
        [SerializeField] private float height = 18f;
        [SerializeField] private float degreesPerSecond = 45f;
        private float yaw;
        public Transform Target { get { return target; } }
        public float Yaw { get { return yaw; } }

        private void Start() { ResetView(); }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;
            float direction = 0f;
            if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) direction -= 1f;
            if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) direction += 1f;
            Step(direction, Time.deltaTime);
        }

        public void Step(float direction, float elapsedSeconds)
        {
            yaw = Mathf.Repeat(yaw + direction * degreesPerSecond * elapsedSeconds, 360f);
        }

        private void LateUpdate() { ApplyView(); }

        private void ApplyView()
        {
            if (target == null) return;
            var offset = Quaternion.Euler(0f, yaw, 0f) * new Vector3(0f, height, -radius);
            transform.position = target.position + offset;
            transform.LookAt(target);
        }

        public void ResetView()
        {
            yaw = 0f;
            ApplyView();
        }
    }
}
