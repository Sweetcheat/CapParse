using System.IO;

namespace CapParse.Configuration;

/// <summary>
/// The user-facing text about the settings file, shown inline (never modal)
/// in the main and settings windows. Null means there is nothing to say.
/// </summary>
public static class SettingsNotice
{
    private const string BackupOnSave =
        "Nada foi apagado; ao salvar nas Configurações, uma cópia do arquivo será criada antes.";

    /// <summary>The notice of an edit that started from a file newer than the session's.</summary>
    public const string ReloadedForEdit =
        "O arquivo de configurações mudou desde que o CapParse o carregou. " +
        "Esta janela mostra as configurações do arquivo; salve para usá-las.";

    public static string? ForLoad(SettingsSnapshot file) => file.Status switch
    {
        SettingsLoadStatus.Degraded =>
            $"Parte das configurações não foi reconhecida e está com o valor padrão: {string.Join(", ", file.Ignored)}. " +
            BackupOnSave,
        SettingsLoadStatus.Invalid =>
            "O arquivo de configurações não pôde ser interpretado, e as configurações padrão estão em uso. " +
            BackupOnSave,
        SettingsLoadStatus.UnsupportedVersion =>
            "O arquivo de configurações é de uma versão não suportada do CapParse, e as configurações padrão estão em uso. " +
            BackupOnSave,
        SettingsLoadStatus.Inaccessible =>
            "O arquivo de configurações não pôde ser lido, e as configurações padrão estão em uso. " +
            "Ele não será alterado enquanto não puder ser lido; abra as Configurações para tentar novamente.",
        _ => null
    };

    /// <summary>Both notices, or the one there is.</summary>
    internal static string? Join(string? first, string? second)
        => first is null || second is null ? first ?? second : first + "\n" + second;

    /// <summary>The notice of a save that was refused before anything was applied.</summary>
    public static string ForRefusal(SettingsSaveResult result)
    {
        var refusal = ForRefusal(result.Status);

        // A conflicting file may itself not be fully understood.
        return result.Snapshot is { } found ? Join(refusal, ForLoad(found))! : refusal;
    }

    internal static string ForRefusal(SettingsSaveStatus status) => status switch
    {
        SettingsSaveStatus.Conflict =>
            "Nada foi aplicado: o arquivo de configurações mudou desde que foi carregado. " +
            "As configurações do arquivo foram recarregadas e as suas alterações, mantidas; revise e salve novamente.",
        SettingsSaveStatus.Inaccessible =>
            "Nada foi aplicado: o arquivo de configurações não pôde ser lido e foi preservado. " +
            "As suas alterações continuam na janela de Configurações; tente salvar novamente.",
        SettingsSaveStatus.Busy =>
            "Nada foi aplicado: outra instância do CapParse está salvando as configurações. Tente salvar novamente.",
        SettingsSaveStatus.BackupFailed =>
            "Nada foi aplicado: não foi possível criar a cópia de segurança, e o arquivo de configurações foi preservado. " +
            "As suas alterações continuam na janela de Configurações; tente salvar novamente.",
        _ =>
            "Nada foi aplicado: o arquivo de configurações existente foi preservado. " +
            "Use as Configurações para alterá-lo."
    };

    /// <summary>The notice of a save whose settings are in force.</summary>
    public static string? ForSave(SettingsSaveResult result)
    {
        var backup = result.BackupPath is { } path
            ? $" O conteúdo anterior foi preservado em {Path.GetFileName(path)}."
            : string.Empty;

        return result.Status switch
        {
            SettingsSaveStatus.Saved => backup.Length > 0 ? "Configurações salvas." + backup : null,
            SettingsSaveStatus.Conflict =>
                "As alterações valem apenas para esta sessão: o arquivo de configurações mudou durante a gravação e foi preservado. " +
                "Salve novamente para revisá-las." + backup,
            _ =>
                "As alterações valem apenas para esta sessão: o arquivo de configurações não pôde ser salvo." + backup
        };
    }

    /// <summary>The outcome of choosing the direct mode in the first run.</summary>
    public static string ForFirstRunDirectMode(SettingsApplyResult result) => result.Outcome switch
    {
        SettingsApplyOutcome.Applied =>
            "Modo Direto ativado. Configure pelo menos um atalho em Configurações para começar a usar.",
        SettingsApplyOutcome.SaveFailed =>
            "Modo Direto ativado apenas nesta sessão: a escolha não pôde ser salva. " +
            "Configure pelo menos um atalho em Configurações para começar a usar.",
        SettingsApplyOutcome.Refused =>
            "O Modo Direto não foi ativado: o arquivo de configurações não pôde ser atualizado com segurança. " +
            "Ative-o nas Configurações.",
        _ =>
            "O Modo Direto não foi ativado. " + result.Message
    };

    /// <summary>The notice of the first run's own save.</summary>
    public static string? ForFirstRun(SettingsSaveStatus status) => status switch
    {
        SettingsSaveStatus.Saved => null,
        SettingsSaveStatus.WriteFailed =>
            "O arquivo de configurações não pôde ser criado ou atualizado. As configurações valem apenas para esta sessão.",
        _ =>
            "O arquivo de configurações mudou ou ficou indisponível durante a inicialização e foi preservado. " +
            "Abra as Configurações para carregá-lo."
    };
}
