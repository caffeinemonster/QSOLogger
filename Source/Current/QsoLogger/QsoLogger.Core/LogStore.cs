using System.Globalization;
using System.Text.Json;
using Microsoft.Data.Sqlite;

namespace QsoLogger.Core;

public sealed class LogStore
{
    private readonly string _cs;

    public LogStore(string path)
    {
        _cs = $"Data Source={path}";
        Folder = Path.GetDirectoryName(Path.GetFullPath(path))!;
        Initialise();
    }

    /// <summary>The folder holding the log file.</summary>
    public string Folder { get; }

    // Creates anything missing: tables, new columns and the stock lookup lists.
    private void Initialise()
    {
        using var db = Open();
        var cols = string.Join(", ", Fields.All.Select(f => $"{f.Adif} TEXT"));
        var cmd = db.CreateCommand();
        cmd.CommandText = $"CREATE TABLE IF NOT EXISTS qso (id TEXT PRIMARY KEY, last_modified TEXT, " +
                          $"start_utc TEXT NOT NULL, end_utc TEXT, extras TEXT, {cols})";
        cmd.ExecuteNonQuery();
        AddMissingColumns(db);
        MovePositions(db);
        CreateLookups(db);
        AddAllBands(db);
        AddFrequencies(db);
        AddEquipment(db);
        var settings = db.CreateCommand();
        settings.CommandText = "CREATE TABLE IF NOT EXISTS setting (key TEXT PRIMARY KEY, value TEXT)";
        settings.ExecuteNonQuery();
    }

    /// <summary>Writes a complete, compact copy of the database.</summary>
    public void Backup(string destination)
    {
        if (File.Exists(destination)) File.Delete(destination);
        using var db = Open();
        var cmd = db.CreateCommand();
        cmd.CommandText = "VACUUM INTO $path";
        cmd.Parameters.AddWithValue("$path", destination);
        cmd.ExecuteNonQuery();
    }

    /// <summary>Replaces the log with a backup. The current log is saved first.</summary>
    public string Restore(string source)
    {
        using (var check = new SqliteConnection($"Data Source={source};Mode=ReadOnly;Pooling=False"))
        {
            check.Open();
            var cmd = check.CreateCommand();
            cmd.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE name = 'qso'";
            if ((long)cmd.ExecuteScalar()! == 0) throw new InvalidDataException("That file is not a QSO Logger backup.");
        }
        var backups = Path.Combine(Folder, "backups");
        Directory.CreateDirectory(backups);
        var safety = Path.Combine(backups, $"before-restore-{DateTime.Now:yyyyMMdd-HHmmss}.db");
        Backup(safety);
        SqliteConnection.ClearAllPools();   // let go of the file before overwriting it
        File.Copy(source, Path.Combine(Folder, "log.db"), true);
        Initialise();                       // upgrades a backup from an older version
        return safety;
    }

    /// <summary>One backup per day, keeping the latest seven.</summary>
    public void AutoBackup()
    {
        var backups = Path.Combine(Folder, "backups");
        Directory.CreateDirectory(backups);
        var today = Path.Combine(backups, $"auto-{DateTime.Now:yyyyMMdd}.db");
        if (!File.Exists(today)) Backup(today);
        foreach (var old in Directory.GetFiles(backups, "auto-*.db").OrderByDescending(f => f).Skip(7)) File.Delete(old);
    }

    /// <summary>
    /// Restores stock settings and lists; optionally deletes every contact too.
    /// A dated backup is made first, and its path returned.
    /// </summary>
    public string Reset(bool deleteContacts)
    {
        var backups = Path.Combine(Folder, "backups");
        Directory.CreateDirectory(backups);
        var copy = Path.Combine(backups, $"before-reset-{DateTime.Now:yyyyMMdd-HHmmss}.db");
        Backup(copy);

        using (var db = Open())
        using (var tx = db.BeginTransaction())
        {
            var cmd = db.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = "DELETE FROM setting; DROP TABLE lookup; PRAGMA user_version = 0;" +
                              (deleteContacts ? "DELETE FROM qso;" : "");
            cmd.ExecuteNonQuery();
            tx.Commit();
        }
        Initialise();
        return copy;
    }

