using System.Collections.Generic;
using System.IO;
using EFT.UI.WeaponModding;
using UnityEngine;
using UnityEngine.UI;

public class WeaponIconGenerator : MonoBehaviour
{
    private static readonly Color BackgroundDefaultColor = new Color32(0, 0, 0, 77);

    private static readonly Color BackgroundConflictingColor = new Color32(83, 0, 0, 63);

    [SerializeField]
    private Camera _camera;

    [SerializeField]
    private RectTransform _cellContainer;

    [SerializeField]
    private RectTransform _itemContainer;

    [SerializeField]
    private Image _colorPanel;

    [SerializeField]
    private Image _imgIcon;

    [SerializeField]
    private int _cellSize;

    [SerializeField]
    private bool _useCache;

    private Dictionary<string, Sprite> _iconCacheMap = new();

    private string _cacheDirectory;

    public string IconCacheDirectory => _cacheDirectory;

    private void Awake()
    {
        _cacheDirectory = Path.Combine(Application.persistentDataPath, "IconCache");

        EnsureDirectoryExists();
    }

    private void OnDestroy()
    {
        foreach (var sprite in _iconCacheMap.Values)
        {
            Destroy(sprite.texture);
            Destroy(sprite);
        }

        _iconCacheMap.Clear();
    }

    public void HideIcon()
    {
        _cellContainer.gameObject.SetActive(false);
    }

    public void ApplyIcon(GameObject model, Vector2Int gridSize, string hash, bool red)
    {
        _cellContainer.gameObject.SetActive(true);

        if (_useCache)
        {
            var existingSprite = GetSpriteFromCache(hash);

            if (existingSprite != null)
            {
                AssignSpriteToImage(existingSprite, red);
                return;
            }
        }

        var textureSize = new Vector2Int(gridSize.x * _cellSize, gridSize.y * _cellSize);

        var modelClone = Instantiate(model);

        var sprite = GClass549_method_7_OR_GClass550_method_5(modelClone, textureSize);

        Destroy(modelClone);

        AssignSpriteToImage(sprite, red);

        sprite.texture.name = hash;
        sprite.name = hash;

        if (_useCache)
        {
            AddSpriteToCache(sprite, true);
        }
    }

    private Sprite GetSpriteFromCache(string hash)
    {
        if (_iconCacheMap.TryGetValue(hash, out var sprite))
        {
            return sprite;
        }

        var path = GetIconPath(hash);

        if (!File.Exists(path))
        {
            return null;
        }

        var bytes = File.ReadAllBytes(path);

        var texture = new Texture2D(1, 1);
        if (!texture.LoadImage(bytes, true))
        {
            Destroy(texture);
            return null;
        }

        var newSprite = GClass548_smethod_1(texture);
        newSprite.texture.name = hash;
        newSprite.name = hash;

        AddSpriteToCache(newSprite, false);

        return newSprite;
    }

    private void AddSpriteToCache(Sprite sprite, bool saveToFile)
    {
        var hash = sprite.name;

        _iconCacheMap.Add(hash, sprite);

        if (saveToFile)
        {
            EnsureDirectoryExists();

            var path = GetIconPath(hash);

            var bytes = sprite.texture.EncodeToPNG();

            File.WriteAllBytes(path, bytes);
        }
    }

    private void EnsureDirectoryExists()
    {
        if (!Directory.Exists(_cacheDirectory))
        {
            Directory.CreateDirectory(_cacheDirectory);
        }
    }

    private string GetIconPath(string hash)
    {
        var filename = string.Format("{0}.png", hash);
        return Path.Combine(_cacheDirectory, filename);
    }

    private void AssignSpriteToImage(Sprite sprite, bool red)
    {
        _cellContainer.sizeDelta = sprite.rect.size;
        _itemContainer.sizeDelta = sprite.rect.size;

        _colorPanel.color = red ? BackgroundConflictingColor : BackgroundDefaultColor;
        _imgIcon.color = red ? Color.red : Color.white;

        _imgIcon.sprite = sprite;
        _imgIcon.SetNativeSize();
    }

    private Sprite GClass549_method_7_OR_GClass550_method_5(
        GameObject model,
        Vector2Int textureSize
    )
    {
        var instance = new GClass550(_camera);

        instance.method_3(model, textureSize, model.GetComponent<PreviewPivot>());

        var texture = GClass548_smethod_0(textureSize);
        GClass548_method_4(texture);
        return GClass548_smethod_1(texture);
    }

    private static Texture2D GClass548_smethod_0(Vector2Int textureSize)
    {
        return new Texture2D(textureSize.x, textureSize.y, TextureFormat.ARGB32, false)
        {
            filterMode = FilterMode.Trilinear,
            name = "Icon"
        };
    }

    private static Sprite GClass548_smethod_1(Texture2D texture)
    {
        return Sprite.Create(
            texture,
            new Rect(0f, 0f, texture.width, texture.height),
            new Vector2(0f, 0f),
            100f
        );
    }

