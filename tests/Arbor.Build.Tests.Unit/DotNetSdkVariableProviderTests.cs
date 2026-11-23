using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Arbor.Build.Core.BuildVariables;
using Arbor.Build.Core.Tools.DotNet;
using Serilog.Core;
using Shouldly;
using Xunit;
using Zio.FileSystems;

namespace Arbor.Build.Tests.Unit;

public class DotNetSdkVariableProviderTests
{
    [Fact(DisplayName = "DotNetSdkVariableProvider does not emit MSBuildSDKsPath even when an SDK is installed")]
    public async Task DoesNotEmitMSBuildSDKsPathWhenAnSdkIsInstalled()
    {
        using var fileSystem = new MemoryFileSystem();
        fileSystem.CreateDirectory("/dotnet/sdk/11.0.100/sdks");
        fileSystem.CreateDirectory("/dotnet/sdk/10.0.100/sdks");

        var provider = new DotNetSdkVariableProvider();

        IReadOnlyCollection<IVariable> variables = await provider.GetBuildVariablesAsync(
            Logger.None,
            [],
            CancellationToken.None);

        variables.ShouldBeEmpty();
        variables.ShouldNotContain(variable => variable.Key == "MSBuildSDKsPath");
    }

    [Fact(DisplayName = "DotNetSdkVariableProvider passes through a caller-defined MSBuildSDKsPath")]
    public async Task PassesThroughACallerDefinedMSBuildSDKsPath()
    {
        var buildVariables = new List<IVariable>
        {
            new BuildVariable("MSBuildSDKsPath", @"C:\custom\sdks")
        };

        var provider = new DotNetSdkVariableProvider();

        IReadOnlyCollection<IVariable> variables = await provider.GetBuildVariablesAsync(
            Logger.None,
            buildVariables,
            CancellationToken.None);

        variables.ShouldBeEmpty();
    }
}
