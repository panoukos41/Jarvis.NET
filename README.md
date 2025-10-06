# Jarvis.NET

A sophisticated AI assistant inspired by Tony Stark's JARVIS, built with .NET 9 and powered by OpenAI's GPT models. Features real-time function calling, a sleek Iron Man-themed web interface, and JARVIS's characteristic personality.

![Example conversation with Jarvis](img/conversation.png)

## Features

- **AI Assistant with Personality**: Responds with JARVIS's sophisticated British wit
- **Real-time Function Calling**: Weather, cryptocurrency prices, and news integration
- **Modern Blazor Interface**: Iron Man-themed chat UI
- **Extensible Architecture**: Easy to add new AI functions

## Quick Start

```powershell
# Configure OpenAI API key
cd src/Jarvis.NET.Web && dotnet user-secrets set "OpenAi:ApiKey" "your-api-key"

# Build and run
dotnet run
```

Application runs at `https://localhost:8001`

## Project Structure

- **`src/Jarvis.NET/Functions/`** - Add new AI functions here
- **`src/Jarvis.NET/Services/AssistantService.cs`** - Core AI logic
- **`src/Jarvis.NET.Web/`** - Blazor web application

## Adding New Functions

Create a class inheriting from `FunctionBase` in the `Functions` folder:

```csharp
public class MyFunction : FunctionBase
{
    public override string Name => "my_function";
    public override string Description => "What this function does";
    
    public override object? GetParameters() { /* JSON schema */ }
    public override async Task<string> ExecuteAsync(string arguments) { /* Logic */ }
}
```

Register it in `ServiceCollectionExtensions.cs`.

## Technologies

- .NET 9, Blazor Server, OpenAI GPT-4o-mini
- Clean architecture with dependency injection
- Secure configuration with User Secrets

## AI Training Project

This project was developed as part of AI training, demonstrating advanced prompt engineering, real-time function calling, and modern .NET development patterns.
