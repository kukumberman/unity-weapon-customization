using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

public interface IDatabaseProvider
{
    List<SerializedItem> GetItems();
    IReadOnlyList<SerializedPreset> GetPresets();
    ILocalizationProvider GetLocalizationProvider();
}

public sealed class JetDatabaseProvider : IDatabaseProvider
{
    private readonly GameConfig _config;

    public JetDatabaseProvider(GameConfig config)
    {
        _config = config;
    }

    public List<SerializedItem> GetItems()
    {
        var itemFiles = Directory.GetFiles(Path.Combine(_config.DatabaseDirectory, "items"));

        var items = new List<SerializedItem>();

        foreach (var absFilePath in itemFiles)
        {
            var json = File.ReadAllText(absFilePath);
            var arrayOfItems = JsonConvert.DeserializeObject<SerializedItem[]>(json);
            items.AddRange(arrayOfItems);
        }

        return items;
    }

    public IReadOnlyList<SerializedPreset> GetPresets()
    {
        var path = Path.Combine(_config.DatabaseDirectory, "cacheBase", "globals.json");

        var json = File.ReadAllText(path);

        var obj = JsonConvert.DeserializeObject<JObject>(json);

        var dict = obj["data"]["ItemPresets"].ToObject<Dictionary<string, SerializedPreset>>();

        return dict.Values.ToArray();
    }

    public ILocalizationProvider GetLocalizationProvider()
    {
        return new JetLocalizationProvider(_config);
    }
}

public sealed class SptDatabaseProvider : IDatabaseProvider
{
    private readonly GameConfig _config;

    public SptDatabaseProvider(GameConfig config)
    {
        _config = config;
    }

    public List<SerializedItem> GetItems()
    {
        var path = Path.Combine(_config.DatabaseDirectory, "templates", "items.json");
        var json = File.ReadAllText(path);

        var dict = JsonConvert.DeserializeObject<Dictionary<string, SerializedItem>>(json);

        var items = dict.Values.ToList();

        return items;
    }

    public IReadOnlyList<SerializedPreset> GetPresets()
    {
        var path = Path.Combine(_config.DatabaseDirectory, "globals.json");
        var json = File.ReadAllText(path);

        var obj = JsonConvert.DeserializeObject<JObject>(json);

        var dict = obj["ItemPresets"].ToObject<Dictionary<string, SerializedPreset>>();

        return dict.Values.ToArray();
    }

    public ILocalizationProvider GetLocalizationProvider()
    {
        return new SptLocalizationProvider(_config);
    }
}

public sealed class SerializedPreset
{
    public string _id;
    public string _name;
    public bool _changeWeaponName;
    public string _parent;
    public string _type;
    public SerializedPresetItem[] _items;
}

public sealed class SerializedPresetItem
{
    public string _id;
    public string _tpl;
    public string parentId;
    public string slotId;
}
