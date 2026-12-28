namespace Winfy.Startup.Application
{
    /// <summary>Abrir a barra do Winfy junto com o Windows.</summary>
    public interface ILoginStart
    {
        void Set(string program, string arguments);
        void Remove();
    }
}
