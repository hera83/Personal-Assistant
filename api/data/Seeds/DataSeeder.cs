namespace api.Data.Seeds;

public static class DataSeeder
{
    // Én ISeeder pr. tabel/formål (dbcontext.md regel 12-15). Ingen endnu.
    private static readonly ISeeder[] Seeders = [];

    public static async Task SeedAsync(ApiDbContext context, CancellationToken cancellationToken = default)
    {
        foreach (var seeder in Seeders)
        {
            await seeder.SeedAsync(context, cancellationToken);
        }
    }
}
