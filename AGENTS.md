# Development rules

- Maintain C# / .NET 10 LTS, nullable reference types and warning-free builds.
- Read PROJECT.md, ARCHITECTURE.md and ROADMAP.md before changing scope. Phase 02 interface and branding are approved and administratively complete at v0.2.0. Phase 03 copy operations are now explicitly authorized. Keep search read-only; transfers use separate Core/Infrastructure services and only write to the confirmed destination. The user approved the Phase 03 interface/copy workflows on 2026-11-30; baseline v0.3.0 is closed locally. This approval does not certify pending environmental validation. Phase 04 requires its separately supplied scope; no remote publication is authorized.
- Core must not reference Infrastructure, Desktop, WPF or external services. Infrastructure implements Core contracts.
- The search engine is read-only: enumerate names and metadata only. Never open document contents, execute found files, change permissions, copy, move, rename, delete or overwrite searched entries.
- No telemetry, integrated AI, mandatory service, subscription, persistent index or administrative runtime requirement.
- Use BCL APIs first. Before adding packages, record necessity, license, maintenance and commercial-use compatibility in docs/DEPENDENCIES.md. Core/Infrastructure have no external NuGet dependencies; Desktop uses the approved CommunityToolkit.Mvvm package.
- Scan each directory at most once per operation, regardless of term count. Do not follow directory reparse points. Preserve cancellation, bounded regex execution and progressive delivery.
- Preserve input as strings, including leading zeros. Keep term counts separate from unique entry counts. Never call unmatched terms definitively absent after errors or cancellation.
- Use temporary, reproducible synthetic fixtures. Verify absolute cleanup paths before recursive deletion; never use personal or corporate datasets. Do not require administrator access for tests.
- Run Release build and xUnit tests after engine changes; record actual results. Benchmark claims require measured data and documented methodology.
- Keep user-facing messages and future UI in English. Documentation may be in Portuguese or English; keep terminology consistent.
- Update README, roadmap, architecture, changelog and validation notes to match real behavior. Do not mark incomplete or untested work complete.
- Do not create empty future-phase projects, scaffolding or placeholder implementations.
- Desktop shell actions (Open, Reveal, Copy path/diagnostics, Properties) require explicit user interaction and belong in Desktop services, never the search engine. Do not add file transfer, rename, delete or file clipboard operations during Phase 02.
- Keep path validation and filesystem calls off the WPF dispatcher. Bound incremental delivery, retain path-based selection across filters/views, and verify grouped/list container virtualization with synthetic fixtures.
- Do not commit SDKs, caches, generated datasets, bin/obj, test artifacts or credentials. Do not make commits or publish without a user request.
