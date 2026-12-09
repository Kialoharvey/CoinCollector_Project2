using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Camera))]
public sealed class ResponsiveMenuCamera : MonoBehaviour
{
    [SerializeField] private float standardOrthographicSize = 5.35f;
    [SerializeField] private float minimumWideAspect = 1.25f;
    [SerializeField] private float targetWorldWidth = 18.2f;
    [SerializeField] private float resizeSmoothness = 8f;

    private Camera menuCamera;

    private void Awake()
    {
        menuCamera = GetComponent<Camera>();
    }

    private void LateUpdate()
    {
        if (menuCamera == null || !menuCamera.orthographic)
        {
            return;
        }

        float aspect = (float)Screen.width / Mathf.Max(1, Screen.height);
        float widthPreservingSize = targetWorldWidth / (2f * Mathf.Max(aspect, minimumWideAspect));
        float desiredSize = Mathf.Max(standardOrthographicSize, widthPreservingSize);
        float blend = 1f - Mathf.Exp(-resizeSmoothness * Time.unscaledDeltaTime);
        menuCamera.orthographicSize = Mathf.Lerp(menuCamera.orthographicSize, desiredSize, blend);
    }
}
