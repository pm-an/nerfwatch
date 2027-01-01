using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SlackWater.Infrastructure.Configurations;

internal static class InternalId
{
    private const string Name = "Id";

    /// <summary>A key that only the database knows, for types that have none.</summary>
    public static void HasInternalId<T>(this EntityTypeBuilder<T> builder)
        where T : class
    {
        builder.Property<long>(Name);
        builder.HasKey(Name);
    }
}
