using System;
using System.Globalization;

public static class FormatUtility
{
    public static string FormatNumber(int value)
    {
        bool isNegative = value < 0;
        long num = Math.Abs((long)value);
        string result = "";

        if (num >= 1000000000)
            result = (num / 100000000 / 10m).ToString("0.#", CultureInfo.InvariantCulture) + "B";
        else if (num >= 1000000)
            result = (num / 100000 / 10m).ToString("0.#", CultureInfo.InvariantCulture) + "M";
        else if (num >= 1000)
            result = (num / 100 / 10m).ToString("0.#", CultureInfo.InvariantCulture) + "K";
        else
            result = num.ToString(CultureInfo.InvariantCulture);

        return isNegative ? "-" + result : result;
    }
}
