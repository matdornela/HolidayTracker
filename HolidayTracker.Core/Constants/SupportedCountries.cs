namespace HolidayTracker.Core.Constants;

public static class SupportedCountries
{
    public static readonly HashSet<string> Codes =
    [
        "AD", "AG", "AI", "AL", "AM", "AO", "AR", "AT", "AU", "AW", "AX",
        "BA", "BB", "BD", "BE", "BG", "BJ", "BL", "BM", "BO", "BQ", "BR", "BS", "BW",
        "BY", "BZ", "CA", "CD", "CG", "CH", "CL", "CN", "CO", "CR",
        "CU", "CW", "CY", "CZ", "DE", "DK", "DM", "DO", "EC", "EE", "EG",
        "ES", "FI", "FK", "FO", "FR", "GA", "GB", "GD", "GE", "GF", "GG", "GH",
        "GI", "GL", "GM", "GP", "GR", "GT", "GY", "HK", "HN", "HR",
        "HT", "HU", "ID", "IE", "IM", "IS", "IT", "JE", "JM", "JP",
        "KE", "KH", "KN", "KR", "KY", "KZ", "LC", "LI", "LS", "LT", "LU", "LV",
        "MA", "MC", "MD", "ME", "MF", "MG", "MK", "MN", "MQ", "MS", "MT",
        "MX", "MZ", "NA", "NE", "NG", "NI", "NL", "NO", "NU", "NZ", "PA",
        "PE", "PG", "PH", "PL", "PM", "PN", "PR", "PT", "PW", "PY", "RO", "RS", "RU",
        "SC", "SE", "SG", "SI", "SJ", "SK", "SM", "SR", "SV", "SX",
        "TC", "TN", "TR", "TT", "TV", "UA", "UG", "US", "UY",
        "VA", "VC", "VE", "VG", "VN", "WS", "ZA", "ZW"
    ];

    public static bool IsSupported(string countryCode) =>
        Codes.Contains(countryCode.Trim().ToUpperInvariant());
}
