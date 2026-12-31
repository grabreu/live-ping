using System.Text.Json;
using Amazon.Runtime;
using Amazon.SimpleSystemsManagement;
using LivePing.Bot.Infrastructure.Parameters;
using Shouldly;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;

namespace LivePing.Bot.Tests.Integration;

public class SsmParameterStoreTests
{
    [Fact]
    public async Task ReadsTheDecryptedParameterOnce()
    {
        using var server = WireMockServer.Start();

        server
            .Given(Request.Create().WithHeader("X-Amz-Target", "AmazonSSM.GetParameter").UsingPost())
            .RespondWith(Response.Create()
                .WithHeader("Content-Type", "application/x-amz-json-1.1")
                .WithBody("""{"Parameter":{"Name":"/live-ping/test","Type":"SecureString","Value":"s3cr3t"}}"""));

        using var ssm = new AmazonSimpleSystemsManagementClient(
            new BasicAWSCredentials("test", "test"),
            new AmazonSimpleSystemsManagementConfig { ServiceURL = server.Url, AuthenticationRegion = "us-east-2" });

        var store = new SsmParameterStore(ssm);

        var firstValue = await store.GetAsync("/live-ping/test");
        var secondValue = await store.GetAsync("/live-ping/test");

        firstValue.ShouldBe("s3cr3t");
        secondValue.ShouldBe("s3cr3t");

        var request = server.LogEntries.ShouldHaveSingleItem().RequestMessage.ShouldNotBeNull();
        using var body = JsonDocument.Parse(request.Body.ShouldNotBeNull());
        body.RootElement.GetProperty("Name").GetString().ShouldBe("/live-ping/test");
        body.RootElement.GetProperty("WithDecryption").GetBoolean().ShouldBeTrue();
    }
}
