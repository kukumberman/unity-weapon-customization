using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[Serializable]
public class BullshitParams
{
    public float MagicNumber = 110f;
    public bool DoSpaceOut = true;
}

public static class Bullshit
{
    private static readonly GClass368 gclass368_0 = new GClass368();

    public static void UpdatePositions(Ellipse ellipse, List<SlotView> slots, BullshitParams props)
    {
        float num = ellipse.SemiMajor;
        float num2 = ellipse.SemiMinor;

        var list = new List<KeyValuePair<float, SlotView>>();

        var GClass494_True = true;

        for (int i = 0; i < slots.Count; i++)
        {
            var slot = slots[i];

            if (!slot.IsVisible)
            {
                continue;
            }

            var vector = slot.BoneScreenPosition;

            float angle = smethod_1(
                (
                    GClass494_True
                        ? smethod_0(new Vector2[] { vector }, ellipse.Center, num, num2)
                        : smethod_3(new Vector2[] { vector }, ellipse.Center, num, num2)
                )[0],
                ellipse.Center,
                num,
                num2
            );
            float key = method_9(angle, num, num2);
            list.Add(new KeyValuePair<float, SlotView>(key, slot));
        }

        if (list.Count == 0)
        {
            return;
        }

        list.Sort((a, b) => a.Key.CompareTo(b.Key));

        if (props.DoSpaceOut)
        {
            float length = gclass368_0.GetLength((double)num2, (double)num);
            GClass563.SpaceOut(list, props.MagicNumber, length);
        }

        foreach (var kvp in list)
        {
            kvp.Value.SlotScreenPosition = smethod_2(
                method_10(kvp.Key, num, num2),
                ellipse.Center,
                num,
                num2
            );
        }
    }

    private static Vector2[] smethod_0(Vector2[] points, Vector2 center, float a, float b)
    {
        if (a <= 0f || b <= 0f)
        {
            throw new ArgumentException("Axes of the ellipse must be positive");
        }
        if (a < b)
        {
            throw new ArgumentException(
                "Major axis of the ellipse cannot be smaller than its minor axis"
            );
        }
        int num = points.Length;
        Vector2[] array = new Vector2[num];
        float num2 = a * a;
        float num3 = b * b;
        float num4 = a * b;
        for (int i = 0; i < num; i++)
        {
            float f = Mathf.Atan2(points[i].y - center.y, points[i].x - center.x);
            float num5 = Mathf.Sin(f);
            float num6 = Mathf.Cos(f);
            float num7 = 1f / Mathf.Sqrt(num3 * num6 * num6 + num2 * num5 * num5) * num4;
            array[i].x = num7 * num6;
            array[i].y = num7 * num5;
        }
        for (int j = 0; j < array.Length; j++)
        {
            array[j] += center;
        }
        return array;
    }

    private static Vector2[] smethod_3(Vector2[] points, Vector2 center, float a, float b)
    {
        Class2032 @class = new Class2032();
        @class.center = center;
        if (a <= 0f || b <= 0f)
        {
            throw new ArgumentException("Axes of the ellipse must be positive");
        }
        if (a < b)
        {
            throw new ArgumentException(
                "Major axis of the ellipse cannot be smaller than its minor axis"
            );
        }
        int num = points.Length;
        Vector2[] array = new Vector2[num];
        float num2 = a * a;
        float num3 = b * b;
        float num4 = (a - b) * (a + b);
        float num5 = 1f / num4;
        Vector2[] array2 = points
            .Select(new Func<Vector2, Vector2>(@class.method_0))
            .ToArray<Vector2>();
        for (int i = 0; i < num; i++)
        {
            float num6 = Mathf.Abs(array2[i].x);
            float num7 = Mathf.Abs(array2[i].y);
            float num8 = Mathf.Max(a * num6 - num4, b * num7);
            if (num8 <= 0f && num4 <= 0f)
            {
                array[i].x = 0f;
                array[i].y = b;
            }
            else if (num8 <= 0f)
            {
                array[i].x = num2 * array2[i].x * num5;
                float num9 = a * num6 * num5;
                float num10 = 1f - num9 * num9;
                array[i].y = ((num10 > 0f) ? (b * Mathf.Sqrt(num10)) : 0f);
            }
            else
            {
                for (int j = 1; j < 100; j++)
                {
                    float num11 = 1f / num8;
                    float num12 = 1f / (num8 + num4);
                    float num13 = a * num6 * num12;
                    num13 *= num13;
                    float num14 = b * num7 * num11;
                    num14 *= num14;
                    float num15 = num13 + num14 - 1f;
                    if (num15 <= 0f)
                    {
                        break;
                    }
                    float num16 = -2f * (num13 * num12 + num14 * num11);
                    float num17 = num15 / num16;
                    if (Math.Abs(num8 - (num8 - num17)) < Mathf.Epsilon)
                    {
                        break;
                    }
                    num8 -= num17;
                }
                float num18 = num2 * num6 / (num8 + num4);
                float num19 = num18 / a;
                float num20 = 1f - num19 * num19;
                float num21 = (num20 > 0f) ? (b * Mathf.Sqrt(num20)) : 0f;
                float num22 = num3 * num7 / num8;
                float num23 = num22 / b;
                float num24 = 1f - num23 * num23;
                float num25 = (num24 > 0f) ? (a * Mathf.Sqrt(num24)) : 0f;
                float num26 = (num18 - num6) * (num18 - num6) + (num21 - num7) * (num21 - num7);
                float num27 = (num25 - num6) * (num25 - num6) + (num22 - num7) * (num22 - num7);
                if (num26 < num27)
                {
                    array[i].x = num18;
                    array[i].y = num21;
                }
                else
                {
                    array[i].x = num25;
                    array[i].y = num22;
                }
                if (array2[i].x < 0f)
                {
                    array[i].x = -array[i].x;
                }
                if (array2[i].y < 0f)
                {
                    array[i].y = -array[i].y;
                }
            }
        }
        for (int k = 0; k < array.Length; k++)
        {
            array[k] += @class.center;
        }
        return array;
    }

    private static float smethod_1(Vector2 point, Vector2 center, float a, float b)
    {
        Vector2 vector = point - center;
        return Mathf.Atan2(vector.y * a, vector.x * b);
    }

    private static Vector2 smethod_2(float angle, Vector2 center, float a, float b)
    {
        return new Vector2(Mathf.Cos(angle) * a, Mathf.Sin(angle) * b) + center;
    }

    private static float method_9(float angle, float a, float b)
    {
        return gclass368_0.LengthFromAngle((double)b, (double)a, angle * 57.29578f);
    }

    private static float method_10(float pos, float a, float b)
    {
        return gclass368_0.AngleFromLength(b, a, pos) * 0.017453292f;
    }
}
