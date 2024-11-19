using System;

public static class PrettyStringUtility
{
    private static readonly string[] SizeUnits = { "b", "kB", "MB", "GB", "TB" };

    private static readonly string format = "{0} {1}";

    public static string PrettyBytes(long value)
    {
        if (value == 0)
        {
            return PrettyWithFixed(0, SizeUnits[0]);
        }

        int index = (int)Math.Floor(Math.Log(value) / Math.Log(1024));

        var num = value / Math.Pow(1024, index);

        return PrettyWithFixed(num, SizeUnits[index]);
    }

    private static string PrettyWithFixed(double number, string suffix)
    {
        return string.Format(format, number.ToString("F2"), suffix);
    }
}
