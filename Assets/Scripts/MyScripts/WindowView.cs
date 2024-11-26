using System;
using System.Collections.Generic;
using System.Linq;
using EFT.InventoryLogic;
using ImGuiNET;
using UImGui;
using UnityEngine;

public class WindowView : MonoBehaviour
{
    private const string TextHelpMarkerDemoWindow =
        "This window is not a part of app, used just for debugging purposes.";
    private const string TextHelpMarkerAdvancedStats = "Press Ctrl+G to change display mode.";
    private const string TextHelpMarkerBundleCache =
        "When enabled - provides faster load time for same objects, but consumes more RAM in long-time perspective.";
    private static readonly string HelpMarkerFonts =
        "You can add custom TTF font (it will have default size). Open directory with config file and then navigate to folder with fonts.";

    private static readonly string HelpMarkerWeaponModding =
        "Press 1/2/3 to toggle checkboxes.\nRight-click on window to change position.";

    private static readonly string TextFormatPopupModalConfirm =
        "After removing [{0}], the associated [{1}] accessories will be removed at the same time, are you sure to remove them?";

    private static readonly KeyCode KeyMiddleMouseButton = KeyCode.Mouse2;

    private const string suffixKey1 = "Default";
    private const string suffixKey2 = "Stock build";

    private static readonly FullScreenMode[] ScreenModes = new FullScreenMode[]
    {
        FullScreenMode.ExclusiveFullScreen,
        FullScreenMode.FullScreenWindow,
        FullScreenMode.Windowed,
    };

    [SerializeField]
    private TarkovBehaviour _controller;

    [SerializeField]
    private GameObject _graphy;

    [SerializeField]
    private RectTransform _ellipseTransform;

    [SerializeField]
    private Texture2D _spinnerTexture;

    [SerializeField]
    private bool _updatePositionsLikeEft;

    [SerializeField]
    private BullshitParams _bullshitProps;

    [Header("Outline")]
    [SerializeField]
    private int _defaultLayer = 0;

    [SerializeField]
    private int _outlineLayer = 6;

    [SerializeField]
    private bool _logSelectionEvents = false;

    private MyWeaponRepository _weaponRepository;

    private MyWeapon _myWeapon;

    private readonly Queue<Action> _actionQueue = new();

    private bool _hideUi = false;

    private bool _showDemoWindow = false;

    private bool _vitalParts = true;
    private bool _funcMods = true;
    private bool _gearParts = true;

    private EModClass _modVisibility = EModClass.All;

    private List<SlotView> _uiSlots = new();

    private float _iconRadius = 10f;

    private Ellipse _ellipse = new Ellipse();

    private Canvas _canvas = null;

    private Vector2 _screenCenter = new Vector2(0, 0);

    private Transform _currentSelectedBone = null;
    private Transform _previousSelectedBone = null;

    private int _currentFontIndex;
    private string[] _fontNames;

    private int _currentLanguageIndex = 0;

    private int _currentScreenModeIndex = 0;
    private string[] _screenModeNames = null;

    private Resolution[] _availableScreenResolutions = null;
    private int _currentScreenResolutionIndex = 0;
    private string[] _screenResolutionNames = null;

    private KeyValuePair<string, string>[] _languages = null;
    private string[] _languageNames = null;
    private IReadOnlyDictionary<string, string> _currentLanguageDict = null;

    private WindowViewLanguageModel _languageModel = new();

    private List<MyWeaponCollection> _weaponRoots = new();
    private List<MyWeaponCollection> _weaponPresets = new();

    private bool _isCreated = false;

    private WeaponIconGenerator _weaponIconGenerator;

    private ModalPopup _modalPopup = new ModalPopup { Name = "Warning" };

    private void Awake()
    {
        _canvas = _ellipseTransform.GetComponentInParent<Canvas>();
        _weaponIconGenerator = FindObjectOfType<WeaponIconGenerator>();
    }

    private void OnEnable()
    {
        UImGui.UImGuiUtility.Layout += OnLayout;

        _controller.OnDataLoaded += Controller_OnDataLoaded;
        _controller.OnWeaponSpawned += Controller_OnWeaponSpawned;
        _controller.OnWeaponPartSpawned += Controller_OnWeaponPartSpawned;
        _controller.OnWeaponPartRemoved += Controller_OnWeaponPartRemoved;
        _controller.OnCleared += Controller_OnCleared;
    }

    private void OnDisable()
    {
        UImGui.UImGuiUtility.Layout -= OnLayout;

        _controller.OnDataLoaded -= Controller_OnDataLoaded;
        _controller.OnWeaponSpawned -= Controller_OnWeaponSpawned;
        _controller.OnWeaponPartSpawned -= Controller_OnWeaponPartSpawned;
        _controller.OnWeaponPartRemoved -= Controller_OnWeaponPartRemoved;
        _controller.OnCleared -= Controller_OnCleared;
    }

