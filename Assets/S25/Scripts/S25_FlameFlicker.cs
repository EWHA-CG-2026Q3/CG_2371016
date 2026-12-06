using UnityEngine;

public sealed class S25_FlameFlicker : MonoBehaviour
{
    Vector3 basePosition;
    Vector3 baseScale;
    float phase;

    void Awake()
    {
        basePosition = transform.localPosition;
        baseScale = transform.localScale;
        phase = Random.value * Mathf.PI * 2f;
    }

    void Update()
    {
        float t = Time.time * 3.3f + phase;
        transform.localPosition = basePosition + Vector3.up * (Mathf.Sin(t) * 0.065f);
        float scale = 1f + Mathf.Sin(t * 1.7f) * 0.12f;
        transform.localScale = baseScale * scale;
    }
}
