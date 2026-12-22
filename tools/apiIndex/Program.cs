using System.Collections.Concurrent;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using NuGet.Common;
using NuGet.Frameworks;
using NuGet.Packaging;
using NuGet.Protocol;
using NuGet.Protocol.Core.Types;
using NuGet.Versioning;

var snippetsDirectory = "../../Snippets";
var nugetAliasFile = "../../components/nugetAlias.txt";
var apiDirectory = "../../components/api";

SourceRepository[] sources =
[
    Repository.Factory.GetCoreV3("https://api.nuget.org/v3/index.json"),
    Repository.Factory.GetCoreV3("https://f.feedz.io/particular-software/packages/nuget/index.json")
];
NuGetFramework[] preferredFrameworks = [NuGetFramework.Parse("net10.0"), NuGetFramework.Parse("net48")];
string[] ownedPrefixes = ["NServiceBus.", "Particular."];

var aliases = File.ReadAllLines(nugetAliasFile)
    .Select(line => line.Split(':'))
    .Where(parts => parts.Length == 2)
    .ToDictionary(parts => parts[0].Trim(), parts => parts[1].Trim(), StringComparer.OrdinalIgnoreCase);

var targets = Directory.EnumerateDirectories(snippetsDirectory)
    .SelectMany(Directory.EnumerateDirectories)
    .Select(directory => Path.GetFileName(directory).Split('_'))
    .Where(parts => parts.Length == 2 && int.TryParse(parts[1], out _) && aliases.ContainsKey(parts[0]))
    .Select(parts => (Package: aliases[parts[0]], Major: int.Parse(parts[1])))
    .Distinct()
    .OrderBy(target => target.Package)
    .ThenBy(target => target.Major)
    .ToList();

if (Directory.Exists(apiDirectory))
{
    Directory.Delete(apiDirectory, true);
}

var skipped = new ConcurrentBag<string>();
var written = 0;
var known = new HashSet<(string Package, int Major)>(targets.Select(target => (target.Package.ToLowerInvariant(), target.Major)));
var pending = targets;

while (pending.Count > 0)
{
    var dependencies = new ConcurrentBag<(string Package, int Major)>();

    await Parallel.ForEachAsync(pending, new ParallelOptions { MaxDegreeOfParallelism = 8 }, async (target, cancellationToken) =>
    {
        var package = await FindPackage(target.Package, target.Major, cancellationToken);
        if (package is null)
        {
            skipped.Add($"{target.Package} {target.Major}: no package version found");
            return;
        }

        var (source, version) = package.Value;
        var content = await ReadPackage(source, target.Package, version, cancellationToken);
        foreach (var dependency in content.Dependencies)
        {
            dependencies.Add(dependency);
        }

        if (content.Symbols.Count == 0)
        {
            skipped.Add($"{target.Package} {version}: no public API found");
            return;
        }

        var packageDirectory = Path.Combine(apiDirectory, target.Package);
        Directory.CreateDirectory(packageDirectory);
        await File.WriteAllLinesAsync(Path.Combine(packageDirectory, $"{target.Major}.txt"), content.Symbols.Prepend($"# {target.Package} {version}"), cancellationToken);
        Interlocked.Increment(ref written);
    });

    pending = [.. dependencies
        .Distinct()
        .Where(dependency => known.Add((dependency.Package.ToLowerInvariant(), dependency.Major)))
        .OrderBy(dependency => dependency.Package)
        .ThenBy(dependency => dependency.Major)];
}

Console.WriteLine($"Wrote {written} index files for {known.Count} package versions.");
foreach (var message in skipped.Order())
{
    Console.WriteLine($"Skipped {message}");
}

async Task<(SourceRepository Source, NuGetVersion Version)?> FindPackage(string packageId, int major, CancellationToken cancellationToken)
{
    using var cache = new SourceCacheContext();
    foreach (var source in sources)
    {
        var resource = await source.GetResourceAsync<FindPackageByIdResource>(cancellationToken);
        var versions = (await resource.GetAllVersionsAsync(packageId, cache, NullLogger.Instance, cancellationToken))
            .Where(version => version.Major == major)
            .ToList();
        var best = versions.Where(version => !version.IsPrerelease).DefaultIfEmpty(versions.Max()).Max();
        if (best is not null)
        {
            return (source, best);
        }
    }
    return null;
}

