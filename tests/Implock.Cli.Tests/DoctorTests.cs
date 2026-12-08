namespace Implock.Cli.Tests;

public class DoctorTests
{
    private const string FakeToken = "ghp_FAKEFAKEFAKEFAKEFAKE1234567890abcd";
    private const string FakeApiKey = "sk-ant-api03-FAKEFAKEFAKEFAKEFAKEFAKE";
    private const string FakeUrlPassword = "hunter2-not-a-real-password";
    private const string FakeHome = "/home/fake-person";

    private static (int Code, string Out) Run(Func<string, string?> env, string? path, string? project = null)
    {
        using var output = new StringWriter();
        var args = project is null ? Array.Empty<string>() : new[] { project };
        var code = DoctorCommand.Run(Options.Parse(args), output, env, path, FakeHome);
        return (code, output.ToString());
    }

    [Fact]
    public void Prints_the_four_sections_and_exits_0_when_every_check_passes()
    {
        using var project = new TempProject();
        var bin = Path.Combine(project.Directory, "bin");
        Directory.CreateDirectory(bin);
        File.WriteAllText(Path.Combine(bin, "fake-model"), string.Empty);

        var result = Run(name => name == "IMPLOCK_MODEL" ? "fake-model -p" : null, bin, project.Directory);

        Assert.Equal(0, result.Code);
        Assert.Contains("### Tool", result.Out);
        Assert.Contains("- name: implock", result.Out);
        Assert.Contains("### Platform", result.Out);
        Assert.Contains("### Configuration", result.Out);
        Assert.Contains("- IMPLOCK_MODEL: set", result.Out);
        Assert.Contains("### Checks", result.Out);
        Assert.DoesNotContain(": fail", result.Out);
    }

    [Fact]
    public void Exits_1_when_a_check_fails()
    {
        var result = Run(name => name == "IMPLOCK_MODEL" ? "no-such-model-command" : null, string.Empty);

        Assert.Equal(1, result.Code);
        Assert.Contains("model command can be started: fail", result.Out);
    }

    [Fact]
    public void Exits_1_when_the_project_directory_is_missing()
    {
        var result = Run(_ => null, string.Empty, Path.Combine(Path.GetTempPath(), "implock-no-such-dir"));

        Assert.Equal(1, result.Code);
        Assert.Contains("project can be read: fail", result.Out);
    }

    [Fact]
    public void Never_prints_a_planted_secret_from_the_environment_or_the_command()
    {
        var model = $"{FakeHome}/bin/model --api-key {FakeApiKey} --token {FakeToken} --url https://user:{FakeUrlPassword}@models.example.lab/v1 --host 100.64.1.9";
        var result = Run(name => name == "IMPLOCK_MODEL" ? model : name.Contains("TOKEN", StringComparison.Ordinal) ? FakeToken : null, FakeHome + "/bin");

        foreach (var secret in new[] { FakeToken, FakeApiKey, FakeUrlPassword, "FAKEFAKE", "100.64.1.9", "models.example.lab", FakeHome })
        {
            Assert.DoesNotContain(secret, result.Out);
        }

        Assert.Contains("- IMPLOCK_MODEL: set", result.Out);
    }

    [Fact]
    public void Redacts_the_shapes_the_convention_names()
    {
        const string Text = "home /home/fake-person/x, mac /Users/someone/y, https://u:p@example.com/a, ssh 192.168.1.5 10.0.0.7 100.100.1.2, box.ts.net nas.lab, "
            + "ghp_FAKEFAKEFAKEFAKE12 sk-FAKEFAKEFAKEFAKE AKIAFAKEFAKEFAKEFAKE eyJhbGciOiJIUzI1NiJ9.eyJzdWIiOiJ4In0.sig";

        var redacted = Redactor.Redact(Text, "/home/fake-person");

        foreach (var leaked in new[] { "fake-person", "someone", "u:p@", "192.168.1.5", "10.0.0.7", "100.100.1.2", "box.ts.net", "nas.lab", "ghp_", "sk-FAKE", "AKIA", "eyJ" })
        {
            Assert.DoesNotContain(leaked, redacted);
        }

        Assert.Contains("~/x", redacted);
        Assert.Contains("example.com", redacted);
    }

    [Fact]
    public void The_cli_routes_doctor_and_its_help_names_it()
    {
        var help = Cli.Run("--help");
        Assert.Contains("implock doctor", help.Out);
    }
}
