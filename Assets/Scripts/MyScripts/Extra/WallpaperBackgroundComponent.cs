using UnityEngine;

public sealed class WallpaperBackgroundComponent : MonoBehaviour
{
    [SerializeField]
    private float _distanceOffset;

    [SerializeField]
    private Camera _camera;

    [SerializeField]
    private SpriteRenderer _spriteRenderer;

    [SerializeField]
    private BackgroundSizeType _backgroundType;

    [SerializeField]
    private bool _refreshInUpdate;

    private void Start()
    {
        UpdateSize();
    }

    private void Update()
    {
        if (_refreshInUpdate)
        {
            UpdateSize();
        }
    }

    private void UpdateSize()
    {
        var cameraTransform = _camera.transform;
        var distance = _camera.farClipPlane - 1e-2f;

        _spriteRenderer.transform.position =
            cameraTransform.position + cameraTransform.forward * (distance + _distanceOffset);

        var imageSize = _spriteRenderer.bounds.size;
        var screenSize = GetCameraWorldSize(_camera, distance);

        var currentScale = _spriteRenderer.transform.localScale.x;

        BackgroundSize.Calculate(imageSize, screenSize, _backgroundType, out var result);

        var scale = currentScale * result.w / imageSize.y;

        _spriteRenderer.transform.localScale = new Vector3(scale, scale, 1f);
    }

    private static Vector2 GetCameraWorldSize(Camera camera, float distance)
    {
        var size = Vector2.zero;

        var bottomLeft = camera.ViewportToWorldPoint(new Vector3(0, 0, distance));
        var topRight = camera.ViewportToWorldPoint(new Vector3(1, 1, distance));

        size.x = topRight.x - bottomLeft.x;
        size.y = topRight.y - bottomLeft.y;

        return size;
    }
}
