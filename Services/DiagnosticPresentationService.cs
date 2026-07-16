using HermesAnywhere.Models;

namespace HermesAnywhere.Services;

public sealed record DiagnosticRow(string Icon, string Title, string Detail, string Suggestion, string Color);
public sealed record DiagnosticPresentation(string Summary, string SummaryDetail, string SummaryColor,
    IReadOnlyList<DiagnosticRow> Rows, string ReportText);

public static class DiagnosticPresentationService
{
    public static DiagnosticPresentation Build(DiagnosticReport report, string? language)
    {
        var zh = LocalizationService.Normalize(language) == "zh-CN";
        var rows = report.Checks.Select(check => BuildRow(check, zh)).ToList();
        var failures = report.Checks.Count(check => check.Level == DiagnosticLevel.Fail);
        var warnings = report.Checks.Count(check => check.Level == DiagnosticLevel.Warning);
        var passed = report.Checks.Count - failures - warnings;
        var summary = failures > 0 ? (zh ? "需要处理" : "Action required")
            : warnings > 0 ? (zh ? "可以使用，但有提醒" : "Ready with warnings")
            : (zh ? "便携环境已就绪" : "Portable environment ready");
        var detail = zh
            ? $"通过 {passed} 项，提醒 {warnings} 项，失败 {failures} 项"
            : $"{passed} passed, {warnings} warnings, {failures} failed";
        var color = failures > 0 ? "#FF6B6B" : warnings > 0 ? "#FFC76B" : "#68E0CF";
        var text = FormatReport(report, rows, summary, detail, zh);
        return new(summary, detail, color, rows, text);
    }

    private static DiagnosticRow BuildRow(DiagnosticCheck check, bool zh)
    {
        var title = Title(check.Name, zh);
        var detail = Detail(check, zh);
        var suggestion = Suggestion(check, zh);
        return check.Level switch
        {
            DiagnosticLevel.Pass => new("✓", title, detail, suggestion, "#68E0CF"),
            DiagnosticLevel.Warning => new("!", title, detail, suggestion, "#FFC76B"),
            _ => new("×", title, detail, suggestion, "#FF6B6B")
        };
    }

    private static string Title(string code, bool zh) => (code, zh) switch
    {
        ("InstallStorage", true) => "Hermes 安装位置", ("InstallStorage", false) => "Hermes installation storage",
        ("DataStorage", true) => "个人数据位置", ("DataStorage", false) => "Personal data storage",
        ("CacheStorage", true) => "下载缓存位置", ("CacheStorage", false) => "Download cache storage",
        ("PortableLauncher", true) => "便携启动脚本", ("PortableLauncher", false) => "Portable launcher",
        ("RepairTool", true) => "Python 路径修复工具", ("RepairTool", false) => "Python path repair tool",
        ("PathConfig", true) => "便携路径配置", ("PathConfig", false) => "Portable path configuration",
        ("WebDistExtractor", true) => "Web 界面便携修复工具", ("WebDistExtractor", false) => "Portable web UI repair tool",
        ("WebDistIndex", true) => "Web 界面真实目录", ("WebDistIndex", false) => "Materialized web UI directory",
        ("RelativeLauncher", true) => "相对路径启动集成", ("RelativeLauncher", false) => "Relative-path launcher integration",
        ("ElectronLaunchSafety", true) => "Hermes 启动管道安全", ("ElectronLaunchSafety", false) => "Hermes launch pipe safety",
        ("AgentPython", true) => "Agent 便携 Python", ("AgentPython", false) => "Bundled Agent Python",
        ("VenvPaths", true) => "Python 虚拟环境路径", ("VenvPaths", false) => "Python virtual environment paths",
        ("InstallWritable", true) => "安装目录可写", ("InstallWritable", false) => "Installation directory writable",
        ("DataWritable", true) => "数据目录可写", ("DataWritable", false) => "Data directory writable",
        ("CacheWritable", true) => "缓存目录可写", ("CacheWritable", false) => "Cache directory writable",
        _ => code
    };

