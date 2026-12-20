using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace ClaimLens.Claims.Api.Data;

/// <summary>
/// Hands out numbers such as "AR-260613-002" (prefix, IST date as yyMMdd, per-day sequence).
/// The counter is bumped with a single atomic MERGE on the caller's connection, so when the caller has an
/// open transaction the increment commits or rolls back with it.
/// </summary>
public class DailyNumberGenerator(ClaimsDbContext db, TimeProvider timeProvider)
{
    private static readonly TimeZoneInfo India = TimeZoneInfo.FindSystemTimeZoneById("Asia/Kolkata");

    public async Task<string> NextAsync(string prefix, CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(timeProvider.GetUtcNow(), India).DateTime);

        var connection = db.Database.GetDbConnection();
        var openedHere = connection.State != System.Data.ConnectionState.Open;
        if (openedHere)
            await connection.OpenAsync(ct);
        try
        {
            await using var command = connection.CreateCommand();
            command.Transaction = db.Database.CurrentTransaction?.GetDbTransaction();
            command.CommandText = """
                MERGE DailyCounters WITH (HOLDLOCK) AS t
                USING (SELECT @prefix AS Prefix, @date AS [Date]) AS s
                    ON t.Prefix = s.Prefix AND t.[Date] = s.[Date]
                WHEN MATCHED THEN UPDATE SET LastValue = t.LastValue + 1
                WHEN NOT MATCHED THEN INSERT (Prefix, [Date], LastValue) VALUES (s.Prefix, s.[Date], 1)
                OUTPUT inserted.LastValue;
                """;

            var p = command.CreateParameter();
            p.ParameterName = "@prefix";
            p.Value = prefix;
            command.Parameters.Add(p);

            var d = command.CreateParameter();
            d.ParameterName = "@date";
            d.DbType = System.Data.DbType.Date;
            d.Value = today.ToDateTime(TimeOnly.MinValue);
            command.Parameters.Add(d);

            var value = Convert.ToInt32(await command.ExecuteScalarAsync(ct), CultureInfo.InvariantCulture);
            return $"{prefix}-{today.ToString("yyMMdd", CultureInfo.InvariantCulture)}-{value:000}";
        }
        finally
        {
            if (openedHere)
                await connection.CloseAsync();
        }
    }
}