    private void Start()
    {
        ImGui.StyleColorsDark();
        var style = ImGui.GetStyle();
        style.Colors[(int)ImGuiCol.ModalWindowDimBg] = (Color)new Color32(0, 0, 0, 222);

        if (_controller.IsLoaded && !_isCreated)
        {
            Controller_OnDataLoaded();

            if (_controller.Weapon != null)
            {
                Controller_OnWeaponSpawned(_controller.Weapon);
            }
        }
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyMiddleMouseButton))
        {
            _hideUi = !_hideUi;

            _canvas.enabled = !_hideUi;
        }

        if (!_controller.IsLoaded)
        {
            return;
        }

        if (Input.GetKeyDown(KeyCode.Alpha1))
        {
            ToggleModClass(EModClass.Master);
        }
        else if (Input.GetKeyDown(KeyCode.Alpha2))
        {
            ToggleModClass(EModClass.Functional);
        }
        else if (Input.GetKeyDown(KeyCode.Alpha3))
        {
            ToggleModClass(EModClass.Gear);
        }
    }

    private void Controller_OnDataLoaded()
    {
        _weaponRepository = _controller.WeaponRepository;

        AddWeaponsFromRepository();

        SetupFont();
        SetupLanguage();
        SetupScreen();
        UpdateDisplayLanguage();

        SetupModClasses();

        UpdateStateOfModClasses();

        _isCreated = true;
    }

    private void Controller_OnWeaponSpawned(MyWeapon weapon)
    {
        _myWeapon = weapon;

        RebuildViewSlots();

        UpdateCurrentWeaponLanguage();
    }

    private void Controller_OnWeaponPartSpawned(MyWeaponPart part)
    {
        AddViewSlots(part);

        UpdateSlotsLanguage();

        UpdateSlotsVisibility();

        if (_currentSelectedBone != null && _currentSelectedBone == _previousSelectedBone)
        {
            OutlineSelect(_currentSelectedBone);
        }
    }

    private void Controller_OnWeaponPartRemoved(HashSet<string> childrenIds)
    {
        _uiSlots.RemoveAll(x => childrenIds.Contains(x.ParentId));
    }

    private void Controller_OnCleared()
    {
        _myWeapon = null;

        _uiSlots.Clear();
    }

    private void ExecuteInNextFrame(Action action)
    {
        _actionQueue.Enqueue(action);
    }

    private void OnLayout(UImGui.UImGui uImGui)
    {
        if (_hideUi)
        {
            return;
        }

        DrawMainWindow();

        if (_showDemoWindow)
        {
            ImGui.ShowDemoWindow();
        }

        _currentSelectedBone = null;

        DrawWeaponSlots();

        _modalPopup.Render();

        UpdateOutlineIfNeeded();

        RunDelayedActions();
    }

    private void RunDelayedActions()
    {
        while (_actionQueue.TryDequeue(out var action))
        {
            action.Invoke();
        }
    }

    private void DrawMainWindow()
    {
        var windowFlags = ImGuiWindowFlags.MenuBar | ImGuiWindowFlags.NoNav;

        if (ImGui.Begin("My Window", windowFlags))
        {
            DrawMenuBar();

            ImGui.Checkbox("Show demo window", ref _showDemoWindow);

            ImGui.SameLine();
            HelpMarker(TextHelpMarkerDemoWindow);

            DrawHelpSection();

            if (ImGui.CollapsingHeader("Settings"))
            {
                DrawSettings();
            }

            if (_weaponRepository != null)
            {
                DrawTabs();
            }

            if (ImGui.CollapsingHeader("Debug"))
            {
                DrawDebug();
            }

            ImGui.End();
        }

        if (_myWeapon != null)
        {
            DrawModdingWindow();
        }
    }

    private void DrawHelpSection()
    {
        if (ImGui.CollapsingHeader("Help"))
        {
            ImGui.Bullet();
            ImGui.TextWrapped(
                "If you don't see anything it means an unexpected error happened, most likely it's due to inappropriate configuration of the file.\n"
                    + "Navigate to 'General/Open/Config directory' and edit 'config.json' file, you can see examples in same folder."
            );

            ImGui.BulletText("LMB - Rotate weapon");
            ImGui.SameLine();
            HelpMarker("Hold and drag left-mouse button to rotate weapon.");

            ImGui.BulletText("MMB - Hide UI");
            ImGui.SameLine();
            HelpMarker("Click middle-mouse button to hide user-interface.");
        }
    }

    private void DrawMenuBar()
    {
        if (ImGui.BeginMenuBar())
        {
            if (ImGui.BeginMenu("General"))
            {
                if (ImGui.BeginMenu("Open"))
                {
                    if (ImGui.MenuItem("Config directory"))
                    {
                        FileSystemUtility.OpenDirectory(_controller.ConfigDirectory);
                    }

                    if (ImGui.MenuItem("Icon cache directory"))
                    {
                        FileSystemUtility.OpenDirectory(_weaponIconGenerator.IconCacheDirectory);
                    }

                    ImGui.EndMenu();
                }

                ImGui.Separator();

                if (ImGui.MenuItem("Quit"))
                {
#if UNITY_EDITOR
                    UnityEditor.EditorApplication.isPlaying = false;
#else
                    Application.Quit();
#endif
                }

                ImGui.EndMenu();
            }

            ImGui.EndMenuBar();
        }
    }

    private void DrawTabs()
    {
        if (ImGui.CollapsingHeader(_languageModel.TabTitleAllWeapons))
        {
            DrawCollection(_weaponRoots, WeaponRootClickHandler);
        }

        if (ImGui.CollapsingHeader(_languageModel.TabTitleWeaponPresets))
        {
            DrawCollection(_weaponPresets, WeaponPresetClickHandler);
        }
    }

    private void DrawSettings()
    {
        if (ImGui.Checkbox("Display advanced stats", ref _controller.Settings.DisplayAdvancedStats))
        {
            _controller.SaveSettings();

            _graphy.SetActive(_controller.Settings.DisplayAdvancedStats);
        }

        ImGui.SameLine();
        HelpMarker(TextHelpMarkerAdvancedStats);

        if (
            ImGui.Checkbox(
                "Keep bundle cache in memory",
                ref _controller.Settings.KeepBundleCacheInMemory
            )
        )
        {
            _controller.SaveSettings();
        }

        ImGui.SameLine();
        HelpMarker(TextHelpMarkerBundleCache);

        ImGui.Text("Fonts");
        ImGui.SameLine();
        HelpMarker(HelpMarkerFonts);

        var fontChanged = ImGui.Combo(
            "##font",
            ref _currentFontIndex,
            _fontNames,
            _fontNames.Length
        );

        if (fontChanged)
        {
            _controller.Settings.PreferredFont = _fontNames[_currentFontIndex];
            _controller.SaveSettings();

            SelectFont();
        }

        LanguageCombo();

        ImGui.Text(_languageModel.ScreenMode);

        var screenModeChanged = ImGui.Combo(
            "##screenMode",
            ref _currentScreenModeIndex,
            _screenModeNames,
            _screenModeNames.Length
        );

        if (screenModeChanged)
        {
            var screenMode = ScreenModes[_currentScreenModeIndex];

            _controller.Settings.ScreenMode = screenMode;
            _controller.SaveSettings();

            Screen.fullScreenMode = screenMode;
        }

        ImGui.Text(_languageModel.ScreenResolution);

        var screenResolutionChanged = ImGui.Combo(
            "##screenResolution",
            ref _currentScreenResolutionIndex,
            _screenResolutionNames,
            _screenResolutionNames.Length
        );

        if (screenResolutionChanged)
        {
            var resolution = _availableScreenResolutions[_currentScreenResolutionIndex];

            _controller.Settings.ScreenResolution.x = resolution.width;
            _controller.Settings.ScreenResolution.y = resolution.height;
            _controller.SaveSettings();

            Screen.SetResolution(
                resolution.width,
                resolution.height,
                _controller.Settings.ScreenMode
            );
        }

        if (ImGui.Checkbox(_languageModel.VSync, ref _controller.Settings.VSync))
        {
            _controller.SaveSettings();

            QualitySettings.vSyncCount = _controller.Settings.VSync ? 1 : 0;
        }
    }

    private void DrawDebug()
    {
        ImGui.Checkbox(
            "MyImGuiUtility.DebugRotated##MyImGuiUtility.DebugRotated",
            ref MyImGuiUtility.DebugRotated
        );

        var time = Time.time;
        var pivot = new Vector2(0.5f, 0.5f);

        if (_spinnerTexture != null)
        {
            MyImGuiUtility.BeginRotated(time * 10f, pivot);
            ImGui.Image(
                UImGuiUtility.GetTextureId(_spinnerTexture),
                new Vector2(_spinnerTexture.width, _spinnerTexture.height)
            );
            MyImGuiUtility.EndRotated();

            if (ImGui.IsItemHovered())
            {
                ImGui.SetTooltip("Spinner (rotated icon)");
            }
        }

        MyImGuiUtility.BeginBounds();

        MyImGuiUtility.BeginRotated(time, pivot);
        ImGui.Text("Hello, World!");
        MyImGuiUtility.EndRotated();

        MyImGuiUtility.EndBounds();
    }

    private void DrawClearButtons()
    {
        if (ImGui.Button("Clear weapon"))
        {
            ExecuteInNextFrame(() =>
            {
                _controller.ClearWeapon();
            });
        }

        if (ImGui.Button("Clear weapon and cache"))
        {
            ExecuteInNextFrame(() =>
            {
                _controller.ClearWeaponAndCache();
            });
        }
    }

    private void LanguageCombo()
    {
        if (_languageNames.Length == 0)
        {
            return;
        }

        ImGui.Text(_languageModel.InterfaceLanguage);

        var languageChanged = ImGui.Combo(
            "##language",
            ref _currentLanguageIndex,
            _languageNames,
            _languageNames.Length
        );

        if (languageChanged)
        {
            UpdateDisplayLanguage();

            _controller.Settings.PreferredLanguage = _languageNames[_currentLanguageIndex];
            _controller.SaveSettings();
        }
    }

    private Vector2[] _pivots = new Vector2[]
    {
        new Vector2(0.5f, 0f),
        new Vector2(0, 0),
        new Vector2(1, 0),
        new Vector2(1, 1),
        new Vector2(0, 1),
    };

    private string[] _pivotNames = new string[]
    {
        "Top-center",
        "Top-left",
        "Top-right",
        "Bottom-right",
        "Bottom-left",
    };

    private int _pivotIndex = 0;

    private void DrawModdingWindow()
    {
        float padding = 50f;

        var viewport = ImGui.GetMainViewport();
        var workPos = viewport.WorkPos;
        var workSize = viewport.WorkSize;

        var pivot = _pivots[_pivotIndex];
        var position = workPos + workSize * pivot;

        var paddingOffset = new Vector2(
            Mathf.Lerp(padding, -padding, pivot.x),
            Mathf.Lerp(padding, -padding, pivot.y)
        );

        position += paddingOffset;

        var windowFlags =
            ImGuiWindowFlags.AlwaysAutoResize
            | ImGuiWindowFlags.NoDecoration
            | ImGuiWindowFlags.NoSavedSettings
            | ImGuiWindowFlags.NoFocusOnAppearing
            | ImGuiWindowFlags.NoNav
            | ImGuiWindowFlags.NoMove;

        ImGui.SetNextWindowPos(position, ImGuiCond.Always, pivot);

        if (ImGui.Begin("##overlay", windowFlags))
        {
            DrawModding();

            DrawModdingContextWindow();

            ImGui.Separator();

            DrawClearButtons();

            ImGui.End();
        }
    }

    private void DrawModdingContextWindow()
    {
        if (ImGui.BeginPopupContextWindow())
        {
            for (int i = 0; i < _pivots.Length; i++)
            {
                var label = _pivotNames[i];
                var selected = _pivotIndex == i;

                if (ImGui.MenuItem(label, null, selected))
                {
                    _pivotIndex = i;
                }
            }

            ImGui.EndPopup();
        }
    }

    private void DrawModding()
    {
        ImGui.Text(_languageModel.WeaponModding);

        ImGui.SameLine();
        HelpMarker(HelpMarkerWeaponModding);

        ImGui.Separator();

        ImGui.Text(_languageModel.CurrentWeaponName);

        //ImGui.Dummy(new Vector2(0, ImGui.GetFontSize() * 0.5f));

        //ImGui.Text(_languageModel.CurrentWeaponShortName);
        //ImGui.TextWrapped(_languageModel.CurrentWeaponDescription);

        if (ImGui.Checkbox(_languageModel.VitalParts, ref _vitalParts))
        {
            ToggleModClass(EModClass.Master);
        }

        if (ImGui.Checkbox(_languageModel.FuncMods, ref _funcMods))
        {
            ToggleModClass(EModClass.Functional);
        }

        if (ImGui.Checkbox(_languageModel.GearParts, ref _gearParts))
        {
            ToggleModClass(EModClass.Gear);
        }
    }

    private static void HelpMarker(string description)
    {
        ImGui.TextDisabled("(?)");

        if (ImGui.IsItemHovered())
        {
            ImGui.BeginTooltip();
            ImGui.PushTextWrapPos(ImGui.GetFontSize() * 25f);
            ImGui.Text(description);
            ImGui.PopTextWrapPos();
            ImGui.EndTooltip();
        }
    }

    private void DrawCollection(IReadOnlyList<MyWeaponCollection> list, Action<string> onClick)
    {
        for (int i = 0; i < list.Count; i++)
        {
            DrawWeaponCollectionAsTreeNodes(list[i], onClick);
        }
    }

    private void DrawWeaponCollectionAsTreeNodes(
        MyWeaponCollection collection,
        Action<string> onClick
    )
    {
        if (ImGui.TreeNode(collection.Label))
        {
            for (int i = 0; i < collection.Items.Count; i++)
            {
                var item = collection.Items[i];
                var id = item.Id;

                ImGui.AlignTextToFramePadding();
                ImGui.Text(item.DisplayName);

                if (ImGui.IsItemHovered())
                {
                    ImGui.SetTooltip(item.Id);
                }

                if (ImGui.IsItemClicked())
                {
                    GUIUtility.systemCopyBuffer = item.Id;
                    Debug.Log(item.Id);
                }

                ImGui.SameLine();

                if (ImGui.Button($"Click me##{item.Id}"))
                {
                    ExecuteInNextFrame(() =>
                    {
                        onClick(id);
                    });
                }
            }

            ImGui.TreePop();
        }
    }

    private void DrawWeaponSlots()
    {
        var drawList = ImGui.GetBackgroundDrawList();

        var thickness = 2f;
        var circleNumSegments = 18;

        var colorRed = ImGui.GetColorU32(new Vector4(255f, 0f, 0f, 255f));
        var colorGreen = ImGui.GetColorU32(new Vector4(0f, 255f, 0f, 255f));
        var colorBlue = ImGui.GetColorU32(new Vector4(0f, 0f, 255f, 255f));
        var colorWhite = ImGui.GetColorU32(new Vector4(255f, 255f, 255f, 255f));

        var screenSize = new Vector2(Screen.width, Screen.height);
        _screenCenter = screenSize * 0.5f;

        var canvasSize = _canvas.pixelRect.size / _canvas.scaleFactor;

        var ellipseSize = _ellipseTransform.sizeDelta * 0.5f;

        var major = screenSize.x * ellipseSize.x / canvasSize.x;
        var minor = screenSize.y * ellipseSize.y / canvasSize.y;

        ellipseSize.x = major;
        ellipseSize.y = minor;

        _ellipse.Center = _screenCenter;
        _ellipse.SemiMajor = ellipseSize.x;
        _ellipse.SemiMinor = ellipseSize.y;
        _ellipse.CalculatePoints();

        /*
        for (int i = 0, length = _ellipse.Points.Length; i < length; i++)
        {
            var a = _ellipse.Points[i];
            var b = _ellipse.Points[(i + 1) % length];
            drawList.AddLine(a, b, colorWhite, 1f);
        }
        */

        for (int i = 0; i < _uiSlots.Count; i++)
        {
            var slot = _uiSlots[i];

            if (!slot.IsVisible)
            {
                continue;
            }

            Vector2 position = Camera.main.WorldToScreenPoint(slot.Bone.position);
            position.y = Screen.height - position.y;

            slot.BoneScreenPosition = position;
            slot.SlotScreenPosition = _ellipse.NearestPointTo(position);
        }

        if (_updatePositionsLikeEft)
        {
            Bullshit.UpdatePositions(_ellipse, _uiSlots, _bullshitProps);
        }

        for (int i = 0; i < _uiSlots.Count; i++)
        {
            var slot = _uiSlots[i];

            if (!slot.IsVisible)
            {
                continue;
            }

            var slotIsEmpty = slot.IsEmpty;

            var position = slot.BoneScreenPosition;

            uint lineColor = colorWhite;

            if (slot.ModClass == EModClass.Master)
            {
                var color = slotIsEmpty ? colorRed : colorBlue;
                lineColor = color;

                drawList.AddCircleFilled(position, _iconRadius, color, circleNumSegments);

                var outerRadius = _iconRadius + 5f;
                drawList.AddCircle(position, outerRadius, colorBlue, circleNumSegments, thickness);
            }
            else if (slot.ModClass == EModClass.Gear)
            {
                lineColor = colorGreen;

                var size = Vector2.one * _iconRadius;

                var rect = new Rect();
                rect.position = position - size;
                rect.size = size * 2f;

                if (slotIsEmpty)
                {
                    drawList.AddRect(
                        rect.min,
                        rect.max,
                        colorGreen,
                        0,
                        ImDrawFlags.Closed,
                        thickness
                    );
                }
                else
                {
                    drawList.AddRectFilled(rect.min, rect.max, colorGreen, 0);
                }
            }
            else if (slot.ModClass == EModClass.Functional)
            {
                lineColor = colorWhite;

                if (slotIsEmpty)
                {
                    drawList.AddCircle(
                        position,
                        _iconRadius,
                        colorWhite,
                        circleNumSegments,
                        thickness
                    );
                }
                else
                {
                    drawList.AddCircleFilled(position, _iconRadius, colorWhite, circleNumSegments);
                }
            }

            drawList.AddLine(slot.BoneScreenPosition, slot.SlotScreenPosition, lineColor, 1f);

            DrawSlotWindow(slot);
        }
    }

    private void DrawSlotWindow(SlotView slot)
    {
        var windowFlags =
            ImGuiWindowFlags.NoDecoration
            | ImGuiWindowFlags.AlwaysAutoResize
            | ImGuiWindowFlags.NoSavedSettings
            | ImGuiWindowFlags.NoNav
            | ImGuiWindowFlags.NoDocking;

        ImGui.SetNextWindowPos(slot.SlotScreenPosition, ImGuiCond.Always);

        var isEmpty = slot.IsEmpty;

        if (ImGui.Begin($"{slot.DisplayId}##SLOT", windowFlags))
        {
            ImGui.TextDisabled($"{slot.SlotName} ({slot.ModClass})");

            ImGui.AlignTextToFramePadding();

            if (ImGui.ArrowButton(slot.DisplayId, slot.IsOpened ? ImGuiDir.Up : ImGuiDir.Down))
            {
                if (!slot.IsOpened)
                {
                    CloseAllSlots();
                }

                slot.IsOpened = !slot.IsOpened;
            }

            ImGui.SameLine();

            if (isEmpty)
            {
                ImGui.Text("None");
            }
            else
            {
                ImGui.Text(slot.SelectedModule.DisplayName);
            }

            if (!isEmpty)
            {
                ImGui.SameLine();

                if (ImGui.Button($"None##{slot.DisplayId}"))
                {
                    ExecuteInNextFrame(() => SlotOnRemoveButtonClicked(slot));
                }
            }

            if (slot.IsOpened)
            {
                DrawSlotWindowModules(slot);
            }

            var hoveredFlags =
                ImGuiHoveredFlags.RootAndChildWindows
                | ImGuiHoveredFlags.AllowWhenBlockedByActiveItem;

            if (ImGui.IsWindowHovered(hoveredFlags))
            {
                _currentSelectedBone = slot.Bone;
            }

            ImGui.End();
        }

        if (slot.ModClass == EModClass.Functional)
        {
            return;
        }

        windowFlags |= ImGuiWindowFlags.NoMouseInputs;

        var position = slot.BoneScreenPosition;
        position.x += _iconRadius * 2f;

        ImGui.SetNextWindowPos(position, ImGuiCond.Always, new Vector2(0f, 0.5f));
        ImGui.SetNextWindowBgAlpha(0.5f);

        if (ImGui.Begin($"{slot.DisplayId}##BONE", windowFlags))
        {
            ImGui.Text(slot.LocalizedSlotName);
        }
    }

    private void DrawSlotWindowModules(SlotView slot)
    {
        var isEmpty = slot.IsEmpty;

        var moduleCount = slot.Modules.Count;

        if (moduleCount == 0)
        {
            return;
        }

        if (moduleCount == 1 && !isEmpty)
        {
            return;
        }

        var maxLineHeight = 200f;
        var lineHeight = ImGui.GetTextLineHeightWithSpacing();

        var scrollOffset = ImGui.GetStyle().ScrollbarSize;

        var height = Mathf.Min(maxLineHeight, lineHeight * 6);
        height = Mathf.Min(height, lineHeight * moduleCount);
        height += scrollOffset;

        ImGui.BeginChild(
            $"##Scroll-{slot.Id}",
            new Vector2(0f, height),
            ImGuiChildFlags.None,
            ImGuiWindowFlags.HorizontalScrollbar | ImGuiWindowFlags.NoSavedSettings
        );

        for (int i = 0; i < moduleCount; i++)
        {
            var module = slot.Modules[i];
            var moduleId = module.Id;

            var isSelected = moduleId == slot.SelectedId;

            if (isSelected)
            {
                ImGui.BeginDisabled();

                ImGui.AlignTextToFramePadding();
                ImGui.Bullet();
            }

            if (ImGui.Button($"{module.DisplayName}##{moduleId}"))
            {
                ExecuteInNextFrame(() => SlotCollectionOnModuleButtonClicked(slot, moduleId));
            }

            if (isSelected)
            {
                ImGui.EndDisabled();
            }

            var isHovered = ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled);

            if (isHovered && !string.IsNullOrEmpty(module.Tooltip))
            {
                ImGui.SetTooltip(module.Tooltip);
            }
        }

        ImGui.EndChild();
    }

    private void CloseAllSlots()
    {
        for (int i = 0; i < _uiSlots.Count; i++)
        {
            _uiSlots[i].IsOpened = false;
        }
    }

    private void RebuildViewSlots()
    {
        _uiSlots.Clear();

        for (int i = 0; i < _myWeapon.Items.Count; i++)
        {
            AddViewSlots(_myWeapon.Items[i]);
        }

        for (int i = 0; i < _uiSlots.Count; i++)
        {
            var slot = _uiSlots[i];

            var part = _myWeapon.Items.Find(x =>
                x.ParentId == slot.ParentId && x.SlotName == slot.SlotName
            );

            if (part != null)
            {
                slot.SelectedId = part.StaticId;
            }
            else
            {
                slot.SelectedId = null;
            }
        }

        UpdateSlotsVisibility();

        UpdateSlotsLanguage();
    }

    private void AddViewSlots(MyWeaponPart part)
    {
        if (!_weaponRepository.TryGetItem(part.StaticId, out var item))
        {
            return;
        }

        var slots = item._props.Slots;

        if (slots == null)
        {
            return;
        }

        if (slots.Length == 0)
        {
            return;
        }

        var instance = _controller.GetBone(part.Id);

        if (instance == null)
        {
            Debug.LogWarning("bone not found");
            return;
        }

        _uiSlots.AddRange(
            slots.Select(x =>
            {
                var modType = EWeaponModType.mod_tactical;

                try
                {
                    modType = (EWeaponModType)Enum.Parse(typeof(EWeaponModType), x._name);
                }
                catch { }

                var slotView = new SlotView
                {
                    Id = x._id,
                    ParentId = part.Id,
                    Bone = UnityTransformUtility.FindChildByNameRecursive(
                        instance.transform,
                        x._name
                    ),
                    IsVisible = true,
                    IsOpened = false,
                    SlotName = x._name,
                    Required = x._required,
                    LocalizedSlotName = "",
                    ModClass = x._required
                        ? EModClass.Master
                        : TarkovUtility.GetSlotModClass(modType),
                    ModType = modType,
                    SelectedId = null,
                    // Dima: dont use just id, rendering issue found in preset "58dffd4586f77408a27629b2"
                    DisplayId = string.Format("{0}.{1}", x._id, part.Id),
                };

                var modules = x._props.filters[0].Filter;

                slotView.Modules = modules
                    .Select(x => new MyEntry { Id = x, DisplayName = "" })
                    .ToList();

                return slotView;
            })
        );
    }

    private void UpdateSlotsVisibility()
    {
        for (int i = 0; i < _uiSlots.Count; i++)
        {
            var slot = _uiSlots[i];
            slot.IsVisible = ModClassIsActive(slot.ModClass);

            if (slot.Bone == null)
            {
                slot.IsVisible = false;
            }
        }
    }

    private void ToggleModClass(EModClass value)
    {
        _modVisibility ^= value;

        UpdateSlotsVisibility();

        UpdateStateOfModClasses();

        _controller.Settings.ModClassBinaryFlags = Convert
            .ToString((int)_modVisibility, 2)
            .PadLeft(3, '0');

        _controller.SaveSettings();
    }

    private void UpdateStateOfModClasses()
    {
        _vitalParts = ModClassIsActive(EModClass.Master);
        _funcMods = ModClassIsActive(EModClass.Functional);
        _gearParts = ModClassIsActive(EModClass.Gear);
    }

    private bool ModClassIsActive(EModClass modClass)
    {
        return (_modVisibility & modClass) > EModClass.None;
    }

    private void UpdateOutlineIfNeeded()
    {
        if (_currentSelectedBone == _previousSelectedBone)
        {
            return;
        }

        if (_currentSelectedBone != null)
        {
            if (_previousSelectedBone != null && _currentSelectedBone != _previousSelectedBone)
            {
                OutlineDeselect(_previousSelectedBone);
            }

            OutlineSelect(_currentSelectedBone);
        }
        else
        {
            OutlineDeselect(_previousSelectedBone);
        }

        _previousSelectedBone = _currentSelectedBone;
    }

    private void OutlineSelect(Transform bone)
    {
        if (_logSelectionEvents)
        {
            Debug.Log("selected", bone);
        }

        ChangeHierarchyLayer(bone, _outlineLayer);
    }

    private void OutlineDeselect(Transform bone)
    {
        if (_logSelectionEvents)
        {
            Debug.Log("deselected", bone);
        }

        ChangeHierarchyLayer(bone, _defaultLayer);
    }

    private void ChangeHierarchyLayer(Transform bone, int layer)
    {
        UnityTransformUtility.IterateHierarchy(bone, (t) => t.gameObject.layer = layer);
    }

    private void SetupModClasses()
    {
        var str = _controller.Settings.ModClassBinaryFlags;

        if (string.IsNullOrEmpty(str))
        {
            _modVisibility = EModClass.All;

            return;
        }

        try
        {
            int number = Convert.ToInt32(str, 2);
            _modVisibility = (EModClass)number;
        }
        catch
        {
            _modVisibility = EModClass.All;
        }
    }

    private void SetupFont()
    {
        var fonts = ImGui.GetIO().Fonts.Fonts;
        var count = fonts.Size;

        _currentFontIndex = -1;
        _fontNames = new string[count];

        for (int i = 0; i < count; i++)
        {
            _fontNames[i] = fonts[i].GetDebugName();
        }

        for (int i = 0; i < count; i++)
        {
            if (_fontNames[i] == _controller.Settings.PreferredFont)
            {
                _currentFontIndex = i;
                break;
            }
        }

        if (_currentFontIndex == -1)
        {
            _currentFontIndex = 0;
        }

        SelectFont();
    }

    private unsafe void SelectFont()
    {
        var io = ImGui.GetIO();
        var font = io.Fonts.Fonts[_currentFontIndex];
        io.NativePtr->FontDefault = font.NativePtr;
    }

    private void SetupLanguage()
    {
        var defaultLanguage = SystemLanguage.English.ToString();
        var preferredLanguage = _controller.Settings.PreferredLanguage;

        _languages = Array.Empty<KeyValuePair<string, string>>();

        if (_controller.LocalizationProvider != null)
        {
            _languages = _controller.LocalizationProvider.GetLanguages();
        }
        _languageNames = _languages.Select(x => x.Value).ToArray();

        _currentLanguageIndex = Array.IndexOf(_languageNames, preferredLanguage);

        if (_currentLanguageIndex == -1)
        {
            var systemLanguage = Application.systemLanguage.ToString();
            _currentLanguageIndex = Array.IndexOf(_languageNames, systemLanguage);
        }

        if (_currentLanguageIndex == -1)
        {
            _currentLanguageIndex = Array.IndexOf(_languageNames, defaultLanguage);
        }

        if (_currentLanguageIndex == -1)
        {
            _currentLanguageIndex = 0;
        }
    }

    private void SetupScreen()
    {
        _availableScreenResolutions = Screen.resolutions.Reverse().ToArray();

        var savedScreenResolution = _controller.Settings.ScreenResolution;

        _currentScreenResolutionIndex = Array.FindIndex(
            _availableScreenResolutions,
            x => x.width == savedScreenResolution.x && x.height == savedScreenResolution.y
        );

        if (_currentScreenResolutionIndex == -1)
        {
            _currentScreenResolutionIndex = 0;
        }

        _screenResolutionNames = _availableScreenResolutions
            .Select(x => string.Format("{0} x {1}", x.width, x.height))
            .ToArray();

        _currentScreenModeIndex = Array.IndexOf(ScreenModes, _controller.Settings.ScreenMode);

        if (_currentScreenModeIndex == -1)
        {
            _currentScreenModeIndex = 0;
        }

        var screenMode = ScreenModes[_currentScreenModeIndex];
        var screenResolution = _availableScreenResolutions[_currentScreenResolutionIndex];

        Screen.SetResolution(screenResolution.width, screenResolution.height, screenMode);

        QualitySettings.vSyncCount = _controller.Settings.VSync ? 1 : 0;

        _graphy.SetActive(_controller.Settings.DisplayAdvancedStats);
    }

    private void UpdateDisplayLanguage()
    {
        var validIndex = _currentLanguageIndex >= 0 && _currentLanguageIndex < _languages.Length;

        var languageKey = validIndex ? _languages[_currentLanguageIndex].Key : "none";
        if (_controller.LocalizationProvider != null)
        {
            _currentLanguageDict = _controller.LocalizationProvider.GetGlobals(languageKey);
        }

        _languageModel.WeaponModding = GetLocalizedText("WEAPON MODDING");
        _languageModel.VitalParts = GetLocalizedText("Vital parts");
        _languageModel.FuncMods = GetLocalizedText("Func mods");
        _languageModel.GearParts = GetLocalizedText("Equipment parts");
        _languageModel.InterfaceLanguage = GetLocalizedText("Interface language:");
        _languageModel.AllWeapons = GetLocalizedText("All weapons");
        _languageModel.WeaponPresets = GetLocalizedText("WEAPON BUILDS");

        _languageModel.ScreenResolution = GetLocalizedText("Screen resolution:");
        _languageModel.VSync = GetLocalizedText("VSync");
        _languageModel.ScreenMode = GetLocalizedText("Fullscreen mode:");

        _screenModeNames = ScreenModes.Select(x => GetLocalizedText(x.ToString())).ToArray();

        UpdateSlotsLanguage();

        UpdateCurrentWeaponLanguage();

        UpdateWeaponTypesLanguage();

        var fmt = "{0} ({1})";

        _languageModel.TabTitleAllWeapons = string.Format(
            fmt,
            _languageModel.AllWeapons,
            _weaponRepository?.WeaponCount ?? -1
        );

        _languageModel.TabTitleWeaponPresets = string.Format(
            fmt,
            _languageModel.WeaponPresets,
            _weaponRepository?.WeaponPresetCount ?? -1
        );

        UpdateListOfCollections(_weaponRoots, WeaponRootDisplayNameSelector);
        UpdateListOfCollections(_weaponPresets, WeaponPresetDisplayNameSelector);
    }

    private void UpdateSlotsLanguage()
    {
        var formatShortName = "{0} ShortName";
        var formatName = "{0} Name";

        for (int i = 0; i < _uiSlots.Count; i++)
        {
            var slot = _uiSlots[i];
            var key = TarkovUtility.GetModSlotName(slot.ModType);

            if (TryGetLocalizedText(key, out var localizedText))
            {
                localizedText = localizedText.ToUpper();
            }
            else
            {
                localizedText = GetLocalizedText(slot.SlotName.ToUpper());
            }

            slot.LocalizedSlotName = localizedText;

            foreach (var module in slot.Modules)
            {
                module.DisplayName = GetLocalizedText(string.Format(formatShortName, module.Id));
                module.Tooltip = GetLocalizedText(string.Format(formatName, module.Id));
            }
        }
    }

    private void UpdateCurrentWeaponLanguage()
    {
        if (_myWeapon == null)
        {
            return;
        }

        var id = _myWeapon.Items[0].StaticId;

        var keyName = string.Format("{0} Name", id);
        var keyShortName = string.Format("{0} ShortName", id);
        var keyDescription = string.Format("{0} Description", id);

        _languageModel.CurrentWeaponName = GetLocalizedText(keyName);
        _languageModel.CurrentWeaponShortName = GetLocalizedText(keyShortName);
        _languageModel.CurrentWeaponDescription = GetLocalizedText(keyDescription);
    }

    private void UpdateWeaponTypesLanguage()
    {
        var dict = new Dictionary<string, string>();

        _languageModel.WeaponTypes = dict;

        if (_weaponRepository == null)
        {
            return;
        }

        foreach (var weaponType in _weaponRepository.WeaponTypes)
        {
            var key = string.Format("{0} Mastering", weaponType);
            dict.Add(weaponType, GetLocalizedText(key));
        }
    }

    private string GetLocalizedText(string key)
    {
        if (_currentLanguageDict != null && _currentLanguageDict.TryGetValue(key, out var text))
        {
            return text;
        }

        return GetUndefinedStr(key);
    }

    private bool TryGetLocalizedText(string key, out string value)
    {
        if (_currentLanguageDict != null && _currentLanguageDict.TryGetValue(key, out value))
        {
            return true;
        }

        value = null;

        return false;
    }

    private static string GetUndefinedStr(string key)
    {
        return string.Format("#[{0}]", key);
    }

    private void AddWeaponsFromRepository()
    {
        if (_weaponRepository == null)
        {
            return;
        }

        _weaponRoots = _weaponRepository
            .WeaponTypes.Select(weaponType =>
            {
                var list = _weaponRepository.GetWeaponList(weaponType);
                var items = list.Select(id => new MyEntry { Id = id }).ToArray();

                var collection = new MyWeaponCollection { WeaponType = weaponType, Items = items };
                return collection;
            })
            .ToList();

        _weaponPresets = _weaponRepository
            .WeaponTypes.Select(weaponType =>
            {
                var list = _weaponRepository.GetWeaponPresetList(weaponType);
                var items = list.Select(id => new MyEntry { Id = id }).ToArray();

                var collection = new MyWeaponCollection { WeaponType = weaponType, Items = items };
                return collection;
            })
            .ToList();
    }

    private void UpdateListOfCollections(
        List<MyWeaponCollection> list,
        Func<string, string> selector
    )
    {
        foreach (var item in list)
        {
            UpdateCollection(item, selector);
        }
    }

    private void UpdateCollection(MyWeaponCollection collection, Func<string, string> selector)
    {
        var labelLocalized = _languageModel.WeaponTypes[collection.WeaponType];
        collection.Label = string.Format("{0} ({1})", labelLocalized, collection.Items.Count);

        foreach (var item in collection.Items)
        {
            item.DisplayName = selector(item.Id);
        }

        if (collection.Items is MyEntry[] array)
        {
            Array.Sort(array, (a, b) => a.DisplayName.CompareTo(b.DisplayName));
        }

        for (int i = 0; i < collection.Items.Count; i++)
        {
            var item = collection.Items[i];
            var num = i + 1;
            item.DisplayName = string.Format("{0}. {1}", num, item.DisplayName);
        }
    }

    private void WeaponRootClickHandler(string id)
    {
        _controller.CreateNewWeapon(id);
    }

    private void WeaponPresetClickHandler(string id)
    {
        var preset = _weaponRepository.GetWeaponPresetById(id);
        _controller.CreateNewWeapon(MyWeaponRepository.ConvertPresetToWeapon(preset));

        Debug.LogFormat("{0}.{1}", preset._id, preset._name);
    }

    private string WeaponRootDisplayNameSelector(string id)
    {
        if (_weaponRepository.TryGetItem(id, out var item))
        {
            var keyName = string.Format("{0} Name", id);
            return GetLocalizedText(keyName);
        }

        return GetUndefinedStr(id);
    }

    private string WeaponPresetDisplayNameSelector(string presetId)
    {
        var preset = _weaponRepository.GetWeaponPresetById(presetId);

        if (preset != null)
        {
            var rootId = preset._items[0]._tpl;
            var keyShortName = string.Format("{0} ShortName", rootId);
            var suffixKey = preset._changeWeaponName ? presetId : suffixKey2;

            var a = GetLocalizedText(keyShortName);
            var b = GetLocalizedText(suffixKey);

            return string.Format("{0} {1}", a, b);
        }

        return GetUndefinedStr(presetId);
    }

    private SlotView _currentSlot = null;
    private string _tempModuleId = null;

    private void SlotOnRemoveButtonClicked(SlotView slot)
    {
        var part = _myWeapon.Items.Find(x =>
            x.SlotName == slot.SlotName && x.ParentId == slot.ParentId
        );

        _currentSlot = slot;

        var childrenModules = _controller.GetChildrensOf(part.Id, true);

        if (childrenModules.Count == 0)
        {
            RemoveModuleFromSlot();
            return;
        }

        var shortName = GetLocalizedText(string.Format("{0} Name", part.StaticId));

        _modalPopup.Text = string.Format(
            TextFormatPopupModalConfirm,
            shortName,
            childrenModules.Count
        );
        _modalPopup.IsActive = true;
        _modalPopup.ConfirmAction = RemoveModuleFromSlot;
    }

    private void RemoveModuleFromSlot()
    {
        _controller.RemoveModuleFromSlot(_currentSlot);
        _controller.UpdateIcon();
        _currentSlot = null;
    }

    private void SlotCollectionOnModuleButtonClicked(SlotView slot, string moduleId)
    {
        _currentSlot = slot;
        _tempModuleId = moduleId;

        var part = _myWeapon.Items.Find(x =>
            x.SlotName == slot.SlotName && x.ParentId == slot.ParentId
        );

        if (part == null)
        {
            ReplaceOrAttachModuleToSlot();
            return;
        }

        var childrenModules = _controller.GetChildrensOf(part.Id, true);

        if (childrenModules.Count == 0)
        {
            ReplaceOrAttachModuleToSlot();
            return;
        }

        var shortName = GetLocalizedText(string.Format("{0} Name", part.StaticId));

        _modalPopup.Text = string.Format(
            TextFormatPopupModalConfirm,
            shortName,
            childrenModules.Count
        );
        _modalPopup.IsActive = true;
        _modalPopup.ConfirmAction = ReplaceOrAttachModuleToSlot;
    }

    private void ReplaceOrAttachModuleToSlot()
    {
        _controller.AttachModuleToSlot(_currentSlot, _tempModuleId);
        _controller.UpdateIcon();
        _currentSlot = null;
        _tempModuleId = null;
    }
}

public class MyWeaponCollection
{
    public string WeaponType;
    public string Label;
    public IReadOnlyList<MyEntry> Items;
}

public class MyEntry
{
    public string Id;
    public string DisplayName;
    public string Tooltip;
}

public class WindowViewLanguageModel
{
    public string WeaponModding;
    public string VitalParts;
    public string FuncMods;
    public string GearParts;

    public string InterfaceLanguage;
    public string ScreenResolution;
    public string VSync;
    public string ScreenMode;

    public string AllWeapons;
    public string WeaponPresets;

    public IReadOnlyDictionary<string, string> WeaponTypes = null;

    public string CurrentWeaponName;
    public string CurrentWeaponShortName;
    public string CurrentWeaponDescription;

    public string TabTitleAllWeapons;
    public string TabTitleWeaponPresets;
}