    // Earlier versions kept imported positions with the unknown fields: give them their own columns.
    private static void MovePositions(SqliteConnection db)
    {
        foreach (var name in new[] { "LAT", "LON", "MY_LAT", "MY_LON" })
        {
            var cmd = db.CreateCommand();
            cmd.CommandText = $"UPDATE qso SET {name} = json_extract(extras, '$.{name}'), " +
                              $"extras = json_remove(extras, '$.{name}') WHERE json_extract(extras, '$.{name}') IS NOT NULL";
            cmd.ExecuteNonQuery();
        }
    }

    // Upgrades a log made by an earlier version: adds a column for each new field.
    private static void AddMissingColumns(SqliteConnection db)
    {
        var have = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var cmd = db.CreateCommand();
        cmd.CommandText = "SELECT name FROM pragma_table_info('qso')";
        using (var r = cmd.ExecuteReader())
            while (r.Read()) have.Add(r.GetString(0));

        foreach (var (name, _) in Fields.All.Where(f => !have.Contains(f.Adif)))
        {
            var alter = db.CreateCommand();
            alter.CommandText = $"ALTER TABLE qso ADD COLUMN {name} TEXT";
            alter.ExecuteNonQuery();
        }
    }

    // Runs the seeding once, when the lookup table is first created.
    private static void CreateLookups(SqliteConnection db)
    {
        var check = db.CreateCommand();
        check.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE name = 'lookup'";
        if ((long)check.ExecuteScalar()! > 0) return;

        using var tx = db.BeginTransaction();
        var cmd = db.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText =
            "CREATE TABLE lookup (category TEXT, value TEXT COLLATE NOCASE, PRIMARY KEY (category, value));" +
            "INSERT OR IGNORE INTO lookup SELECT 'Callsign', CALL FROM qso WHERE CALL <> '';" +
            "INSERT INTO lookup SELECT 'Mode', column1 FROM (VALUES ('SSB'),('CW'),('FM'),('AM'),('FT8'),('RTTY'));";
        cmd.ExecuteNonQuery();
        tx.Commit();
    }

    // ADIF band list. Runs once per log, so bands you later remove stay removed.
    private static void AddAllBands(SqliteConnection db)
    {
        var check = db.CreateCommand();
        check.CommandText = "PRAGMA user_version";
        if ((long)check.ExecuteScalar()! >= 1) return;

        var bands = ("2190m 630m 560m 160m 80m 60m 40m 30m 20m 17m 15m 12m 10m 8m 6m 5m 4m 2m 1.25m " +
                     "70cm 33cm 23cm 13cm 9cm 6cm 3cm 1.25cm 6mm 4mm 2.5mm 2mm 1mm submm").Split(' ');
        using var tx = db.BeginTransaction();
        var cmd = db.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = "INSERT OR IGNORE INTO lookup VALUES ('Band', $v)";
        var value = cmd.Parameters.Add("$v", SqliteType.Text);
        foreach (var band in bands)
        {
            value.Value = band;
            cmd.ExecuteNonQuery();
        }
        cmd.CommandText = "PRAGMA user_version = 1";
        cmd.ExecuteNonQuery();
        tx.Commit();
    }

    // Common calling, QRP and FT8 frequencies in MHz (UK / Region 1 bias). Runs once per log.
    private static void AddFrequencies(SqliteConnection db)
    {
        var check = db.CreateCommand();
        check.CommandText = "PRAGMA user_version";
        if ((long)check.ExecuteScalar()! >= 2) return;

        var list = ("1.840 3.560 3.573 3.690 5.357 7.030 7.074 7.090 10.136 14.060 14.070 14.074 14.285 " +
                    "18.100 21.060 21.074 24.915 28.060 28.074 29.600 50.150 50.313 70.154 70.200 70.450 " +
                    "144.174 144.300 145.500 432.174 432.200 433.500").Split(' ');
        using var tx = db.BeginTransaction();
        var cmd = db.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = "INSERT OR IGNORE INTO lookup VALUES ('Frequency', $v)";
        var value = cmd.Parameters.Add("$v", SqliteType.Text);
        foreach (var mhz in list)
        {
            value.Value = mhz;
            cmd.ExecuteNonQuery();
        }
        cmd.CommandText = "PRAGMA user_version = 2";
        cmd.ExecuteNonQuery();
        tx.Commit();
    }

