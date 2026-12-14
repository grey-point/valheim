# Original package inventory

The November 27, 2026 recovery yielded 32 original ZIPs totaling 359,368,723 bytes.  The December 14 import preserved all 32 byte for byte and extracted 226 files from the three current source packages.

| Mod | Current version | Files in current source | Current ZIPs | Earlier ZIPs |
| --- | --- | ---: | ---: | ---: |
| [LoxWagon](LoxWagon/) | 0.11.3 | 129 | 2 | 16 |
| [Bone Spire](BoneSpire/) | 0.1.9 | 80 | 2 | 10 |
| [DarkCellars](DarkCellars/) | 0.1.1-alpha | 17 | 2 | 0 |

## Coverage

- **LoxWagon** includes source and release packages for every version from 0.10.5 through 0.11.3.  The 0.11.0 and 0.11.3 DLL checksums match the historical delivery records.
- **Bone Spire** includes source and release packages for 0.1.4, 0.1.5, 0.1.7, and 0.1.9.  Only release packages are available for 0.1.1, 0.1.2, 0.1.3, and 0.1.6.  The recovered 0.1.2 and 0.1.6 source copies failed ZIP validation and were excluded.
- **DarkCellars** includes the alpha source and matching release.  The DLL matches its [build record](DarkCellars/source/current/BUILD-INFO.json), which reports 29 regression checks and no Unity scene or in-game testing.

## Verification

Each ZIP passed CRC validation and matched its entry in [SHA256SUMS.txt](SHA256SUMS.txt).  To verify a checkout from the repository root, run `sha256sum -c SHA256SUMS.txt` on Linux or `shasum -a 256 -c SHA256SUMS.txt` on macOS.

The import preserved the original binaries and assets.  It did not rebuild the mods or test gameplay.
