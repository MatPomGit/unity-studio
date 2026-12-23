using UnityEngine;

namespace MatPom.Studio
{
    // Neutral demo only. Recorder's constant frame rate advances Time.time predictably.
    public sealed class DemoOrbit : MonoBehaviour
    {
        [SerializeField] private Vector3 center = new(0f, 1f, 0f);
        [SerializeField, Min(0.1f)] private float radius = 12f;
        [SerializeField] private float elevation = 4f;
        [SerializeField, Min(0.1f)] private float duration = 12f;
        private float startTime;

        private void Start() => startTime = Time.time;
        private void LateUpdate()
        {
            float angle = (Time.time - startTime) / duration * Mathf.PI * 2f;
            transform.position = center + new Vector3(Mathf.Sin(angle) * radius, elevation, Mathf.Cos(angle) * radius);
            transform.LookAt(center);
        }
    }
}