    private static string Detail(DiagnosticCheck check, bool zh)
    {
        if (check.Name.EndsWith("Storage", StringComparison.Ordinal))
        {
            var parts = check.Detail.Split('\u001f');
            if (parts.Length == 3)
                return zh ? $"{parts[0]}  ·  {DriveType(parts[1], true)}  ·  剩余 {parts[2]} GiB"
                    : $"{parts[0]}  ·  {DriveType(parts[1], false)}  ·  {parts[2]} GiB free";
        }
        if (check.Name == "RelativeLauncher")
            return check.Level == DiagnosticLevel.Pass
                ? (zh ? "启动器会根据自身位置加载便携路径。" : "The launcher resolves its own location and loads portable paths.")
                : (zh ? "启动脚本没有加载相对路径配置。" : "The launcher does not load the relative-path configuration.");
        if (check.Name == "ElectronLaunchSafety")
            return check.Level == DiagnosticLevel.Pass
                ? (zh ? "Hermes 不会继承即将关闭的控制台输出管道。" : "Hermes does not inherit the launcher's short-lived console pipes.")
                : (zh ? "启动方式可能导致 Electron 出现 EPIPE 错误。" : "The launch method may cause an Electron EPIPE error.");
        if (check.Name == "VenvPaths")
            return check.Level == DiagnosticLevel.Pass
                ? (zh ? "未发现指向旧盘符的绝对路径。" : "No stale absolute bundle path was found.")
                : (zh ? $"发现旧盘符：{check.Detail.Replace("|", "、")}" : $"Old drive roots found: {check.Detail.Replace("|", ", ")}");
        if (check.Name is "PortableLauncher" or "RepairTool" or "PathConfig" or "AgentPython" or "WebDistExtractor" or "WebDistIndex")
            return check.Level == DiagnosticLevel.Pass ? check.Detail : (zh ? $"缺少：{check.Detail}" : $"Missing: {check.Detail}");
        return check.Detail;
    }

    private static string Suggestion(DiagnosticCheck check, bool zh)
    {
        if (check.Level == DiagnosticLevel.Pass) return "";
        if (check.Name.EndsWith("Storage", StringComparison.Ordinal) && check.Level == DiagnosticLevel.Warning)
            return zh ? "建议把该路径改到 U 盘或非系统盘。" : "Move this location to a USB drive or non-system disk.";
        if (check.Name == "VenvPaths")
            return zh ? "点击“修复便携环境”后再重新诊断。" : "Run Repair portable environment, then diagnose again.";
        if (check.Name is "RepairTool" or "PathConfig" or "RelativeLauncher" or "ElectronLaunchSafety" or "WebDistExtractor" or "WebDistIndex")
            return zh ? "请先运行“修复便携环境”。" : "Run Repair portable environment first.";
        return zh ? "请检查路径和文件权限，然后重新诊断。" : "Check the path and permissions, then diagnose again.";
    }

    private static string DriveType(string value, bool zh) => !zh ? value : value switch
    {
        "Removable" => "可移动磁盘", "Fixed" => "本地磁盘", "Network" => "网络磁盘", _ => value
    };

    private static string FormatReport(DiagnosticReport report, IEnumerable<DiagnosticRow> rows,
        string summary, string detail, bool zh)
    {
        var lines = new List<string>
        {
            zh ? "Hermes Anywhere 便携性诊断报告" : "Hermes Anywhere portability report",
            zh ? $"生成时间：{report.CreatedAt:yyyy-MM-dd HH:mm:ss zzz}" : $"Created: {report.CreatedAt:yyyy-MM-dd HH:mm:ss zzz}",
            zh ? $"结论：{summary}（{detail}）" : $"Result: {summary} ({detail})", ""
        };
        foreach (var row in rows)
        {
            lines.Add($"[{row.Icon}] {row.Title}：{row.Detail}");
            if (!string.IsNullOrWhiteSpace(row.Suggestion)) lines.Add(zh ? $"    建议：{row.Suggestion}" : $"    Suggestion: {row.Suggestion}");
        }
        return string.Join(Environment.NewLine, lines);
    }
}
