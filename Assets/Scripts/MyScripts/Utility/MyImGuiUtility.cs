using System.Collections.Generic;
using ImGuiNET;
using UnityEngine;

// https://github.com/ocornut/imgui/issues/1286
// https://github.com/ocornut/imgui/issues/1982

public static class MyImGuiUtility
{
    public static bool DebugRotated = false;

    private static readonly uint ColorRed = ImGui.GetColorU32(new Vector4(255f, 0f, 0f, 255f));
    private static readonly uint ColorGreen = ImGui.GetColorU32(new Vector4(0f, 255f, 0f, 255f));

    private static readonly Stack<int> _stack = new();
    private static float _angle;
    private static Vector2 _pivot;

    public static void BeginRotated(float angleRadians, Vector2 pivot)
    {
        var startIndex = ImGui.GetWindowDrawList().VtxBuffer.Size;
        _stack.Push(startIndex);
        _angle = angleRadians;
        _pivot = pivot;
    }

    public static void EndRotated()
    {
        var startIndex = _stack.Pop();

        var rect = GetRect(startIndex);

        var center = new Vector2(
            Mathf.Lerp(rect.min.x, rect.max.x, _pivot.x),
            Mathf.Lerp(rect.min.y, rect.max.y, _pivot.y)
        );

        float s = Mathf.Sin(_angle);
        float c = Mathf.Cos(_angle);

        var buffer = ImGui.GetWindowDrawList().VtxBuffer;

        for (int i = startIndex; i < buffer.Size; i++)
        {
            buffer[i].pos = ImRotate(buffer[i].pos - center, c, s) + center;
        }

        if (DebugRotated)
        {
            ImGui.GetWindowDrawList().AddRect(rect.min, rect.max, ColorRed);
            ImGui.GetWindowDrawList().AddCircleFilled(center, 2, ColorRed);
        }
    }

    public static void BeginBounds()
    {
        var startIndex = ImGui.GetWindowDrawList().VtxBuffer.Size;
        _stack.Push(startIndex);
    }

    public static void EndBounds()
    {
        var startIndex = _stack.Pop();

        var rect = GetRect(startIndex);

        ImGui.GetForegroundDrawList().AddRect(rect.min, rect.max, ColorGreen);
    }

    private static Rect GetRect(int startIndex)
    {
        var buffer = ImGui.GetWindowDrawList().VtxBuffer;

        if (!(startIndex < buffer.Size))
        {
            // Dima: prevents bad index in certain cases when no geometry created between Begin/End calls
            /*
             * MyImGuiUtility.BeginBounds();
             * MyImGuiUtility.EndBounds();
             */
            return new Rect();
        }

        var min = buffer[startIndex].pos;
        var max = min;

        for (int i = startIndex + 1; i < buffer.Size; i++)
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
