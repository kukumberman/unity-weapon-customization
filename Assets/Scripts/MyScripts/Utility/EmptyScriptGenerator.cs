using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class EmptyScriptGenerator : MonoBehaviour
{
#if UNITY_EDITOR
    [SerializeField]
    private DefaultAsset _baseDirectory;

    [TextArea(10, 10)]
    [SerializeField]
    private string _lines;

    [ContextMenu(nameof(Execute))]
    private void Execute()
    {
        var folder = AssetDatabase.GetAssetPath(_baseDirectory);

        if (!AssetDatabase.IsValidFolder(folder))
        {
            return;
        }

        var lines = _lines.Split("\n");

        for (int i = 0; i < lines.Length; i++)
        {
            var absScriptName = lines[i].Trim();

            if (string.IsNullOrEmpty(absScriptName) || string.IsNullOrWhiteSpace(absScriptName))
            {
                continue;
            }

            var contents = EmptyScriptGeneratorUtility.GetScriptContents(absScriptName);

            EmptyScriptGeneratorUtility.SaveScriptToFile(folder, absScriptName, contents);
        }
    }
#endif
}