    // Fills the rig and antenna lists from contacts already logged. Runs once per log.
    private static void AddEquipment(SqliteConnection db)
    {
        var check = db.CreateCommand();
        check.CommandText = "PRAGMA user_version";
        if ((long)check.ExecuteScalar()! >= 3) return;

        var cmd = db.CreateCommand();
        cmd.CommandText =
            "INSERT OR IGNORE INTO lookup SELECT 'Rig', MY_RIG FROM qso WHERE MY_RIG <> '';" +
            "INSERT OR IGNORE INTO lookup SELECT 'Antenna', MY_ANTENNA FROM qso WHERE MY_ANTENNA <> '';" +
            "PRAGMA user_version = 3;";
        cmd.ExecuteNonQuery();
    }

    // New equipment typed on a contact joins the lists.
    private void Remember(Qso q)
    {
        if (!string.IsNullOrWhiteSpace(q.MyRig)) AddLookup("Rig", q.MyRig);
        if (!string.IsNullOrWhiteSpace(q.MyAntenna)) AddLookup("Antenna", q.MyAntenna);
    }

    // Longest wavelength first; anything unrecognised goes last.
    private static double Metres(string band)
    {
        foreach (var (unit, scale) in new[] { ("mm", 0.001), ("cm", 0.01), ("m", 1.0) })
            if (band.EndsWith(unit, StringComparison.OrdinalIgnoreCase) &&
                double.TryParse(band[..^unit.Length], NumberStyles.Float, CultureInfo.InvariantCulture, out var n))
                return n * scale;
        return band.Equals("submm", StringComparison.OrdinalIgnoreCase) ? 0 : -1;
    }

    public Dictionary<string, string> Settings()
    {
        using var db = Open();
        var cmd = db.CreateCommand();
        cmd.CommandText = "SELECT key, value FROM setting";
        using var r = cmd.ExecuteReader();
        var map = new Dictionary<string, string>();
        while (r.Read()) map[r.GetString(0)] = r.GetString(1);
        return map;
    }

    public void SaveSettings(IReadOnlyDictionary<string, string> values)
    {
        using var db = Open();
        using var tx = db.BeginTransaction();
        foreach (var pair in values)
        {
            var cmd = db.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = "INSERT OR REPLACE INTO setting VALUES ($k, $v)";
            cmd.Parameters.AddWithValue("$k", pair.Key);
            cmd.Parameters.AddWithValue("$v", pair.Value);
            cmd.ExecuteNonQuery();
        }
        tx.Commit();
    }

    public List<string> Lookup(string category)
    {
        using var db = Open();
        var cmd = db.CreateCommand();
        cmd.CommandText = "SELECT value FROM lookup WHERE category = $c ORDER BY value";
        cmd.Parameters.AddWithValue("$c", category);
        using var r = cmd.ExecuteReader();
        var list = new List<string>();
        while (r.Read()) list.Add(r.GetString(0));
        if (category == "Frequency")
            return list.OrderBy(v => decimal.TryParse(v, NumberStyles.Number, CultureInfo.InvariantCulture, out var f) ? f : 0).ToList();
        return category == "Band" ? list.OrderByDescending(Metres).ToList() : list;
    }

    public void AddLookup(string category, string value) =>
        Run("INSERT OR IGNORE INTO lookup VALUES ($c, $v)", category, value);

    public void RemoveLookup(string category, string value) =>
        Run("DELETE FROM lookup WHERE category = $c AND value = $v", category, value);

    /// <summary>Changes the list only, not saved contacts. Renaming onto an existing value merges them.</summary>
    public void RenameLookup(string category, string oldValue, string newValue) =>
        Run("UPDATE OR REPLACE lookup SET value = $n WHERE category = $c AND value = $v", category, oldValue, newValue);

    private void Run(string sql, string category, string value, string? newValue = null)
    {
        using var db = Open();
        var cmd = db.CreateCommand();
        cmd.CommandText = sql;
        cmd.Parameters.AddWithValue("$c", category);
        cmd.Parameters.AddWithValue("$v", value);
        if (newValue is not null) cmd.Parameters.AddWithValue("$n", newValue);
        cmd.ExecuteNonQuery();
    }

    private SqliteConnection Open()
    {
        var db = new SqliteConnection(_cs);
        db.Open();
        return db;
    }

    private static string Key(Qso q) =>
        $"{q.Call}|{q.Band}|{q.Mode}|{q.StartUtc.UtcDateTime:yyyyMMddHHmm}".ToUpperInvariant();

