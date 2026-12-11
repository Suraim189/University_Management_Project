# Changelog

All notable changes to CampusConnect are documented here. Format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/); versioning follows [Semantic Versioning](https://semver.org/).

## [Unreleased]

### Planned
- Phase 4: CSV persistence and startup index rebuild.
- Phases 5–16: authentication, dashboard, modules, integration, testing and demo.

## [0.3.0] — 2026-12-11

### Added
- Custom data structures in `CampusConnect/DataStructures/`: `CustomLinkedList<T>`, `CustomStack<T>`, `CustomQueue<T>`, `CustomBST<T>`, `CustomHashTable<TKey,TValue>`, `CustomMinHeap<T>`, `CustomMaxHeap<T>`, `CustomGraph<TVertex>`.
- Algorithms in `CampusConnect/Algorithms/`: linear and binary search; bubble, selection, insertion, merge and quick sort; recursive DFS, Dijkstra and Prim.
- `DijkstraResult<TVertex>`, `PrimResult<TVertex>` and `GraphEdge<TVertex>` result types.
- 51 xUnit tests for structures, algorithms, collisions, resizing, stability, disconnected graphs and invalid input.

### Changed
- `DSA_GUIDE.md` documents the implemented API surface and Phase 3 test status.

## [0.2.0] — 2026-12-11

### Added
- `CampusConnect.sln`, WinForms project targeting `net8.0-windows`, and the layered folder skeleton.
- Phase 1 startup form and application entry point.
- All entity models: `User`, `Student`, `Faculty`, `Department`, `Facility`, `Reservation`, `Complaint`, `Event`, `EventRegistration`, `Activity`, `CampusLocation`, `CampusEdge`.
- Enums: `Role`, `ReservationStatus`, `ComplaintStatus`, `Priority`, `EventStatus`, `RegistrationStatus`.
- `ValidationHelper` and `ValidationException` covering required text, email, phone, capacity, ranges, dates, enums and PBKDF2 hash format.
- `CampusConnect.Tests` with model-construction and validation tests (32 tests).
- `global.json`, `.editorconfig` and `.gitignore` updates.

### Changed
- Roadmap, phase log, setup guide and ADRs updated to reflect Phases 1–2.

## [0.1.0] — 2026-12-11

### Added
- `README.md` — project overview, features, DSA coverage, documentation index.
- `ARCHITECTURE.md` — layers, dependency rules, startup/request flows, index synchronization, persistence and security.
- `DATA_MODEL.md` — entities, enums, relationships, validation, CSV schema and sample rows.
- `DSA_GUIDE.md` — class/API contracts, complexities, algorithm rules, edge cases, viva checklist.
- `MODULES.md` — per-module features, workflows, screens and business rules.
- `ROADMAP.md` — 16-phase waterfall plan, gates, 10-week schedule, definition of done.
- `TESTING.md` — test strategy, DSA/module matrices, failure cases, acceptance checklist.
- `CONTRIBUTING.md` — branching, commits, PR checklist, coding standards, data/doc rules.
- `AGENTS.md` — rules and workflow for AI coding assistants.
- `docs/SETUP.md` — prerequisites, build/run, tests, data reset, troubleshooting.
- `docs/AI_WORKFLOW.md` — master, per-class, review and test prompt templates.
- `docs/DECISIONS.md` — ADRs 001–012.
- `docs/TEAM.md` — ownership, roles, viva prep and handover.
- `docs/DEMO_SCRIPT.md` — final demonstration walkthrough and fallback plan.
- `docs/PHASE_LOG.md` — phase log and gate checklist.
- `docs/FAQ.md` — common questions and scope clarifications.
- `docs/GLOSSARY.md` — terminology.
- `.gitignore` — .NET/Visual Studio build and local artifacts.
