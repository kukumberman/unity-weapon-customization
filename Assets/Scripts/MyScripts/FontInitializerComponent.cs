using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ImGuiNET;
using UnityEngine;
using UObject = UnityEngine.Object;

public class FontInitializerComponent : MonoBehaviour
{
    [Serializable]
    public class FontEntry
    {
        public UObject FontAsset;
        public string Name;
        public int FontSize;
    }

    [SerializeField]
    private string _subFolderPath;

    [SerializeField]
    private FontEntry[] _fonts = null;

    [SerializeField]
    private int _defaultFontSize = 14;

    private Dictionary<string, FontEntry> _fontsByName = new();
    private IntPtr _glyphRanges;
    private string _fontsDirectory;

    [ContextMenu(nameof(EditorOnly_SetupPathForEachEntry))]
    private void EditorOnly_SetupPathForEachEntry()
    {
#if UNITY_EDITOR
        for (int i = 0; i < _fonts.Length; i++)
        {
            var font = _fonts[i];
            var path = UnityEditor.AssetDatabase.GetAssetPath(font.FontAsset);
            font.Name = Path.GetFileName(path);
        }

        UnityEditor.EditorUtility.SetDirty(this);
#endif
    }

    private string GetFontsDirectory()
    {
        return Path.Combine(Application.streamingAssetsPath, _subFolderPath.Trim());
    }

    public void FontInitializerCallback(ImGuiIOPtr io)
    {
        _fontsByName = _fonts.ToDictionary(x => Path.GetFileNameWithoutExtension(x.Name));

        _glyphRanges = io.Fonts.GetGlyphRangesCyrillic();

        _fontsDirectory = GetFontsDirectory();

        AddDefinedFonts(io);
        AddCustomFonts(io);

        io.Fonts.AddFontDefault();
    }

    private void AddDefinedFonts(ImGuiIOPtr io)
    {
        for (int i = 0; i < _fonts.Length; i++)
        {
            var font = _fonts[i];

            string fontPath = Path.Combine(_fontsDirectory, font.Name);

            if (!File.Exists(fontPath))
            {
                Debug.LogWarning($"Font file not found: {fontPath}");
                continue;
            }

            io.Fonts.AddFontFromFileTTF(fontPath, font.FontSize, null, _glyphRanges);
        }
    }

    private void AddCustomFonts(ImGuiIOPtr io)
    {
        var files = Directory.GetFiles(_fontsDirectory, "*.ttf");

        foreach (var absFilePath in files)
        {
            var fontName = Path.GetFileNameWithoutExtension(absFilePath);

            if (_fontsByName.ContainsKey(fontName))
            {
                continue;
            }

            io.Fonts.AddFontFromFileTTF(absFilePath, _defaultFontSize, null, _glyphRanges);
        }
    }
}
