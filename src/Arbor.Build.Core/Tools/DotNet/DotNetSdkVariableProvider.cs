using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Arbor.Build.Core.BuildVariables;
using Arbor.Build.Core.GenericExtensions;
using Arbor.Build.Core.Tools.Cleanup;
using JetBrains.Annotations;
using Serilog;

namespace Arbor.Build.Core.Tools.DotNet;

/// <summary>
/// This provider used to probe the highest installed .NET SDK and emit MSBuildSDKsPath, but that
/// value is a build-time input for the SDK resolver, not an output: pinning it makes SDK resolution
/// fail under Visual Studio MSBuild.exe (MSB4236) and overrides global.json-based SDK selection.
/// The path is therefore never emitted automatically. If the caller has already defined
/// MSBuildSDKsPath, the value is passed through untouched.
/// </summary>
[UsedImplicitly]
public class DotNetSdkVariableProvider : IVariableProvider
{
    private const string MSBuildSdksPath = "MSBuildSDKsPath";

    public int Order => VariableProviderOrder.Ignored;

    public Task<IReadOnlyCollection<IVariable>> GetBuildVariablesAsync(
        ILogger logger,
        IReadOnlyCollection<IVariable> buildVariables,
        CancellationToken cancellationToken)
    {
        string? definedValue = buildVariables.GetVariableValueOrDefault(MSBuildSdksPath, "");

        if (!string.IsNullOrWhiteSpace(definedValue))
        {
            // Pass-through: the caller already defined MSBuildSDKsPath, do not override it.
            return Task.FromResult(EnumerableOf<IVariable>.Empty);
        }

        // No automatic MSBuildSDKsPath emission: the .NET SDK resolver discovers the SDK set on its own.
        return Task.FromResult(EnumerableOf<IVariable>.Empty);
    }
}
