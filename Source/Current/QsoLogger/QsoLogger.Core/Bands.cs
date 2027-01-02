namespace QsoLogger.Core;

public static class Bands
{
    // ADIF limits in MHz, up to 23cm.
    private static readonly (decimal Low, decimal High, string Name)[] Plan =
    {
        (0.1357m, 0.1378m, "2190m"), (0.472m, 0.479m, "630m"), (1.8m, 2m, "160m"), (3.5m, 4m, "80m"),
        (5.06m, 5.45m, "60m"), (7m, 7.3m, "40m"), (10.1m, 10.15m, "30m"), (14m, 14.35m, "20m"),
        (18.068m, 18.168m, "17m"), (21m, 21.45m, "15m"), (24.89m, 24.99m, "12m"), (28m, 29.7m, "10m"),
        (50m, 54m, "6m"), (70m, 71m, "4m"), (144m, 148m, "2m"), (420m, 450m, "70cm"), (1240m, 1300m, "23cm")
    };

    public static string? FromMHz(decimal mhz) =>
        Plan.FirstOrDefault(b => mhz >= b.Low && mhz <= b.High).Name;
}
