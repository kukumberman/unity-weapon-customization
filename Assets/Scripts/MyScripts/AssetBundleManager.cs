using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class AssetBundleManager : MonoBehaviour
{
    // csharpier-ignore
    private static readonly string[] FileNames = new string[]
    {
        "Windows",
        "Windows.json",
    };

    private GameConfig _gameConfig;

    private AssetBundleManifest _manifest;
    private CustomManifest _customManifest;
    private Dictionary<string, AssetBundle> _bundleCache = new();

    public void LoadBundleManifest(GameConfig config)
    {
        _gameConfig = config;

        var manifestPath = GetManifestPath(0);

        if (File.Exists(manifestPath))
        {
            var manifestBundle = AssetBundle.LoadFromFile(manifestPath);
            _manifest = manifestBundle.LoadAsset<AssetBundleManifest>("AssetBundleManifest");
            return;
        }

        manifestPath = GetManifestPath(1);

        if (File.Exists(manifestPath))
        {
            var json = File.ReadAllText(manifestPath);

            _customManifest = new CustomManifest();
            _customManifest.FromJson(json);

            return;
        }

        throw new FileNotFoundException("Manifest not found");
    }

    public void UnloadAndClearBundleCache()
    {
        foreach (var bundle in _bundleCache.Values)
        {
            bundle.Unload(true);
        }

        _bundleCache.Clear();
    }

    public AssetBundle LoadAssetBundle(string bundleName)
    {
        var path = Path.Combine(_gameConfig.AssetsDirectory, bundleName);

        if (_bundleCache.TryGetValue(bundleName, out var bundle))
        {
            return bundle;
        }
        else
        {
            bundle = AssetBundle.LoadFromFile(path);
            _bundleCache.Add(bundle.name, bundle);

            TryLoadDependencies(bundle.name);

            return bundle;
        }
    }

    private string GetManifestPath(int index)
    {
        return Path.Combine(_gameConfig.AssetsDirectory, FileNames[index]);
    }

    private void TryLoadDependencies(string assetBundleName)
    {
        string[] deps = null;

        if (_manifest != null)
        {
            deps = _manifest.GetAllDependencies(assetBundleName);
        }
        else if (_customManifest != null)
        {
            deps = _customManifest.GetAllDependencies(assetBundleName);
        }

        foreach (var name in deps)
        {
            if (_bundleCache.ContainsKey(name))
            {
                continue;
            }

            var path = Path.Combine(_gameConfig.AssetsDirectory, name);
            var bundle = AssetBundle.LoadFromFile(path);
            _bundleCache.Add(bundle.name, bundle);
        }
    }
}
