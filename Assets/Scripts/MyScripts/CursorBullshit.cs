using UnityEngine;

public class CursorBullshit : MonoBehaviour
{
    [SerializeField]
    private Texture2D _cursorTexture;

    [SerializeField]
    private Vector2 _cursorHotspot;

    private void Start()
    {
        Cursor.SetCursor(_cursorTexture, _cursorHotspot, CursorMode.ForceSoftware);
    }
}
