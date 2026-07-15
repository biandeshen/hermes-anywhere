namespace HermesAnywhere.Models;

public sealed record InstallationStatus(
    bool IsInstalled,
    string Root,
    string DesktopVersion,
    string AgentVersion,
    string PythonVersion,
    string State,
    bool UsesSystemDrive);

