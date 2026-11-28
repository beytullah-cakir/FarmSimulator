using System;
using System.Collections.Generic;
using System.Globalization;

public static class FormatUtility
{
    private static readonly Dictionary<int, string> secondLabels = new Dictionary<int, string>();

    /// <summary>"12s" bicimi. Her kare cagrilan sayaclar string uretmesin diye onbelleklenir.</summary>
    public static string FormatSeconds(float seconds)
    {
        int whole = (int)Math.Ceiling(Math.Max(0f, seconds));
        if (!secondLabels.TryGetValue(whole, out string label))
        {
            label = whole.ToString(CultureInfo.InvariantCulture) + "s";
            secondLabels[whole] = label;
        }
        return label;
    }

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
