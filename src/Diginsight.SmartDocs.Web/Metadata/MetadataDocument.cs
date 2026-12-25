using System.Collections.Immutable;
using Diginsight.SmartDocs.Web.Authorization;
using Diginsight.SmartDocs.Web.Shared.Navigation;

namespace Diginsight.SmartDocs.Web.Metadata;

public enum MetadataStatus
{
    Missing,
    Valid,
    Invalid,
    Unreadable,
}

/// <summary>Repository authoring information; it never grants runtime access.</summary>
public sealed record RepositoryMetadata(
    string? Id,
    string? Visibility,
    ImmutableDictionary<string, string?> InternalPeer,
    ImmutableArray<string> DeliberatelyPublic);

/// <summary>Optional presentation overrides supplied by a space's content root.</summary>
public sealed record SpacePresentation(
    string? Title,
    string? Icon,
    string? IconPath,
    string? StylesheetPath,
    string? Description,
    string? RepositoryUrl,
    string? DefaultTheme);

/// <summary>A parsed document and its distinct, server-side projections.</summary>
public sealed record MetadataDocument(
    string Schema,
    FolderMeta Navigation,
    RepositoryMetadata? Repository,
    AccessFile? Access,
    string Fingerprint,
    SpacePresentation? Space = null);

public sealed record MetadataOutcome(
    MetadataStatus Status,
    MetadataDocument? Document,
    string? Problem,
    string? Fingerprint)
{
    public static MetadataOutcome Missing { get; } = new(MetadataStatus.Missing, null, null, null);

    public static MetadataOutcome Valid(MetadataDocument document) =>
        new(MetadataStatus.Valid, document, null, document.Fingerprint);

    public static MetadataOutcome Invalid(string problem, string? fingerprint = null) =>
        new(MetadataStatus.Invalid, null, problem, fingerprint);

    public static MetadataOutcome Unreadable(string problem) =>
        new(MetadataStatus.Unreadable, null, problem, null);
}

public interface IMetadataDocumentParser
{
    MetadataOutcome Parse(byte[] bytes, bool isContentRoot);

}
