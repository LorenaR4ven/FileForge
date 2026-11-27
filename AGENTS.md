# Development rules

- Maintain C# / .NET 10 LTS, nullable reference types and warning-free builds.
- Read PROJECT.md, ARCHITECTURE.md and ROADMAP.md before changing scope. Stop at Phase 01 unless the user authorizes another phase.
- Core must not reference Infrastructure, Desktop, WPF or external services. Infrastructure implements Core contracts.
- The search engine is read-only: enumerate names and metadata only. Never open document contents, execute found files, change permissions, copy, move, rename, delete or overwrite searched entries.
- No telemetry, integrated AI, mandatory service, subscription, persistent index or administrative runtime requirement.
- Use BCL APIs first. Before adding packages, record necessity, license, maintenance and commercial-use compatibility in docs/DEPENDENCIES.md. Runtime projects currently have no NuGet dependencies.
- Scan each directory at most once per operation, regardless of term count. Do not follow directory reparse points. Preserve cancellation, bounded regex execution and progressive delivery.
- Preserve input as strings, including leading zeros. Keep term counts separate from unique entry counts. Never call unmatched terms definitively absent after errors or cancellation.
- Use temporary, reproducible synthetic fixtures. Verify absolute cleanup paths before recursive deletion; never use personal or corporate datasets. Do not require administrator access for tests.
- Run Release build and xUnit tests after engine changes; record actual results. Benchmark claims require measured data and documented methodology.
- Keep user-facing messages and future UI in English. Documentation may be in Portuguese or English; keep terminology consistent.
- Update README, roadmap, architecture, changelog and validation notes to match real behavior. Do not mark incomplete or untested work complete.
- Do not create empty future-phase projects, scaffolding or placeholder implementations.
- Do not commit SDKs, caches, generated datasets, bin/obj, test artifacts or credentials. Do not make commits or publish without a user request.
