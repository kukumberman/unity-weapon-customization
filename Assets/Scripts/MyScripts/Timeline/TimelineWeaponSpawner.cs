using System.Collections.Generic;
using System.Linq;
using EFT.UI.WeaponModding;
using UnityEngine;

public class TimelineWeaponSpawner : MonoBehaviour
{
    [TextArea(20, 30)]
    [SerializeField]
    private string _presetIdsAsMultilineText;

    [SerializeField]
    private TarkovBehaviour _controller;

    [SerializeField]
    private WeaponPreview _weaponPreview;

    [SerializeField]
    private int _startYaw;

    [SerializeField]
    private float _rotationSpeed;

    [SerializeField]
    private bool _autoRotate = false;

    private List<WeaponView> _weapons = new();

    private void OnEnable()
    {
        _controller.OnDataLoaded += Controller_OnDataLoaded;
    }

    private void OnDisable()
    {
        _controller.OnDataLoaded += Controller_OnDataLoaded;
    }

    private void Update()
    {
        if (_autoRotate)
        {
            _weaponPreview.Rotate(_rotationSpeed * Time.deltaTime, 0, 0, 0);
        }
    }

    private void Controller_OnDataLoaded()
    {
        var weaponRepository = _controller.WeaponRepository;

        var lines = _presetIdsAsMultilineText
            .Split("\n")
            .Select(x => x.Trim())
            .Where(x => x.Length > 0)
            .ToArray();

        for (int i = 0; i < lines.Length; i++)
        {
            var line = lines[i];

            var go = new GameObject(line);
            go.transform.SetParent(transform);

            var view = go.AddComponent<WeaponView>();
            _controller.SetupDependencies(view);

            _weapons.Add(view);

            var presetId = ConvertPresetId(line);
            var preset = weaponRepository.GetWeaponPresetById(presetId);
            var weapon = MyWeaponRepository.ConvertPresetToWeapon(preset);

            var item = view.Spawn(weapon);
            item.SetActive(false);
        }

        SetActive(0);
    }

    private static string ConvertPresetId(string id)
    {
        var index = id.IndexOf(".");

        if (index == -1)
        {
            return id;
        }

        return id.Substring(0, index);
    }

    public void SetActive(int index)
    {
        for (int i = 0, length = _weapons.Count; i < length; i++)
        {
            var weaponInstance = _weapons[i].GetRootInstance();
            var active = i == index;
            weaponInstance.SetActive(active);

            if (active)
            {
                _weaponPreview.method_5(weaponInstance, new Vector3(0f, -90f, 0f));
            }
        }
    }

    public void BeginAutoRotaion()
    {
        SetActive(0);

        _weaponPreview.Yaw = _startYaw;
        _autoRotate = true;
    }
}
