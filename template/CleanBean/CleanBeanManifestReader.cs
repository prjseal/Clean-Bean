using System.Text.Json.Nodes;
using Umbraco.Cms.Core.Manifest;
using Umbraco.Cms.Infrastructure.Manifest;

namespace CleanBean;

/// <summary>Lists the starter kit under Packages, Installed in the backoffice.</summary>
internal class StarterKitManifestReader : IPackageManifestReader
{
    public Task<IEnumerable<PackageManifest>> ReadPackageManifestsAsync()
    {
        var assembly = typeof(StarterKitManifestReader).Assembly;
        List<PackageManifest> manifest =
        [
            new PackageManifest
            {
                Extensions = [new JsonObject()],
                Name = StarterKit.PackageName,
                Version = assembly.GetName().Version?.ToString(3) ?? "19.0.0",
                AllowTelemetry = true,
            },
        ];

        return Task.FromResult(manifest.AsEnumerable());
    }
}

internal static class StarterKit
{
    /// <summary>
    /// The package's name: shown in the backoffice, and the name of its
    /// migration plan (key "Umbraco.Core.Upgrader.State+Clean Bean" in the
    /// key-value table).
    /// </summary>
    public const string PackageName = "Clean Bean";
}
