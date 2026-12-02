---
title: "Why SmartDocs returns a publication-unavailable error"
author: "GitHub Copilot"
date: "2026-12-02"
categories: [analysis, troubleshooting, caching]
description: "Explains the missing Blob revision markers, their cache-safety purpose, the site-wide failure, and safe publication recovery options."
---

# Why SmartDocs returns a publication-unavailable error

**The immediate problem is missing publication-control blobs, not evidence that an upload stopped halfway through.** On December 2, 2026, read-only Azure queries found that all seven containers in the content storage account lacked `_smartdocs/revision.json`. The original local log identifies the dispatcher space as the failing dependency. The later deployed-site screenshot shows the same application-specific publication error.

The application now requires this blob before it reuses Blob-backed content and policy cache entries. Existing containers can hold valid Markdown and still fail that requirement. Updating the reader without migrating every content publisher therefore creates a <mark>publication-protocol compatibility gap</mark>: the reader expects a completion record that the stored content doesn't provide.

**Follow-up after the reported full docs deployment:** inspection confirmed that the private space publisher didn't implement the revision protocol, its pruning didn't protect the marker, and the private deployment orchestrator skipped dispatcher because that space had no configured filesystem source. Follow-up checks still found no marker in dispatcher or the device-API container.

**Tooling repair is now implemented:** standard and full deployments synchronize from the filesystem, then double-check the staged file inventory, lengths, and hashes against storage before committing and reading back a `ready` revision. Missing, invalid, and interrupted markers are repaired automatically under a renewable publication lease; no adoption flag is needed for filesystem publication. Both modes also read the marker of every official space the run didn't publish and fail if any remains unavailable. Dispatcher still needs a real source or removal from the environment's space list because its container is empty. Live recovery still requires running the corrected tooling.

This explanation traces the failure through the current source, distinguishes confirmed facts from inference, and describes recovery options. It assumes familiarity with SmartDocs spaces, Azure Blob containers, and content deployment. Resource identifiers are represented by their operational roles.

## 📚 Table of contents

