using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;

namespace Implock.Cli;

/// <summary>
/// <c>implock doctor</c>: one markdown report to paste into an issue. It reads the environment and the local machine only,
/// sends nothing anywhere, and prints setting names, never their values.
/// </summary>
internal static class DoctorCommand
{
    private sealed record Check(string Name, bool Ok, string Detail);

    public static int Run(Options options, TextWriter output, TextWriter error) =>
        Run(options, output, Environment.GetEnvironmentVariable, Environment.GetEnvironmentVariable("PATH"), Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));

    internal static int Run(Options options, TextWriter output, Func<string, string?> env, string? path, string? home)
    {
        var report = new StringBuilder();
        var info = typeof(DoctorCommand).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "unknown";
        var plus = info.IndexOf('+', StringComparison.Ordinal);
        var version = plus < 0 ? info : info[..plus];
        var commit = plus < 0 ? "unknown" : info[(plus + 1)..];
        const int ShortCommitLength = 12;
        if (commit.Length > ShortCommitLength)
        {
            commit = commit[..ShortCommitLength];
        }

        var modelFromEnv = !string.IsNullOrWhiteSpace(env(ModelRunner.EnvironmentVariable));
        var effective = modelFromEnv ? env(ModelRunner.EnvironmentVariable)! : ModelRunner.DefaultCommand;
        var words = ModelRunner.Tokenize(effective);

        var checks = new List<Check>
        {
            new("model command is set", words.Count > 0, words.Count > 0 ? "a command is configured" : "the model command is empty"),
            ModelOnPath(words.Count > 0 ? words[0] : string.Empty, path),
            ScratchWritable(),
            ProjectDirectory(options.Positionals.Count > 0 ? options.Positionals[0] : null),
        };

        report.AppendLine("## implock doctor").AppendLine();
        report.AppendLine("### Tool").AppendLine();
        report.AppendLine("- name: implock");
        report.AppendLine(Line("version", version));
        report.AppendLine(Line("commit", commit)).AppendLine();

        report.AppendLine("### Platform").AppendLine();
        report.AppendLine(Line("os", RuntimeInformation.OSDescription));
        report.AppendLine(Line("arch", RuntimeInformation.OSArchitecture.ToString()));
        report.AppendLine(Line("runtime", RuntimeInformation.FrameworkDescription)).AppendLine();

        report.AppendLine("### Configuration").AppendLine();
        report.AppendLine(Line(ModelRunner.EnvironmentVariable, modelFromEnv ? "set" : "not set (default model command is used)")).AppendLine();

        report.AppendLine("### Checks").AppendLine();
        foreach (var check in checks)
        {
            report.AppendLine(Line(check.Name, (check.Ok ? "ok" : "fail") + ": " + check.Detail));
        }

        output.Write(Redactor.Redact(report.ToString(), home));
        return checks.All(c => c.Ok) ? Program.Ok : Program.Findings;
    }

    private static string Line(string name, string value) => string.Create(CultureInfo.InvariantCulture, $"- {name}: {value}");

    private static Check ModelOnPath(string executable, string? path)
    {
        if (executable.Length == 0)
        {
            return new Check("model command can be started", false, "no executable to look for");
        }

        var name = Path.GetFileName(executable);
        if (executable.Contains('/', StringComparison.Ordinal) || executable.Contains('\\', StringComparison.Ordinal))
        {
            return new Check("model command can be started", File.Exists(executable), File.Exists(executable) ? "'" + name + "' exists" : "'" + name + "' not found at the given path");
        }

        var found = (path ?? string.Empty)
            .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
            .Any(dir => File.Exists(Path.Combine(dir, executable)) || (OperatingSystem.IsWindows() && File.Exists(Path.Combine(dir, executable + ".exe"))));
        return new Check("model command can be started", found, found ? "'" + name + "' found on PATH" : "'" + name + "' not found on PATH");
    }

    private static Check ScratchWritable()
    {
        try
        {
            var dir = Directory.CreateTempSubdirectory("implock-doctor-");
            dir.Delete(recursive: true);
            return new Check("temporary directory is writable", true, "a scratch directory could be created");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new Check("temporary directory is writable", false, ex.GetType().Name);
        }
    }

    private static Check ProjectDirectory(string? project)
    {
        var target = project ?? ".";
        if (File.Exists(target) && target.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase))
        {
            return new Check("project can be read", true, "a project file was given");
        }

        if (!Directory.Exists(target))
        {
            return new Check("project can be read", false, "the project directory does not exist");
        }

        var sources = Directory.EnumerateFiles(target, "*.cs", SearchOption.TopDirectoryOnly).Any();
        var hasLock = File.Exists(Path.Combine(target, "implement.lock"));
        return new Check("project can be read", true, (sources ? "C# sources found" : "no C# sources in the directory") + (hasLock ? ", implement.lock present" : ", no implement.lock yet"));
    }
}
