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
    public struct FontEntry
    {
        public UObject FontAsset;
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

    public void FontInitializerCallback(ImGuiIOPtr io)
    {
        _fontsByName = _fonts.ToDictionary(x => x.FontAsset.name);

        _glyphRanges = io.Fonts.GetGlyphRangesCyrillic();

        _subFolderPath = _subFolderPath.Trim();

        _fontsDirectory = Path.Combine(Application.streamingAssetsPath, _subFolderPath);

        AddDefinedFonts(io);
        AddCustomFonts(io);

        io.Fonts.AddFontDefault();
    }

    private void AddDefinedFonts(ImGuiIOPtr io)
    {
        for (int i = 0; i < _fonts.Length; i++)
        {
            var font = _fonts[i];

            string fontPath = Path.Combine(_fontsDirectory, font.FontAsset.name + ".ttf");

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
