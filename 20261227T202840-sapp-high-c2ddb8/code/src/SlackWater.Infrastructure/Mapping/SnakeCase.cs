using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace SlackWater.Infrastructure.Mapping;

internal static class SnakeCase
{
    public static void UseSnakeCaseColumns(this ModelBuilder modelBuilder)
    {
        foreach (var property in modelBuilder.Model.GetEntityTypes().SelectMany(entity => entity.GetProperties()))
        {
            property.SetColumnName(JsonNamingPolicy.SnakeCaseLower.ConvertName(property.Name));
        }
    }
}
