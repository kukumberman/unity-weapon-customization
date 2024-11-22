using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

public interface ILocalizationProvider
{
    void ReadSync();
    KeyValuePair<string, string>[] GetLanguages();
    IReadOnlyDictionary<string, string> GetGlobals(string languageKey);
}

public class JetLocalizationProvider : ILocalizationProvider
{
    private readonly GameConfig _config;

    private KeyValuePair<string, string>[] _languages = null;

    private IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> _globals = null;

    public JetLocalizationProvider(GameConfig config)
    {
        _config = config;
    }

    public void ReadSync()
    {
        try
        {
            _languages = ReadLanguages(_config.DatabaseDirectory);
        }
        catch
        {
            _languages = LocalizationProviderCommonLogic.EmptyLanguages;
        }

        _globals = LocalizationProviderCommonLogic.ReadAllGlobals(
            _config.DatabaseDirectory,
            _languages,
            ReadGlobalsPerLanguage
        );
    }

    public KeyValuePair<string, string>[] GetLanguages()
    {
        return _languages;
    }

    public IReadOnlyDictionary<string, string> GetGlobals(string languageKey)
    {
        if (_globals != null && _globals.TryGetValue(languageKey, out var dict))
        {
            return dict;
        }

        return LocalizationProviderCommonLogic.EmptyDict;
    }

    private static KeyValuePair<string, string>[] ReadLanguages(string databaseDirectory)
    {
        var list = new List<KeyValuePair<string, string>>();

        var path = Path.Combine(databaseDirectory, "locales");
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

        return list.ToArray();
    }

    private static IReadOnlyDictionary<string, string> ReadGlobalsPerLanguage(
        string databaseDirectory,
        string languageKey
    )
    {
        var path = Path.Combine(databaseDirectory, "locales", languageKey);

        var interfaceDict = GetInterfaceDict(path);
        var presetDict = GetPresetDict(path);
        var templatesDict = GetTemplatesDict(path);

        var capacity = interfaceDict.Count + presetDict.Count + templatesDict.Count;
        var comparer = StringComparer.OrdinalIgnoreCase;

        var targetDict = new Dictionary<string, string>(capacity, comparer);

        MergeDicts(interfaceDict, targetDict);
        MergeDicts(presetDict, targetDict);
        MergeDicts(templatesDict, targetDict);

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

    private IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> _globals = null;

    public SptLocalizationProvider(GameConfig config)
    {
        _config = config;
    }

    public void ReadSync()
    {
        try
        {
            _languages = ReadLanguages(_config.DatabaseDirectory);
        }
        catch
        {
            _languages = LocalizationProviderCommonLogic.EmptyLanguages;
        }

        _globals = LocalizationProviderCommonLogic.ReadAllGlobals(
            _config.DatabaseDirectory,
            _languages,
            ReadGlobalsPerLanguage
        );
    }

    public KeyValuePair<string, string>[] GetLanguages()
    {
        return _languages;
    }

    public IReadOnlyDictionary<string, string> GetGlobals(string languageKey)
    {
        if (_globals != null && _globals.TryGetValue(languageKey, out var dict))
        {
            return dict;
        }

        return LocalizationProviderCommonLogic.EmptyDict;
    }

    private static KeyValuePair<string, string>[] ReadLanguages(string databaseDirectory)
    {
        var path = Path.Combine(databaseDirectory, "locales", "languages.json");
        var json = File.ReadAllText(path);

        var dict = JsonConvert.DeserializeObject<Dictionary<string, string>>(json);

        return dict.ToArray();
    }

    private static IReadOnlyDictionary<string, string> ReadGlobalsPerLanguage(
        string databaseDirectory,
        string languageKey
    )
    {
        var keyJson = languageKey + ".json";

        var path = Path.Combine(databaseDirectory, "locales", "global", keyJson);

        var json = File.ReadAllText(path);

        var newDict = JsonConvert.DeserializeObject<Dictionary<string, string>>(json);

        var comparer = StringComparer.OrdinalIgnoreCase;

        var targetDict = new Dictionary<string, string>(newDict, comparer);

        return targetDict;
    }
}

public static class LocalizationProviderCommonLogic
{
    public static readonly Dictionary<string, string> EmptyDict = new();

    public static readonly KeyValuePair<string, string>[] EmptyLanguages = new KeyValuePair<
        string,
        string
    >[0];

    public static IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> ReadAllGlobals(
        string databaseDirectory,
        KeyValuePair<string, string>[] languages,
        Func<string, string, IReadOnlyDictionary<string, string>> readerFunc
    )
    {
        var globals = new Dictionary<string, IReadOnlyDictionary<string, string>>();

        foreach (var pair in languages)
        {
            try
            {
                var dict = readerFunc(databaseDirectory, pair.Key);
                globals.Add(pair.Key, dict);
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
            }
        }

        return globals;
    }
}
