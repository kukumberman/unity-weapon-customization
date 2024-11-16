using EFT.UI.WeaponModding;
using ImGuiNET;
using UnityEngine;

public class DraggableWeaponPreview : MonoBehaviour
{
    [SerializeField]
    private WeaponPreview _weaponPreview;

    private Vector2 _delta;

    private bool _isDragging = false;
    private Vector2 _lastMousePosition;

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Mouse0))
        {
            _isDragging = true;
            _lastMousePosition = Input.mousePosition;
        }
        else if (Input.GetKeyUp(KeyCode.Mouse0))
        {
            _isDragging = false;
        }

        if (_isDragging)
        {
            if (ImGui.GetIO().WantCaptureMouse)
            {
                return;
            }

            Vector2 currentMousePosition = Input.mousePosition;
            _delta = currentMousePosition - _lastMousePosition;
            _lastMousePosition = currentMousePosition;

            _weaponPreview.Rotate(_delta.x, _delta.y, -30f, 30f);
        }
    }
}
