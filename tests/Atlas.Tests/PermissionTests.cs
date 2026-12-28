using System.Reflection;
using Atlas.Controllers;
using Atlas.Models.Shared;
using Microsoft.AspNetCore.Authorization;

namespace Atlas.Tests;

public class PermissionTests
{
    // Encargada y trabajadores no quitan ni regresan productos
    [Theory]
    [InlineData(nameof(ProductController.Delete))]
    [InlineData(nameof(ProductController.DeleteConfirmed))]
    [InlineData(nameof(ProductController.Activate))]
    public void Only_the_admin_turns_products_off_or_on(string action)
    {
        var methods = typeof(ProductController).GetMethods().Where(m => m.Name == action);

        Assert.All(methods, m => Assert.Equal(Roles.Administrator, m.GetCustomAttribute<AuthorizeAttribute>()?.Roles));
    }
}
