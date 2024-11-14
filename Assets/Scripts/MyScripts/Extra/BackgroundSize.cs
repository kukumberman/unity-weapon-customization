using UnityEngine;

public enum BackgroundSizeType
{
    Auto = 0,
    Cover = 1,
    Contain = 2,
}

public static class BackgroundSize
{
    public static void Calculate(
        Vector2 imageSize,
        Vector2 screenSize,
        BackgroundSizeType type,
        out Vector4 result
    )
    {
        result = Vector4.zero;

        if (type == BackgroundSizeType.Auto)
        {
            type =
                imageSize.x > imageSize.y ? BackgroundSizeType.Cover : BackgroundSizeType.Contain;
        }

        float imageRatio = imageSize.y / imageSize.x;
        float screenRatio = screenSize.y / screenSize.x;

        if (
            (imageRatio < screenRatio && type == BackgroundSizeType.Contain)
            || (imageRatio > screenRatio && type == BackgroundSizeType.Cover)
        )
        {
            float h = screenSize.x * imageRatio;

            result.x = 0f;
            result.y = (screenSize.y - h) / 2f;
            result.z = screenSize.x;
            result.w = h;
        }

        if (
            (imageRatio > screenRatio && type == BackgroundSizeType.Contain)
            || (imageRatio < screenRatio && type == BackgroundSizeType.Cover)
        )
        {
            float w = (screenSize.x * screenRatio) / imageRatio;

            result.x = (screenSize.x - w) / 2f;
            result.y = 0f;
            result.z = w;
            result.w = screenSize.y;
        }

        if (imageRatio == screenRatio)
        {
            result.x = 0f;
            result.y = 0f;
            result.z = screenSize.x;
            result.w = screenSize.y;
        }
    }
}
