using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Microsoft.EntityFrameworkCore.Storage;

namespace Platform.Web.Data;

/// <summary>Memperbarui skema lama dengan mempertahankan riwayat, ID, dan nomor urut berikutnya.</summary>
internal static class MigrasiSkema
{
    private const string PenandaLama = "__PlatformSchema";
    private const string PenandaPembersihan = "HapusTabelV3";
    private const string PenandaPersiapan = "PersiapanSkemaIndonesiaV4";

    internal static Task<bool> AdaTabelAsync(AppDbContext db, string tabel)
    {
        var sql = db.Database.IsSqlite()
            ? "SELECT name AS \"Value\" FROM sqlite_master WHERE type='table' AND name=@p0"
            : DbSeeder.IsMySql(db)
                ? "SELECT TABLE_NAME AS `Value` FROM information_schema.TABLES WHERE TABLE_SCHEMA=DATABASE() AND TABLE_NAME=@p0"
                : "SELECT table_name AS \"Value\" FROM information_schema.tables WHERE table_schema=current_schema() AND table_name=@p0";
        return db.Database.SqlQueryRaw<string>(sql, tabel).AnyAsync();
    }

    internal static Task<bool> PembersihanTertundaAsync(AppDbContext db) =>
        db.Database.SqlQueryRaw<string>("SELECT Nilai AS `Value` FROM __SkemaAplikasi WHERE Kunci=@p0", PenandaPembersihan).AnyAsync();

    internal static async Task JalankanAsync(AppDbContext db)
    {
        var mysql = DbSeeder.IsMySql(db);
        await db.Database.OpenConnectionAsync();
        try
        {
            if (mysql)
            {
                var kunci = await db.Database.SqlQueryRaw<int>("SELECT GET_LOCK(SHA2(CONCAT(DATABASE(), ':sirpas-v4'), 256), 60) AS `Value`").SingleAsync();
                if (kunci != 1) throw new InvalidOperationException("Gagal memperoleh kunci migrasi SIRPAS.");
            }
            await MigrasiTerkunciAsync(db, mysql);
        }
        finally
        {
            try
            {
                if (mysql) await db.Database.ExecuteSqlRawAsync("DO RELEASE_LOCK(SHA2(CONCAT(DATABASE(), ':sirpas-v4'), 256))");
            }
            finally { await db.Database.CloseConnectionAsync(); }
        }
    }

