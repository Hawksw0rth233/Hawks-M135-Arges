# M135 Arges for SPT

Release 1.1.3 targets SPT 4.1.6. Extract the release ZIP into the folder containing EscapeFromTarkov.exe.

In the F12 configuration manager, open **M135 Arges spin-up → Weapon → Fire rate (RPM)**. The default is 1337 RPM. Changes apply on the next burst.

## Build the plugins

With the .NET 10 SDK installed, run these commands from the repository root. Substitute your SPT installation directory.

    dotnet build Client/Hawks.Arges.Client.csproj -c Release "-p:SPTRoot=E:/SPT 4.1.6"
    dotnet build Server/Hawks.Arges.Server.csproj -c Release "-p:SPTRoot=E:/SPT 4.1.6"

Install the client DLL and Client/inspect-rotor.txt in BepInEx/plugins/Hawks-Arges. Install the server DLL and bundles.json in SPT_Runtime/user/mods/Hawks-Arges, with the two asset bundles under bundles/hawks.

## Unity assets

Editor contains the Unity asset build scripts and animation samples. Rebuilding the bundles requires the project-specific Unity 2022.3.43f1 WTT SDK assets, prepared prefabs, animation controllers, and PAYDAY 3 conversion inputs. These inputs and game libraries are external to this source repository. The scripts use paths relative to the Unity project root. Place the editor C# scripts in Assets/Editor; provide Editor/*.txt, Editor/anim-audio.json and the Client and bundles directories at the project root.

To reproduce the 1.1.3 arm bake, put the unmodified 1.1.2 weapon bundle at `right-arm-bake/before.bundle` in the Unity project. Run `ArgesRightArmBake.Run`, then run `python Editor/merge_right_arm_clips.py right-arm-bake` and `ArgesRightArmBake.Verify`. The repaired weapon bundle is `right-arm-bake/after.bundle`. Set `HAWKS_ARGES_BAKE_WORK` to use another directory and pass the same directory to the Python script.

## License

The MIT license applies to original mod code. PAYDAY 2, PAYDAY 3 and Escape from Tarkov models, animation data, audio, textures and other third-party assets remain the property of their respective owners.
