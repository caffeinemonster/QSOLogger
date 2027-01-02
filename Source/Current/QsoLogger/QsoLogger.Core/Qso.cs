using System;
using System.Collections.Generic;

namespace QsoLogger.Core;

/// <summary>One contact. Property names map to ADIF fields.</summary>
public sealed class Qso
{
    // Internal
    public Guid Id { get; init; } = Guid.NewGuid();
    public DateTimeOffset LastModified { get; set; } = DateTimeOffset.UtcNow;

    // Core
    public required string Call { get; set; }
    public required DateTimeOffset StartUtc { get; set; }   // QSO_DATE + TIME_ON
    public DateTimeOffset? EndUtc { get; set; }             // QSO_DATE_OFF + TIME_OFF
    public string? Band { get; set; }                       // e.g. "20m"
    public decimal? FrequencyMHz { get; set; }              // FREQ
    public required string Mode { get; set; }
    public string? Submode { get; set; }

    // Signal
    public string? RstSent { get; set; }
    public string? RstReceived { get; set; }
    public decimal? TxPowerWatts { get; set; }              // TX_PWR
    public decimal? RxPowerWatts { get; set; }              // RX_PWR

    // Contact
    public string? Name { get; set; }
    public string? Qth { get; set; }
    public string? GridSquare { get; set; }
    public string? Country { get; set; }
    public int? Dxcc { get; set; }
    public int? CqZone { get; set; }
    public int? ItuZone { get; set; }

    // Positions in ADIF form, e.g. "N052 35.172". They take priority over grid squares.
    public string? Lat { get; set; }
    public string? Lon { get; set; }
    public string? MyLat { get; set; }
    public string? MyLon { get; set; }

    // Your station
    public string? MyName { get; set; }                     // MY_NAME
    public string? MyCity { get; set; }                     // MY_CITY
    public string? MyCountry { get; set; }                  // MY_COUNTRY
    public string? StationCallsign { get; set; }
    public string? Operator { get; set; }
    public string? MyGridSquare { get; set; }
    public string? MyRig { get; set; }
    public string? MyAntenna { get; set; }

    // Portable and satellite
    public string? PotaRef { get; set; }
    public string? SotaRef { get; set; }
    public string? MyPotaRef { get; set; }
    public string? MySotaRef { get; set; }
    public string? Iota { get; set; }
    public string? PropagationMode { get; set; }            // PROP_MODE
    public string? SatelliteName { get; set; }              // SAT_NAME

    // Confirmations (ADIF status codes such as Y, N, R)
    public string? QslSent { get; set; }
    public string? QslReceived { get; set; }
    public string? LotwSent { get; set; }
    public string? LotwReceived { get; set; }
    public string? EqslSent { get; set; }
    public string? EqslReceived { get; set; }

    // Contest
    public string? ContestId { get; set; }
    public string? SerialSent { get; set; }                 // STX
    public string? SerialReceived { get; set; }             // SRX

    // Text
    public string? Comment { get; set; }
    public string? Notes { get; set; }

    // Any ADIF field not listed above, so imports lose nothing
    public Dictionary<string, string> Extras { get; } =
        new(StringComparer.OrdinalIgnoreCase);
}
