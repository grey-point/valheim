# Recovered packages

User-supplied on 2026-11-27. All five unique ZIP archives passed ZIP CRC validation. The two uploaded 0.11.2 source copies were byte-identical; retain one. Original ZIP bytes are unchanged in the prepared import bundle. **The archives themselves are pending import into GitHub; this inventory is not evidence that they have been committed.** See `SHA256SUMS.txt` for intended paths and hashes.

| Package | Bytes | Contents |
| --- | ---: | --- |
| DarkCellars 0.1.1-alpha | 25,551 | Compiled DLL, manifest, icon, README, changelog, testing and build metadata |
| LoxWagon 0.11.1 | 4,368,781 | Install package |
| LoxWagon 0.11.2 | 4,422,622 | Install package |
| LoxWagon 0.11.2 source | 9,952,744 | 144 archive entries: C# source, geometry, authoring assets, scripts, validation and documentation |
| LoxWagon 0.11.3 | 4,302,603 | Recovery release; DLL SHA-256 matches the previously recorded hash |

DarkCellars build metadata reports compilation with warnings as errors and 29 regression checks passed; it explicitly reports no Unity scene or in-game compatibility test. Its compiled DLL matches its recorded hash. The 0.11.2 source is historical, not the exact 0.11.3 runtime source. The 0.11.3 release restores the 0.11.0 behavior. Do not treat 0.11.2 as current source or substitute it for the missing 0.11.3 source.

Still missing: LoxWagon 0.11.0 and 0.11.3 original source packages, DarkCellars original source, and BoneSpire source and install packages. No new build or game testing performed.
