# Instructions for coding agents — Docs tree

This file applies only to files under `Docs/`. Follow `../AGENTS.md` for repository-wide rules; this file adds documentation-specific guidance and does not repeat project-wide code, Unity, asset or gameplay policies.

## Documentation workflow

- Before editing, use `README.md` and `Docs/Docs/DOCUMENT_INDEX.md` to orient yourself, then read the relevant specifications and decisions. Locate a heading or stable ID with `grep` and read only that range; read a large document in full only when `../AGENTS.md` allows it. `Tasks.md` is the canonical source for all TASK, LD and UI queues and criteria; use its links to open the relevant design contracts.
- The design package was unpacked one level deeper than its original layout: references such as `GDD.md` in the package correspond here to `Docs/GDD.md` relative to this file's directory. Keep task definitions in `Tasks.md`; detailed design specifications, project status and task reports remain separate documents.
- Keep `DOCUMENT_INDEX.md` and relevant README links accurate when adding, moving or removing documentation. Check references before removing or renaming files, and preserve useful historical findings rather than silently discarding them.
- Treat design documents and preliminary catalogs as proposals unless an owner decision or verified project status says otherwise. Do not silently resolve contradictions between specifications; report them and seek the owner's decision where needed.
- The v0.4 structure, conventions, scene, asset-pipeline and edition documents are proposed baselines. Apply them only within the assigned task; do not use them to justify a broad documentation or repository reorganization.
- Keep status and verification claims evidence-based. Use `PASS`, `FAIL` or `NOT RUN`; cite the relevant check or record manual steps and blockers. Do not claim tests, Unity checks or screenshots that were not actually performed.
- Keep documentation edits narrow and consistent with the existing language and format. Record approved decisions in `Docs/Docs/DECISIONS.md`; do not rewrite the GDD or other broad design documents without authorization.
