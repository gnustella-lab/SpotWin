using SpotWin.Models;

namespace SpotWin.Services;

internal static class SettingsProvider
{
    public static IEnumerable<SearchResult> GetSettings()
    {
        yield return Setting("Configuracoes", "Inicio dos ajustes do Windows", "ms-settings:", "windows settings ajustes sistema");
        yield return Setting("Tela", "Sistema > Tela", "ms-settings:display", "monitor brilho escala resolucao display");
        yield return Setting("Som", "Sistema > Som", "ms-settings:sound", "audio volume microfone speaker");
        yield return Setting("Bluetooth", "Bluetooth e dispositivos", "ms-settings:bluetooth", "dispositivos mouse teclado fone");
        yield return Setting("Rede", "Rede e internet", "ms-settings:network", "wifi ethernet vpn internet");
        yield return Setting("Windows Update", "Atualizacao do Windows", "ms-settings:windowsupdate", "update atualizacao seguranca");
        yield return Setting("Apps instalados", "Aplicativos > Apps instalados", "ms-settings:appsfeatures", "programas desinstalar aplicativos");
        yield return Setting("Armazenamento", "Sistema > Armazenamento", "ms-settings:storagesense", "disco storage limpeza");
        yield return Setting("Energia", "Sistema > Energia e bateria", "ms-settings:powersleep", "bateria suspender energia power");
        yield return Setting("Personalizacao", "Personalizacao", "ms-settings:personalization", "tema papel parede cores");
        yield return Setting("Cores", "Personalizacao > Cores", "ms-settings:colors", "tema claro escuro accent");
        yield return Setting("Barra de tarefas", "Personalizacao > Barra de tarefas", "ms-settings:taskbar", "taskbar tray icones");
        yield return Setting("Privacidade", "Privacidade e seguranca", "ms-settings:privacy", "permissoes camera microfone localizacao");
        yield return Setting("Seguranca do Windows", "Privacidade e seguranca", "ms-settings:windowsdefender", "defender antivirus firewall");
        yield return Setting("Data e hora", "Hora e idioma", "ms-settings:dateandtime", "relogio timezone fuso");
        yield return Setting("Idioma", "Hora e idioma > Idioma e regiao", "ms-settings:regionlanguage", "teclado linguagem regiao");
        yield return Setting("Mouse", "Bluetooth e dispositivos > Mouse", "ms-settings:mousetouchpad", "ponteiro touchpad clique");
        yield return Setting("Teclado", "Hora e idioma > Digitacao", "ms-settings:typing", "digitacao teclado autocorrecao");
        yield return Setting("Impressoras", "Bluetooth e dispositivos > Impressoras", "ms-settings:printers", "printer scanner");
        yield return Setting("Recursos opcionais", "Sistema > Recursos opcionais", "ms-settings:optionalfeatures", "windows features recursos");
    }

    private static SearchResult Setting(string title, string subtitle, string uri, string keywords)
    {
        return new SearchResult(title, subtitle, uri, SearchResultKind.Setting, keywords);
    }
}

