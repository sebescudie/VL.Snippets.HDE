using System;
using System.IO;
using Serilog;
using System.Linq;
using System.Net;
using Fallout.Common;
using Fallout.Common.CI;
using Fallout.Common.Execution;
using Fallout.Common.IO;
using Fallout.Solutions;
using Fallout.Common.Tooling;
using Fallout.Common.Tools.NuGet;
using Fallout.Common.Utilities.Collections;
using static Fallout.Common.EnvironmentInfo;
using static Fallout.Common.IO.PathConstruction;

class Build : FalloutBuild
{
    public static int Main () => Execute<Build>(x => x.Clean);

    private AbsolutePath ArtifactsDirectory => RootDirectory / "artifacts";
    private AbsolutePath VersionFile => RootDirectory / "version.txt";

    private AbsolutePath DeploymentFolder => RootDirectory / "deployment";
    private AbsolutePath NuspecFile => DeploymentFolder / "VL.Snippets.HDE.nuspec";
    
    string Version => File.ReadAllText(VersionFile).Trim();
    
    Target Clean => _ => _
        .Before(Pack)
        .Executes(() =>
        {
            Log.Information("Cleaning artifacts directory");
            ArtifactsDirectory.CreateOrCleanDirectory();
        });
    
    Target Pack => _ => _
        .DependsOn(Clean)
        .Requires(() => File.Exists(VersionFile))
        .Executes(() =>
        {
            Version.NotNullOrEmpty($"{VersionFile} empty or not found");

            NuGetTasks.NuGetPack(p => p
                .SetTargetPath(NuspecFile)
                .SetOutputDirectory(ArtifactsDirectory)
                .SetVersion(Version));
        });
}
