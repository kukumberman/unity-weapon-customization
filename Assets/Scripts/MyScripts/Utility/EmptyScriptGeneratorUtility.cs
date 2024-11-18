using System.Collections.Generic;
using System.IO;

public static class EmptyScriptGeneratorUtility
{
    private const string k_Name = "%NAME%";
    private const string k_Namespace = "%NAMESPACE%";

    private const string TemplateWithEmptyNamespace =
        @"using UnityEngine;
public class %NAME% : MonoBehaviour
{
    //
}
";

    private const string TemplateWithNamespace =
        @"using UnityEngine;
namespace %NAMESPACE%
{
    public class %NAME% : MonoBehaviour
    {
        //
    }
}
";

    public static string GetScriptContents(string absoluteScriptName)
    {
        var indexOfDot = absoluteScriptName.LastIndexOf(".");

        if (indexOfDot == -1)
        {
            return TemplateWithEmptyNamespace.Replace(k_Name, absoluteScriptName);
        }

        var namespaceName = absoluteScriptName.Substring(0, indexOfDot);
        var scriptName = absoluteScriptName.Substring(indexOfDot + 1);

        return TemplateWithNamespace
            .Replace(k_Namespace, namespaceName)
            .Replace(k_Name, scriptName);
    }

    public static void SaveScriptToFile(
        string baseDirectory,
        string absoluteScriptName,
        string contents
    )
    {
        var parts = absoluteScriptName.Split(".");

        if (parts.Length == 1)
        {
            CreateScriptFile(baseDirectory, parts[0], contents);
            return;
        }

        var list = new List<string>();
        list.Add(baseDirectory);
        list.AddRange(parts);
        list.RemoveAt(list.Count - 1);

        var path = Path.Combine(list.ToArray());

        if (!Directory.Exists(path))
        {
            Directory.CreateDirectory(path);
        }

        CreateScriptFile(path, parts[parts.Length - 1], contents);
    }

    private static void CreateScriptFile(string directory, string name, string contents)
    {
        var scriptName = name + ".cs";
        var scriptPath = Path.Combine(directory, scriptName);

        if (File.Exists(scriptPath))
        {
            return;
        }

        File.WriteAllText(scriptPath, contents);
    }
}
