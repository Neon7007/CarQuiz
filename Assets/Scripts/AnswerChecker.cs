using System.Collections.Generic;
using System.Linq;
using System.Text;

public static class AnswerChecker
{
    public static string Normalize(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        var sb = new StringBuilder();
        foreach (char c in s.ToLowerInvariant())
            if (char.IsLetterOrDigit(c)) sb.Append(c);
        return sb.ToString();
    }

    public static bool IsCorrect(string input, CarData car, bool brandOnly)
    {
        string user = Normalize(input);
        if (user.Length == 0) return false;

        IEnumerable<string> variants = car.acceptedAnswers ?? new string[0];
        if (brandOnly)
        {
            variants = variants
                .Concat(car.acceptedBrandAnswers ?? new string[0])
                .Concat(new[] { car.brand });
        }

        foreach (string variant in variants)
        {
            string correct = Normalize(variant);
            if (correct.Length == 0) continue;
            if (user == correct) return true;
            if (correct.Length >= 6 && Levenshtein(user, correct) <= 1) return true;
        }
        return false;
    }

    static int Levenshtein(string a, string b)
    {
        int[,] d = new int[a.Length + 1, b.Length + 1];
        for (int i = 0; i <= a.Length; i++) d[i, 0] = i;
        for (int j = 0; j <= b.Length; j++) d[0, j] = j;

        for (int i = 1; i <= a.Length; i++)
            for (int j = 1; j <= b.Length; j++)
            {
                int cost = a[i - 1] == b[j - 1] ? 0 : 1;
                d[i, j] = System.Math.Min(
                    System.Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1),
                    d[i - 1, j - 1] + cost);
            }
        return d[a.Length, b.Length];
    }
}