    private static async Task MigrasiTerkunciAsync(AppDbContext db, bool mysql)
    {
        // DDL MySQL melakukan commit implisit. Buat struktur kosong lebih dulu, lalu salin seluruh
        // data dan ganti versi dalam satu transaksi. Penanda pembersihan memungkinkan restart.
        await using var transaksi = mysql ? null : await db.Database.BeginTransactionAsync();
        if (db.Database.IsNpgsql())
            await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(481925413)");

        var model = db.GetService<IDesignTimeModel>().Model;
        var operasi = db.GetService<IMigrationsModelDiffer>().GetDifferences(null, model.GetRelationalModel());
        var tabel = operasi.OfType<CreateTableOperation>().ToArray();
        var namaLama = SkemaIndonesia.Tabel.ToDictionary(p => p.Value, p => p.Key);
        var versi = await DbSeeder.ReadSchemaVersionAsync(db);
        if (versi == 3)
        {
            if (mysql)
            {
                await SiapkanMySqlAsync(db, tabel);
                // Proses V3 sebelumnya mungkin sudah membuat tabel tujuan sebelum terhenti.
                if (await AdaTabelAsync(db, "Penjualan")) await UbahJenisSumberAsync(db);
            }
            var generator = db.GetService<IMigrationsSqlGenerator>();
            foreach (var op in operasi.Where(o => o is CreateTableOperation or CreateIndexOperation or AddForeignKeyOperation))
            {
                if (mysql && await SudahDibuatAsync(db, op)) continue;
                foreach (var cmd in generator.Generate(new[] { op }, model))
                    await db.Database.ExecuteSqlRawAsync(cmd.CommandText);
            }

            await SqlAsync(db, $"CREATE TABLE IF NOT EXISTS {Q(db, DbSeeder.SchemaTable)} ({Q(db, "Kunci")} VARCHAR(40) NOT NULL PRIMARY KEY, {Q(db, "Nilai")} VARCHAR(200) NOT NULL)");
            if (mysql)
            {
                foreach (var t in tabel)
                {
                    var angka = await db.Database.SqlQueryRaw<decimal>(
                        "SELECT CAST(COALESCE(AUTO_INCREMENT,1) AS DECIMAL(20,0)) AS `Value` FROM information_schema.TABLES WHERE TABLE_SCHEMA=DATABASE() AND TABLE_NAME=@p0", namaLama[t.Name]).SingleAsync();
                    if (angka > 1)
                        await SqlAsync(db, $"ALTER TABLE {Q(db, t.Name)} AUTO_INCREMENT = {angka:0}");
                }
            }

            await using var salinan = mysql ? await db.Database.BeginTransactionAsync() : null;
            foreach (var t in tabel)
            {
                var lama = namaLama[t.Name];
                if (db.Database.IsNpgsql()) await SqlAsync(db, $"LOCK TABLE {Q(db, lama)} IN ACCESS EXCLUSIVE MODE");
                var entity = model.GetEntityTypes().Single(e => e.GetTableName() == t.Name);
                await SalinTabelAsync(db, entity, lama, t.Name);
            }

            var referensi = Q(db, "ReferensiSumber");
            var kelompok = Q(db, "KelompokStok");
            var ubahJenis = $"UPDATE {kelompok} SET {referensi} = REPLACE({referensi}, @p0, @p1) WHERE {referensi} = @p0 OR {referensi} LIKE @p2";
            foreach (var (asal, nama) in SkemaIndonesia.ReferensiStok.Terjemahan)
                await db.Database.ExecuteSqlRawAsync(ubahJenis, asal, nama, asal + " #%");

            var tujuan = Q(db, DbSeeder.SchemaTable);
            var k = Q(db, "Key");
            var v = Q(db, "Value");
            await SqlAsync(db, $"INSERT INTO {tujuan} ({Q(db, "Kunci")}, {Q(db, "Nilai")}) " +
                $"SELECT CASE {k} WHEN 'SchemaVersion' THEN 'VersiSkema' WHEN 'CreatedAtUtc' THEN 'DibuatPadaUtc' WHEN 'DemoImagesV1' THEN 'GambarDemoV1' ELSE {k} END, " +
                $"CASE WHEN {k}='SchemaVersion' THEN '{DbSeeder.SchemaVersion}' WHEN {k}='DemoImagesV1' AND {v}='done' THEN 'selesai' ELSE {v} END FROM {Q(db, PenandaLama)} WHERE {k} <> '{PenandaPersiapan}'");
            if (salinan is not null)
            {
                await db.Database.ExecuteSqlRawAsync("INSERT INTO __SkemaAplikasi (Kunci, Nilai) VALUES (@p0, '1')", PenandaPembersihan);
                await salinan.CommitAsync();
            }
        }
        else if (versi == 4)
        {
            await UbahJenisSumberAsync(db);
            var ubahVersi = $"UPDATE {Q(db, DbSeeder.SchemaTable)} SET {Q(db, "Nilai")} = @p0 WHERE {Q(db, "Kunci")} = 'VersiSkema'";
            await db.Database.ExecuteSqlRawAsync(ubahVersi, DbSeeder.SchemaVersion.ToString(CultureInfo.InvariantCulture));
        }
        else if (versi != DbSeeder.SchemaVersion)
            throw new InvalidOperationException($"Versi skema {versi} tidak dapat dimigrasikan.");

        if (versi == 3 || (mysql && await PembersihanTertundaAsync(db)))
        {
            foreach (var t in tabel.Reverse())
                await SqlAsync(db, $"DROP TABLE IF EXISTS {Q(db, namaLama[t.Name])}");
            await SqlAsync(db, $"DROP TABLE IF EXISTS {Q(db, PenandaLama)}");
            if (mysql) await db.Database.ExecuteSqlRawAsync("DELETE FROM __SkemaAplikasi WHERE Kunci=@p0", PenandaPembersihan);
        }
        if (transaksi is not null) await transaksi.CommitAsync();
    }

