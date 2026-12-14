# TW04 — common automatic-rotation dispatch correction

The actual released assembly was produced with .NET SDK 9.0.321 (Roslyn csc), Mono.Cecil 0.11.3, and the TW03 development DLL. This is a managed binary patch, not a complete upstream source rebuild. No FFXIV client was run. 

1. Extract WrathCombo.dll from the public TW03 1.0.1.27 package identified in validation.json. Run `python Normalize04.py base <public-dll> TW03.dll` to verify and reverse the eight previous release version bytes.
2. Compile Patch04.cs as an optimized net9.0 console program referencing Mono.Cecil 0.11.3. Run it with TW03.dll and an output DLL path. It must produce the exact intermediate SHA-256 required by Normalize04.py. Run `python Normalize04.py release <intermediate> TW04.dll` to normalize the five Win32 version-resource bytes and verify the final output hash.
3. Compile Audit04.cs and Replay04.cs separately as net9.0 console programs referencing Mono.Cecil. Run each with the public TW03 DLL and final TW04 DLL. Audit checks every existing method, fields, dependencies, exception handler boundaries and branch targets. Replay interprets the actual modified method tails with simulated action-handled booleans; it is not a game runtime simulation.
4. The original TW03 LB helper and TW02b opener helper suites were recompiled and run against the final TW04 DLL as isolated fixtures; see the captured logs. The five changed instructions are confined to ProcessAutoActions. The prior role helpers' boolean semantics are retained; in particular AoE true can mean handled rather than confirmed by the game.
5. Package changes are limited to WrathCombo.dll and WrathCombo.json. Other ZIP entries, licenses and dependencies are retained byte-for-byte. Manifest version and assembly version are 1.0.1.28.

Scope: this corrects one proven dispatch-flow defect (DPS handled path returning false; tank/healer results ignored). It does not establish or repair every cause of cross-frame request overlap, BMR warnings, or the PvE LB symptom. Live compatibility and efficacy remain pending. No global throttle, native memory writes, IPC contract, opener algorithm or LB guard changes are introduced.
