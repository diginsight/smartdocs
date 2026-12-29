<!-- Run before choosing facts or storage for each file or host text. -->
# Content classification and split — procedure

## Step 1 — establish each destination

Use [Rule 0](../instructions/content-classification.instructions.md) points 1–4 at the receiving root, not the source. Match identity and root `metadata.yml` policy to current evidence. Confirm new or doubtful private claims independently (owner, host or authoritative record). No required provider. Report conflicts; missing access proves nothing.

- Portable guidance in any tree: use public-safe roles and synthetic examples. Skip all peer, registry and companion operations.
- Effective `private`: stop. No split, alias, peer step or scan. Retain page-shape audience requirements.
- Otherwise, including missing or uncertain visibility: public-safe only. For code or host text without private storage, skip peer and companion steps.

## Step 2 — verify the internal peer

Check authority first. Resolve `repository.internal_peer` using the variable named by `path_env` when set, otherwise root-relative `default_relative_path`. Require the existing Git root, matching identity and independently established **effective private** visibility under Rule 0. Honor `on_missing: fail-closed`. If unresolved, inaccessible or not private, stop dependent work and report. Never clone or substitute storage.

## Step 3 — fetch any existing companion

For documents, use the same repository-relative path, replacing `.md` with `.internal.md`. Read and extend the existing copy. Create only after confirming absence. Abort on failed reads or divergent versions; never overwrite.

## Step 4 — classify before drafting

Check each fact, including samples and captures:

- `credential`: secret values or distinguishing prefixes.
- `personal-data`: identifying details, including account names inside paths.
- `exploit-enabling`: actionable weaknesses.
- `internal-surface`: internal hosts, endpoints, management URLs, tenant/subscription IDs, resource names, address ranges, workstation paths, machine names, private-repository paths.

Respect `repository.deliberately_public`. Treat doubt as sensitive. Use readable roles, not opaque tokens. Before using a mapped alias publicly, verify the peer and record its mapping in `repository.internal_peer.alias_registry`.

## Step 5 — write the internal companion first

Preserve every required or existing pair. For unpaired documents without a split requirement or withheld detail, skip this step. Write and verify complete permitted detail: identifiers, as-built diagrams, actual commands and failures, dated observations and explicit corrections. Set `classification: internal` and `publish: false`. Store private assets only in the verified peer's `_internal/`.

## Step 6 — write the public output

Make it self-contained. Never quote private content. Put companion pointers only in terminal References as backticked paths, not links; group multiple pointers on the entry page only. At most one necessary body note, without paths, peer names or lists.

## Step 7 — verify

Require zero sensitive hits across public outputs. Inspect images, including window titles, prompts and address bars. Check completeness, pointers and alias resolution. Correcting an internal identifier must leave public content unchanged.

## Step 8 — report

Identify each output and withheld category without disclosing private values or locations to unauthorized readers.
