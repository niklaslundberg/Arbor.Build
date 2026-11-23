using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Arbor.Build.Core.BuildVariables;
using Arbor.Build.Core.Tools.MSBuild;
using Arbor.Build.Core.Tools.NuGet;
using Arbor.FS;
using Arbor.Processing;
using Serilog;
using Serilog.Core;
using Shouldly;
using Xunit;
using Zio;
using Zio.FileSystems;

namespace Arbor.Build.Tests.Unit;

public class MsBuildEnvironmentVerificationTests
{
    private const string ExePath = "/vs/MSBuild/Current/bin/MSBuild.exe";
    private const string ResolverDirectory = "/vs/MSBuild/Current/bin/SdkResolvers/Microsoft.DotNet.MSBuildSdkResolver";

    [Fact(DisplayName = "MSBuild environment verification fails when the .NET SDK resolver is missing")]
    public async Task FailsWhenTheDotNetSdkResolverIsMissing()
    {
        if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            Assert.Skip("test only applicable on Windows");
        }

        using var fileSystem = new MemoryFileSystem();
        fileSystem.CreateDirectory("/vs/MSBuild/Current/bin");

        await using (fileSystem.CreateFile(ExePath))
        {
        }

        var messages = new List<string>();
        ILogger logger = InMemoryLoggerHelper.CreateInMemoryLogger((message, _) => messages.Add(message));

        var tool = new MSBuildEnvironmentVerification(fileSystem);

        var buildVariables = new List<IVariable>
        {
            new BuildVariable(WellKnownVariables.ExternalTools_MSBuild_ExePath, ExePath)
        };

        ExitCode exitCode = await tool.ExecuteAsync(logger, buildVariables, [], CancellationToken.None);

        exitCode.ShouldBe(ExitCode.Failure);

        string allMessages = string.Join(System.Environment.NewLine, messages);

        allMessages.ShouldContain(ExePath);
        allMessages.ShouldContain(ResolverDirectory);
        allMessages.ShouldContain("install the .NET SDK component in that Visual Studio installation");
        allMessages.ShouldContain("set the environment variable Arbor.Build.Tools.External.MSBuild.DotNet.Enabled=true");
    }

    [Fact(DisplayName = "MSBuild environment verification succeeds when the .NET SDK resolver exists")]
    public async Task SucceedsWhenTheDotNetSdkResolverExists()
    {
        if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            Assert.Skip("test only applicable on Windows");
        }

        using var fileSystem = new MemoryFileSystem();
        fileSystem.CreateDirectory(ResolverDirectory);

        await using (fileSystem.CreateFile(ExePath))
        {
        }

        var messages = new List<string>();
        ILogger logger = InMemoryLoggerHelper.CreateInMemoryLogger((message, _) => messages.Add(message));

        var tool = new MSBuildEnvironmentVerification(fileSystem);

        var buildVariables = new List<IVariable>
        {
            new BuildVariable(WellKnownVariables.ExternalTools_MSBuild_ExePath, ExePath)
        };

        ExitCode exitCode = await tool.ExecuteAsync(logger, buildVariables, [], CancellationToken.None);

        exitCode.ShouldBe(ExitCode.Success);
        messages.ShouldNotContain(message => message.Contains(ResolverDirectory));
    }
}
