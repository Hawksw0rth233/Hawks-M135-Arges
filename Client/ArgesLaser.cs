using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Comfort.Common;
using Diz.Resources;
using EFT;
using EFT.Ballistics;
using EFT.InventoryLogic;
using HarmonyLib;
using UnityEngine;

namespace Hawks.Arges
{
    public sealed partial class SpinUp
    {
        // M135 model space. Centre of the forward circular end cap of the offset motor.
        static readonly Vector3 MotorFace = new Vector3(-.252f, -.20025f, .10125f);
        const float ImpactRange = 500f;
        static readonly int DistanceId = Shader.PropertyToID("_Distance");
        static readonly int IntensityId = Shader.PropertyToID("_Intensity");
        static readonly int SizeId = Shader.PropertyToID("_Size");
        static readonly int MaxDistanceId = Shader.PropertyToID("_MaxDist");
        static readonly int FactorId = Shader.PropertyToID("_Factor");
        static readonly int ColorId = Shader.PropertyToID("_Color");
        readonly TrajectoryCalculator laserTrajectory = new TrajectoryCalculator();
        readonly RaycastHit[] beamObstacles = new RaycastHit[16];
        Material beamOnly;
        Mesh impactMesh,
            beamMesh;
        MaterialPropertyBlock impactProperties,
            beamProperties;
        Light impactLight;
        int laserLayer,
            beamCollisionMask;
        Func<RaycastHit, bool> ignoreOwner;
        Player.FirearmController laserController;
        Transform laserBody;
        LaserBeam beamPrefab;
        Action releaseLaserAsset;
        bool loadingBeam;
        float retryAt;

        const string LaserKey =
            "assets/content/items/mods/tactical/tactical_tt_dlp_tactical_precision_laser_sight.bundle";

        sealed class SingleMode : ILightComponentTemplate
        {
            public int ModesCount => 1;
        }

        static readonly SingleMode mode = new SingleMode();
        static readonly ConditionalWeakTable<Weapon, LightComponent> lights =
            new ConditionalWeakTable<Weapon, LightComponent>();

        static LightComponent LightFor(Weapon weapon) =>
            lights.GetValue(weapon, w => new LightComponent(w, mode));

        static void BeginToggle(
            Player.FirearmController __instance,
            ref bool animated,
            out (bool active, bool animated) __state
        )
        {
            __state = default;
            if (__instance.Item is Weapon w && w.TemplateId == WeaponId)
            {
                __state = (LightFor(w).IsActive, animated);
                animated = false;
            }
        }

        static void EndToggle(
            Player.FirearmController __instance,
            (bool active, bool animated) __state,
            bool __result
        )
        {
            if (
                !__result
                || !(__instance.Item is Weapon w)
                || w.TemplateId != WeaponId
                || LightFor(w).IsActive == __state.active
            )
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
            patch.Patch(
                AccessTools.Method(typeof(Player.FirearmController), "SetLightsState"),
                prefix: new HarmonyMethod(typeof(SpinUp), nameof(BeginToggle)),
                postfix: new HarmonyMethod(typeof(SpinUp), nameof(EndToggle))
            );
            patch.Patch(
                AccessTools.Method(typeof(FirearmHandsInputTranslator), "GetCurrentLightStates"),
                postfix: new HarmonyMethod(typeof(SpinUp), nameof(IncludeLaserState))
            );
            patch.Patch(
                AccessTools.Method(typeof(Player.FirearmController), "GetCurrentLightStatus"),
                postfix: new HarmonyMethod(typeof(SpinUp), nameof(IncludeLaserComponent))
            );
            patch.Patch(
                AccessTools.Method(typeof(Player.FirearmController), "GetAllLightMods"),
                postfix: new HarmonyMethod(typeof(SpinUp), nameof(IncludeLaserMod))
            );
        }

        static void IncludeLaserState(
            FirearmHandsInputTranslator __instance,
            ref LightsState[] __result
        )
        {
            var w = __instance._controller?.Item;
            if (w?.TemplateId != WeaponId)
                return;
            Array.Resize(ref __result, __result.Length + 1);
            __result[__result.Length - 1] = LightFor(w).GetLightState();
        }

        static void IncludeLaserComponent(
            Player.FirearmController __instance,
            Dictionary<string, LightComponent> __result
        )
        {
            if (__instance.Item is Weapon w && w.TemplateId == WeaponId)
                __result[w.Id] = LightFor(w);
        }

        static void IncludeLaserMod(
            Player.FirearmController __instance,
            List<LightComponent> __result
        )
        {
            if (__instance.Item is Weapon w && w.TemplateId == WeaponId)
                __result.Add(LightFor(w));
        }

