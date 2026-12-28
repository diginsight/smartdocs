using Diginsight.SmartDocs.Web.Metadata;
using Diginsight.SmartDocs.Web.Shared.Navigation;

internal static class MetadataTreeChecks
{
    public static async Task<IReadOnlyList<string>> ValidateAsync(string path, bool requireAccess)
    {
        string root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
        if (!Directory.Exists(root)) throw new DirectoryNotFoundException(root);
        var problems = new List<string>();
        var parser = new MetadataParser();
        bool rootPolicy = false;
        bool rootRequiresPolicy = false;
        var pending = new Stack<string>();
        pending.Push(root);
        while (pending.TryPop(out string? folder))
        {
            foreach (string entry in Directory.EnumerateFileSystemEntries(folder))
            {
                FileAttributes attributes = File.GetAttributes(entry);
                if ((attributes & FileAttributes.ReparsePoint) != 0)
                {
                    problems.Add($"{entry}: symbolic links/reparse points require explicit staging, not recursive validation.");
                    continue;
                }

                if ((attributes & FileAttributes.Directory) != 0)
                {
                    // Underscore- and dot-prefixed folders are never navigated, so their metadata is never read.
                    string folderName = Path.GetFileName(entry);
                    if (folderName is not "bin" and not "obj" and not "node_modules" && !NavRules.IsExcludedName(folderName))
                        pending.Push(entry);
                    continue;
                }

                string name = Path.GetFileName(entry);
                if (MetadataFiles.IsRetiredKey(name))
                {
                    problems.Add($"{entry}: retired metadata filename; convert to metadata.yml.");
                    continue;
                }

                if (!MetadataFiles.IsCanonicalKey(name)) continue;
                if (name != MetadataParser.FileName)
                {
                    problems.Add($"{entry}: use the exact lowercase filename metadata.yml.");
                    continue;
                }

                bool isRoot = folder == root;
                MetadataOutcome outcome = parser.Parse(await File.ReadAllBytesAsync(entry), isRoot);
                if (outcome.Status != MetadataStatus.Valid)
                    problems.Add($"{entry}: {outcome.Problem}");
                else if (isRoot)
                {
                    rootPolicy = outcome.Document?.Access is not null;
                    // The host ORs space.access-file-required into the configured AccessFileRequired.
                    rootRequiresPolicy = outcome.Document?.Space?.AccessFileRequired == true;
                }
            }
        }

        if ((requireAccess || rootRequiresPolicy) && !rootPolicy)
            problems.Add($"{root}: requires a root access policy in versioned metadata.yml (AccessFileRequired or space.access-file-required).");
        return problems;
    }
}
