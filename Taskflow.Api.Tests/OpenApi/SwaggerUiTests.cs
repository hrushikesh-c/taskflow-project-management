using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Taskflow.Api.Tests.Infrastructure;

namespace Taskflow.Api.Tests.OpenApi;

public class SwaggerUiTests : IntegrationTestBase
{
    [Test]
    public async Task SwaggerUi_InDevelopment_IsServed()
    {
        using WebApplicationFactory<Program> developmentApi =
            Factory.WithWebHostBuilder(builder => builder.UseEnvironment("Development"));
        using HttpClient client = developmentApi.CreateClient();

        HttpResponseMessage response = await client.GetAsync("/swagger/index.html");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    // The normal client runs as "Testing", which stands for every environment except Development
    [TestCase("/swagger/index.html")]
    [TestCase("/openapi/v1.json")]
    public async Task ApiDocs_OutsideDevelopment_AreNotServed(string url)
    {
        HttpResponseMessage response = await Client.GetAsync(url);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }
}
