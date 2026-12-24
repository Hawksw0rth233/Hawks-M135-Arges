using BepInEx.Configuration;
using EFT.InventoryLogic;
using HarmonyLib;
using SPTushonka.Reflection.Patching;

namespace Hawks.Arges
{
    public sealed partial class SpinUp
    {
        private sealed class HookOnWeaponCreated0(System.Reflection.MethodBase target) : ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;

            [PatchPostfix]
            static void Postfix(Weapon __instance) => OnWeaponCreated(__instance);
        }

        ConfigEntry<int> configuredFireRate;
        WeaponTemplate argesTemplate,
            westernTemplate;

        void RegisterFireRate()
        {
            configuredFireRate = Config.Bind(
                "Weapon",
                "Fire rate (RPM)",
                1805,
                new ConfigDescription(
                    "Automatic fire rate for the M135 Arges. Takes effect on the next burst.",
                    new AcceptableValueRange<int>(60, 6000)
                )
            );
            configuredFireRate.SettingChanged += (sender, args) => ApplyFireRate();
            var constructor = AccessTools.Constructor(
                typeof(Weapon),
                new[] { typeof(string), typeof(WeaponTemplate) }
            );
            Register(new HookOnWeaponCreated0(constructor));
        }

        static void OnWeaponCreated(Weapon __instance)
        {
            if (!IsArges(__instance.TemplateId))
                return;
            if (__instance.TemplateId == WesternId)
                instance.westernTemplate = __instance.GetTemplate<WeaponTemplate>();
            else
                instance.argesTemplate = __instance.GetTemplate<WeaponTemplate>();
            instance.ApplyFireRate();
        }

        void ApplyFireRate()
        {
            if (westernTemplate != null)
                westernTemplate.bFirerate = configuredFireRate.Value;
            if (argesTemplate != null)
                argesTemplate.bFirerate = configuredFireRate.Value;
        }
    }
}
