using Amazon.Lambda.APIGatewayEvents;
using Amazon.Lambda.Core;
using System.Text.Json;

[assembly: LambdaSerializer(typeof(Amazon.Lambda.Serialization.SystemTextJson.DefaultLambdaJsonSerializer))]

namespace QrssPlusUpdater.Lambda;

public class Function
{
    public APIGatewayHttpApiV2ProxyResponse FunctionHandler(APIGatewayHttpApiV2ProxyRequest request, ILambdaContext context)
    {
        var response = new
        {
            Request = $"{request.RequestContext.Http.Method} {request.RequestContext.Http.Path}",
            Body = request.Body,
            Timestamp = DateTime.UtcNow,
            Random = Random.Shared.NextDouble(),
        };

        return new APIGatewayHttpApiV2ProxyResponse
        {
            StatusCode = 200,
            Headers = new Dictionary<string, string> { ["Content-Type"] = "text/plain" },
            Body = JsonSerializer.Serialize(response),
        };
    }
}