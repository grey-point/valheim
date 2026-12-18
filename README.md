# Valheim mods

**Public repository** for four Valheim mods by greypoint.  Each mod includes its source code, assets, and compiled release package.

| Mod | What it does | Download | Source and installation |
| --- | --- | --- | --- |
| [LoxWagon](LoxWagon/) | Hitch a lox to a cargo wagon or a covered traveling camp. | [0.11.3 ZIP](https://github.com/grey-point/valheim/raw/refs/heads/main/LoxWagon/releases/LoxWagon-0.11.3.zip) | [LoxWagon guide](LoxWagon/source/current/) |
| [Bone Spire](BoneSpire/) | Fill spires with Bone Fragments to expand the area protected from hostile spawns. | [0.2.0 test](BoneSpire/releases/) · [0.1.11 ZIP](https://gcdn.thunderstore.io/live/repository/packages/greypoint-BoneSpire-0.1.11.zip) | [Bone Spire guide](BoneSpire/source/current/) |
| [DarkCellars](DarkCellars/) | Darken enclosed lower floors while preserving light from torches, fires, and lamps. | [0.1.1-alpha ZIP](https://github.com/grey-point/valheim/raw/refs/heads/main/DarkCellars/releases/DarkCellars-0.1.1-alpha.zip) | [DarkCellars guide](DarkCellars/source/current/) |
| [Ninefold Gate](NinefoldGate/) | Build a stone portal with a glowing rune dial. | [0.1.6 test ZIP](https://github.com/grey-point/valheim/raw/refs/heads/main/NinefoldGate/releases/NinefoldGate-0.1.6-test.zip) | [Ninefold Gate guide](NinefoldGate/source/current/) |

## Installation

Download the ZIP for the mod you want and follow its guide.  GitHub’s **Code → Download ZIP** includes the entire development archive.

- **LoxWagon** requires BepInExPack Valheim and Jötunn.  Version 0.11.3 restores 0.11.0 gameplay and inventory behavior.  Multiplayer is unsupported.
- **Bone Spire** requires BepInExPack Valheim and Jötunn.  For multiplayer, install the same version on the server and each client.
- **DarkCellars** requires BepInExPack Valheim.  Install this alpha on each client that should use the effect.  The dedicated server does not need it.
- **Ninefold Gate** requires BepInExPack Valheim.  Model 21 is pending in-game verification.

## Development archive

For LoxWagon and DarkCellars, each mod’s `source/current/` directory contains the extracted files from its original source ZIP.  The original source and release ZIPs are in `source/` and `releases/`.  Earlier packages are in [LoxWagon history](LoxWagon/archive/) and [Bone Spire history](BoneSpire/archive/).

See the [package inventory](RECOVERED-PACKAGES.md) and [SHA-256 checksums](SHA256SUMS.txt) for all 32 original ZIPs.  These checks verify file integrity.  Compatibility with the latest Valheim build has not been tested as part of this import.
