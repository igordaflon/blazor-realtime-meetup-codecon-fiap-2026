# blazor-chat-ai-meetup-codecon-fiap-2026

Material apresentado durante o **Meetup Codecon** realizado na **FIAP Rio de Janeiro** em **30/05/2026**.

Esta demonstração apresenta uma aplicação Blazor integrada com IA em tempo real utilizando OpenAI e Azure OpenAI.

## Evento

🔗 **Link do evento:** https://eventos.codecon.dev/eventos/rio-de-janeiro-meetup-codecon-2

📸 **Fotos do evento:**

![Foto 1](./images/foto-01.jpg)
![Foto 2](./images/foto-02.jpg)

## Demonstração

### Demo II — Chat AI App

Aplicação de exemplo utilizando:

- Blazor
- .NET 9
- OpenAI Realtime API
- Azure OpenAI Realtime API
- Captura de áudio via navegador

---

## Pré-requisitos

Você precisará de uma conta **OpenAI** ou **Azure OpenAI** com acesso ao modelo `gpt-realtime-2`.

Certifique-se também de estar utilizando o **.NET 9**:

```bash
dotnet --version
```

---

## Configuração com OpenAI

No arquivo `Program.cs`, descomente as linhas abaixo e comente as linhas equivalentes do Azure OpenAI:

```cs
var openAiClient = new OpenAIClient(
    builder.Configuration["OpenAI:Key"]!);
```

Em seguida, configure sua chave utilizando os User Secrets do .NET:

```bash
dotnet user-secrets set "OpenAI:Key" "SUA_CHAVE_API"
```

---

## Configuração com Azure OpenAI

Primeiramente, realize o deployment do modelo no Azure OpenAI Studio.

> Certifique-se de que o nome do deployment seja exatamente `gpt-realtime-2`.

Caso utilize outro nome, ajuste a seguinte linha em `Program.cs`:

```cs
var realtimeClient = openAiClient.GetRealtimeConversationClient("gpt-realtime-2");
```

Configure o endpoint e a chave de acesso:

```bash
dotnet user-secrets set "AzureOpenAI:Endpoint" "https://SEU-RECURSO.openai.azure.com/"
dotnet user-secrets set "AzureOpenAI:Key" "SUA_CHAVE_API"
```

---

## Executando a aplicação

Execute o projeto através do Visual Studio, VS Code ou terminal:

```bash
dotnet run
```

O navegador será aberto automaticamente em:

```text
http://localhost:5174
```

Quando solicitado, permita o acesso ao microfone.

Após conectar, clique no ícone do microfone e converse com a IA em tempo real para preencher ou alterar os dados do formulário através de comandos de voz.