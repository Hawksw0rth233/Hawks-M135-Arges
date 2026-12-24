using System;
using System.Collections.Generic;
using System.Linq;
using Comfort.Common;
using Diz.Resources;
using EFT;
using EFT.Ballistics;
using EFT.InventoryLogic;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using UnityEngine;
using LightStates = Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<EFT.LightsState>;

namespace Hawks.Arges
{
    public sealed partial class SpinUp
    {
        private sealed class HookBeginToggle0(System.Reflection.MethodBase target) : ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;

            [PatchPrefix]
            static void Prefix(
                Player.FirearmController __instance,
                ref bool animated,
                out (bool active, bool animated) __state
            ) => BeginToggle(__instance, ref animated, out __state);

            [PatchPostfix]
            static void Postfix(
                Player.FirearmController __instance,
                (bool active, bool animated) __state,
                bool __result,
                LightStates __0
            ) => EndToggle(__instance, __state, __result, __0);
        }

        private sealed class HookIncludeLaserState1(System.Reflection.MethodBase target)
            : ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;

            [PatchPostfix]
            static void Postfix(
                FirearmHandsInputTranslator __instance,
                ref Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<LightsState> __result
            ) => IncludeLaserState(__instance, ref __result);
        }

        private sealed class HookIncludeLaserComponent2(System.Reflection.MethodBase target)
            : ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;

            [PatchPostfix]
            static void Postfix(
                Player.FirearmController __instance,
                Il2CppSystem.Collections.Generic.Dictionary<string, LightComponent> __result
            ) => IncludeLaserComponent(__instance, __result);
        }

        private sealed class HookIncludeLaserMod3(System.Reflection.MethodBase target) : ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;

            [PatchPostfix]
            static void Postfix(
                Player.FirearmController __instance,
                Il2CppSystem.Collections.Generic.List<LightComponent> __result
            ) => IncludeLaserMod(__instance, __result);
        }

        Quaternion beamAxis;
        LaserBeam visibleBeam;
        Player.FirearmController laserController;
        Transform laserBody;
        Vector3 laserTip;
        LaserBeam beamPrefab;
        Action releaseLaserAsset;
        bool loadingBeam;
        float retryAt;

        const string LaserKey =
            "assets/content/items/mods/tactical/tactical_tt_dlp_tactical_precision_laser_sight.bundle";

        // Different managed wrappers can refer to the same IL2CPP weapon.
        // Keep only a small session cache, without adding components to saved items.
        static readonly Dictionary<nint, LightComponent> lights = new();
        static readonly Queue<nint> lightOrder = new();

        static LightComponent LightFor(Weapon weapon)
        {
            var key = weapon.Pointer;
            if (lights.TryGetValue(key, out var cached))
                return cached;
            var light = new LightComponent(weapon, new LightLaserTemplate { ModesCount = 1 });
            if (lightOrder.Count >= 32)
                lights.Remove(lightOrder.Dequeue());
            lights.Add(key, light);
            lightOrder.Enqueue(key);
            return light;
        }

        static void BeginToggle(
            Player.FirearmController __instance,
            ref bool animated,
            out (bool active, bool animated) __state
        )
        {
            __state = default;
            if (__instance.Item is Weapon w && IsArges(w.TemplateId))
            {
                __state = (LightFor(w).IsActive, animated);
                animated = false;
            }
        }

        static void EndToggle(
            Player.FirearmController __instance,
            (bool active, bool animated) __state,
            bool __result,
            LightStates requested
        )
        {
            if (!__result || __instance.Item is not Weapon w || !IsArges(w.TemplateId))
                return;
            var light = LightFor(w);
            if (requested != null)
                foreach (var value in requested)
                    if (value != null && value.Id == w.Id)
                    {
                        if (light.IsActive != value.IsActive)
                            light.SetLightState(value);
                        break;
                    }
            if (light.IsActive == __state.active)
                return;
            var player = Singleton<GameWorld>.Instantiated
                ? Singleton<GameWorld>.Instance.MainPlayer
                : null;
            if (player && player.HandsController == __instance && __state.animated)
                player.PlayTacticalSound();
            if (player && player.HandsController == __instance)
                player.ProceduralWeaponAnimation?.HandsContainer?.HandsRotation?.AddAcceleration(
                    new Vector3(.6f, -.2f, .25f)
                );
        }

        void RegisterLaserCommands()
        {
            Register(
                new HookBeginToggle0(
                    AccessTools.Method(typeof(Player.FirearmController), "SetLightsState")
                )
            );
            Register(
                new HookIncludeLaserState1(
                    AccessTools.Method(typeof(FirearmHandsInputTranslator), "GetCurrentLightStates")
                )
            );
            Register(
                new HookIncludeLaserComponent2(
                    AccessTools.Method(typeof(Player.FirearmController), "GetCurrentLightStatus")
                )
            );
            Register(
                new HookIncludeLaserMod3(
                    AccessTools.Method(typeof(Player.FirearmController), "GetAllLightMods")
                )
            );
        }

        static void IncludeLaserState(
            FirearmHandsInputTranslator __instance,
            ref Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<LightsState> __result
        )
        {
            var w = __instance._controller?.Item;
            if (!IsArges(w?.TemplateId))
                return;
            int count = __result?.Length ?? 0;
            for (int i = 0; i < count; i++)
                if (__result[i]?.Id == w.Id)
                    return;
            var states =
                new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<LightsState>(
                    count + 1
                );
            for (int i = 0; i < count; i++)
                states[i] = __result[i];
            states[count] = LightFor(w).GetLightState();
            __result = states;
        }

        static void IncludeLaserComponent(
            Player.FirearmController __instance,
            Il2CppSystem.Collections.Generic.Dictionary<string, LightComponent> __result
        )
        {
            if (__instance.Item is Weapon w && IsArges(w.TemplateId))
                __result[w.Id] = LightFor(w);
        }

        static void IncludeLaserMod(
            Player.FirearmController __instance,
            Il2CppSystem.Collections.Generic.List<LightComponent> __result
        )
        {
            if (__instance.Item is Weapon w && IsArges(w.TemplateId))
            {
                var light = LightFor(w);
                if (!__result.Contains(light))
                    __result.Add(light);
            }
        }

        async void LoadNativeBeam()
        {
            if (loadingBeam || Time.unscaledTime < retryAt || !Singleton<IEasyAssets>.Instantiated)
                return;
            loadingBeam = true;
            try
            {
                var assets = Singleton<IEasyAssets>.Instance;
                var token = assets.Retain(
                    new Il2CppSystem.Collections.Generic.List<string> { LaserKey }
                );
                releaseLaserAsset = () => token.Release();
                await EasyAssetsExtensions.LoadBundles(token);
                if (!this)
                    return;
                var device = assets.GetAsset<GameObject>(LaserKey);
                var beams = device.GetComponentsInChildren<LaserBeam>(true);
                beamPrefab = beams.FirstOrDefault(b => b.transform.parent.name == "VIS_000");
                if (!beamPrefab)
                    throw new InvalidOperationException("Arges: missing DLP visible laser");
            }
            catch (Exception e)
            {
                releaseLaserAsset?.Invoke();
                releaseLaserAsset = null;
                retryAt = Time.unscaledTime + 10;
                if (this)
                    Logger.LogError(e);
            }
            finally
            {
                loadingBeam = false;
            }
        }

        void HideBeam()
        {
            if (visibleBeam && visibleBeam.gameObject.activeSelf)
                visibleBeam.gameObject.SetActive(false);
        }

        void ClearLaser()
        {
            HideBeam();
            if (visibleBeam)
                Destroy(visibleBeam.gameObject);
            visibleBeam = null;
            laserBody = null;
            laserController = null;
        }

        void DisposeLaser()
        {
            ClearLaser();
            lights.Clear();
            lightOrder.Clear();
        }

        static bool FindEmitter(
            Player.FirearmController controller,
            Transform rig,
            out Transform body,
            out Vector3 tip
        )
        {
            tip = default;
            // The gameplay fireport is temporarily offset outside camera rendering.
            // Use the visible rotor instead. Gatling has a shorter barrel.
            body = rig.GetComponentsInChildren<Transform>(true)
                .FirstOrDefault(t =>
                    t.name == "ArgesFireRotor"
                    && t.gameObject.activeInHierarchy
                    && t.Find("Barrel_Standard")
                );
            if (!body)
                return false;
            var barrel = body.Find("Barrel_Standard");
            var face = new Vector3(
                controller.Item.TemplateId == WesternId ? -.00665881f : -.00669925f,
                0f,
                -.001457172f
            );
            // Project the end plane onto the rotation axis, avoiding any radial wobble.
            tip = Vector3.Project(
                body.InverseTransformPoint(barrel.TransformPoint(face)),
                Vector3.down
            );
            return true;
        }

        bool BindLaser(Player player, Player.FirearmController controller)
        {
            var rig = controller.HandsHierarchy?.Self;
            if (!rig)
                return false;
            if (
                laserController == controller
                && visibleBeam
                && laserBody
                && laserBody.IsChildOf(rig)
            )
                return true;
            ClearLaser();
            if (!beamPrefab)
            {
                LoadNativeBeam();
                return false;
            }
            if (!FindEmitter(controller, rig, out laserBody, out laserTip))
                return false;
            var clone = Instantiate(beamPrefab.gameObject, laserBody, false);
            clone.transform.localPosition = laserTip;
            clone.SetActive(false);
            clone.name = "Arges DLP VIS";
            visibleBeam = clone.GetComponent<LaserBeam>();
            visibleBeam.RayStart = 0f;
            visibleBeam.SetOwner(true);
            laserController = controller;
            return true;
        }

        void UpdateLaser()
        {
            var player = Singleton<GameWorld>.Instantiated
                ? Singleton<GameWorld>.Instance.MainPlayer
                : null;
            if (
                !player
                || !(
                    player.HandsController?.TryCast<Player.FirearmController>()
                    is Player.FirearmController controller
                )
                || !(controller.Item is Weapon weapon)
                || !IsArges(weapon.TemplateId)
            )
            {
                if (laserController != null)
                    ClearLaser();
                return;
            }

            if (
                !LightFor(weapon).IsActive
                || player.IsInventoryOpened
                || !BindLaser(player, controller)
                || !laserBody.gameObject.activeInHierarchy
            )
            {
                HideBeam();
                return;
            }

            // Parallel zero: follow the weapon axis, without sampling ammo or the next spread offset.
            var direction = controller.WeaponDirection.normalized;
            if (direction.sqrMagnitude < .99f)
            {
                HideBeam();
                return;
            }

            beamAxis = Quaternion.LookRotation(direction);
            SyncLaserOrigin(false);
            if (!visibleBeam.gameObject.activeSelf)
                visibleBeam.gameObject.SetActive(true);
        }

        void SyncLaserOrigin(bool rendering)
        {
            if (!visibleBeam || !laserBody)
                return;
            var origin = laserBody.TransformPoint(laserTip);
            if (!rendering && gripPort && laserBody.IsChildOf(gripPort.parent))
            {
                var camera = Camera.main;
                var owner = gripFovOwner;
                if (camera && owner && owner.PlayerBones.RightPalm)
                    origin = GripPose(camera.transform, owner.PlayerBones.RightPalm.position)
                        .MultiplyPoint3x4(origin);
            }
            visibleBeam.transform.SetPositionAndRotation(origin, beamAxis);
            // Native LateUpdate caches a world matrix before ApplyGrip moves the viewmodel.
            // Keep native beam shape, length, direction, and hit point.
            if (!rendering || visibleBeam._beamInfo == null)
                return;
            var matrix = visibleBeam._beamInfo.BeamTransform;
            matrix.m03 = origin.x;
            matrix.m13 = origin.y;
            matrix.m23 = origin.z;
            visibleBeam._beamInfo.BeamTransform = matrix;
        }

        static float PredictDispersion(
            Player player,
            Player.FirearmController controller,
            Weapon weapon,
            Ammo ammo
        )
        {
            var settings = Singleton<GlobalConfiguration>.Instance.Overheat;
            float heat = weapon.AllowOverheat
                ? Mathf.Clamp(
                    weapon.GetCurrentOverheat(GameHelper.PastTime, settings, out _)
                        + weapon.GetShotOverheat(ammo.HeatFactor, settings.ModHeatFactor, out _),
                    settings.MinOverheat,
                    settings.MaxOverheat
                )
                : 0f;
            float heatSpread =
                heat >= settings.OverheatProblemsStart
                    ? Mathf.Lerp(
                        1f,
                        settings.MaxCOIIncreaseMult,
                        Mathf.InverseLerp(
                            settings.OverheatProblemsStart,
                            settings.MaxOverheat,
                            heat
                        )
                    )
                    : 1f;
            float durability = weapon.Repairable.Durability;
            if (durability > 0f)
            {
                float wearHeat =
                    Mathf.Clamp(heat, settings.OverheatProblemsStart, settings.MaxOverheat) / 100f;
                float wear = weapon.GetDurabilityLossOnShot(
                    ammo.DurabilityBurnModificator,
                    Mathf.Lerp(settings.DurReduceMinMult, settings.DurReduceMaxMult, wearHeat - 1f),
                    player.Skills.WeaponDurabilityLosOnShotReduce.Value,
                    out _
                );
                durability = Mathf.Max(0f, durability - wear);
            }

            var buff = weapon.Buff;
            bool wearsOff =
                weapon.Repairable.Durability > 0f
                && durability < Math.Max(buff.ThresholdDurability, .5);
            float buffSpread = wearsOff ? 1f : (float)buff.WeaponSpread;
            float deviation = weapon.GetBarrelDeviation(durability) * buffSpread;
            return controller.COI
                * ammo.AmmoFactor
                * heatSpread
                * deviation
                * (Mathf.Approximately(buffSpread, 0f) ? 1f : buffSpread);
        }
    }
}
