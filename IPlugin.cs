namespace Batarong_Codebreaker;

public interface IPlugin : IDisposable
{
    string Id { get; }
    string Name { get; }
    string Version { get; }
    void Initialize(System.Windows.Forms.Form host);
}