    private void GClass548_method_4(Texture2D texture)
    {
        _camera.gameObject.SetActive(true);

        RenderTexture temporary = RenderTexture.GetTemporary(
            texture.width * 2,
            texture.height * 2,
            16,
            RenderTextureFormat.ARGB32,
            RenderTextureReadWrite.Default,
            8
        );
        temporary.name = "IconCreator TextureDouble";

        _camera.targetTexture = temporary;

        RenderTexture temporary2 = RenderTexture.GetTemporary(texture.width, texture.height);
        ClearTexture(temporary2);

        _camera.Render();

        Graphics.Blit(temporary, temporary2);
        RenderTexture active = RenderTexture.active;
        RenderTexture.active = temporary2;
        texture.ReadPixels(new Rect(0f, 0f, _camera.pixelWidth, _camera.pixelHeight), 0, 0, false);
        texture.Apply();
        RenderTexture.active = active;
        _camera.targetTexture = null;
        RenderTexture.ReleaseTemporary(temporary);
        RenderTexture.ReleaseTemporary(temporary2);
        _camera.gameObject.SetActive(false);
    }

    private static void ClearTexture(RenderTexture tex)
    {
        RenderTexture active = RenderTexture.active;
        Graphics.SetRenderTarget(tex);
        GL.Clear(true, true, new Color(0f, 0f, 0f, 0f));
        RenderTexture.active = active;
    }

    [ContextMenu(nameof(OpenIconCacheFolder))]
    private void OpenIconCacheFolder()
    {
        FileSystemUtility.OpenDirectory(_cacheDirectory);
    }
}

public class GClass548
{
    private readonly Camera _camera;

    public GClass548(Camera camera)
    {
        _camera = camera;
    }

    public virtual Bounds GetBounds(GameObject model)
    {
        return WeaponPreview.GetBounds(model);
    }

    public void method_3(GameObject model, Vector2Int textureSize, PreviewPivot previewPivot)
    {
        float num = (float)textureSize.x / textureSize.y;
        model.transform.SetParent(_camera.transform);
        if (previewPivot != null)
        {
            model.transform.localPosition = Vector3.zero;
            model.transform.rotation = Quaternion.identity;
            model.transform.localScale = Vector3.one;
            PoseModelByPivot(model, _camera, num, previewPivot.Icon);
        }
        else
        {
            Bounds bounds = GetBounds(model);
            _camera.orthographic = true;
            PoseModelByBounds(model, _camera, bounds);
        }
        _camera.aspect = num;
    }

    protected virtual void PoseModelByPivot(
        GameObject model,
        Camera camera,
        float cameraAspect,
        PreviewPivot.IconSettings settings
    )
    {
        //
    }

    protected virtual void PoseModelByBounds(GameObject model, Camera camera, Bounds bounds)
    {
        //
    }
}

public class GClass549 : GClass548
{
    private readonly Quaternion _quaternion_0 = new Quaternion(
        0.1227878f,
        -0.6963643f,
        -0.6963643f,
        -0.1227878f
    );

    public GClass549(Camera camera)
        : base(camera)
    {
        //
    }

    public override Bounds GetBounds(GameObject model)
    {
        return model.GetComponent<MeshFilter>().sharedMesh.bounds;
    }

    protected override void PoseModelByPivot(
        GameObject model,
        Camera camera,
        float cameraAspect,
        PreviewPivot.IconSettings settings
    )
    {
        model.transform.rotation = settings.rotation;
        model.transform.localPosition = settings.position;
    }

    protected override void PoseModelByBounds(GameObject model, Camera camera, Bounds bounds)
    {
        model.transform.rotation = _quaternion_0;
        Bounds bounds2 = new Bounds(_quaternion_0 * bounds.center, _quaternion_0 * bounds.size);
        model.transform.localPosition = new Vector3(
            -bounds2.center.x - 0.05f,
            -bounds2.center.y - bounds2.extents.y + camera.orthographicSize + 0.03f,
            3f
        );
    }
}

public class GClass550 : GClass548
{
    public GClass550(Camera camera)
        : base(camera)
    {
        //
    }

    protected override void PoseModelByPivot(
        GameObject model,
        Camera camera,
        float cameraAspect,
        PreviewPivot.IconSettings settings
    )
    {
        model.transform.rotation = settings.rotation;
        CenterByBounds(model, camera, cameraAspect, settings.boundsScale);
    }

    protected override void PoseModelByBounds(GameObject model, Camera camera, Bounds bounds)
    {
        camera.orthographicSize = bounds.extents.y;
    }

    public static void CenterByBounds(
        GameObject model,
        Camera camera,
        float cameraAspect,
        float boundsScale
    )
    {
        Bounds bounds = WeaponPreview.GetBounds(model);
        camera.orthographic = true;
        float num = bounds.extents.x / bounds.extents.y;
        Vector3 vector = model.transform.position;
        vector -= bounds.center;
        Vector3 position = new Vector3(vector.x, vector.y + camera.transform.position.y, vector.z);
        model.transform.position = position;
        if (num > cameraAspect)
        {
            camera.orthographicSize = bounds.extents.x / cameraAspect / boundsScale;
            return;
        }
        camera.orthographicSize = bounds.extents.y / boundsScale;
    }
}
