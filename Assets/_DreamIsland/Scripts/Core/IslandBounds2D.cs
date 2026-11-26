using UnityEngine;

namespace DreamIsland.Core
{
    /// <summary>
    /// Defines playable world bounds for camera clamping and boundary validation.
    /// </summary>
    public sealed class IslandBounds2D : MonoBehaviour
    {
        [SerializeField] private Vector2 m_Center = Vector2.zero;
        [SerializeField] private Vector2 m_Size = new Vector2(28f, 20f);

        public Bounds WorldBounds => new Bounds(
            new Vector3(m_Center.x, m_Center.y, 0f),
            new Vector3(Mathf.Max(1f, m_Size.x), Mathf.Max(1f, m_Size.y), 1f));

        public void Configure(Vector2 center, Vector2 size)
        {
            m_Center = center;
            m_Size = size;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.25f, 0.85f, 0.95f, 0.9f);
            Bounds b = WorldBounds;
            Gizmos.DrawWireCube(b.center, b.size);
        }
    }
}
