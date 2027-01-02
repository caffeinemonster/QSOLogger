using System.Globalization;
using System.Reflection;

namespace QsoLogger.Core;

/// <summary>ADIF name to Qso property. Used by both ADIF and the database.</summary>
internal static class Fields
{
    public static readonly (string Adif, PropertyInfo Prop)[] All =
        ("CALL:Call BAND:Band FREQ:FrequencyMHz MODE:Mode SUBMODE:Submode RST_SENT:RstSent RST_RCVD:RstReceived " +
         "TX_PWR:TxPowerWatts RX_PWR:RxPowerWatts NAME:Name QTH:Qth GRIDSQUARE:GridSquare COUNTRY:Country DXCC:Dxcc " +
         "CQZ:CqZone ITUZ:ItuZone STATION_CALLSIGN:StationCallsign OPERATOR:Operator MY_GRIDSQUARE:MyGridSquare LAT:Lat LON:Lon MY_LAT:MyLat MY_LON:MyLon " +
         "MY_NAME:MyName MY_CITY:MyCity MY_COUNTRY:MyCountry MY_RIG:MyRig MY_ANTENNA:MyAntenna POTA_REF:PotaRef SOTA_REF:SotaRef MY_POTA_REF:MyPotaRef " +
         "MY_SOTA_REF:MySotaRef IOTA:Iota PROP_MODE:PropagationMode SAT_NAME:SatelliteName QSL_SENT:QslSent " +
         "QSL_RCVD:QslReceived LOTW_QSL_SENT:LotwSent LOTW_QSL_RCVD:LotwReceived EQSL_QSL_SENT:EqslSent " +
         "EQSL_QSL_RCVD:EqslReceived CONTEST_ID:ContestId STX:SerialSent SRX:SerialReceived COMMENT:Comment NOTES:Notes")
        .Split(' ')
        .Select(p => p.Split(':'))
        .Select(p => (p[0], typeof(Qso).GetProperty(p[1])!))
        .ToArray();

    public static string? Get(Qso q, PropertyInfo p) =>
        Convert.ToString(p.GetValue(q), CultureInfo.InvariantCulture);

    /// <summary>Returns false if the text does not fit the property type.</summary>
    public static bool Set(Qso q, PropertyInfo p, string text)
    {
        var type = Nullable.GetUnderlyingType(p.PropertyType) ?? p.PropertyType;
        try
        {
            p.SetValue(q, Convert.ChangeType(text, type, CultureInfo.InvariantCulture));
            return true;
        }
        catch (Exception e) when (e is FormatException or OverflowException) { return false; }
    }
}
