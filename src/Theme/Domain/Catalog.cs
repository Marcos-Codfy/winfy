using System.Collections.Generic;

namespace Winfy.Theme.Domain
{
    /// <summary>Atalhos com o mesmo logo: recebem o mesmo ícone novo.</summary>
    public sealed class AppEntry
    {
        public string id,
            name,
            icon; // icon: PNG original em base64
        public List<string> files = new List<string>();
        public List<StoreApp> store = new List<StoreApp>(); // apps da Loja com este logo
    }

    /// <summary>Tipo de arquivo, identificado pela chave do registro que define o ícone dele.</summary>
    public sealed class FileTypeEntry
    {
        public string key,
            app; // key: ProgID ou ".ext"; app: programa que abre, ou nulo
        public List<string> extensions = new List<string>();
    }

    public sealed class Catalog
    {
        public List<AppEntry> apps;
        public List<FileTypeEntry> types;
        public Dictionary<string, string> logos; // programa que abre -> PNG em base64
    }

    /// <summary>App da Loja que aparece no menu Iniciar.</summary>
    public sealed class StoreApp
    {
        public string aumid,
            name; // aumid: identidade do app no Windows
    }
}
