using Microsoft.Extensions.AI;
using OpenAI.Realtime;
using RealtimeFormApp.Support;
using System.Text;
using System.Text.Json;
using System.Text.Json.Schema;

namespace RealtimeFormApp;

public class RealtimeConversationManager<TModel>(
    string modelDescription,
    RealtimeClient realtimeClient,
    Stream micStream,
    Speaker speaker,
    Action<TModel> updateCallback,
    Action<string> addMessage) : IDisposable
{
    RealtimeSessionClient? session;
    string? prevModelJson;

    // Chamar de volta para a camada de UI para atualizar os dados no formulário
    AIFunction[] tools = [AIFunctionFactory.Create((TModel modelData) => updateCallback(modelData), "Save_ModelData")];

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        var jsonSchema = JsonSerializer.Serialize(
            JsonSerializerOptions.Default.GetJsonSchemaAsNode(typeof(TModel), new() { TreatNullObliviousAsNonNullable = true }));

        var sessionOptions = new RealtimeConversationSessionOptions()
        {
            Instructions = $"""
                Você está ajudando a editar um objeto JSON que representa {modelDescription}.
                Este objeto JSON está em conformidade com o seguinte esquema: {jsonSchema}

                Escute o usuário e colete informações dele. Não responda a menos que ele explicitamente
                peça sua opinião; apenas escute.
                Cada vez que ele forneceu informações que podem ser adicionadas ao objeto JSON, adicione-as ao objeto existente,
                e então chame a ferramenta para salvar o objeto atualizado. Não pare de atualizar o objeto JSON.
                Mesmo que você ache que a informação está incorreta, aceite-a - não tente corrigir erros.
                Após cada vez que você chamou a ferramenta de atualização JSON, apenas responda OK.
                """,
            AudioOptions = new RealtimeConversationSessionAudioOptions
            {
                InputAudioOptions = new RealtimeConversationSessionInputAudioOptions
                {
                    TurnDetection = new RealtimeServerVadTurnDetection
                    {
                        DetectionThreshold = 0.4f,
                        SilenceDuration = TimeSpan.FromMilliseconds(500),
                    },
                },
                OutputAudioOptions = new RealtimeConversationSessionOutputAudioOptions
                {
                    Voice = RealtimeVoice.Alloy,
                },
            },
        };

        sessionOptions.OutputModalities.Add(RealtimeOutputModality.Text);

        foreach (var tool in tools)
        {
            sessionOptions.Tools.Add(tool.ToConversationFunctionTool());
        }

        addMessage("Conectando...");
        session = await realtimeClient.StartConversationSessionAsync(
            model: "gpt-realtime-2",
            options: null!,
            cancellationToken);
        await session.ConfigureConversationSessionAsync(sessionOptions, cancellationToken);
        var outputStringBuilder = new StringBuilder();

        await foreach (RealtimeServerUpdate update in session.ReceiveUpdatesAsync(cancellationToken))
        {
            switch (update)
            {
                case RealtimeServerUpdateSessionCreated:
                    addMessage("Conectado");
                    _ = Task.Run(async () => await session.SendInputAudioAsync(micStream, cancellationToken));
                    break;

                case RealtimeServerUpdateInputAudioBufferSpeechStarted:
                    addMessage("Fala iniciada");
                    await speaker.ClearPlaybackAsync(); // Se o usuário interromper, pare de falar
                    break;

                case RealtimeServerUpdateInputAudioBufferSpeechStopped:
                    addMessage("Fala finalizada");
                    break;

                case RealtimeServerUpdateResponseOutputAudioDelta audioDelta:
                    // Chunk de áudio recebido
                    await speaker.EnqueueAsync(audioDelta.Delta?.ToArray());
                    break;

                case RealtimeServerUpdateResponseOutputAudioTranscriptDelta transcriptDelta:
                    outputStringBuilder.Append(transcriptDelta.Delta);
                    break;

                case RealtimeServerUpdateResponseOutputTextDelta textDelta:
                    outputStringBuilder.Append(textDelta.Delta);
                    break;

                case RealtimeServerUpdateResponseDone responseDone:
                    // Acontece quando um "response turn" é finalizado
                    addMessage(outputStringBuilder.ToString());
                    outputStringBuilder.Clear();
                    break;
            }

            await HandleToolCallsAsync(update, tools);
        }
    }

    public void Dispose()
    {
        session?.Dispose();
    }

    // Chamado pela UI quando o usuário edita manualmente o formulário. Isso permite que a IA saiba
    // o estado mais recente caso precise fazer atualizações adicionais.
    public async Task SetModelData(TModel modelData)
    {
        if (session is not null)
        {
            var newJson = JsonSerializer.Serialize(modelData);
            if (newJson != prevModelJson)
            {
                prevModelJson = newJson;
                await session.AddItemAsync(
                    RealtimeItem.CreateUserMessageItem(
                        $"O valor atual de modelData é {newJson}. Ao atualizar isso posteriormente, inclua todos esses mesmos valores se estiverem inalterados (ou serão sobrescritos com nulos)."));
            }
        }
    }

    private async Task HandleToolCallsAsync(RealtimeServerUpdate update, AIFunction[] tools)
    {
        switch (update)
        {
            case RealtimeServerUpdateResponseFunctionCallArgumentsDone fnArgsDone:
                // Se precisamos chamar uma ferramenta para atualizar o modelo, faça isso
                if (!string.IsNullOrEmpty(fnArgsDone.FunctionName)
                    && await fnArgsDone.GetFunctionCallOutputAsync(tools) is { } output)
                {
                    await session!.AddItemAsync(output);
                }
                break;

            case RealtimeServerUpdateResponseDone responseDone:
                // Se adicionamos um ou mais resultados de chamada de função, instruir o modelo a responder a eles
                if (responseDone.Response?.OutputItems is { } items
                    && items.Any(item => item is RealtimeFunctionCallItem))
                {
                    await session!.StartResponseAsync();
                }
                break;
        }
    }
}