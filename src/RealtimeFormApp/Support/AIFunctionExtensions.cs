using System.Text.Json;
using Microsoft.Extensions.AI;
using OpenAI.Realtime;

namespace RealtimeFormApp.Support;

public static class AIFunctionExtensions
{
    /// <summary>
    /// Converts a <see cref="AIFunction"/> into a <see cref="RealtimeFunctionTool"/> so that
    /// it can be used with <see cref="RealtimeClient"/>.
    /// </summary>
    public static RealtimeFunctionTool ToConversationFunctionTool(this AIFunction aiFunction)
    {
        return new RealtimeFunctionTool(aiFunction.Name)
        {
            FunctionDescription = aiFunction.Description,
            FunctionParameters = BinaryData.FromString(aiFunction.JsonSchema.GetRawText()),
        };
    }

    public static async Task<RealtimeItem?> GetFunctionCallOutputAsync(
        this RealtimeServerUpdateResponseFunctionCallArgumentsDone update,
        IReadOnlyList<AIFunction> tools)
    {
        if (!string.IsNullOrEmpty(update.FunctionName)
            && tools.FirstOrDefault(t => t.Name == update.FunctionName) is AIFunction aiFunction)
        {
            try
            {
                var argsJson = update.FunctionArguments?.ToString() ?? "{}";
                var jsonArgs = JsonSerializer.Deserialize<Dictionary<string, object?>>(argsJson)
                               ?? new Dictionary<string, object?>();
                var output = await aiFunction.InvokeAsync(new AIFunctionArguments(jsonArgs));
                return RealtimeItem.CreateFunctionCallOutputItem(update.CallId, output?.ToString() ?? "");
            }
            catch (JsonException)
            {
                return RealtimeItem.CreateFunctionCallOutputItem(update.CallId, "Invalid JSON");
            }
            catch
            {
                return RealtimeItem.CreateFunctionCallOutputItem(update.CallId, "Error calling tool");
            }
        }

        return null;
    }
}