    private static async Task SiapkanMySqlAsync(AppDbContext db, IEnumerable<CreateTableOperation> tabel)
    {
        var dimulai = await db.Database.SqlQueryRaw<string>(
            "SELECT `Value` FROM __PlatformSchema WHERE `Key`=@p0", PenandaPersiapan).AnyAsync();
        if (dimulai) return;
        foreach (var nama in tabel.Select(t => t.Name).Append(DbSeeder.SchemaTable))
        {
            if (await AdaTabelAsync(db, nama))
                throw new InvalidOperationException($"Tabel tujuan {nama} sudah ada sebelum migrasi dimulai.");
        }
        await db.Database.ExecuteSqlRawAsync("INSERT INTO __PlatformSchema (`Key`, `Value`) VALUES (@p0, '1')", PenandaPersiapan);
    }

    private static Task<bool> SudahDibuatAsync(AppDbContext db, MigrationOperation op) => op switch
    {
        CreateTableOperation t => AdaTabelAsync(db, t.Name),
        CreateIndexOperation i => db.Database.SqlQueryRaw<string>(
            "SELECT INDEX_NAME AS `Value` FROM information_schema.STATISTICS WHERE TABLE_SCHEMA=DATABASE() AND TABLE_NAME=@p0 AND INDEX_NAME=@p1",
            i.Table, i.Name).AnyAsync(),
        AddForeignKeyOperation fk => db.Database.SqlQueryRaw<string>(
            "SELECT CONSTRAINT_NAME AS `Value` FROM information_schema.TABLE_CONSTRAINTS WHERE TABLE_SCHEMA=DATABASE() AND TABLE_NAME=@p0 AND CONSTRAINT_NAME=@p1",
            fk.Table, fk.Name).AnyAsync(),
        _ => throw new ArgumentOutOfRangeException(nameof(op))
    };

    private static async Task UbahJenisSumberAsync(AppDbContext db)
    {
        const string tabel = "Penjualan";
        const string indeksLama = "IX_Penjualan_IdUsaha_SourceType_IdSumber";
        const string indeksBaru = "IX_Penjualan_IdUsaha_JenisSumber_IdSumber";
        var mysql = DbSeeder.IsMySql(db);
        var kolom = await BacaKolomAsync(db, tabel);
        if (kolom.Contains("SourceType") && !kolom.Contains("JenisSumber"))
        {
            await SqlAsync(db, mysql
                ? "ALTER TABLE `Penjualan` CHANGE COLUMN `SourceType` `JenisSumber` VARCHAR(20) NULL"
                : """ALTER TABLE "Penjualan" RENAME COLUMN "SourceType" TO "JenisSumber" """);
        }
        else if (kolom.Contains("SourceType") || !kolom.Contains("JenisSumber"))
        {
            throw new InvalidOperationException("Skema kolom sumber penjualan tidak dikenali.");
        }

        var cekIndeks = db.Database.IsSqlite()
            ? """SELECT name AS "Value" FROM pragma_index_list(@p0) WHERE name=@p1"""
            : mysql
                ? "SELECT INDEX_NAME AS `Value` FROM information_schema.STATISTICS WHERE TABLE_SCHEMA=DATABASE() AND TABLE_NAME=@p0 AND INDEX_NAME=@p1"
                : """SELECT indexname AS "Value" FROM pg_indexes WHERE schemaname=current_schema() AND tablename=@p0 AND indexname=@p1""";
        if (!await db.Database.SqlQueryRaw<string>(cekIndeks, tabel, indeksLama).AnyAsync()) return;

        if (db.Database.IsSqlite())
        {
            await SqlAsync(db, $"""CREATE UNIQUE INDEX "{indeksBaru}" ON "Penjualan" ("IdUsaha", "JenisSumber", "IdSumber")""");
            await SqlAsync(db, $"""DROP INDEX "{indeksLama}" """);
        }
        else if (mysql)
        {
            await SqlAsync(db, $"ALTER TABLE `Penjualan` RENAME INDEX `{indeksLama}` TO `{indeksBaru}`");
        }
        else
        {
            await SqlAsync(db, $"""ALTER INDEX "{indeksLama}" RENAME TO "{indeksBaru}" """);
        }
    }