- [🔎 What the investigation established](#what-the-investigation-established)
- [🧭 Why a running host returns a bare error](#why-a-running-host-returns-a-bare-error)
- [📦 Why the revision blob is needed](#why-the-revision-blob-is-needed)
- [🚧 Why the markers are missing](#why-the-markers-are-missing)
- [🛠️ How to recover safely](#how-to-recover-safely)
- [🧪 Evidence and recovery criteria](#evidence-and-recovery-criteria)
- [💡 Conclusion](#conclusion)
- [📚 References](#references)

## 🔎 What the investigation established

The observations below separate direct evidence from conclusions that still need deployed-host or publisher access.

| Evidence | Observation | Meaning |
|---|---|---|
| Original local application log, approximately 09:00 UTC | The dispatcher marker download returns `404 BlobNotFound`. | A specific required blob is absent; this isn't an article-not-found response. |
| Direct Azure storage queries during this investigation | All seven expected containers exist; every marker existence check returns `false`. | Repairing only dispatcher won't migrate the full seven-space deployment. |
| Deployed-site screenshot supplied with this request | The browser displays the publication-unavailable Problem Details response. | The symptom matches an explicit application failure path, not a generic App Service startup error. |
| Reader source | Blob publication verification precedes content-path cache retrieval. | Clearing caches doesn't remove the missing dependency. |
| Source history | The reader and publisher marker implementation appeared in the November 30 optimization commit. | The publication contract changed recently. |
| Latest inspected public SmartDocs content run | Publication fails before uploading, with a possible storage-network-rule block. | A workflow invocation isn't proof of a completed content redeploy. |
| Follow-up screenshot and private publisher source | The user's deployment compares content files, finds them unchanged, and doesn't create a publication marker. | The actual deployment command isn't compatible with the new reader contract. |
| Follow-up read-only deployment plan | Six filesystem sources are selected; dispatcher is explicitly skipped. | “Full docs deployment” doesn't include the Blob-only dispatcher space. |
| Follow-up Azure queries after the reported deployment | Dispatcher and the device-API marker existence checks still return `false`. | Those two spaces remain uninitialized; the other five weren't rechecked in this follow-up. |

The seven missing markers belong to the desktop-client, model-editor, plugin-delivery, device-API, event-adapter, gateway, and dispatcher spaces. These are storage observations, not proof of the deployed application's current effective space configuration.

**Investigation boundary:** deployed-host management access was unavailable because the investigation credentials needed renewed/correct-tenant authentication. Direct HTTP probes didn't resolve the tested hostnames, so no fresh deployed HTTP response or server log was captured. The screenshot and local log mustn't be presented as a newly reproduced production trace. The exact deployed binary version and first failing deployed space remain unverified.

## 🧭 Why a running host returns a bare error

### The failure happens while resolving a request

The [navigation warm-up service][warmup] waits until the application starts listening, then discovers navigation. It catches and logs warm-up failures. Consequently, a failed warm-up doesn't itself prove that the server process failed to start.

For the original local root request, the relevant source path is:

```text
Root-page route guard
  -> Rendered-page resolution
  -> Content-path SmartCache lookup
  -> BlobRevisionCoordinator.VerifyAsync
  -> Download _smartdocs/revision.json
  -> Azure 404 BlobNotFound
  -> BlobPublicationUnavailableException
  -> HTTP 503 Problem Details
```

The [cache wrapper][cache-wrapper] verifies the publication before calling the underlying cache. The [revision coordinator][coordinator] wraps storage, JSON, and I/O failures as a publication-unavailable exception. The [application middleware][error-middleware] catches that exception before the response starts and deliberately writes:

```json
{
  "title": "Content publication is temporarily unavailable.",
  "status": 503
}
```

The actual Problem Details response can include additional fields. The middleware also sends private, no-store cache instructions and `Retry-After: 5`.

This explains the screenshot's raw JSON. The exception interrupts normal page entry before the interactive shell renders; the middleware returns a machine-readable error rather than a branded recovery page. The five-second header is a retry hint, **not an automatic repair process or a promise that publication will complete in five seconds**.

### One space can block shared page entry

The [coordinator's space selection][coordinator] checks only the owning space when it can resolve a nonempty path. An empty path, or a path without a resolved owner, checks every configured Blob-backed space. Root navigation and root-page candidate lookups therefore have broader dependencies than one article.

The local seven-space host overrides six spaces to filesystem sources, but keeps dispatcher on Blob storage. That remaining Blob dependency is enough to fail a root request. A deployed configuration using all seven Blob containers has more potential blockers.

This doesn't prove every endpoint always fails. A point API confined to a healthy space can have a narrower dependency set. Full page entry can still consult shared space visibility and navigation, however, so a healthy article container alone doesn't guarantee a working shell. [Page entry handling][route-guard] explicitly loads visible spaces before continuing to a successful component page.

## 📦 Why the revision blob is needed

### It protects cache freshness across hosts

<mark>A publication marker</mark> is a small control record written by the publisher. It identifies a content revision and whether the publisher finished changing the container. It isn't renderer frontmatter, folder metadata, an article, or a file that authors should add to their documentation tree.

SmartDocs can reuse cached article and access-policy results across requests. A push invalidation can be missed by another application replica. Without a durable revision boundary, that replica could continue serving an old article or evaluating an old access policy after publication.

The marker supplies a shared version check independent of push delivery. The [reader contract][marker-reader] contains the following fields:

| Field | Role |
|---|---|
| `schema` | Must be `1` for the current reader. |
| `revision` | Current revision identifier, a GUID represented by 32 hexadecimal characters without separators. |
| `previousRevision` | Previous revision, or `null` for an initial boundary. |
| `state` | `publishing` or `ready`. |
| `paths` | Changed content-relative paths; an empty array requests space-wide recovery. |
| `publisher` | Publisher identity used by the writer to track publication ownership. |

The reader validates the schema, revision identifiers, states, and path constraints. The publisher, rather than the reader host, owns completion. The marker is a trusted publisher declaration; it isn't a cryptographic proof that every article uploaded correctly.

### Begin and Complete define the publication boundary

The [publisher helper][publisher] implements this sequence:

1. `Begin` creates a new revision in `publishing` state before content changes.
2. The publisher uploads content and performs required stale-content cleanup.
3. `Complete` verifies publication ownership and changes the same revision to `ready`.

Writes use ETag conditions, or a create-only condition when no marker exists, to detect conflicting marker updates. The helper also saves a local state file. Completion requires that file and the matching publisher/revision.

The reader refuses to reuse cached content while the marker is missing, invalid, unreadable, or `publishing`. When it sees a new `ready` revision, it changes cache versioning and invalidates affected records. A broken revision chain triggers space-wide recovery because the last change list can't describe skipped revisions. A request deduplicates checks per touched space, and unchanged markers can be read conditionally.

This is <mark>fail-closed behavior</mark>: uncertainty blocks reuse instead of treating old content or an old access grant as current. It deliberately trades availability during publication for safer cache reuse. It isn't a transactional snapshot across every blob or a guarantee that a publisher can't change files outside the protocol.

## 🚧 Why the markers are missing

### Missing and incomplete are different conditions

The possible states imply different investigations:

| Observed state | Interpretation |
|---|---|
| No marker | The protocol was never initialized, a writer never adopted it, publication failed before marker creation, the target is wrong, or another process deleted the marker. |
| Valid marker with `state: publishing` | A publication began but hasn't committed; it may still be running or may have failed. |
| Valid marker with `state: ready` | The publisher declared completion; remaining failures need the exact reader error and effective target. |
| Invalid or unreadable marker | Serialization/schema problems, access failures, or storage availability require separate diagnosis. |

**An ordinary interruption after a successful `Begin` leaves `publishing`, not a missing file.** The current evidence therefore doesn't justify reducing this incident to "an upload wasn't completed."

The original seven missing markers suggested a rollout in which the new reader reached existing content before publishers initialized the new contract. The follow-up establishes that the actual private publisher lacks this protocol. Historical deletion events, other writers, and the complete source/content history still weren't audited.

### Why the reported deployment didn't publish revision boundaries

The later screenshot identifies the private deployment orchestrator, not the public GitHub workflow discussed below. Its space publisher stages source files, compares their sizes and hashes against storage, uploads changes, prunes stale entries, and optionally invalidates navigation.

**The publisher used for that run never read or wrote the required revision marker.** Neither private script implemented the Begin/Complete protocol or called the public publication helper. This was a confirmed integration defect, not merely a possibility that a publication wasn't completed. The implementation described below repairs it.

The screenshot's messages mean:

| Message | What it establishes | What it doesn't establish |
|---|---|---|
| `0 new, 0 changed` | Staged content matches the remote content comparison. | A ready publication boundary exists. |
| `0 stale in storage` | No remote content was selected for pruning in that comparison. | The new reader can verify a revision. |
| `Storage already matched the source; nothing to invalidate.` | The publisher chose not to notify the host of content changes. | The deployed site is healthy or the publication protocol is satisfied. |

This wasn't only a no-op optimization bug. Even if an article changed and uploads occurred, that version of the private publisher still wouldn't create the marker.

Two additional defects explain why a workaround alone isn't durable:

- **The orchestrator skipped Blob-only local sources.** A read-only deployment plan confirmed that dispatcher wasn't selected. Publishing the other six content sources couldn't initialize its container. Both modes now warn about that missing source, publish the configured sources, and check the remaining markers before reporting the outcome.
- **Pruning didn't reserve the control namespace.** The old publisher treated remote files absent from its local content set as stale. Local staging excludes root underscore folders, so an existing marker could be selected for deletion. Directory cleanup likewise didn't exempt the control folder. The repair now protects both. No actual marker deletion was observed during this investigation.

Adding the marker to the documentation source won't help: the staging rules exclude that root folder. The deployment's `-Force` switch only relaxes its large-prune guard; it doesn't introduce marker support or force reuploads.

The screenshot's separate warning about an authenticated space without a root access policy doesn't explain the missing marker. That warning concerns policy configuration, whereas the reported exception occurs during revision-blob verification.

### A separate public workflow failure

The latest inspected [public SmartDocs content run][failed-run] selected the public SmartDocs space and its own environment overlay. It wasn't a confirmed execution of the seven-space deployment's publishers.

That run authenticated successfully, but storage listing reported a possible network-rule block. Change-set computation continued with a full-invalidation fallback. The next step, **Begin durable publication**, failed while creating or accessing the destination container, **before calling the marker helper**. Upload, cleanup, commit, and invalidation were skipped.

This is a distinct, confirmed reason why that particular content redeploy didn't produce a ready publication. It doesn't establish the network rules or failure history of the seven missing-marker containers. It also shows why the earlier advice "redeploy content" needs two qualifications: **the correct target and a successfully completed, protocol-aware publisher**.

## 🛠️ How to recover safely

### Preferred recovery: migrate and publish every Blob space

For the operator restoring this deployment, use this sequence:

1. Read the host's effective space configuration and map every Blob space to its actual account, container, source content, and publisher.
2. Check marker state in every mapped container, not only the first space named in a warning.
3. Update each publisher to use `Begin`, successful upload/cleanup, and `Complete`, with a consistent publisher identity and state file.
4. Ensure the source contains the intended complete content and access policies, and ensure the publisher has storage connectivity and appropriate data-plane authorization.
5. Serialize writers for the same container and run a complete publication, preserving `_smartdocs/` during mirroring and cleanup.
6. Confirm every required marker is valid and `ready`, then check the root page, navigation, an allowed article, and a denied article.

The [public publisher workflow][workflow] already demonstrates the protocol and excludes `_smartdocs/` from change-set comparison and stale deletion. Its staged content explicitly mustn't contain that reserved folder. Other publishers need equivalent behavior; changing this one repository's workflow doesn't migrate external writers.

For the actual private deployment, the publisher must establish a boundary even when content is unchanged, verify filesystem/storage alignment before completion, and preserve the control namespace during file and directory pruning. Dispatcher needs a real documentation source or removal from the environment's space list: the later inspection found no existing content to migrate. Don't silently mark skipped spaces ready.

The public helper's `Begin` rejects a different publisher while a publication is incomplete, so its workflow must be resumed with matching ownership. The repaired private publisher instead acquires a renewable Blob lease and reconciles from the filesystem before completing, even when a previous run owned the interrupted marker. Stop older publishers before adopting the lease-based tooling; manual writes and other publishers that don't participate in the lease protocol must still be serialized operationally. Don't rerun only `Complete` after an upload or cleanup failure.

For the inspected public workflow, diagnose the runner's storage access before retrying. Its network diagnostic is a lead, not proof of a particular firewall rule. Check routing, DNS, approved network access, and authorization without opening storage broadly.

### Controlled alternative: initialize existing complete content

A one-time initialization can migrate an existing stable container without reuploading every article. It is appropriate only after the content owner verifies completeness, excludes concurrent writers, and ensures future publishers will maintain the marker.

The operator can then use the existing helper to establish an initial boundary and mark it ready, using an empty change set for whole-space recovery. This must be an explicit migration operation, not a reader-side fallback. Don't run `Begin` and `Complete` merely to make the error disappear when the underlying content state is unknown.

Creating the file once isn't a sustainable fix if later upload-only publishers continue changing content without changing its revision. Deploy the corrected publisher before relying on an initialized boundary; the old version's pruning could select it for deletion.

The private orchestrator retains this migration as the opt-in `-AdoptBlobOnlyContent` switch. **This isn't part of normal filesystem deployment:** both standard and full modes derive completion from verified alignment and repair their own markers automatically.

### Implemented full and incremental deployment modes

The private deployment orchestrator and space publisher now provide these behaviors:

| Mode or condition | Behavior |
|---|---|
| Default, without `-FullDeploy` | Compare files incrementally; upload only new or changed files. |
| `-FullDeploy` | Reupload every staged Markdown file, access policy, and asset, even when hashes match. |
| Unchanged content with no marker | Establish an initial `publishing` then `ready` boundary without unnecessary content uploads. |
| Unchanged content with a valid ready marker | Verify the source and storage again, then refresh and read back a ready revision without uploading unchanged content. |
| Invalid or interrupted marker | Acquire the publication lease, reconcile from the filesystem, verify alignment, and replace the marker with a valid completed revision. |
| Upload, cleanup, source-drift, or alignment failure | Fail before committing or announcing success; the marker remains `publishing`. |
| Another cooperating writer holds the lease | Fail without changing its content or marker. An abandoned lease expires within 60 seconds of its last renewal. |
| Space not published by this run, in either mode | After publishing, read its marker without writing. Report every space that is missing, incomplete, or invalid, then fail the run. |
| Blob-only source during an unfiltered run, in either mode | Warn, publish the configured filesystem sources, then verify the skipped space's marker as above. |
| `-AdoptBlobOnlyContent` | For selected Blob-only spaces without a marker, write a `ready` marker for existing content, with a creation-only conditional write. |

PowerShell uses `-FullDeploy`; omitting the switch, or passing `-FullDeploy:$false`, keeps incremental mode. Full mode doesn't bypass source validation, access-policy checks, or the large-prune guard. `-WhatIf` remains read-only, and the orchestrator's `-PlanOnly` validates source mappings without cloud writes.

Each run prints a generated `-PublicationId` for diagnostics. **A normal rerun is enough to recover an interrupted filesystem publication; the original identifier isn't required.** A 60-second lease, renewed every 15 seconds, provides exclusive publication ownership. The publisher recomputes its plan after acquiring the lease and includes the lease ID and ETag in marker writes. Renewal failures cancel pending uploads and prevent completion. Normal exit releases the lease; process termination lets it expire.

After synchronization, the publisher re-enumerates and hashes the source to detect edits, additions, and removals during the run. It then re-lists storage and compares every staged file's length and MD5. Missing or different blobs and unexpected stale files prevent a `ready` write, even if upload/delete requests reported success. After committing, it reads the marker back and checks the revision, owner, state, and ETag.

Alignment means the **staged, publishable filesystem inventory**, after existing exclusions and size limits. `-SkipPrune` and required-policy retention preserve their existing semantics: retained extras are reported, and the run doesn't claim an exact mirror when those exceptions apply.

The publisher intentionally requests whole-space cache recovery through an empty change list. It keeps the existing tenant-aware storage transport and uses conditional marker writes. The compatibility switch `-FailOnPruneError` remains accepted, but cleanup errors now always fail publication: warning-only cleanup can't safely claim that the publication completed.

**The better routine solution is corrected incremental publication, not repeated full uploads.** Full mode is useful for repair or a deliberate resynchronization. Both modes write markers only for spaces they publish. They never treat a skipped or unselected space as ready by default.

Adoption is the explicit migration path for a space without a source. It refuses a container with no Markdown, and one missing a required root access policy. It never overwrites an existing marker, including an incomplete `publishing` marker, and `-WhatIf` writes nothing. It can't verify that the content is complete or current. Use it only after the content owner confirms both. Adoption can't recover dispatcher in this environment: its container holds no content, so adoption refuses it. Dispatcher needs a documentation source, or removal from the environment's space list until one exists. No upload flag can manufacture missing content.

### Reader improvements and compatibility choices

The following changes are proposals, not changes made by this analysis:

- Add deployment preflight checks that reject a reader rollout when required publication boundaries aren't ready. (📌 next steps)
- Report the failing space, marker path, and failure category in operator diagnostics while keeping public error details appropriately limited. (📌 next steps)
- Render a usable publication-unavailable page rather than raw Problem Details for browser page entry. Preserve HTTP 503 and no-store behavior. (📌 next steps)
- Evaluate per-space failure isolation for the shared shell, without treating unavailable access policies as public or silently serving stale grants. (📌 next steps)
- If a compatibility period is essential, design and test a separate legacy freshness contract. Don't equate a missing marker with a ready publication. (📌 next steps)

Restarting the host, clearing browser data, clearing Redis, or disabling navigation prefetch doesn't create the required marker. A code-only redeploy also leaves container publication state unchanged. A development-only filesystem override can remove that local Blob dependency when a valid local content source exists, but it doesn't repair the deployed site.

## 🧪 Evidence and recovery criteria

The investigation completed the following checks:

- Read the local exception chain and the reader-to-HTTP failure path. (✅ done)
- Confirmed all seven content containers lack the marker through read-only storage queries. (✅ done)
- Inspected the latest public publisher's failed step and distinguished its target from the affected deployment. (✅ done)
- Ran the existing offline publisher fixture: `PASS: 8 publication protocol assertions.` No cloud writes were involved. (✅ done)
- Traced the actual private deployment and confirmed it has no revision-protocol implementation or reserved-prefix pruning protection. (✅ done)
- Ran a read-only deployment plan confirming dispatcher is skipped, and rechecked the missing dispatcher and device-API markers after the reported deployment. (✅ done)
- Implemented default-off full uploads, incremental marker initialization, reserved-prefix protection, and fail-closed publication ownership and completion. (✅ done)
- Passed both existing private publisher/orchestrator regression suites after extending them. The real upload loop runs against an offline HTTP fixture; forced full deployment uploads every staged file between `publishing` and `ready`. (✅ done)
- Confirmed that the first full-deploy implementation rejected the missing dispatcher source before publication. This was subsequently replaced by publish-configured-sources-then-verify behavior in both modes. (✅ done)
- Added post-publication marker verification for every space a run doesn't publish, plus guarded explicit adoption. The extended offline suites passed. They cover aggregated failures, read-only checks, refused adoption of empty or policy-less content, creation-only adoption writes, and dry runs without writes. (✅ done)
- Ran the new read-only check against the actual storage. It correctly reported missing markers for dispatcher and for a filesystem-sourced space; no marker was written. (✅ done)
- Listed the dispatcher container read-only. It exists but holds no files, and a dry-run adoption refused it as an empty space. A dry run of a filesystem-sourced space found all its content unchanged; the corrected publisher still writes the missing marker in that case. (✅ done)
- Added post-synchronization inventory/hash verification, automatic marker recovery, renewable lease ownership, and ready-marker readback. Both offline suites passed, including simulated false-success uploads/deletes, source drift, new-run recovery, active/lost leases, and the actual renewal worker in a background runspace. (✅ done)
- Reran both real-environment mapping plans without cloud access. Each selected the six configured filesystem sources and warned about the source-less dispatcher; full mode no longer stops those six repairs at preflight. (✅ done)

The [Blob replica checks][replica-tests] also contain missing-marker, malformed-marker, incomplete-publication, completed-publication recovery, skipped-revision, and late-fill scenarios. Those integration checks were inspected, **not rerun** during this analysis. Their existence documents intended behavior; it isn't fresh end-to-end evidence.

Recovery remains unverified until the operator has:

- Established a valid ready boundary for every configured Blob space and verified successful publication against each correct target. (🟡 todo)
- Rechecked the running host's effective configuration and logs with authorized management access. (🟡 todo)
- Observed successful root-page and navigation rendering in a visible browser, plus correct allowed and denied content behavior. (🟡 todo)
- Confirmed that a subsequent real publication updates the revision and reaches readers without requiring a restart. (🟡 todo)

The reader application and cloud state weren't changed. Publisher tooling was repaired and tested offline. No successful site recovery is claimed.

## 💡 Conclusion

The missing revision blob is a reader dependency for safe distributed cache reuse. Its absence doesn't prove that publication stopped halfway through. The initial checks found seven missing boundaries; the follow-up identified the actual publisher's missing protocol and its skipped dispatcher source.

**The corrected tooling initializes boundaries in both standard and full modes.** It also fails any run that leaves an official space without a ready marker, instead of reporting success while the site still returns 503. Dispatcher's container is empty and it has no configured source, so no deployment option can make it ready. Give it a documentation source, or remove it from the environment's space list until it has one. Then validate the deployed site; don't bypass the reader's safety check.

## 📚 References

- **[Blob publication reader][marker-reader]** 📘 [Repository]. Defines the reserved blob name and validates marker contents. This is the authoritative reader-side format.
- **[Revision coordinator][coordinator]** 📘 [Repository]. Defines affected-space selection, ready-state enforcement, revision-chain recovery, and failure wrapping.
- **[SmartCache coordination][cache-wrapper]** 📘 [Repository]. Shows why publication verification happens before a content-path cache lookup, including warm-cache reuse.
- **[Page entry handling][route-guard]**, **[rendered-page resolution][rendering]**, **[navigation warm-up][warmup]**, and **[error middleware][error-middleware]** 📘 [Repository]. Explain the request path, broader shell dependencies, startup warning, and public 503 response.
- **[Publication helper][publisher]** and **[content publisher workflow][workflow]** 📘 [Repository]. Define publisher ownership, conditional writes, completion, and reserved-prefix protection.
- **[Failed public content run][failed-run]** 📘 [Repository]. Establishes a separate publisher failure before upload. Its target mustn't be confused with the affected seven-space deployment.
- **[Offline publication checks][publisher-tests]** and **[Blob replica checks][replica-tests]** 📘 [Repository]. Cover writer behavior and the intended reader safety/recovery cases, respectively.

Internal companion: `src/docs/90.00-issues/202612/20261202.01-loaderror/01-smartdocs-startup-fail.analysis.internal.md` in `diginsight/smartdocs.internal`. Preserves actual resource mappings, private publisher paths and source locations, executed observations, and access limitations.

[marker-reader]: ../../../../Diginsight.SmartDocs.Web/Caching/BlobPublication.cs
[coordinator]: ../../../../Diginsight.SmartDocs.Web/Caching/BlobRevisionCoordinator.cs
[cache-wrapper]: ../../../../Diginsight.SmartDocs.Web/Caching/CoordinatedSmartCache.cs
[route-guard]: ../../../../Diginsight.SmartDocs.Web/Endpoints/PageRouteGuard.cs
[rendering]: ../../../../Diginsight.SmartDocs.Web/Rendering/RenderedPageProvider.cs
[warmup]: ../../../../Diginsight.SmartDocs.Web/Navigation/NavigationWarmupService.cs
[error-middleware]: ../../../../Diginsight.SmartDocs.Web/Program.cs#L359
[publisher]: ../../../../../eng/Publish-ContentRevision.ps1
[workflow]: ../../../../../.github/workflows/03.PublishDocsContent.yml
[failed-run]: https://github.com/diginsight/smartdocs/actions/runs/46707004923
[publisher-tests]: ../../../../../eng/metadata-checks/Test-Publication.ps1
[replica-tests]: ../../../../../eng/metadata-checks/BlobReplicaChecks.cs

<!--
validations:
  evidence_review: {status: "completed", last_run: "2026-12-02"}
  live_recovery: {status: "not_run", last_run: null}
article_metadata:
  filename: "01-smartdocs-startup-fail.analysis.md"
  diataxis: "explanation"
  created: "2026-12-02"
  last_updated: "2026-12-02"
-->
