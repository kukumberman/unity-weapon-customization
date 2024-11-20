using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;

public interface ILocalizationProvider
{
    KeyValuePair<string, string>[] GetLanguages();
    IReadOnlyDictionary<string, string> GetGlobals(string languageKey);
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