    private static async Task<HashSet<string>> BacaKolomAsync(AppDbContext db, string tabel)
    {
        var sql = db.Database.IsSqlite()
            ? "SELECT name AS \"Value\" FROM pragma_table_info(@p0)"
            : DbSeeder.IsMySql(db)
                ? "SELECT COLUMN_NAME AS `Value` FROM information_schema.COLUMNS WHERE TABLE_SCHEMA=DATABASE() AND TABLE_NAME=@p0"
                : "SELECT column_name AS \"Value\" FROM information_schema.columns WHERE table_schema=current_schema() AND table_name=@p0";
        return (await db.Database.SqlQueryRaw<string>(sql, tabel).ToListAsync()).ToHashSet(StringComparer.Ordinal);
    }

    private static async Task SalinTabelAsync(AppDbContext db, IEntityType entity, string lama, string baru)
    {
        var sumber = await BacaKolomAsync(db, lama);
        var tujuan = new List<string>();
        var ekspresi = new List<string>();
        var parameter = new List<object>();
        foreach (var p in entity.GetProperties())
        {
            if (p.GetComputedColumnSql() is not null)
            {
                sumber.Remove(p.Name);
                continue;
            }
            if (!sumber.Remove(p.Name))
            {
                if (lama == "Products" && p.Name == "ImagePath") continue; // kolom opsional baru pada sebagian V3
                throw new InvalidOperationException($"Kolom sumber {lama}.{p.Name} tidak ditemukan.");
            }

            tujuan.Add(Q(db, p.GetColumnName()));
            var kolom = Q(db, p.Name);
            var kamus = SkemaIndonesia.Kode(lama, p.Name, p.ClrType);
            if (kamus is null) ekspresi.Add(kolom);
            else
            {
                var pilihan = new List<string>();
                foreach (var (asal, terjemahan) in kamus.Terjemahan)
                {
                    pilihan.Add($"WHEN @p{parameter.Count} THEN @p{parameter.Count + 1}");
                    parameter.Add(asal);
                    parameter.Add(terjemahan);
                }
                ekspresi.Add($"CASE {kolom} {string.Join(" ", pilihan)} ELSE {kolom} END");
            }
        }
        if (sumber.Count > 0)
            throw new InvalidOperationException($"Migrasi dihentikan untuk melindungi kolom tambahan di {lama}: {string.Join(", ", sumber)}.");

        var salin = $"INSERT INTO {Q(db, baru)} ({string.Join(", ", tujuan)}) SELECT {string.Join(", ", ekspresi)} FROM {Q(db, lama)}";
        await db.Database.ExecuteSqlRawAsync(salin, parameter);
        if (await JumlahAsync(db, lama) != await JumlahAsync(db, baru))
            throw new InvalidOperationException($"Jumlah baris {lama} dan {baru} berbeda.");

        if (entity.FindProperty("Id")?.ValueGenerated != ValueGenerated.OnAdd) return;
        if (db.Database.IsSqlite())
        {
            // Pertahankan urutan ID sekalipun baris dengan ID terbesar sudah dihapus.
            await db.Database.ExecuteSqlRawAsync("DELETE FROM sqlite_sequence WHERE name=@p0", baru);
            await db.Database.ExecuteSqlRawAsync("INSERT INTO sqlite_sequence(name,seq) SELECT @p0,seq FROM sqlite_sequence WHERE name=@p1", baru, lama);
        }
        else if (db.Database.IsNpgsql())
        {
            var id = Q(db, "Id");
            var urutan = $"pg_sequence_last_value(pg_get_serial_sequence(@p0, 'Id')::regclass)";
            var pulihkan = $"SELECT setval(pg_get_serial_sequence(@p1, 'Id'), GREATEST({urutan}, MAX({id}), 1), COALESCE({urutan}, MAX({id})) IS NOT NULL) FROM {Q(db, baru)}";
            await db.Database.ExecuteSqlRawAsync(pulihkan, Q(db, lama), Q(db, baru));
        }
    }

    private static Task<long> JumlahAsync(AppDbContext db, string tabel)
    {
        var sql = $"SELECT COUNT(*) AS {Q(db, "Value")} FROM {Q(db, tabel)}";
        return db.Database.SqlQueryRaw<long>(sql).SingleAsync();
    }

    private static string Q(AppDbContext db, string nama) => DbSeeder.QuoteIdentifier(db, nama);
    private static Task SqlAsync(AppDbContext db, string sql) => db.Database.ExecuteSqlRawAsync(sql);
}
