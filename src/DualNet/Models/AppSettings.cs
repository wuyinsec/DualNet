namespace DualNet.Models;

public sealed class AppSettings
{
    public bool RestoreSingleModeOnClose { get; set; }
    public bool StartWithWindows { get; set; }
    public bool ScriptHooksEnabled { get; set; }
    public string BeforeEnableScriptPath { get; set; } = string.Empty;
    public string AfterEnableScriptPath { get; set; } = string.Empty;
    public string AfterCloseScriptPath { get; set; } = string.Empty;
}
