using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SlackWater.Application.Storage;

namespace SlackWater.Infrastructure.Tables;

internal static class DatabaseId
{
    public static void HasDatabaseId<T>(this EntityTypeBuilder<T> builder)
        where T : class
    {
        builder.Property<long>(StorageKeys.Id).UseIdentityAlwaysColumn();
        builder.HasKey(StorageKeys.Id);
    }
}
