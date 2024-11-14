using UnityEngine;

public sealed class Ellipse
{
    public const int RESOLUTION = 30;
    public const float STEP = 360f / RESOLUTION;

    public Vector2 Center;
    public float SemiMajor;
    public float SemiMinor;

    public readonly Vector2[] Points;

    public Ellipse()
    {
        Points = new Vector2[RESOLUTION];
    }

    public void CalculatePoints()
    {
        for (int i = 0; i < Points.Length; i++)
        {
            var angle = i * STEP * Mathf.Deg2Rad;
            Points[i].x = Center.x + Mathf.Sin(angle) * SemiMajor;
            Points[i].y = Center.y + Mathf.Cos(angle) * SemiMinor;
        }
    }

    // https://math.stackexchange.com/questions/475436/2d-point-projection-on-an-ellipse
    public Vector2 Project(Vector2 point)
    {
        var dir = point - Center;
        var angle = Mathf.Atan2(dir.y, dir.x);

        var result = Vector2.zero;

        var a = SemiMajor;
        var b = SemiMinor;
        var cos = Mathf.Cos(angle);
        var sin = Mathf.Sin(angle);
        var k = a * b / Mathf.Sqrt(b * b * cos * cos + a * a * sin * sin);
        result.x = k * cos;
        result.y = k * sin;

        result += Center;
        return result;
    }

    // https://www.geeksforgeeks.org/check-if-a-point-is-inside-outside-or-on-the-ellipse/
    public bool IsPointInside(Vector2 point)
    {
        return (Mathf.Pow(point.x - Center.x, 2) / Mathf.Pow(SemiMajor, 2))
                + (Mathf.Pow(point.y - Center.y, 2) / Mathf.Pow(SemiMinor, 2))
            < 1;
    }

    // https://gist.github.com/JohannesMP/777bdc8e84df6ddfeaa4f0ddb1c7adb3
    public Vector2 NearestPointTo(Vector2 point)
    {
        var p = point - Center;

        float px = Mathf.Abs(p.x);
        float py = Mathf.Abs(p.y);

        float a = SemiMajor;
        float b = SemiMinor;

        float tx = 0.70710678118f;
        float ty = 0.70710678118f;

        float x,
            y,
            ex,
            ey,
            rx,
            ry,
            qx,
            qy,
            r,
            q,
            t = 0;

        for (int i = 0; i < 3; ++i)
        {
            x = a * tx;
            y = b * ty;

            ex = (a * a - b * b) * (tx * tx * tx) / a;
            ey = (b * b - a * a) * (ty * ty * ty) / b;

            rx = x - ex;
            ry = y - ey;

            qx = px - ex;
            qy = py - ey;

            r = Mathf.Sqrt(rx * rx + ry * ry);
            q = Mathf.Sqrt(qy * qy + qx * qx);

            tx = Mathf.Min(1, Mathf.Max(0, (qx * r / q + ex) / a));
            ty = Mathf.Min(1, Mathf.Max(0, (qy * r / q + ey) / b));

            t = Mathf.Sqrt(tx * tx + ty * ty);

            tx /= t;
            ty /= t;
        }

        return new Vector2
        {
            x = a * (p.x < 0 ? -tx : tx) + Center.x,
            y = b * (p.y < 0 ? -ty : ty) + Center.y
        };
    }
}
