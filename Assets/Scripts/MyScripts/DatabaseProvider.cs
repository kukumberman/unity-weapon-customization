using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

public interface IDatabaseProvider
{
    List<JObject> GetItems();
    List<MyWeapon> GetPresets();
    ILocalizationProvider GetLocalizationProvider();
}

public sealed class JetDatabaseProvider : IDatabaseProvider
{
    private readonly GameConfig _config;

    public JetDatabaseProvider(GameConfig config)
    {
        _config = config;
    }

    public List<JObject> GetItems()
    {
        var itemFiles = Directory.GetFiles(Path.Combine(_config.DatabaseDirectory, "items"));

        var items = new List<JObject>();

        foreach (var absFilePath in itemFiles)
        {
            var json = File.ReadAllText(absFilePath);
            var arrayOfItems = JsonConvert.DeserializeObject<JObject[]>(json);
            items.AddRange(arrayOfItems);
        }

        return items;
    }

    public List<MyWeapon> GetPresets()
    {
        throw new System.NotImplementedException();
    }

    public ILocalizationProvider GetLocalizationProvider()
    {
        throw new System.NotImplementedException();
    }
}

public sealed class SptDatabaseProvider : IDatabaseProvider
{
    private readonly GameConfig _config;

    public SptDatabaseProvider(GameConfig config)
    {
        _config = config;
    }

    public List<JObject> GetItems()
    {
        var path = Path.Combine(_config.DatabaseDirectory, "templates", "items.json");
        var json = File.ReadAllText(path);

        var dict = JsonConvert.DeserializeObject<Dictionary<string, JObject>>(json);

        var items = dict.Values.ToList();

        return items;
    }

    public List<MyWeapon> GetPresets()
    {
        var path = Path.Combine(_config.DatabaseDirectory, "globals.json");
        var json = File.ReadAllText(path);

        var obj = JsonConvert.DeserializeObject<JObject>(json);

        var dict = obj["ItemPresets"].ToObject<Dictionary<string, JObject>>();

        var presets = dict.Values.Select(RemapPreset).ToList();

        return presets;
    }

    public ILocalizationProvider GetLocalizationProvider()
    {
        return new SptLocalizationProvider(_config);
    }

    private static MyWeapon RemapPreset(JObject obj)
    {
        var weapon = new MyWeapon();

        weapon.Id = obj["_id"].ToString();
        weapon.PresetName = obj["_name"].ToString();

        weapon.Items = obj["_items"]
            .ToObject<SerializedPreset[]>()
            .Select(RemapWeaponPart)
            .ToList();

        return weapon;
    }

    private static MyWeaponPart RemapWeaponPart(SerializedPreset obj)
    {
        return new MyWeaponPart
        {
            Id = obj._id,
            StaticId = obj._tpl,
            ParentId = obj.parentId,
            SlotName = obj.slotId,
        };
    }
}

public sealed class SerializedPreset
{
    public string _id;
    public string _tpl;
    public string parentId;
    public string slotId;
}
