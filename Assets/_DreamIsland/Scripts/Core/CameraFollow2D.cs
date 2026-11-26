using UnityEngine;

namespace DreamIsland.Core
{
    /// <summary>
    /// Smoothly follows a target Transform while keeping the orthographic camera inside IslandBounds2D.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class CameraFollow2D : MonoBehaviour
    {
        [SerializeField] private Transform m_Target;
        [SerializeField] private IslandBounds2D m_Bounds;
        [SerializeField] private float m_SmoothTime = 0.12f;

        private Camera _camera;
        private Vector2 _velocity;

        private void Awake()
        {
            _camera = GetComponent<Camera>();
        }

        public void Configure(Transform target, IslandBounds2D bounds)
        {
            m_Target = target;
            m_Bounds = bounds;
            SnapToTarget();
        }

        public void SnapToTarget()
        {
            if (m_Target == null)
            {
                return;
            }

            if (_camera == null)
            {
                _camera = GetComponent<Camera>();
            }

            Vector3 desired = new Vector3(m_Target.position.x, m_Target.position.y, transform.position.z);
            transform.position = ClampIfBounded(desired);
            _velocity = Vector2.zero;
        }

        private void LateUpdate()
        {
            if (m_Target == null)
            {
                return;
            }

            Vector2 current = new Vector2(transform.position.x, transform.position.y);
            Vector2 goal = new Vector2(m_Target.position.x, m_Target.position.y);

            Vector2 next = m_SmoothTime <= 0.001f
                ? goal
                : Vector2.SmoothDamp(current, goal, ref _velocity, m_SmoothTime, Mathf.Infinity, Time.unscaledDeltaTime);

            Vector3 desired = new Vector3(next.x, next.y, transform.position.z);
            transform.position = ClampIfBounded(desired);
        }

        private Vector3 ClampIfBounded(Vector3 desired)
        {
            if (m_Bounds == null || _camera == null || !_camera.orthographic)
            {
                return desired;
            }

            return CameraBoundsCalculator.ClampCameraPosition(
                desired,
                m_Bounds.WorldBounds,
                _camera.orthographicSize,
                _camera.aspect);
        }
    }
}
