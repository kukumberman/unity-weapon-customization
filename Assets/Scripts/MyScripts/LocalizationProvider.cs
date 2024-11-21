using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

public interface ILocalizationProvider
{
    KeyValuePair<string, string>[] GetLanguages();
    IReadOnlyDictionary<string, string> GetGlobals(string languageKey);
}

public class JetLocalizationProvider : ILocalizationProvider
{
    private readonly GameConfig _config;

    private KeyValuePair<string, string>[] _languages = null;

    private Dictionary<string, Dictionary<string, string>> _globals = new();

    public JetLocalizationProvider(GameConfig config)
    {
        _config = config;
    }

    public KeyValuePair<string, string>[] GetLanguages()
    {
        if (_languages == null)
        {
            var list = new List<KeyValuePair<string, string>>();

            var path = Path.Combine(_config.DatabaseDirectory, "locales");
            var folders = Directory.GetDirectories(path);

            foreach (var folder in folders)
            {
                var key = Path.GetFileName(folder);
                var filePath = Path.Combine(folder, key + ".json");
                var json = File.ReadAllText(filePath);
                var obj = JsonConvert.DeserializeObject<JObject>(json);

                var langShortName = obj["ShortName"].ToString();
                var langName = obj["Name"].ToString();

                var pair = new KeyValuePair<string, string>(langShortName, langName);
                list.Add(pair);
            }

            _languages = list.ToArray();
        }

        return _languages;
    }

    public IReadOnlyDictionary<string, string> GetGlobals(string languageKey)
    {
        if (_globals.TryGetValue(languageKey, out var dict))
        {
            return dict;
        }

        var path = Path.Combine(_config.DatabaseDirectory, "locales", languageKey);

        var interfaceDict = GetInterfaceDict(path);
        var presetDict = GetPresetDict(path);
        var templatesDict = GetTemplatesDict(path);

        var capacity = interfaceDict.Count + presetDict.Count + templatesDict.Count;
        var comparer = StringComparer.OrdinalIgnoreCase;

        var targetDict = new Dictionary<string, string>(capacity, comparer);

        MergeDicts(interfaceDict, targetDict);
        MergeDicts(presetDict, targetDict);
        MergeDicts(templatesDict, targetDict);

        _globals.Add(languageKey, targetDict);

        return targetDict;
    }

    private static Dictionary<string, string> GetInterfaceDict(string path)
    {
        var filePath = Path.Combine(path, "interface.json");

        var json = File.ReadAllText(filePath);

        var dict = JsonConvert.DeserializeObject<Dictionary<string, string>>(json);

        return dict;
    }

    private static Dictionary<string, string> GetPresetDict(string path)
    {
        var filePath = Path.Combine(path, "preset.json");

        var json = File.ReadAllText(filePath);

        var dict = JsonConvert.DeserializeObject<Dictionary<string, JObject>>(json);

        var output = new Dictionary<string, string>(dict.Count);

        foreach (var (id, obj) in dict)
        {
            var value = obj["Name"].ToString();
            output.Add(id, value);
        }

        return output;
    }

    private static Dictionary<string, string> GetTemplatesDict(string path)
    {
        var filePath = Path.Combine(path, "templates.json");

        var json = File.ReadAllText(filePath);

        var dict = JsonConvert.DeserializeObject<Dictionary<string, JObject>>(json);

        var output = new Dictionary<string, string>(dict.Count);

        foreach (var (id, obj) in dict)
        {
            foreach (var property in obj.Properties())
            {
                var key = string.Format("{0} {1}", id, property.Name);
                var value = property.Value.ToString();
                output.Add(key, value);
            }
        }

        return output;
    }

    private static void MergeDicts(
        Dictionary<string, string> source,
        Dictionary<string, string> destination
    )
    {
        foreach (var pair in source)
        {
            destination.Add(pair.Key, pair.Value);
        }
    }
}

public class SptLocalizationProvider : ILocalizationProvider
{
    private readonly GameConfig _config;

    private KeyValuePair<string, string>[] _languages = null;

    private Dictionary<string, Dictionary<string, string>> _globals = new();

    public SptLocalizationProvider(GameConfig config)
    {
        _config = config;
    }

    public KeyValuePair<string, string>[] GetLanguages()
    {
        if (_languages == null)
        {
            var path = Path.Combine(_config.DatabaseDirectory, "locales", "languages.json");
            var json = File.ReadAllText(path);

            var dict = JsonConvert.DeserializeObject<Dictionary<string, string>>(json);

            _languages = dict.ToArray();
        }

        return _languages;
    }

    public IReadOnlyDictionary<string, string> GetGlobals(string languageKey)
    {
        if (_globals.TryGetValue(languageKey, out var dict))
        {
            return dict;
        }

        var keyJson = languageKey + ".json";

        var path = Path.Combine(_config.DatabaseDirectory, "locales", "global", keyJson);

        var json = File.ReadAllText(path);

        var newDict = JsonConvert.DeserializeObject<Dictionary<string, string>>(json);

        var comparer = StringComparer.OrdinalIgnoreCase;

        var targetDict = new Dictionary<string, string>(newDict, comparer);

        _globals.Add(languageKey, targetDict);

        return targetDict;
    }
}
