# M135 Arges for SPT

Version 1.2.0 targets SPT 5.0.x. The previous 1.1.3 release remains available for SPT 4.1.6.

Peacekeeper sells the M135 Arges and its brass-and-wood "Gatling" variant. The two models share weapon mastery and accept either 500-round belt. The "Gatling" costs $2,160 at loyalty level 4, with one available per restock. Its weapon and matching belt are excluded from the flea market by default.

In F12, open **M135 Arges spin-up → Weapon → Fire rate (RPM)**. The default is 1,805 RPM. Changes apply on the next burst. Existing settings carry over.

## Fika 3

Install the same Arges package on the host, all clients and any headless host. Set the same RPM on each machine. Fika carries the firing direction and tactical light state. Remote players replay the rotating barrels and laser without applying spread or the trigger delay again. Pre-spinning without firing stays local. Single-player use requires no Fika installation.

## Build the plugins

Use the .NET 10 SDK and the NuGet sources in this repository. Run these commands from the repository root, substituting your SPT installation directory.

    dotnet build Client/Hawks.Arges.Client.csproj -c Release
    dotnet build Server/Hawks.Arges.Server.csproj -c Release "-p:SPTRoot=E:/SPT 5.0.0"

The client DLL and Client/inspect-rotor.txt belong in BepInEx/plugins/Hawks-Arges. The server DLL and bundles.json belong in SPT_Runtime/user/mods/Hawks-Arges. The four bundles from the matching release go in its bundles/hawks subdirectory.

## Assets

The Editor directory preserves the earlier Unity 2022 asset pipeline for reference. The 5.0 release uses updated animation and audio data and a separate set of "Gatling" assets. Building the plugins does not rebuild those bundles. The original project assets and game libraries are external to this repository.

## License

The MIT license applies to original mod code. PAYDAY 2, PAYDAY 3 and Escape from Tarkov models, animation data, audio, textures and other third-party assets remain the property of their respective owners.
