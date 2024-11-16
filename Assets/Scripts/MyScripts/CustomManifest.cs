using System.Collections.Generic;
using Newtonsoft.Json;

public sealed class CustomManifest
{
    private sealed class Entry
    {
        public string FileName;
        public uint Crc;
        public string[] Dependencies;
    }

    private Dictionary<string, Entry> _dict;

    public void FromJson(string json)
    {
        _dict = JsonConvert.DeserializeObject<Dictionary<string, Entry>>(json);
    }

    public string[] GetAllDependencies(string assetBundleName)
    {
        return _dict[assetBundleName].Dependencies;
    }
}
