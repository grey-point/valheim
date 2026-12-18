# Bone Spire 0.2.1 verification

The automated suites cover protection, inventory access, storage, destruction, lantern interactions, configuration, materials, mesh structure and managed API bindings.  RecoveryTests simulates destruction callbacks, persistence and network ownership by default.  Pass NativeRecoverySource to select a local implementation instead.  ConfigTests requires the installed Jotunn and BepInEx assemblies.

MeshTests checks twenty growth stages, three mesh detail levels, the rope hanger and four lantern clearances.  Run `python Tests/Diagnostics/verify_geometry.py` from the project directory with NumPy installed to check projected triangle edges against the lantern envelope.

In-game verification is still needed for actual inventory transfers, multiplayer sync, light placement, rendering performance and saved worlds.

The 0.2.0 candidate passed eight automated suites using a compile-only Jotunn reference.  The 20 Jotunn member signatures matched the published 0.1.11 plugin.  The operator reported a successful in-game test.  Live multiplayer synchronization remains unverified.
The 0.2.1 binary updates the tested DLL in place for the rope tint and version.  In-game review is pending.
