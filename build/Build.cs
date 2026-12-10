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
using Fallout.Common.Tools.Git;
using static Fallout.Common.Tools.Git.GitTasks;
using Fallout.Common.Tools.NuGet;
using Fallout.Common.Tools.DotNet;
using static Fallout.Common.Tools.DotNet.DotNetTasks;
using Fallout.Common.Utilities.Collections;
using static Fallout.Common.EnvironmentInfo;
using static Fallout.Common.IO.PathConstruction;

class Build : FalloutBuild
{
    public static int Main () => Execute<Build>(x => x.Clean);
    
    string PackageName = "VL.Snippets.HDE";
    
    private AbsolutePath ArtifactsDirectory => RootDirectory / "artifacts";
    private AbsolutePath VersionFile => RootDirectory / "version.txt";

    private AbsolutePath DeploymentFolder => RootDirectory / "deployment";
    private AbsolutePath NuspecFile => DeploymentFolder / $"{PackageName}.nuspec";

    [Parameter("NuGet API key")] [Secret] private string NugetApiKey;
    [Parameter("NuGet feed URL")] string Source = "https://api.nuget.org/v3/index.json";
    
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

    Target Push => _ => _
        .DependsOn(Pack)
        .Requires(() => NugetApiKey)
        .Executes(() =>
        {
            var packageFileName = $"{PackageName}.{Version}.nupkg";
            AbsolutePath packageFile = ArtifactsDirectory / packageFileName;
            
            Assert.FileExists(packageFile);
            
            DotNetNuGetPush(p => p
                .SetSource(Source)
                .SetApiKey(NugetApiKey)
                .SetTargetPath(packageFile));
        });

    Target Tag => _ => _
        .Requires(() => File.Exists(VersionFile))
        .After(Push)
        .Executes(() =>
        {
            Log.Information($"Creating tag {Version}");
            try
            {
                Git($"tag -a {Version} -m \"{Version}\"");
            }
            catch (Exception e)
            {
                Log.Error($"Could not create tag {Version}");
                throw;
            }
        });

    private Target Release => _ => _
        .DependsOn(Push)
        .DependsOn(Tag)
        .Executes(() =>
        {
            Log.Information($"Releasing version {Version}");
        });
}