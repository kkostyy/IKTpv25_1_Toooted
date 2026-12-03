using System.Globalization;

namespace IKTpv25_1_Toooted;

// Toote sisendi kontroll (vormist eraldi, et seda saaks ühiktestidega kontrollida)
public static class ToodeValidaator
{
    public const decimal MaxHind = 99999999m;   // veerg on Precision(10, 2)

    public static bool OnKorrektneNimi(string? nimi) =>
        !string.IsNullOrWhiteSpace(nimi);

    // Kogus peab olema täisarv, 0 või rohkem
    public static bool LoeKogus(string? tekst, out int kogus) =>
        int.TryParse((tekst ?? "").Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out kogus) && kogus >= 0;

    // Hind: lubatud on nii koma kui punkt (2,50 või 2.50)
    public static bool LoeHind(string? tekst, out decimal hind) =>
        decimal.TryParse((tekst ?? "").Trim().Replace(',', '.'), NumberStyles.AllowDecimalPoint,
                         CultureInfo.InvariantCulture, out hind) && hind >= 0 && hind <= MaxHind;
}
