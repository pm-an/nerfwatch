using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;

namespace SlackWater.Infrastructure;

internal static partial class SnakeCaseColumns
{
    /// <summary>Names every column as PostgreSQL does, so that queries by hand need no quotes.</summary>
    public static void UseSnakeCaseColumns(this ModelBuilder modelBuilder)
    {
        foreach (var property in modelBuilder.Model.GetEntityTypes().SelectMany(entity => entity.GetProperties()))
        {
            property.SetColumnName(WordStart().Replace(property.Name, "_$0").ToLowerInvariant());
        }
    }

    [GeneratedRegex("(?<!^)[A-Z]")]
    private static partial Regex WordStart();
}
