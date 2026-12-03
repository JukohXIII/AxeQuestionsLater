using UnityEngine;

//Same horizontal view on every screen: narrower screens see a bit more height instead of losing the sides
[RequireComponent(typeof(Camera))]
public class FixedWidthCamera : MonoBehaviour
{
    //the screen shape the stages were designed for
    [SerializeField] private float targetAspect = 16f / 9f;

    private Camera cam;
    private float baseSize;

    void Awake()
    {
        cam = GetComponent<Camera>();
        baseSize = cam.orthographicSize;
    }

    void Update()
    {
        float aspect = (float)Screen.width / Screen.height;
        cam.orthographicSize = aspect < targetAspect ? baseSize * targetAspect / aspect : baseSize;
    }
}