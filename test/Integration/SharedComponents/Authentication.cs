using System.Net.Http.Headers;
using giraf_core_v2.Auth;
using Microsoft.Extensions.DependencyInjection;

namespace giraf_core_v2.Tests.Integration.SharedComponents;

internal static class Authentication
{
    public static async Task<(HttpClient Client, SeededUser User)> CreateAuthenticatedClientNonCitizenAsync(
        GirafApiFactory factory, int seed)
    {
        // 1. Seed a NonCitizen
        var seededUser = await factory.ArrangeAsync(db =>
            new UserSeeder().SeedAsync(db, seed, new UserOptions(Type: UserType.NonCitizen)));

        // 2. Create a JWT for that user (TokenProvider is scoped)
        using var scope = factory.Services.CreateScope();
        var token = scope.ServiceProvider.GetRequiredService<TokenProvider>().Create(seededUser.User);

        // 3. A client that sends the token on every request
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        return (client, seededUser);
    }
    
    public static async Task<(HttpClient Client, SeededUser User)> CreateAuthenticatedClientCitizenAsync(
        GirafApiFactory factory, int seed)
    {
        // 1. Seed an Organization, a Class in that Organization, and a Citizen in that Class.
        //    A Citizen must belong to an existing Class, and a Class to an existing Organization,
        //    so they are created in that order.
        var seededUser = await factory.ArrangeAsync(async db =>
        {
            var organization = await new OrganizationSeeder().SeedAsync(db, seed);
            var seededClass = await new ClassSeeder().SeedAsync(db, seed, new ClassOptions(OrganizationId: organization.Id));
            return await new UserSeeder().SeedAsync(db, seed, new UserOptions(ClassId: seededClass.Id, Type: UserType.Citizen));
        });

        // 2. Create a JWT for that user (TokenProvider is scoped)
        using var scope = factory.Services.CreateScope();
        var token = scope.ServiceProvider.GetRequiredService<TokenProvider>().Create(seededUser.User);

        // 3. A client that sends the token on every request
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        return (client, seededUser);
    }
}