async Task<(SortedSet<string> Symbols, List<(string Package, int Major)> Dependencies)> ReadPackage(SourceRepository source, string packageId, NuGetVersion version, CancellationToken cancellationToken)
{
    var symbols = new SortedSet<string>(StringComparer.Ordinal);
    var dependencies = new List<(string Package, int Major)>();
    using var cache = new SourceCacheContext();
    var resource = await source.GetResourceAsync<FindPackageByIdResource>(cancellationToken);
    using var packageStream = new MemoryStream();
    if (!await resource.CopyNupkgToStreamAsync(packageId, version, packageStream, cache, NullLogger.Instance, cancellationToken))
    {
        return (symbols, dependencies);
    }

    packageStream.Position = 0;
    using var reader = new PackageArchiveReader(packageStream);
    var dependencyGroup = SelectGroup((await reader.GetPackageDependenciesAsync(cancellationToken)).ToList());
    if (dependencyGroup is not null)
    {
        dependencies.AddRange(dependencyGroup.Packages
            .Where(dependency => ownedPrefixes.Any(prefix => dependency.Id.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)))
            .Where(dependency => dependency.VersionRange.HasLowerBound)
            .Select(dependency => (dependency.Id, dependency.VersionRange.MinVersion.Major)));
    }

    var group = SelectGroup((await reader.GetLibItemsAsync(cancellationToken)).ToList());
    if (group is null)
    {
        return (symbols, dependencies);
    }

    foreach (var item in group.Items.Where(item => item.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)))
    {
        using var assemblyStream = new MemoryStream();
        await using (var entryStream = reader.GetStream(item))
        {
            await entryStream.CopyToAsync(assemblyStream, cancellationToken);
        }
        assemblyStream.Position = 0;
        using var peReader = new PEReader(assemblyStream);
        if (peReader.HasMetadata)
        {
            AddSymbols(peReader.GetMetadataReader(), symbols);
        }
    }
    return (symbols, dependencies);
}

TGroup SelectGroup<TGroup>(List<TGroup> groups) where TGroup : class, IFrameworkSpecific
{
    var reducer = new FrameworkReducer();
    foreach (var preferred in preferredFrameworks)
    {
        var nearest = reducer.GetNearest(preferred, groups.Select(group => group.TargetFramework));
        if (nearest is not null)
        {
            return groups.First(group => group.TargetFramework.Equals(nearest));
        }
    }
    return groups.FirstOrDefault();
}

static void AddSymbols(MetadataReader metadata, SortedSet<string> symbols)
{
    foreach (var typeHandle in metadata.TypeDefinitions)
    {
        var type = metadata.GetTypeDefinition(typeHandle);
        if (!IsVisible(metadata, type))
        {
            continue;
        }

        var typeName = FullName(metadata, type);
        if (typeName.Contains('<'))
        {
            continue;
        }
        symbols.Add($"T:{typeName}");

        foreach (var methodHandle in type.GetMethods())
        {
            var method = metadata.GetMethodDefinition(methodHandle);
            var access = method.Attributes & MethodAttributes.MemberAccessMask;
            if (access is MethodAttributes.Public or MethodAttributes.Family or MethodAttributes.FamORAssem && !method.Attributes.HasFlag(MethodAttributes.SpecialName))
            {
                symbols.Add($"M:{typeName}.{metadata.GetString(method.Name)}");
            }
        }

        foreach (var propertyHandle in type.GetProperties())
        {
            var property = metadata.GetPropertyDefinition(propertyHandle);
            var accessors = property.GetAccessors();
            if (IsVisibleMethod(metadata, accessors.Getter) || IsVisibleMethod(metadata, accessors.Setter))
            {
                symbols.Add($"P:{typeName}.{metadata.GetString(property.Name)}");
            }
        }

        foreach (var fieldHandle in type.GetFields())
        {
            var field = metadata.GetFieldDefinition(fieldHandle);
            var access = field.Attributes & FieldAttributes.FieldAccessMask;
            if (access is FieldAttributes.Public or FieldAttributes.Family or FieldAttributes.FamORAssem && !field.Attributes.HasFlag(FieldAttributes.SpecialName))
            {
                symbols.Add($"F:{typeName}.{metadata.GetString(field.Name)}");
            }
        }

        foreach (var eventHandle in type.GetEvents())
        {
            var eventDefinition = metadata.GetEventDefinition(eventHandle);
            if (IsVisibleMethod(metadata, eventDefinition.GetAccessors().Adder))
            {
                symbols.Add($"E:{typeName}.{metadata.GetString(eventDefinition.Name)}");
            }
        }
    }
}

static bool IsVisibleMethod(MetadataReader metadata, MethodDefinitionHandle handle)
{
    if (handle.IsNil)
    {
        return false;
    }
    var access = metadata.GetMethodDefinition(handle).Attributes & MethodAttributes.MemberAccessMask;
    return access is MethodAttributes.Public or MethodAttributes.Family or MethodAttributes.FamORAssem;
}

static bool IsVisible(MetadataReader metadata, TypeDefinition type)
{
    var visibility = type.Attributes & TypeAttributes.VisibilityMask;
    if (visibility == TypeAttributes.Public)
    {
        return true;
    }
    if (visibility is TypeAttributes.NestedPublic or TypeAttributes.NestedFamily or TypeAttributes.NestedFamORAssem)
    {
        return IsVisible(metadata, metadata.GetTypeDefinition(type.GetDeclaringType()));
    }
    return false;
}

static string FullName(MetadataReader metadata, TypeDefinition type)
{
    var name = metadata.GetString(type.Name);
    var declaringType = type.GetDeclaringType();
    if (!declaringType.IsNil)
    {
        return $"{FullName(metadata, metadata.GetTypeDefinition(declaringType))}.{name}";
    }
    var typeNamespace = metadata.GetString(type.Namespace);
    return typeNamespace.Length == 0 ? name : $"{typeNamespace}.{name}";
}
