using UnityEngine;
using UnityEngine.UI;

// Black background with small twinkling stars. Put it on a full-screen object behind the map.
[RequireComponent(typeof(Image))]
public class StarfieldBackground : MonoBehaviour
{
    private const int StarCount = 140;
    private const float MinSize = 4f;
    private const float MaxSize = 14f;
    private const float MinSpeed = 0.6f;    // twinkle speed, in radians per second
    private const float MaxSpeed = 2.2f;
    private const float MinAlpha = 0.1f;
    private const float MaxAlpha = 1f;

    [SerializeField] private Sprite starSprite;   // soft white dot

    private Image[] stars;
    private float[] phases;
    private float[] speeds;

    void Awake()
    {
        var background = GetComponent<Image>();
        background.color = Color.black;
        background.raycastTarget = false;

        stars = new Image[StarCount];
        phases = new float[StarCount];
        speeds = new float[StarCount];

        for (int i = 0; i < StarCount; i++)
        {
            var go = new GameObject("Star", typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)go.transform;
            rect.SetParent(transform, false);

            // Anchored on a random point of the screen, so it works at any resolution
            rect.anchorMin = rect.anchorMax = new Vector2(Random.value, Random.value);
            rect.anchoredPosition = Vector2.zero;
            float size = Mathf.Lerp(MinSize, MaxSize, Random.value * Random.value);   // mostly small ones
            rect.sizeDelta = new Vector2(size, size);

            var image = go.GetComponent<Image>();
            image.sprite = starSprite;
            image.raycastTarget = false;
            stars[i] = image;
            phases[i] = Random.value * Mathf.PI * 2f;
            speeds[i] = Random.Range(MinSpeed, MaxSpeed);
        }
    }

    void Update()
    {
        float time = Time.unscaledTime;
        for (int i = 0; i < stars.Length; i++)
        {
            float wave = 0.5f + 0.5f * Mathf.Sin(time * speeds[i] + phases[i]);
            stars[i].color = new Color(1f, 1f, 1f, Mathf.Lerp(MinAlpha, MaxAlpha, wave));
        }
    }
}
