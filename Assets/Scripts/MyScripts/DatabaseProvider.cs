using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

public interface IDatabaseProvider
{
    List<JObject> GetItems(GameConfig config);
}

public sealed class JetDatabaseProvider : IDatabaseProvider
{
    public List<JObject> GetItems(GameConfig config)
    {
        var itemFiles = Directory.GetFiles(Path.Combine(config.DatabaseDirectory, "items"));

        var items = new List<JObject>();

        foreach (var absFilePath in itemFiles)
        {
            var json = File.ReadAllText(absFilePath);
            var arrayOfItems = JsonConvert.DeserializeObject<JObject[]>(json);
            items.AddRange(arrayOfItems);
        }

        return items;
    }
}

public sealed class SptDatabaseProvider : IDatabaseProvider
{
    public List<JObject> GetItems(GameConfig config)
    {
        var path = Path.Combine(config.DatabaseDirectory, "templates", "items.json");
        var json = File.ReadAllText(path);

        var dict = JsonConvert.DeserializeObject<Dictionary<string, JObject>>(json);

        var items = dict.Values.ToList();

        return items;
    }
}