        async void LoadNativeBeam()
        {
            if (loadingBeam || Time.unscaledTime < retryAt || !Singleton<IEasyAssets>.Instantiated)
                return;
            loadingBeam = true;
            try
            {
                var assets = Singleton<IEasyAssets>.Instance;
                var token = assets.Retain(new[] { LaserKey });
                releaseLaserAsset = () => token.Release();
                await EasyAssetsExtensions.LoadBundles(token);
                if (!this)
                    return;
                var device = assets.GetAsset<GameObject>(LaserKey);
                beamPrefab = device
                    .GetComponentsInChildren<LaserBeam>(true)
                    .Single(b => b.transform.parent.name == "VIS_000");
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

        void ClearLaser()
        {
            if (impactLight)
                impactLight.enabled = false;
            laserBody = null;
            laserController = null;
            ignoreOwner = null;
        }

        void DisposeLaser()
        {
            ClearLaser();
            if (impactLight)
                Destroy(impactLight.gameObject);
            if (impactMesh)
                Destroy(impactMesh);
            if (beamMesh)
                Destroy(beamMesh);
            if (beamOnly)
                Destroy(beamOnly);
        }

        bool BindLaser(Player player, Player.FirearmController controller)
        {
            var rig = controller.HandsHierarchy?.Self;
            if (!rig)
                return false;
            if (laserController == controller && laserBody && laserBody.IsChildOf(rig))
                return true;
            if (!beamPrefab)
            {
                LoadNativeBeam();
                return false;
            }

            ClearLaser();
            laserBody = rig.GetComponentsInChildren<Transform>()
                .FirstOrDefault(node => node.name == "M135");
            if (!laserBody)
                return false;

            if (!beamMesh)
                CreateLaserGraphics();
            laserController = controller;
            ignoreOwner = hit => player.HasBodyPartCollider(hit.collider);
            return true;
        }

        void CreateLaserGraphics()
        {
            beamOnly = new Material(beamPrefab.BeamMaterial);
            beamOnly.SetFloat(FactorId, beamOnly.GetFloat(FactorId) * 4f);
            beamProperties = new MaterialPropertyBlock();
            impactProperties = new MaterialPropertyBlock();
            impactProperties.SetFloat(MaxDistanceId, ImpactRange);
            laserLayer = LayerMask.NameToLayer("Default");
            beamCollisionMask = beamPrefab.Mask | LayerMask.GetMask("HitCollider");
            impactMesh = CreateLaserQuad("Arges impact point", -1f, 1f, 1f);
            float width = beamPrefab.BeamSize;
            beamMesh = CreateLaserQuad("Arges beam", 0f, 1f, width);
            beamMesh.bounds = new Bounds(
                Vector3.forward * (ImpactRange / 2f),
                new Vector3(width * 2f, width * 2f, ImpactRange)
            );

            if (beamPrefab.UsePointLight)
            {
                impactLight = new GameObject("Arges impact light").AddComponent<Light>();
                impactLight.enabled = false;
                impactLight.type = LightType.Spot;
                impactLight.color =
                    beamPrefab.BeamMaterial.GetColor(ColorId)
                    * beamPrefab.BeamMaterial.GetFloat(FactorId);
                impactLight.range = beamPrefab.LightRange;
                impactLight.cookie = beamPrefab.Cookie;
                impactLight.shadows = LightShadows.None;
            }
        }

        static Mesh CreateLaserQuad(string name, float bottom, float top, float halfWidth) =>
            new Mesh
            {
                name = name,
                vertices = new[]
                {
                    new Vector3(-halfWidth, bottom),
                    new Vector3(halfWidth, bottom),
                    new Vector3(-halfWidth, top),
                    new Vector3(halfWidth, top),
                },
                uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one },
                triangles = new[] { 0, 1, 3, 3, 2, 0 },
            };

        void UpdateLaser()
        {
            var player = Singleton<GameWorld>.Instantiated
                ? Singleton<GameWorld>.Instance.MainPlayer
                : null;
            if (
                !player
                || !(player.HandsController is Player.FirearmController controller)
                || !(controller.Item is Weapon weapon)
                || weapon.TemplateId != WeaponId
            )
            {
                if (laserController != null)
                    ClearLaser();
                return;
            }

            if (impactLight && impactLight.enabled)
                impactLight.intensity = 0f;
            if (
                !LightFor(weapon).IsActive
                || player.IsInventoryOpened
                || !BindLaser(player, controller)
                || !laserBody.gameObject.activeInHierarchy
            )
                return;

            var fireport = controller.CurrentFireport;
            if (fireport == null || !fireport.Original)
                return;
            var ammo = weapon.HasChambers
                ? weapon.Chambers[0].ContainedItem as Ammo
                : weapon.GetCurrentMagazine()?.Cartridges?.Last as Ammo;
            if (ammo == null || ammo.IsUsed || ammo.InitialSpeed <= 0f)
                return;

            var origin = fireport.position;
            var direction = controller.WeaponDirection;
            controller.AdjustShotVectors(ref origin, ref direction);
            if (!controller.IsNoOffsetShooting())
            {
                var spread = SpreadAt(controller, NextSpreadIndex(controller));
                direction = (
                    direction * 100f + spread * PredictDispersion(player, controller, weapon, ammo)
                ).normalized;
            }

            var emitter = laserBody.TransformPoint(MotorFace);
            var view = Camera.main;
            if (view && player.FirstPersonPointOfView && player.PlayerBones.RightPalm)
                emitter = GripPose(view.transform, player.PlayerBones.RightPalm.position)
                    .MultiplyPoint3x4(emitter);

            bool found = TraceLaserImpact(
                origin,
                direction,
                ammo,
                weapon.SpeedFactor,
                out var hit,
                out var end
            );
            DrawLaserImpact(
                emitter,
                found ? hit.point : end,
                hit.normal,
                found && ammo.ProjectileCount == 1
            );
        }

        bool TraceLaserImpact(
            Vector3 origin,
            Vector3 direction,
            Ammo ammo,
            float speedFactor,
            out RaycastHit hit,
            out Vector3 end
        )
        {
            var velocity = direction * (ammo.InitialSpeed * speedFactor);
            var mask = BallisticsCalculatorConstants.HitMask;
            var previous = origin;
            hit = default;
            end = origin;
            laserTrajectory.Initialize(
                origin,
                velocity,
                ammo.BulletMassGram,
                ammo.BulletDiameterMilimeters,
                ammo.BallisticCoeficient
            );
            try
            {
                for (int step = 1; step < laserTrajectory.MaxAllowedLength; ++step)
                {
                    end = laserTrajectory.Next().position;
                    bool atLimit = (end - origin).sqrMagnitude >= ImpactRange * ImpactRange;
                    if (atLimit)
                        end = origin + (end - origin).normalized * ImpactRange;
                    if (
                        Shot.LinecastInBothSides(
                            previous,
                            end,
                            out hit,
                            out _,
                            mask,
                            mask,
                            ignoreOwner
                        )
                    )
                        return true;
                    if (atLimit)
                        break;
                    previous = end;
                }
                return false;
            }
            finally
            {
                laserTrajectory.ClearClass();
            }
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
            return controller.float_3
                * ammo.AmmoFactor
                * heatSpread
                * deviation
                * (Mathf.Approximately(buffSpread, 0f) ? 1f : buffSpread);
        }

        void DrawLaserImpact(Vector3 emitter, Vector3 target, Vector3 normal, bool hasImpact)
        {
            Vector3 axis = target - emitter;
            float distance = axis.magnitude;
            if (distance <= .001f)
                return;

            Vector3 forward = axis / distance;
            Quaternion orientation = Quaternion.LookRotation(forward);
            float beamDistance = distance;
            float start = beamPrefab.RayStart;
            // A cover edge can block the emitter's straight beam without being on the shot path.
            // Clip the beam separately so it cannot light through that cover.
            if (distance > start)
            {
                int count = Physics.RaycastNonAlloc(
                    emitter + forward * start,
                    forward,
                    beamObstacles,
                    distance - start,
                    beamCollisionMask
                );
                for (int index = 0; index < count; ++index)
                    if (!ignoreOwner(beamObstacles[index]))
                        beamDistance = Mathf.Min(
                            beamDistance,
                            start + beamObstacles[index].distance
                        );
            }

            float factor = beamPrefab.IntensityFactor;
            beamProperties.SetFloat(DistanceId, beamDistance);
            float beamIntensity =
                hasImpact || beamDistance < distance - .001f
                    ? (1f - Mathf.Clamp01(beamDistance / ImpactRange)) * factor
                    : factor;
            beamProperties.SetFloat(IntensityId, beamIntensity);
            Graphics.DrawMesh(
                beamMesh,
                emitter,
                orientation,
                beamOnly,
                laserLayer,
                null,
                0,
                beamProperties
            );
            if (!hasImpact)
                return;

            float fraction = Mathf.Clamp01(distance / ImpactRange);
            float intensity = (1f - fraction) * factor;
            impactProperties.SetFloat(IntensityId, intensity);
            impactProperties.SetFloat(
                SizeId,
                Mathf.Lerp(beamPrefab.PointSizeClose, beamPrefab.PointSizeFar, fraction)
            );
            Graphics.DrawMesh(
                impactMesh,
                target,
                Quaternion.LookRotation(normal),
                beamPrefab.PointMaterial,
                laserLayer,
                null,
                0,
                impactProperties
            );

            if (!impactLight || beamDistance + .01f < distance)
                return;
            var lightPosition =
                target + (normal - forward).normalized * beamPrefab.SurfaceOffsetForLight;
            impactLight.transform.SetPositionAndRotation(
                lightPosition,
                Quaternion.Lerp(Quaternion.LookRotation(target - lightPosition), orientation, .25f)
            );
            impactLight.intensity = intensity * beamPrefab.LightIntensity;
            impactLight.spotAngle = Mathf.Lerp(
                beamPrefab.AngleCloseFar.x,
                beamPrefab.AngleCloseFar.y,
                fraction
            );
            if (!impactLight.enabled)
                impactLight.enabled = true;
        }
    }
}
