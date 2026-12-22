# Phase 3: Testability Seams - Discussion Log

> **Audit trail only.** Do not use as input to planning, research, or execution agents.
> Decisions are captured in CONTEXT.md — this log preserves the alternatives considered.

**Date:** 2026-12-22
**Phase:** 3-Testability Seams
**Areas discussed:** How statics forward, How far call sites migrate, Test doubles and packages

Note: `/gsd-discuss-phase 2` was invoked. Phase 2 was already complete and verified, so the user chose to discuss Phase 3 instead.

---

## How statics forward

| Option | Description | Selected |
|--------|-------------|----------|
| Minimal AppServices now | Seams + settable `Current`; grown in Phase 8 | ✓ |
| Per-seam static holders | Separate backing field per static; no AppServices until Phase 8 | |
| You decide | | |

| Option | Description | Selected |
|--------|-------------|----------|
| NullLogger by default | `Program.helper` retyped to `ILogger`, Main swaps in `Helper` | ✓ |
| Keep null, tests must set it | | |

| Option | Description | Selected |
|--------|-------------|----------|
| Accessor owns it | `Program.settings` forwards to the accessor's `Current` | ✓ |
| Accessor reads Program.settings | Wraps `() => Program.settings` | |
| You decide | | |

| Option | Description | Selected |
|--------|-------------|----------|
| Inject via ctor = parallel | Only `AppServices.Current`/legacy-static tests are serial | ✓ |
| All seam tests serial | | |

---

## How far call sites migrate

| Option | Description | Selected |
|--------|-------------|----------|
| Instance clients + static facade | GitHub/smapi.io instances with injected HttpClient; NexusSession factory | ✓ |
| Static classes, settable HttpClient | | |
| Full client refactor now | Pull the Phase 5 matrix forward | |

| Option | Description | Selected |
|--------|-------------|----------|
| Utilities + named flows | All `Utilities/`; Views wait for extraction | ✓ |
| Every call site now | | |
| Only the four SC2 behaviours | | |

| Option | Description | Selected |
|--------|-------------|----------|
| Migrate VMs + Utilities now | 3 VMs + `Utilities` `DateTime.Now` | ✓ |
| Seams only, migrate later | | |

| Option | Description | Selected |
|--------|-------------|----------|
| FIX-01 commit in Phase 3 | Fix when the fix is needed for an SC | ✓ |
| Pin only, fix in Phase 5 | | |

---

## Test doubles and packages

| Option | Description | Selected |
|--------|-------------|----------|
| MS TimeProvider.Testing | Official `FakeTimeProvider` | ✓ |
| Hand-written fake | | |

| Option | Description | Selected |
|--------|-------------|----------|
| Rx TestScheduler | Microsoft.Reactive.Testing virtual time | ✓ |
| ImmediateScheduler only | | |

| Option | Description | Selected |
|--------|-------------|----------|
| NetArchTest.Rules | IL scan incl. method bodies | ✓ |
| Hand-written reflection | | |
| Hand-written Cecil/IL scan | | |

| Option | Description | Selected |
|--------|-------------|----------|
| Hand-written StubHttpMessageHandler | | |
| RichardSzalay.MockHttp | Mature fluent matching library | ✓ |

**Notes:** MockHttp was chosen over the recommended hand-written stub.

---

## Claude's Discretion

- `ILogger` shape (keep `Helper.Status`), location and visibility of the abstractions, how `AppServices.Current` is initialised, `IAppPaths` mutability, exact package versions.

## Deferred Ideas

- Client error-matrix tests → Phase 5
- Views' `Process.Start`/`DateTime.Now` sites → Phases 4–7
- Full composition root → Phase 8
- Non-SC bugs found → fixed in Phase 5
