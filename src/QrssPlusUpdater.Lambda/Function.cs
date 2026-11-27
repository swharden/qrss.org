using Amazon.Lambda.Core;
using System.Text.Json;

[assembly: LambdaSerializer(typeof(Amazon.Lambda.Serialization.SystemTextJson.DefaultLambdaJsonSerializer))]

namespace QrssPlusUpdater.Lambda;

public class Function
{
    public async Task FunctionHandler(JsonElement scheduledEvent, ILambdaContext context)
    {
        await FullRun.Execute();
    }
}
