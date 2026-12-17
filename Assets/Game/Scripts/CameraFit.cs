using UnityEngine;

/// <summary>Keeps the whole level in view at any window size.</summary>
[RequireComponent(typeof(Camera))]
public class CameraFit : MonoBehaviour
{
    [Tooltip("Width and height (in world units) that must always be visible.")]
    public Vector2 viewSize = new Vector2(8.4f, 4.8f);

    Camera cam;

    void Awake()
    {
        cam = GetComponent<Camera>();
        cam.orthographic = true;
    }

    void LateUpdate()
    {
        float aspect = Mathf.Max(0.1f, cam.aspect);
        cam.orthographicSize = Mathf.Max(viewSize.y * 0.5f, viewSize.x * 0.5f / aspect);
    }
}
