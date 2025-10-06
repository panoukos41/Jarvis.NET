namespace Jarvis.NET.Functions;

public abstract class FunctionBase
{
    public abstract string Name { get; }
    public abstract string Description { get; }
    public abstract object? GetParameters();
    public abstract Task<string> ExecuteAsync(string arguments);
}
