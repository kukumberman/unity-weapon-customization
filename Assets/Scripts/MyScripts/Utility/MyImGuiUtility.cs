using ImGuiNET;
using UnityEngine;

// https://github.com/ocornut/imgui/issues/1286
// https://github.com/ocornut/imgui/issues/1982

public static class MyImGuiUtility
{
    public static bool Debug = false;

    private static int _startIndex;
    private static float _angle;
    private static Vector2 _pivot;

    public static void BeginRotated(float angleRadians, Vector2 pivot)
    {
        _startIndex = ImGui.GetWindowDrawList().VtxBuffer.Size;
        _angle = angleRadians;
        _pivot = pivot;
    }

    public static void EndRotated()
    {
        var rect = GetRect();

        var center = new Vector2(
            Mathf.Lerp(rect.min.x, rect.max.x, _pivot.x),
            Mathf.Lerp(rect.min.y, rect.max.y, _pivot.y)
        );

        float s = Mathf.Sin(_angle);
        float c = Mathf.Cos(_angle);

        var buffer = ImGui.GetWindowDrawList().VtxBuffer;

        for (int i = _startIndex; i < buffer.Size; i++)
        {
            buffer[i].pos = ImRotate(buffer[i].pos - center, c, s) + center;
        }

        if (Debug)
        {
            var colorRed = ImGui.GetColorU32(new Vector4(255f, 0f, 0f, 255f));

            ImGui.GetWindowDrawList().AddRect(rect.min, rect.max, colorRed);
            ImGui.GetWindowDrawList().AddCircleFilled(center, 2, colorRed);
        }

        _startIndex = -1;
    }

    private static Rect GetRect()
    {
        var buffer = ImGui.GetWindowDrawList().VtxBuffer;

        var min = buffer[_startIndex].pos;
        var max = min;

        for (int i = _startIndex + 1; i < buffer.Size; i++)
        {
            var pos = buffer[i].pos;
            min = Vector2.Min(min, pos);
            max = Vector2.Max(max, pos);
        }

        var size = max - min;

        return new Rect(min, size);
    }

    private static Vector2 ImRotate(Vector2 v, float cos_a, float sin_a)
    {
        return new Vector2(v.x * cos_a - v.y * sin_a, v.x * sin_a + v.y * cos_a);
    }
}
