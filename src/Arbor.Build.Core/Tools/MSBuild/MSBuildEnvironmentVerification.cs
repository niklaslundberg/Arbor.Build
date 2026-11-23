using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Arbor.Build.Core.BuildVariables;
using Arbor.Build.Core.Tools.EnvironmentVariables;
using Arbor.Build.Core.Tools.Platform;
using Arbor.FS;
using JetBrains.Annotations;
using Serilog;
using Zio;

namespace Arbor.Build.Core.Tools.MSBuild;

[Priority(51)]
[UsedImplicitly]
public class MSBuildEnvironmentVerification : EnvironmentVerification
{
    private const string DotNetSdkResolverFolderName = "Microsoft.DotNet.MSBuildSdkResolver";

    private readonly IFileSystem _fileSystem;

    public MSBuildEnvironmentVerification(IFileSystem fileSystem)
    {
        _fileSystem = fileSystem;
        RequiredValues.Add(WellKnownVariables.ExternalTools_MSBuild_ExePath);
    }

    protected override bool Enabled(IReadOnlyCollection<IVariable> buildVariables) =>
        PlatformHelper.IsWindows && !buildVariables.GetBooleanByKey(WellKnownVariables.ExternalTools_MSBuild_DotNetEnabled);

    protected override Task<bool> PostVariableVerificationAsync(
        StringBuilder variableBuilder,
        IReadOnlyCollection<IVariable> buildVariables,
        ILogger logger)
    {
        string? msBuildExePathValue =
            buildVariables.GetVariableValueOrDefault(WellKnownVariables.ExternalTools_MSBuild_ExePath);

        if (string.IsNullOrWhiteSpace(msBuildExePathValue))
        {
            // The missing required variable is already reported by the base verification.
            return Task.FromResult(true);
        }

        UPath msBuildExePath = msBuildExePathValue.ParseAsPath();

        UPath sdkResolverDirectory = UPath.Combine(
            msBuildExePath.GetDirectory(),
            "SdkResolvers",
            DotNetSdkResolverFolderName);

        if (_fileSystem.DirectoryExists(sdkResolverDirectory))
        {
            return Task.FromResult(true);
        }

        variableBuilder
            .AppendLine(
                "MSBuild.exe cannot resolve the .NET SDK because the .NET SDK resolver is missing from this Visual Studio installation")
            .Append("Checked MSBuild.exe path: '").Append(msBuildExePathValue).AppendLine("'")
            .Append("Missing SDK resolver directory: '").Append(_fileSystem.ConvertPathToInternal(sdkResolverDirectory))
            .AppendLine("'")
            .AppendLine("To fix this, do either of the following:")
            .AppendLine("- install the .NET SDK component in that Visual Studio installation")
            .AppendLine("- set the environment variable Arbor.Build.Tools.External.MSBuild.DotNet.Enabled=true");

        return Task.FromResult(false);
    }
}
