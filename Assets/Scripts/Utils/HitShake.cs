using UnityEngine;
using System.Collections;

public class HitShake : MonoBehaviour
{
    [SerializeField] private Transform sprite;
    [SerializeField] private float duration = 0.12f;
    [SerializeField] private float strength = 0.1f;
    [SerializeField] private float interval = 0.02f;

    private Health health;
    private Vector3 startPos;

    void Awake()
    {
        health = GetComponent<Health>();
        startPos = sprite.localPosition;
    }

    void OnEnable()  { health.OnHit += Shake; health.OnDeath += Shake; }
    void OnDisable() { health.OnHit -= Shake; health.OnDeath -= Shake; sprite.localPosition = startPos; }

    void Shake()
    {
        StopAllCoroutines();
        StartCoroutine(ShakeRoutine());
    }

    IEnumerator ShakeRoutine()
    {
        float t = 0f;
        float side = 1f;
        float flipTimer = 0f;
        while (t < duration)
        {
            float fade = 1f - t / duration;
            sprite.localPosition = startPos + new Vector3(side * strength * fade, 0f, 0f);
            t += Time.unscaledDeltaTime;
            flipTimer += Time.unscaledDeltaTime;
            if (flipTimer >= interval) { flipTimer -= interval; side = -side; }   // same speed at any FPS
            yield return null;
        }
        sprite.localPosition = startPos;
    }
}