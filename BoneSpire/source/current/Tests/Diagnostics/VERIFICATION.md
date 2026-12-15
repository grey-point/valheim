# Bone Spire 0.1.11 verification

The automated suites check protection, inventory access and storage, removal, lighting interactions, configuration, materials, mesh structure and managed API bindings.  The recovery suite uses selected methods extracted from local Valheim assemblies.  It simulates persistence and network ownership.  It does not launch Unity.

MeshTests checks all twenty stages and all three viewing distances, including four lantern clearances.  The optional verify_geometry.py checks projected triangle edges against the lantern envelope.  Run it from the project directory with NumPy installed.  The cached renderer diagnostic only reports candidates after a matching game exception.  The engine may have already removed the affected piece.

Rebuilding the packaged models is unnecessary to compile the plugin.  To reproduce the Greater meshes, use Python with NumPy and SciPy and run python Scripts/crown.py OLD_ASSETS Assets, where OLD_ASSETS is the extracted 0.1.10 Assets directory.  The Lesser meshes are unchanged.  The native lantern mesh and rendered lighting require verification in Valheim.
