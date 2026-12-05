using System.Net;
using System.Net.Http.Json;
using Bakery.Catalog;
using Bakery.SharedKernel;
using Microsoft.AspNetCore.Mvc;

namespace Bakery.Api.IntegrationTests;

public sealed class CatalogApiTests(PostgresFixture postgres) : IClassFixture<PostgresFixture>, IDisposable
{
    private static readonly Uri Admin = new("/api/admin/products", UriKind.Relative);
    private static readonly Uri Menu = new("/api/products", UriKind.Relative);
    private readonly ApiHost _api = new(postgres.ConnectionString);
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Owner_adds_bread_with_a_comma_price_and_customers_see_it_on_the_menu()
    {
        var owner = _api.ClientWith(Permissions.AdminCatalog);

        var created = await owner.PostAsJsonAsync(Admin, new ProductInput("Seeded rye", "Sunflower, pumpkin, flax", "4,80", 6, true), Ct);

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var product = await created.Content.ReadFromJsonAsync<ProductDto>(Ct);
        Assert.Equal(480, product!.PriceCents);
        var menu = await _api.CreateClient().GetFromJsonAsync<ProductDto[]>(Menu, Ct);
        Assert.Contains(menu!, p => p.Id == product.Id && p.Name == "Seeded rye");
    }

    [Fact]
    public async Task Hidden_bread_stays_on_the_owners_list_but_leaves_the_menu()
    {
        var owner = _api.ClientWith(Permissions.AdminCatalog);
        var product = await Create(owner, "Stollen", "14.00", onSale: true);

        var hidden = await owner.PutAsJsonAsync(new Uri($"{Admin}/{product.Id}", UriKind.Relative),
            new ProductInput("Stollen", null, "14.00", 2, false), Ct);

        Assert.Equal(HttpStatusCode.OK, hidden.StatusCode);
        var menu = await _api.CreateClient().GetFromJsonAsync<ProductDto[]>(Menu, Ct);
        Assert.DoesNotContain(menu!, p => p.Id == product.Id);
        var list = await owner.GetFromJsonAsync<ProductDto[]>(Admin, Ct);
        Assert.Contains(list!, p => p.Id == product.Id && !p.OnSale);
    }

    [Fact]
    public async Task Owner_edits_name_price_and_limit()
    {
        var owner = _api.ClientWith(Permissions.AdminCatalog);
        var product = await Create(owner, "Baguette", "1.90", onSale: true);

        var response = await owner.PutAsJsonAsync(new Uri($"{Admin}/{product.Id}", UriKind.Relative),
            new ProductInput("Baguette tradition", "Baked through the morning", "2,10", 24, true), Ct);

        var edited = await response.Content.ReadFromJsonAsync<ProductDto>(Ct);
        Assert.Equal(new ProductDto(product.Id, "Baguette tradition", "Baked through the morning", 210, 24, true), edited);
    }

    [Fact]
    public async Task Rejects_invalid_bread_and_says_what_to_fix_per_field()
    {
        var owner = _api.ClientWith(Permissions.AdminCatalog);

        var response = await owner.PostAsJsonAsync(Admin, new ProductInput("  ", null, "4,8O", 0, true), Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(Ct);
        Assert.Equal("catalog.validation", problem!.Extensions["code"]?.ToString());
        Assert.Equal(["maxPerOrder", "name", "price"], problem.Errors.Keys.Order());
    }

    [Fact]
    public async Task Editing_bread_that_does_not_exist_is_not_found()
    {
        var owner = _api.ClientWith(Permissions.AdminCatalog);

        var response = await owner.PutAsJsonAsync(new Uri($"{Admin}/{Guid.NewGuid()}", UriKind.Relative),
            new ProductInput("Rye", null, "4.00", 3, true), Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task The_shop_account_cannot_manage_bread()
    {
        var shop = _api.ClientWith(Permissions.CounterRead, Permissions.CounterWrite);

        var list = await shop.GetAsync(Admin, Ct);
        var create = await shop.PostAsJsonAsync(Admin, new ProductInput("Rye", null, "4.00", 3, true), Ct);

        Assert.Equal(HttpStatusCode.Forbidden, list.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, create.StatusCode);
    }

    [Fact]
    public async Task Owner_puts_hidden_bread_back_on_sale_and_it_returns_to_the_menu()
    {
        var owner = _api.ClientWith(Permissions.AdminCatalog);
        var product = await Create(owner, "Pumpkin loaf", "5.20", onSale: false);

        var response = await owner.PutAsJsonAsync(Item(product.Id), new ProductInput("Pumpkin loaf", null, "5.20", 6, true), Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var menu = await _api.CreateClient().GetFromJsonAsync<ProductDto[]>(Menu, Ct);
        Assert.Contains(menu!, p => p.Id == product.Id);
    }

    [Fact]
    public async Task Owner_opens_one_bread_for_editing()
    {
        var owner = _api.ClientWith(Permissions.AdminCatalog);
        var product = await Create(owner, "Brioche", "3,40", onSale: true);

        var fetched = await owner.GetFromJsonAsync<ProductDto>(Item(product.Id), Ct);

        Assert.Equal(product, fetched);
    }

    [Fact]
    public async Task Opening_bread_that_does_not_exist_is_not_found()
    {
        var owner = _api.ClientWith(Permissions.AdminCatalog);

        var response = await owner.GetAsync(Item(Guid.NewGuid()), Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Rejects_a_name_or_description_over_the_length_limit()
    {
        var owner = _api.ClientWith(Permissions.AdminCatalog);
        var input = new ProductInput(new string('x', CatalogService.NameMaxLength + 1),
            new string('y', CatalogService.DescriptionMaxLength + 1), "4.00", 3, true);

        var response = await owner.PostAsJsonAsync(Admin, input, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(Ct);
        Assert.Equal(["description", "name"], problem!.Errors.Keys.Order());
    }

    [Fact]
    public async Task The_shop_account_cannot_open_or_edit_one_bread()
    {
        var product = await Create(_api.ClientWith(Permissions.AdminCatalog), "Rye", "4.00", onSale: true);
        var shop = _api.ClientWith(Permissions.CounterRead, Permissions.CounterWrite);

        var get = await shop.GetAsync(Item(product.Id), Ct);
        var put = await shop.PutAsJsonAsync(Item(product.Id), new ProductInput("Rye", null, "0.01", 3, true), Ct);

        Assert.Equal(HttpStatusCode.Forbidden, get.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, put.StatusCode);
    }

    [Fact]
    public async Task A_signed_in_caller_without_any_permission_cannot_list_bread()
    {
        var response = await _api.ClientWith().GetAsync(Admin, Ct);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Managing_bread_needs_a_signed_in_owner()
    {
        var response = await _api.CreateClient().PostAsJsonAsync(Admin, new ProductInput("Rye", null, "4.00", 3, true), Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private static Uri Item(Guid id) => new($"{Admin}/{id}", UriKind.Relative);

    private static async Task<ProductDto> Create(HttpClient owner, string name, string price, bool onSale)
    {
        var response = await owner.PostAsJsonAsync(Admin, new ProductInput(name, null, price, 6, onSale), Ct);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<ProductDto>(Ct))!;
    }

    public void Dispose() => _api.Dispose();
}
