using Microsoft.Data.Sqlite;

namespace BookStore.Web.Services;

// Lab 5 H: dostęp do bazy gravity bez EF Core – czyste ADO.NET (Microsoft.Data.Sqlite)
public class PublisherReportRepository
{
    private readonly string _connectionString;

    public PublisherReportRepository(IConfiguration cfg) =>
        _connectionString = cfg.GetConnectionString("Gravity")!;

    // H1: raport wydawców – SqliteConnection → SqliteCommand → SqliteDataReader
    public async Task<List<PublisherStats>> GetStatsAsync(string? search, int top)
    {
        // nazwy tabel i kolumn bazy (publisher_name), a nie klas C# (PublisherName)
        const string sql = """
            SELECT p.publisher_id, p.publisher_name, COUNT(b.book_id) AS book_count,
                   MIN(strftime('%Y', b.publication_date)) AS first_year, MAX(strftime('%Y', b.publication_date)) AS last_year,
                   AVG(CAST(b.num_pages AS REAL)) AS avg_pages
            FROM publisher p JOIN book b ON b.publisher_id = p.publisher_id
            WHERE @search IS NULL OR p.publisher_name LIKE '%' || @search || '%'
            GROUP BY p.publisher_id, p.publisher_name
            ORDER BY book_count DESC, p.publisher_name
            LIMIT @top
            """;
        var result = new List<PublisherStats>();

        await using var conn = new SqliteConnection(_connectionString);    // using → Dispose zwraca połączenie do puli
        await conn.OpenAsync();

        await using var cmd = new SqliteCommand(sql, conn);
        cmd.Parameters.Add("@top", SqliteType.Integer).Value = top;        // parametry zamiast sklejania tekstu!
        cmd.Parameters.Add("@search", SqliteType.Text).Value = (object?)search ?? DBNull.Value;

        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())                                   // wiersz po wierszu, tylko do przodu
        {
            result.Add(new PublisherStats(
                reader.GetInt32(0),
                reader.IsDBNull(1) ? "(bez nazwy)" : reader.GetString(1),  // NULL z bazy to DBNull, nie null
                reader.GetInt32(2),
                reader.IsDBNull(3) ? null : reader.GetString(3),           // strftime zwraca tekst
                reader.IsDBNull(4) ? null : reader.GetString(4),
                reader.IsDBNull(5) ? 0 : reader.GetDouble(5)));
        }
        return result;
    }

    // H2: scalenie zdublowanych wydawców w transakcji – albo wszystko, albo nic.
    // fromId – wydawca do usunięcia, toId – wydawca, do którego przechodzą książki. Zwraca liczbę przeniesionych książek.
    public async Task<int> MergePublishersAsync(int fromId, int toId)
    {
        await using var conn = new SqliteConnection(_connectionString);
        await conn.OpenAsync();
        await using var tx = (SqliteTransaction)await conn.BeginTransactionAsync();

        await using var cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.Parameters.AddWithValue("@from", fromId);
        cmd.Parameters.AddWithValue("@to", toId);

        cmd.CommandText = "SELECT COUNT(*) FROM publisher WHERE publisher_id IN (@from, @to)";
        if (Convert.ToInt32(await cmd.ExecuteScalarAsync()) != 2)          // w SQLite COUNT(*) zwraca long
        {
            await tx.RollbackAsync();
            throw new InvalidOperationException("Nie ma takiego wydawcy");
        }

        cmd.CommandText = "UPDATE book SET publisher_id = @to WHERE publisher_id = @from";
        int moved = await cmd.ExecuteNonQueryAsync();

        cmd.CommandText = "DELETE FROM publisher WHERE publisher_id = @from";
        await cmd.ExecuteNonQueryAsync();

        await tx.CommitAsync();                                            // dopiero teraz zmiany są widoczne dla innych połączeń
        return moved;
    }
}

public record PublisherStats(int Id, string Name, int BookCount, string? FirstYear, string? LastYear, double AvgPages);