    /// <summary>Adds new contacts, skipping duplicates. Returns the number added.</summary>
    public int Add(IEnumerable<Qso> qsos)
    {
        var batch = qsos.ToList();
        var seen = All().Select(Key).ToHashSet();
        using var db = Open();
        using var tx = db.BeginTransaction();
        var names = new[] { "id", "last_modified", "start_utc", "end_utc", "extras" }
            .Concat(Fields.All.Select(f => f.Adif)).ToArray();
        var added = 0;
        foreach (var q in batch)
        {
            if (!seen.Add(Key(q))) continue;
            var values = new object?[]
            {
                q.Id.ToString(), q.LastModified.ToString("O"), q.StartUtc.ToString("O"),
                q.EndUtc?.ToString("O"), JsonSerializer.Serialize(q.Extras)
            }.Concat(Fields.All.Select(f => (object?)Fields.Get(q, f.Prop))).ToArray();

            var cmd = db.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = $"INSERT OR IGNORE INTO qso ({string.Join(",", names)}) " +
                              $"VALUES ({string.Join(",", names.Select(n => "$" + n))})";
            for (var i = 0; i < names.Length; i++)
                cmd.Parameters.AddWithValue("$" + names[i], values[i] ?? DBNull.Value);
            added += cmd.ExecuteNonQuery();

            var call = db.CreateCommand();
            call.Transaction = tx;
            call.CommandText = "INSERT OR IGNORE INTO lookup VALUES ('Callsign', $v)";
            call.Parameters.AddWithValue("$v", q.Call);
            call.ExecuteNonQuery();
        }
        tx.Commit();
        foreach (var q in batch.DistinctBy(q => (q.MyRig, q.MyAntenna))) Remember(q);
        return added;
    }

    public void Update(Qso q)
    {
        q.LastModified = DateTimeOffset.UtcNow;
        using var db = Open();
        var cmd = db.CreateCommand();
        var sets = new List<string> { "last_modified=$last_modified", "start_utc=$start_utc", "end_utc=$end_utc" };
        cmd.Parameters.AddWithValue("$id", q.Id.ToString());
        cmd.Parameters.AddWithValue("$last_modified", q.LastModified.ToString("O"));
        cmd.Parameters.AddWithValue("$start_utc", q.StartUtc.ToString("O"));
        cmd.Parameters.AddWithValue("$end_utc", (object?)q.EndUtc?.ToString("O") ?? DBNull.Value);
        foreach (var (name, prop) in Fields.All)
        {
            sets.Add($"{name}=${name}");
            cmd.Parameters.AddWithValue("$" + name, (object?)Fields.Get(q, prop) ?? DBNull.Value);
        }
        cmd.CommandText = $"UPDATE qso SET {string.Join(",", sets)} WHERE id=$id";
        cmd.ExecuteNonQuery();
        AddLookup("Callsign", q.Call);
        Remember(q);
    }

    public void Delete(IEnumerable<Guid> ids)
    {
        using var db = Open();
        using var tx = db.BeginTransaction();
        foreach (var id in ids)
        {
            var cmd = db.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = "DELETE FROM qso WHERE id=$id";
            cmd.Parameters.AddWithValue("$id", id.ToString());
            cmd.ExecuteNonQuery();
        }
        tx.Commit();
    }

    public List<Qso> All()
    {
        using var db = Open();
        var cmd = db.CreateCommand();
        cmd.CommandText = "SELECT * FROM qso ORDER BY start_utc DESC";
        using var r = cmd.ExecuteReader();
        var list = new List<Qso>();
        string? S(string col) => r[col] as string;
        DateTimeOffset Time(string s) => DateTimeOffset.Parse(s, CultureInfo.InvariantCulture);

        while (r.Read())
        {
            var q = new Qso
            {
                Id = Guid.Parse(S("id")!),
                Call = S("CALL") ?? "",
                Mode = S("MODE") ?? "",
                StartUtc = Time(S("start_utc")!),
                EndUtc = S("end_utc") is { } end ? Time(end) : null,
                LastModified = Time(S("last_modified")!)
            };
            foreach (var (name, prop) in Fields.All)
                if (S(name) is { Length: > 0 } v) Fields.Set(q, prop, v);
            foreach (var pair in JsonSerializer.Deserialize<Dictionary<string, string>>(S("extras") ?? "{}")!)
                q.Extras[pair.Key] = pair.Value;
            list.Add(q);
        }
        return list;
    }
}
