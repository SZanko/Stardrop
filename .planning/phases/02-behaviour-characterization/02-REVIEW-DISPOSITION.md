---
phase: 02-behaviour-characterization
source: 02-REVIEW.md
created: 2026-12-22
---

# Phase 02 Code Review Disposition

| ID | Severity | Finding | Disposition |
|----|----------|---------|-------------|
| WR-01 | warning | SettingsPersistenceTests.cs:275/:288 interpolate ints under current culture; sv_SE/ar_SA minus sign breaks JSON | fixed (invariant-culture formatting; verified under sv_SE, ar_SA, de_DE) |
| WR-02 | warning | LegacyStaticsMetaTests guard is file-level text heuristic; misses Toolkit.GetFileChecksum, Program.nxmLink/assetLoader/onBootStartSMAPI, Nexus.*, SMAPI.* | open |
| IN-01 | info | Literal U+FEFF in test rows (ManifestParserTests.cs:140, SettingsPersistenceTests.cs:181) | open |
| IN-02 | info | LegacyStaticsTestBase.Dispose non-virtual; throwing derived ctor would leave tripwire stuck | open |
| IN-03 | info | PersistedJson file:line comments will rot | open |
| IN-04 | info | ManifestParser builds JsonSerializerOptions twice per call | open |
