using System.Collections.Generic;
using System.Linq;
using BepInEx;
using EFT;
using EFT.Communications;
using EFT.InventoryLogic;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using UnityEngine;

namespace Hawks.Arges
{
    [BepInDependency("com.fika.core", BepInDependency.DependencyFlags.SoftDependency)]
    [BepInPlugin("team.aminus.arges.client", "M135 Arges spin-up", "1.2.0")]
    public sealed class Bootstrap : BepInEx.Unity.IL2CPP.BasePlugin
    {
        internal static Bootstrap Instance;

        public override void Load()
        {
            Instance = this;
            SpinUp.BindFika();
            AddComponent<SpinUp>();
        }
    }

    public sealed partial class SpinUp : UnityEngine.MonoBehaviour
    {
        private sealed class HookPackRounds0(System.Reflection.MethodBase target) : ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;

            [PatchPrefix]
            static bool Prefix(
                EFT.InventoryLogic.StackSlot __instance,
                bool simulate,
                ref Diz.LanguageExtensions.OperationResult<EFT.InventoryLogic.ContainerAddResult> __result
            ) => PackRounds(__instance, simulate, ref __result);
        }

        private sealed class HookHideIconTool1(System.Reflection.MethodBase target) : ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;

            [PatchPrefix]
            static void Prefix(GameObject model) => HideIconTool(model);

            [PatchPostfix]
            static void Postfix(GameObject model, Camera camera, float cameraAspect) =>
                FitArgesIcon(model, camera, cameraAspect);
        }

        private sealed class HookArgesIconHash2(System.Reflection.MethodBase target) : ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;

            [PatchPostfix]
            static void Postfix(EFT.InventoryLogic.Item __0, ref int __result) =>
                ArgesIconHash(__0, ref __result);
        }

        private sealed class HookIconRequest3(System.Reflection.MethodBase target) : ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;

            [PatchPrefix]
            static void Prefix(EFT.InventoryLogic.Item item, ref bool forcedGeneration) =>
                IconRequest(item, ref forcedGeneration);
        }

        private sealed class HookPositionPreview4(System.Reflection.MethodBase target) : ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;

            [PatchPrefix]
            static void Prefix(
                GameObject itemGameObject,
                ref Il2CppSystem.Nullable<Vector3> initialRotation
            ) => PositionPreview(itemGameObject, ref initialRotation);
        }

        private sealed class HookCameraFit5(System.Reflection.MethodBase target) : ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;

            [PatchPrefix]
            static bool Prefix(Camera camera, Bounds bounds, string itemTemplateId) =>
                CameraFit(camera, bounds, itemTemplateId);
        }

        private sealed class HookFilter6(System.Reflection.MethodBase target) : ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;

            [PatchPrefix]
            static bool Prefix(Player.FirearmController __instance, bool __0) =>
                Filter(__instance, __0);
        }

        private sealed class HookAllowMenuReload7(System.Reflection.MethodBase target) : ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;

            [PatchPrefix]
            static bool Prefix(EFT.InventoryLogic.Weapon __0) => AllowMenuReload(__0);
        }

        private sealed class HookUnloadFromBag8(System.Reflection.MethodBase target) : ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;

            [PatchPrefix]
            static bool Prefix(
                EFT.InventoryLogic.Weapon __0,
                EFT.UI.ItemUiContext __instance,
                ref Il2CppSystem.Threading.Tasks.Task __result
            ) => UnloadFromBag(__0, __instance, ref __result);
        }

        private sealed class HookAllowMenuLoadUnload9(System.Reflection.MethodBase target)
            : ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;

            [PatchPrefix]
            static bool Prefix(
                EFT.InventoryLogic.Weapon __0,
                ref Il2CppSystem.Threading.Tasks.Task __result
            ) => AllowMenuLoadUnload(__0, ref __result);
        }

        private sealed class HookInsertFeed10(System.Reflection.MethodBase target) : ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;

            [PatchPrefix]
            static bool Prefix(
                EFT.InventoryLogic.Slot __instance,
                bool simulate,
                bool ignoreRestrictions,
                ref Diz.LanguageExtensions.OperationResult<EFT.InventoryLogic.ContainerAddResult> __result
            )
            {
                if (!BlockFeedChange(__instance, simulate, ignoreRestrictions))
                    return true;
                __result = new EFT.InventoryLogic.NotRaidModdableError(__instance.ParentItem);
                return false;
            }
        }

        private sealed class HookRemoveFeed11(System.Reflection.MethodBase target) : ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;

            [PatchPrefix]
            static bool Prefix(
                EFT.InventoryLogic.Slot __instance,
                bool simulate,
                bool ignoreRestrictions,
                ref Diz.LanguageExtensions.OperationResult<EFT.InventoryLogic.ContainerRemoveResult> __result
            )
            {
                if (!BlockFeedChange(__instance, simulate, ignoreRestrictions))
                    return true;
                __result = new EFT.InventoryLogic.NotRaidModdableError(__instance.ParentItem);
                return false;
            }
        }

        private sealed class HookLoadFeed12(System.Reflection.MethodBase target) : ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;

            [PatchPrefix]
            static bool Prefix(
                EFT.InventoryLogic.Magazine __1,
                ref Il2CppSystem.Threading.Tasks.Task<Comfort.Common.IResult> __result
            ) => LoadFeed(__1, ref __result);
        }

        private sealed class HookSteadyHipFire13(System.Reflection.MethodBase target) : ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;

            [PatchPostfix]
            static void Postfix(Player.FirearmController __instance) => SteadyHipFire(__instance);
        }

        private sealed class HookArgesShot14(System.Reflection.MethodBase target) : ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;

            // Let Fika transmit the final direction, including the local burst spread.
            [HarmonyBefore("FirearmController_InitiateShot_Patch")]
            [PatchPrefix]
            static void Prefix(
                Player.FirearmController __instance,
                EFT.InventoryLogic.IWeapon __0,
                Ammo __1,
                ref Vector3 __3
            ) => ArgesShot(__instance, __0, __1, ref __3);
        }

        private sealed class HookSlowRecovery15(System.Reflection.MethodBase target) : ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;

            [PatchPrefix]
            static void Prefix(Stamina __instance, float dt) => SlowRecovery(__instance, dt);
        }

        private sealed class HookInventoryPortraitStart18(System.Reflection.MethodBase target)
            : ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;

            [PatchPrefix]
            static void Prefix(
                EFT.UI.PlayerModelLoader __instance,
                EFT.InventoryLogic.Item weapon,
                ref bool animateWeapon,
                out bool __state
            )
            {
                __state = IsArges(weapon?.TemplateId);
                if (__state)
                    animateWeapon = false;
                TrackPortrait(__instance.ModelPlayerPoser, __state);
            }

            [PatchPostfix]
            static void Postfix(EFT.UI.PlayerModelLoader __instance, bool __state)
            {
                if (__state)
                    TrackPortrait(__instance.ModelPlayerPoser, true);
            }
        }

        private sealed class HookAllowCheck19(System.Reflection.MethodBase target) : ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;

            [PatchPrefix]
            static bool Prefix(Player.FirearmController __instance) => AllowCheck(__instance);
        }

        private sealed class HookClientChamber(System.Reflection.MethodBase target) : ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;

            [PatchPrefix]
            static bool Prefix(EFT.ClientFirearmController __instance) => AllowCheck(__instance);
        }

        private sealed class HookAim20(System.Reflection.MethodBase target) : ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;

            [PatchPrefix]
            static bool Prefix(Player.FirearmController __instance, bool __0) =>
                Aim(__instance, __0);
        }

        private sealed class HookExamine21(System.Reflection.MethodBase target) : ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;

            [PatchPostfix]
            static void Postfix(Player.FirearmController __instance, bool __result) =>
                Examine(__instance, __result);
        }

        public SpinUp(System.IntPtr pointer)
            : base(pointer) { }

        internal BepInEx.Configuration.ConfigFile Config => Bootstrap.Instance.Config;
        private BepInEx.Logging.ManualLogSource Logger => Bootstrap.Instance.Log;
        const string WeaponId = "686a13500000000000000001";
        const string WesternId = "686a13500000000000000011";

        static bool IsArges(string id) => id is WeaponId or WesternId;

        static bool IsBelt(string id) =>
            id is "686a13500000000000000002" or "686a13500000000000000012";

        // The source start clip lasts 29 frames at 30 fps.
        const float ReadyTime = 29f / 30f;
        static SpinUp instance;
        readonly Dictionary<Player.FirearmController, Gate> gates =
            new Dictionary<Player.FirearmController, Gate>();

        sealed class Gate
        {
            public Player Owner;
            public string Item;
            public bool Held,
                PreSpin,
                ReleasedToGame;
            public float Charge;
            public Transform Rotor;
            public AudioSource Motor;
            public AudioClip[] Clicks;
            public WeaponSoundPlayer Sounds;
            public BaseSoundPlayer.SoundElement Release;
            public bool ShotPending;
            public float MotorLevel;
            public bool Playback;
            public float PlaybackUntil;

            public void EndBurst()
            {
                if (!ShotPending)
                    return;
                ShotPending = false;
                if (Sounds && Sounds.isActiveAndEnabled && Release != null)
                    Sounds.PlayRandomClip(Release);
            }
        }

        float[] inspectionAngles;

        sealed class Look
        {
            public Player Owner;
            public Gate Gate;
            public float Wait;
            public bool Started;
            public Quaternion Base;
        }

        readonly Dictionary<Player.FirearmController, Look> looks =
            new Dictionary<Player.FirearmController, Look>();
        readonly List<ModulePatch> hooks = new();

        void Register(ModulePatch hook)
        {
            hook.Enable();
            hooks.Add(hook);
        }

        static readonly HashSet<int> refreshed = new HashSet<int>();

        static void IconRequest(EFT.InventoryLogic.Item item, ref bool forcedGeneration)
        {
            if (
                (IsArges(item.TemplateId) || IsBelt(item.TemplateId))
                && refreshed.Add(IconsHash.GetItemHash(item))
            )
                forcedGeneration = true;
        }

        static void HidePreviewTool(GameObject root)
        {
            if (!root || !root.GetComponentsInChildren<Transform>(true).Any(t => t.name == "M135"))
                return;
            var tone = root.GetComponent<ArgesPreviewRestore>()
                ?? root.AddComponent<ArgesPreviewRestore>();
            tone.ApplyTone(root);
            var meshes = root.GetComponentsInChildren<MeshRenderer>(true);
            foreach (var mesh in meshes)
            {
                if (
                    mesh.name != "EquipTool"
                    || !mesh.enabled
                    || !mesh.transform.parent
                    || mesh.transform.parent.name != "weapon_bolt"
                )
                    continue;
                if (!root.GetComponentsInChildren<Transform>(true).Any(t => t.name == "M135"))
                    return;
                var restore = root.GetComponent<ArgesPreviewRestore>()
                    ?? root.AddComponent<ArgesPreviewRestore>();
                restore.Hidden.Add(mesh);
                mesh.enabled = false;
            }
        }

        static void ArgesIconHash(EFT.InventoryLogic.Item __0, ref int __result)
        {
            if (IsArges(__0?.TemplateId) && __0.TryCast<Weapon>() is Weapon weapon)
                __result ^= weapon.GetCurrentMagazine() == null ? 0x41B40A : 0x41B40B;
        }

        static void HideIconTool(GameObject model)
        {
            HidePreviewTool(model);
        }

        static void FitArgesIcon(GameObject model, Camera camera, float cameraAspect)
        {
            if (!model || !camera || !camera.orthographic)
                return;
            var nodes = model.GetComponentsInChildren<Transform>();
            var body = nodes.FirstOrDefault(t => t.name == "M135");
            if (!body)
                return;
            // Align the visible mesh, including the live rig rotation, before measuring it.
            Quaternion target = camera.transform.rotation * Quaternion.Euler(6, -16, 0);
            model.transform.rotation =
                target * Quaternion.Inverse(body.rotation) * model.transform.rotation;
            var meshes = model
                .GetComponentsInChildren<MeshRenderer>()
                .Where(m => m.enabled && m.name != "EquipTool")
                .ToArray();
            if (meshes.Length == 0)
                return;
            // The original body bounds include the detached belt. Gatling's do not.
            // Projected visible triangle limits in the camera-aligned M135 frame at (6,-16,0).
            var receiver = meshes.FirstOrDefault(m => m.name == "Body_Standard");
            if (!receiver)
                return;
            bool western =
                receiver.sharedMaterial
                && receiver.sharedMaterial.name.StartsWith(
                    "Western_",
                    System.StringComparison.Ordinal
                );
            bool mounted =
                meshes.Any(m => m.name == "Feed(Clone)" || m.name == "Feed box decals")
                || nodes.Any(t =>
                    t.name.StartsWith("mag_m135_arges", System.StringComparison.OrdinalIgnoreCase)
                );
            float left = western ? -.6668f : -.6456f;
            const float right = .1450f,
                top = .0455f;
            float bottom = mounted ? -.458f : -.2566f;
            var origin = camera.transform.InverseTransformPoint(body.position);
            float scale = Mathf.Abs(body.lossyScale.x / camera.transform.lossyScale.x);
            var center = new Vector3(
                origin.x + scale * (left + right) * .5f,
                origin.y + scale * (bottom + top) * .5f,
                0f
            );
            model.transform.position -= camera.transform.TransformVector(center);
            // Use one horizontal span for 5x2 and 5x3, protecting vertical margins.
            camera.orthographicSize =
                scale * Mathf.Max(.47484f / Mathf.Max(.01f, cameraAspect), (top - bottom) * .55f);
        }

        static bool PackRounds(
            EFT.InventoryLogic.StackSlot __instance,
            bool simulate,
            ref Diz.LanguageExtensions.OperationResult<EFT.InventoryLogic.ContainerAddResult> __result
        )
        {
            if (!simulate || !MountedFeed(__instance.ParentItem))
                return true;
            __result = new EFT.InventoryLogic.NotRaidModdableError(__instance.ParentItem);
            return false;
        }

        static void PositionPreview(
            GameObject itemGameObject,
            ref Il2CppSystem.Nullable<Vector3> initialRotation
        )
        {
            if (!itemGameObject)
                return;
            HidePreviewTool(itemGameObject);
            if (
                itemGameObject.name.StartsWith(
                    "mag_m135_arges",
                    System.StringComparison.OrdinalIgnoreCase
                )
            )
            {
                var magazinePivot = itemGameObject.GetComponent<PreviewPivot>();
                if (magazinePivot)
                    initialRotation = (
                        Quaternion.Euler(-3, 9, 0) * magazinePivot.Icon.rotation
                    ).eulerAngles;
                return;
            }
            if (!itemGameObject.GetComponent<WeaponPrefab>())
                return;
            var model = itemGameObject
                .GetComponentsInChildren<Transform>(true)
                .FirstOrDefault(t => t.name == "M135" && t.gameObject.activeInHierarchy);
            var pivot = itemGameObject.GetComponent<PreviewPivot>();
            if (!model || !pivot)
                return;
            var meshes = itemGameObject
                .GetComponentsInChildren<MeshRenderer>()
                .Where(m => m.enabled && m.name != "EquipTool")
                .ToArray();
            if (meshes.Length == 0)
                return;
            var bounds = meshes[0].bounds;
            foreach (var mesh in meshes)
                bounds.Encapsulate(mesh.bounds);
            pivot.pivotPosition = itemGameObject.transform.InverseTransformPoint(bounds.center);
            pivot.scale =
                Vector3.one
                * (
                    meshes.Any(m => m.name == "Feed box decals" || m.name == "Feed(Clone)")
                        ? .60f
                        : 1f
                );
            initialRotation = (
                Quaternion.Euler(6, -16, 0)
                * Quaternion.Inverse(model.rotation)
                * itemGameObject.transform.rotation
            ).eulerAngles;
        }

        static bool CameraFit(Camera camera, Bounds bounds, string itemTemplateId)
        {
            if (!IsArges(itemTemplateId) || !camera)
                return true;
            float tan = Mathf.Tan(camera.fieldOfView * Mathf.Deg2Rad * .5f);
            float distance = .45f;
            for (int i = 0; i < 8; i++)
            {
                var corner =
                    Quaternion.Inverse(camera.transform.rotation)
                    * Vector3.Scale(
                        bounds.extents,
                        new Vector3(
                            (i & 1) == 0 ? -1 : 1,
                            (i & 2) == 0 ? -1 : 1,
                            (i & 4) == 0 ? -1 : 1
                        )
                    );
                distance = Mathf.Max(
                    distance,
                    1.12f * Mathf.Abs(corner.y) / tan - corner.z,
                    1.12f * Mathf.Abs(corner.x) / (tan * Mathf.Max(.1f, camera.aspect)) - corner.z
                );
            }
            camera.transform.position = bounds.center - camera.transform.forward * distance;
            return false;
        }

        static void Examine(Player.FirearmController __instance, bool __result)
        {
            if (!__result || !IsArges(__instance.Item?.TemplateId) || Headless)
                return;
            var owner = __instance._player;
            var root = __instance.HandsHierarchy?.Self;
            if (!owner || !root)
                return;
            if (instance.gates.TryGetValue(__instance, out var firing))
            {
                firing.EndBurst();
                firing.Held = false;
                firing.ReleasedToGame = false;
                if (firing.Motor)
                    firing.Motor.Stop();
                instance.gates.Remove(__instance);
            }
            var rotor = root.GetComponentsInChildren<Transform>(true)
                .FirstOrDefault(t => t.name == "ArgesRotor");
            instance.looks[__instance] = new Look
            {
                Owner = owner,
                Gate = new Gate { Rotor = rotor },
                Wait = Time.unscaledTime + 1,
                Base = rotor ? rotor.localRotation : Quaternion.identity,
            };
        }

        const int DrawFrames = 57;
        static readonly int DrawState = Animator.StringToHash("OUT TO IDLE ARM");
        readonly Vector3[] drawPositions = new Vector3[DrawFrames];
        readonly Quaternion[] drawRotations = new Quaternion[DrawFrames];
        readonly float[] drawScales = new float[DrawFrames];
        MeshRenderer originalTool;
        Transform visibleTool;
        bool originalSuppressed;

        void ReadDrawTrack()
        {
            using (
                var stream = typeof(SpinUp).Assembly.GetManifestResourceStream(
                    "Arges.EquipToolTrack"
                )
            )
            using (var reader = new System.IO.BinaryReader(stream))
            {
                for (int i = 0; i < DrawFrames; i++)
                {
                    drawPositions[i] = new Vector3(
                        reader.ReadSingle(),
                        reader.ReadSingle(),
                        reader.ReadSingle()
                    );
                    drawRotations[i] = new Quaternion(
                        reader.ReadSingle(),
                        reader.ReadSingle(),
                        reader.ReadSingle(),
                        reader.ReadSingle()
                    );
                    drawScales[i] = reader.ReadSingle();
                }
            }
        }

        void ClearDrawTool()
        {
            if (visibleTool)
            {
                visibleTool.gameObject.SetActive(false);
                Destroy(visibleTool.gameObject);
            }
            if (originalTool)
                originalTool.forceRenderingOff = originalSuppressed;
            visibleTool = null;
            originalTool = null;
        }

        void UpdateDrawTool()
        {
            var player = Comfort.Common.Singleton<GameWorld>.Instantiated
                ? Comfort.Common.Singleton<GameWorld>.Instance.MainPlayer
                : null;
            if (
                !player
                || player.PointOfView != EPointOfView.FirstPerson
                || !(
                    player.HandsController?.TryCast<Player.FirearmController>()
                    is Player.FirearmController controller
                )
                || !IsArges(controller.Item?.TemplateId)
            )
            {
                if (visibleTool || originalTool)
                    ClearDrawTool();
                return;
            }
            var animator = player.HandsAnimator?.Animator;
            int layer = animator?.GetLayerIndex("Hands") ?? -1;
            float time = -1;
            if (layer >= 0)
            {
                var state = animator.GetCurrentAnimatorStateInfo(layer);
                if (animator.IsInTransition(layer))
                {
                    var next = animator.GetNextAnimatorStateInfo(layer);
                    if (next.shortNameHash == DrawState)
                        state = next;
                }
                if (state.shortNameHash == DrawState)
                    time = state.normalizedTime;
            }
            if (time < 0)
            {
                if (visibleTool || originalTool)
                    ClearDrawTool();
                return;
            }
            var root = controller.HandsHierarchy?.Self;
            if (!root)
                return;
            if (visibleTool && !visibleTool.IsChildOf(root.transform))
                ClearDrawTool();
            if (!visibleTool)
            {
                originalTool = root.GetComponentsInChildren<MeshRenderer>(true)
                    .FirstOrDefault(r =>
                        r.name == "EquipTool" && r.transform.parent?.name == "weapon_bolt"
                    );
                if (!originalTool)
                    return;
                var gun = originalTool.transform.parent.parent;
                visibleTool = Instantiate(originalTool.gameObject, gun, false).transform;
                visibleTool.name = "Arges draw wrench";
                var renderer = visibleTool.GetComponent<MeshRenderer>();
                renderer.enabled = true;
                renderer.forceRenderingOff = false;
                // Preview pooling can leave the original on the icon layer.
                var body = gun.GetComponentsInChildren<MeshRenderer>(true)
                    .FirstOrDefault(m => m.name == "Body_Standard");
                if (body)
                    visibleTool.gameObject.layer = body.gameObject.layer;
                originalSuppressed = originalTool.forceRenderingOff;
                originalTool.forceRenderingOff = true;
            }
            float frame = Mathf.Clamp01(time) * (DrawFrames - 1);
            int a = (int)frame,
                b = Mathf.Min(a + 1, DrawFrames - 1);
            visibleTool.localPosition = Vector3.Lerp(drawPositions[a], drawPositions[b], frame - a);
            visibleTool.localRotation = Quaternion.Slerp(
                drawRotations[a],
                drawRotations[b],
                frame - a
            );
            visibleTool.localScale = Vector3.one;
            visibleTool.gameObject.SetActive(drawScales[a] > .5f);
        }

        void LateUpdate()
        {
            if (Headless)
                return;
            UpdateGripFov();
            UpdateGripPort();
            UpdateDrawTool();
            UpdateLaser();
            foreach (var pair in looks.ToArray())
            {
                var l = pair.Value;
                var c = pair.Key;
                if (!l.Owner || l.Owner.HandsController != c)
                {
                    looks.Remove(c);
                    continue;
                }
                var anim = l.Owner.HandsAnimator?.Animator;
                var layer = anim == null ? -1 : anim.GetLayerIndex("Hands");
                if (layer >= 0)
                {
                    var state = anim.GetCurrentAnimatorStateInfo(layer);
                    if (state.shortNameHash == Animator.StringToHash("LOOK"))
                    {
                        l.Started = true;
                        var pos =
                            Mathf.Clamp01(state.normalizedTime) * (inspectionAngles.Length - 1);
                        int n = (int)pos;
                        float angle = Mathf.Lerp(
                            inspectionAngles[n],
                            inspectionAngles[Mathf.Min(n + 1, inspectionAngles.Length - 1)],
                            pos - n
                        );
                        if (l.Gate.Rotor)
                            l.Gate.Rotor.localRotation =
                                l.Base * Quaternion.AngleAxis(-angle, Vector3.up);
                        continue;
                    }
                }
                if (l.Started || Time.unscaledTime >= l.Wait)
                    looks.Remove(c);
            }
        }

        sealed class FeedStats : ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() =>
                AccessTools.Method(typeof(EFT.UI.ItemSpecificationPanel), "RecreateAttributeBars");

            [PatchPrefix]
            static void Prefix(EFT.UI.ItemSpecificationPanel __instance, out BeltDisplay __state)
            {
                __state = null;
                var belt = __instance._item;
                if (!IsBelt(belt?.TemplateId))
                    return;
                var filtered = new Il2CppSystem.Collections.Generic.List<ItemAttribute>();
                foreach (var row in belt.Attributes)
                {
                    if (
                        System.Enum.TryParse<EItemAttributeId>(row.Id?.ToString(), out var id)
                        && id
                            is EItemAttributeId.Size
                                or EItemAttributeId.ContainerSize
                                or EItemAttributeId.RaidModdable
                                or EItemAttributeId.Ergonomics
                                or EItemAttributeId.MaxCount
                                or EItemAttributeId.MalfFeedChance
                                or EItemAttributeId.CompatibleWith
                    )
                        filtered.Add(row);
                }
                __state = new BeltDisplay(belt, belt.Attributes, filtered);
                belt.Attributes = filtered;
            }

            [PatchFinalizer]
            static void Restore(BeltDisplay __state)
            {
                // A later UI patch may have installed its own list. Never overwrite it.
                if (__state != null && __state.Item.Attributes?.Pointer == __state.Filtered.Pointer)
                    __state.Item.Attributes = __state.Rows;
            }
        }

        sealed record BeltDisplay(
            Item Item,
            Il2CppSystem.Collections.Generic.List<ItemAttribute> Rows,
            Il2CppSystem.Collections.Generic.List<ItemAttribute> Filtered
        );

        void Awake()
        {
            inspectionAngles = System
                .IO.File.ReadAllLines(
                    System.IO.Path.Combine(
                        System.IO.Path.GetDirectoryName(
                            System.Reflection.Assembly.GetExecutingAssembly().Location
                        ),
                        "inspect-rotor.txt"
                    )
                )
                .Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture))
                .ToArray();
            ReadDrawTrack();
            instance = this;
            Il2CppInterop.Runtime.Injection.ClassInjector.RegisterTypeInIl2Cpp<ArgesPreviewRestore>();
            Register(new FeedStats());
            Register(
                new HookPackRounds0(
                    AccessTools.Method(
                        typeof(EFT.InventoryLogic.StackSlot),
                        "Add",
                        new[] { typeof(EFT.InventoryLogic.Item), typeof(bool) }
                    )
                )
            );
            Register(
                new HookHideIconTool1(
                    AccessTools.Method(typeof(ItemIconCreator), "PoseModelByPivot")
                )
            );
            Register(
                new HookArgesIconHash2(
                    AccessTools.Method(
                        typeof(IconsHash),
                        "GetItemHash",
                        new[] { typeof(EFT.InventoryLogic.Item) }
                    )
                )
            );
            RegisterFireRate();
            RegisterLaserCommands();
            Register(
                new HookIconRequest3(AccessTools.Method(typeof(ItemIconCreator), "GetItemIcon"))
            );
            Register(
                new HookPositionPreview4(
                    AccessTools.Method(
                        typeof(EFT.UI.WeaponModding.WeaponPreview),
                        "PositionGameObject"
                    )
                )
            );
            Register(
                new HookCameraFit5(
                    AccessTools.Method(typeof(RendererExtensions), "PlaceInClosestPosition")
                )
            );
            Register(
                new HookFilter6(
                    AccessTools.Method(
                        typeof(Player.FirearmController),
                        "SetTriggerPressed",
                        new[] { typeof(bool) }
                    )
                )
            );
            Register(
                new HookAllowMenuReload7(
                    AccessTools.Method(typeof(EFT.UI.ItemUiContext), "ReloadWeapon")
                )
            );
            Register(
                new HookUnloadFromBag8(
                    AccessTools.Method(typeof(EFT.UI.ItemUiContext), "UnloadWeapon")
                )
            );
            Register(
                new HookAllowMenuLoadUnload9(
                    AccessTools.Method(typeof(EFT.UI.ItemUiContext), "LoadWeapon")
                )
            );
            Register(
                new HookInsertFeed10(
                    AccessTools.Method(
                        typeof(EFT.InventoryLogic.Slot),
                        "AddInternal",
                        new[]
                        {
                            typeof(EFT.InventoryLogic.Item),
                            typeof(bool),
                            typeof(bool),
                            typeof(bool),
                        }
                    )
                )
            );
            Register(
                new HookRemoveFeed11(
                    AccessTools.Method(
                        typeof(EFT.InventoryLogic.Slot),
                        "RemoveItemInternal",
                        new[] { typeof(bool), typeof(bool) }
                    )
                )
            );
            Register(
                new HookLoadFeed12(
                    AccessTools.Method(
                        typeof(EFT.InventoryLogic.ItemController),
                        "LoadMagazine",
                        new[]
                        {
                            typeof(EFT.InventoryLogic.Ammo),
                            typeof(EFT.InventoryLogic.Magazine),
                            typeof(int),
                            typeof(bool),
                        }
                    )
                )
            );
            Register(
                new HookSteadyHipFire13(
                    AccessTools.Method(typeof(Player.FirearmController), "UpdateHipInaccuracy")
                )
            );
            Register(
                new HookArgesShot14(
                    AccessTools.Method(typeof(Player.FirearmController), "InitiateShot")
                )
            );
            Register(new HookSlowRecovery15(AccessTools.Method(typeof(Stamina), "Process")));
            Register(
                new HookMenuArms(
                    AccessTools.DeclaredMethod(
                        typeof(MenuPlayerPoser),
                        "LateUpdate",
                        System.Type.EmptyTypes
                    )
                )
            );
            Register(
                new HookWorldArms(
                    AccessTools.DeclaredMethod(typeof(Player), "IkApply", new[] { typeof(float) })
                )
            );
            Register(
                new HookInventoryPortraitStart18(
                    AccessTools.Method(typeof(EFT.UI.PlayerModelLoader), "CreateWeapon")
                )
            );
            foreach (var command in new[] { "CheckAmmo", "CheckChamber", "CanStartReload" })
                Register(
                    new HookAllowCheck19(
                        AccessTools.Method(
                            typeof(Player.FirearmController),
                            command,
                            command == "CanStartReload"
                                ? new[] { typeof(bool) }
                                : System.Type.EmptyTypes
                        )
                    )
                );
            // The client inlines the base check. Retain the base hook for virtual calls.
            Register(
                new HookClientChamber(
                    AccessTools.DeclaredMethod(
                        typeof(EFT.ClientFirearmController),
                        "CheckChamber",
                        System.Type.EmptyTypes
                    )
                )
            );
            Register(
                new HookAim20(
                    AccessTools.Method(
                        typeof(Player.FirearmController),
                        "SetAim",
                        new[] { typeof(bool) }
                    )
                )
            );
            Register(
                new HookExamine21(
                    AccessTools.Method(
                        typeof(Player.FirearmController),
                        "ExamineWeapon",
                        System.Type.EmptyTypes
                    )
                )
            );
        }

        static bool Filter(Player.FirearmController __instance, bool __0)
        {
            if (!IsArges(__instance.Item?.TemplateId))
                return true;
            if (IsPlayback(__instance))
                return true;
            if (__0 && instance.looks.ContainsKey(__instance))
                return false;
            var gates = instance.gates;
            if (!__0)
            {
                if (gates.TryGetValue(__instance, out var old))
                {
                    old.EndBurst();
                    old.Held = false;
                    old.ReleasedToGame = false;
                }
                return true;
            }
            var g = PrepareSpin(__instance);
            if (g == null)
                return false;
            g.Held = true;
            return g.ReleasedToGame;
        }

        static bool MountedWeapon(EFT.InventoryLogic.Item item)
        {
            return IsArges(item?.TemplateId)
                && item.Parent?.Container?.TryCast<Slot>() is Slot slot
                && slot.ParentItem?.TryCast<InventoryEquipment>() != null;
        }

        static bool AllowMenuReload(EFT.InventoryLogic.Weapon __0) => !MountedWeapon(__0);

        static bool AllowMenuLoadUnload(
            EFT.InventoryLogic.Weapon __0,
            ref Il2CppSystem.Threading.Tasks.Task __result
        )
        {
            if (!MountedWeapon(__0))
                return true;
            __result = Il2CppSystem.Threading.Tasks.Task.CompletedTask;
            return false;
        }

        static bool UnloadFromBag(
            EFT.InventoryLogic.Weapon __0,
            EFT.UI.ItemUiContext __instance,
            ref Il2CppSystem.Threading.Tasks.Task __result
        )
        {
            if (!IsArges(__0?.TemplateId))
                return true;
            if (MountedWeapon(__0))
            {
                __result = Il2CppSystem.Threading.Tasks.Task.CompletedTask;
                return false;
            }
            if (
                !InGameStatus.InRaid
                || !(__0.CurrentAddress?.TryCast<GridItemAddress>() is GridItemAddress address)
                || __instance._equipment == null
                || !__instance._equipment.Contains(__0)
            )
                return true;
            __result = CompleteUnload(
                UnloadStoredFeed(__0, address, __instance._equipment, __instance._itemController)
            );
            return false;
        }

        static Il2CppSystem.Threading.Tasks.Task CompleteUnload(
            System.Threading.Tasks.Task operation
        )
        {
            var completion = new Il2CppSystem.Threading.Tasks.TaskCompletionSource<bool>();
            _ = Complete();
            return completion.Task;

            async System.Threading.Tasks.Task Complete()
            {
                try
                {
                    await operation;
                    completion.TrySetResult(true);
                }
                catch (System.OperationCanceledException)
                {
                    completion.TrySetCanceled();
                }
                catch (System.Exception ex)
                {
                    completion.TrySetException(new Il2CppSystem.Exception(ex.ToString()));
                }
            }
        }

        static async System.Threading.Tasks.Task UnloadStoredFeed(
            EFT.InventoryLogic.Weapon weapon,
            EFT.InventoryLogic.GridItemAddress address,
            EFT.InventoryLogic.InventoryEquipment equipment,
            EFT.InventoryLogic.ItemController controller
        )
        {
            var feed = weapon.GetCurrentMagazine();
            if (feed == null || feed.PinLockState == EFT.InventoryLogic.EItemPinLockState.Locked)
                return;
            var held =
                Comfort.Common.Singleton<GameWorld>.Instance?.MainPlayer?.HandsController?.TryCast<Player.FirearmController>();
            if (held?.Item == weapon)
                return;
            var grids = new[] { address.Grid }
                .Concat(equipment.GetPrioritizedGridsForUnloadedObject())
                .Distinct();
            foreach (var grid in grids)
            {
                var destination = grid.FindLocationForItem(feed);
                if (destination == null)
                    continue;
                var move = EFT.InventoryLogic.ItemManipulator.Move(
                    feed,
                    destination,
                    controller,
                    simulate: true
                );
                if (!move.Succeeded)
                    continue;
                var result = await EFT.UI.ItemUiContext.RunWithSound(controller, feed, move);
                if (result.Failed)
                    NotificationManager.DisplayWarningNotification(result.Error.ToString());
                return;
            }
            NotificationManager.DisplayWarningNotification(
                "Can't find a place for item".Localized()
            );
        }

        static bool MountedFeed(EFT.InventoryLogic.Item item)
        {
            return IsBelt(item?.TemplateId) && MountedWeapon(item.Parent?.Container?.ParentItem);
        }

        static bool BlockFeedChange(
            EFT.InventoryLogic.Slot slot,
            bool simulate,
            bool ignoreRestrictions
        )
        {
            return simulate
                && !ignoreRestrictions
                && slot.ID == "mod_magazine"
                && MountedWeapon(slot.ParentItem);
        }

        static bool LoadFeed(
            EFT.InventoryLogic.Magazine __1,
            ref Il2CppSystem.Threading.Tasks.Task<Comfort.Common.IResult> __result
        )
        {
            if (!MountedFeed(__1))
                return true;
            __result = Il2CppSystem.Threading.Tasks.Task.FromResult<Comfort.Common.IResult>(
                new Comfort.Common.FailedResult("Cant StartReload", 0)
            );
            return false;
        }

        static void SteadyHipFire(Player.FirearmController __instance)
        {
            if (!IsArges(__instance.Item?.TemplateId))
                return;
            var player = __instance._player;
            if (player == null || player.IsAI || player.ProceduralWeaponAnimation?.Breath == null)
                return;
            __instance.HipInaccuracy *= .65f;
            player.ProceduralWeaponAnimation.Breath.HipPenalty = __instance.HipInaccuracy;
        }

        static readonly System.Runtime.CompilerServices.ConditionalWeakTable<
            Player.FirearmController,
            Burst
        > bursts = new System.Runtime.CompilerServices.ConditionalWeakTable<
            Player.FirearmController,
            Burst
        >();

        sealed class Burst
        {
            public int Index;
            public float Last = -10;
        }

        static void ArgesShot(
            Player.FirearmController controller,
            EFT.InventoryLogic.IWeapon source,
            Ammo ammo,
            ref Vector3 direction
        )
        {
            var weapon = controller.Item;
            if (!IsArges(weapon?.TemplateId))
                return;
            var owner = controller._player;
            if (IsPlayback(controller))
            {
                if (
                    owner
                    && ammo != null
                    && source != null
                    && source.Pointer == weapon.Pointer
                    && !Headless
                )
                    PlayRemoteShot(controller, weapon);
                return;
            }
            if (
                ammo != null
                && source != null
                && source.Pointer == weapon.Pointer
                && instance.gates.TryGetValue(controller, out var gate)
                && gate.Item == weapon.Id
            )
                gate.ShotPending = true;
            // Preserve the direction already supplied by the game and any earlier patches.
            if (
                owner
                && source != null
                && source.Pointer == weapon.Pointer
                && ammo != null
                && direction.sqrMagnitude > 1e-10f
                && !controller.IsNoOffsetShooting.Invoke()
            )
            {
                var burst = bursts.GetOrCreateValue(controller);
                int n = NextSpreadIndex(controller);
                var spread = SpreadAt(direction, n);
                if (spread.sqrMagnitude > 0f)
                    direction = (
                        direction.normalized * 100f
                        + spread * PredictDispersion(owner, controller, weapon, ammo)
                    ).normalized;
                burst.Last = Time.time;
                burst.Index = n + 1;
            }
            if (!owner || !owner.IsYourPlayer)
                return;
            var stamina = owner.Physical.HandsStamina;
            stamina.Current = Mathf.Max(0, stamina.Current - (float)stamina.TotalCapacity * .01f);
            stamina.DisableRestoration = Mathf.Max(stamina.DisableRestoration, Time.time + 3f);
            instance.recovering = stamina;
            instance.recoveryUntil = Time.time + 18f;
        }

        static int NextSpreadIndex(Player.FirearmController controller) =>
            bursts.TryGetValue(controller, out var burst)
            && Time.time - burst.Last <= Mathf.Max(.18f, 90f / instance.configuredFireRate.Value)
                ? burst.Index
                : 0;

        static Vector3 SpreadAt(Vector3 direction, int n)
        {
            const float burstScale = .75f;
            var point = BurstPoint(n) * burstScale;
            var forward = direction.normalized;
            var right = Vector3.Cross(Vector3.up, forward).normalized;
            return right * point.x + Vector3.Cross(forward, right) * point.y;
        }

        internal static Vector2 BurstPoint(int n)
        {
            const int riseShots = 10;
            if (n <= riseShots)
                return new Vector2(0f, Mathf.SmoothStep(0f, .32f, n / (float)riseShots));
            float phase = ((n - riseShots) % 40) * (2f * Mathf.PI / 40f);
            return new Vector2(.18f * Mathf.Sin(phase), .32f + .025f * (1f - Mathf.Cos(phase)));
        }

        Stamina recovering;
        float recoveryUntil;

        static void SlowRecovery(Stamina __instance, float dt)
        {
            if (
                instance.recovering != __instance
                || Time.time >= instance.recoveryUntil
                || Time.time <= __instance.DisableRestoration
                || __instance.Current >= (float)__instance.TotalCapacity
            )
                return;
            float gain = (float)__instance.SelfRestoration * __instance.Multiplier * dt;
            __instance.Current -= Mathf.Min(__instance.Current, Mathf.Max(0, gain * .5f));
        }

        static bool AllowCheck(Player.FirearmController __instance)
        {
            return !IsArges(__instance.Item?.TemplateId);
        }

        static bool Aim(Player.FirearmController __instance, bool __0)
        {
            if (!IsArges(__instance.Item?.TemplateId))
                return true;
            if (IsPlayback(__instance))
                return true;
            if (!__0)
            {
                if (instance.gates.TryGetValue(__instance, out var existing))
                    existing.PreSpin = false;
            }
            else if (!Headless && Input.GetMouseButton(1))
            {
                var g = PrepareSpin(__instance);
                if (g != null)
                    g.PreSpin = true;
            }
            return false;
        }

        static Gate PrepareSpin(Player.FirearmController __instance)
        {
            if (
                instance.looks.ContainsKey(__instance)
                || __instance.IsInReloadOperation()
                || __instance.IsInRemoveOperation()
                || __instance.IsInSpawnOperation()
            )
                return null;
            var gates = instance.gates;
            if (!gates.TryGetValue(__instance, out var g) || g.Item != __instance.Item.Id)
            {
                var owner = __instance._player;
                if (!owner)
                    return null;
                var root = __instance.HandsHierarchy?.Self;
                var rotor = root
                    ? root.GetComponentsInChildren<Transform>(true)
                        .FirstOrDefault(t => t.name == "ArgesRotor")
                    : null;
                var bank = root ? root.GetComponentInParent<WeaponSoundPlayer>() : null;
                gates[__instance] = g = new Gate
                {
                    Owner = owner,
                    Item = __instance.Item.Id,
                    Rotor = rotor,
                    Motor = !Headless && rotor ? rotor.GetComponent<AudioSource>() : null,
                    Sounds = Headless ? null : bank,
                    Release = bank?.AdditionalSounds.FirstOrDefault(s =>
                        s.EventName == "ArgesRelease"
                    ),
                    Clicks = bank
                        ?.AdditionalSounds.FirstOrDefault(s => s.EventName == "ArgesSpinStart")
                        ?.SoundClips,
                };
            }

            if (!Headless && !g.Held && !g.PreSpin && g.Motor && !g.Motor.isPlaying)
            {
                g.MotorLevel = 0;
                g.Motor.volume = 0;
                g.Motor.pitch = .55f;
                g.Motor.Play();
                if (g.Clicks != null && g.Clicks.Length > 0)
                    g.Motor.PlayOneShot(g.Clicks[UnityEngine.Random.Range(0, g.Clicks.Length)]);
            }
            return g;
        }

        void Update()
        {
            foreach (var pair in gates.ToArray())
            {
                var c = pair.Key;
                var g = pair.Value;
                if (!g.Owner || g.Owner.HandsController != c || c.Item?.Id != g.Item)
                {
                    if (g.Motor)
                        g.Motor.Stop();
                    gates.Remove(c);
                    continue;
                }
                if (c.IsInReloadOperation() || c.IsInRemoveOperation())
                {
                    g.EndBurst();
                    g.Held = false;
                    g.PreSpin = false;
                    g.ReleasedToGame = false;
                }
                if (g.PreSpin && (!Application.isFocused || !Input.GetMouseButton(1)))
                    g.PreSpin = false;
                bool charging = g.Held || g.PreSpin;
                if (g.Playback)
                {
                    charging =
                        Time.time < g.PlaybackUntil
                        && !c.IsInRemoveOperation()
                        && !c.IsInReloadOperation();
                    if (!charging)
                        g.EndBurst();
                }
                g.Charge = Mathf.MoveTowards(
                    g.Charge,
                    charging ? 1 : 0,
                    Time.deltaTime * (charging ? 1 : 2) / ReadyTime
                );
                if (
                    !g.Playback
                    && g.Held
                    && g.ReleasedToGame
                    && c.Item is EFT.InventoryLogic.Weapon empty
                    && empty.ChamberAmmoCount == 0
                    && empty.GetCurrentMagazineCount() == 0
                )
                {
                    c.SetTriggerPressed(false);
                    g.Held = true;
                    g.ReleasedToGame = false;
                }
                if (g.Rotor)
                    g.Rotor.Rotate(Vector3.down, 1660f * g.Charge * Time.deltaTime, Space.Self);
                if (g.Motor)
                {
                    g.MotorLevel = Mathf.MoveTowards(
                        g.MotorLevel,
                        charging ? 1f : 0f,
                        Time.unscaledDeltaTime / (charging ? .08f : .16f)
                    );
                    g.Motor.volume = .65f * Mathf.SmoothStep(0f, 1f, g.MotorLevel);
                    g.Motor.pitch = Mathf.Lerp(.55f, 1f, g.Charge);
                }
                if (
                    !g.Playback
                    && g.Held
                    && !g.ReleasedToGame
                    && g.Charge >= 1
                    && c.Item is EFT.InventoryLogic.Weapon w
                    && (w.ChamberAmmoCount > 0 || w.GetCurrentMagazineCount() > 0)
                )
                {
                    g.ReleasedToGame = true;
                    c.SetTriggerPressed(true);
                }
                if (!charging && g.Charge <= 0)
                {
                    if (g.Motor)
                        g.Motor.Stop();
                    gates.Remove(c);
                }
            }
        }

        void OnDestroy()
        {
            DisposePeers();
            DisposeLaser();
            releaseLaserAsset?.Invoke();
            releaseLaserAsset = null;
            ClearDrawTool();
            foreach (var hook in hooks)
                hook.Disable();
            gates.Clear();
            instance = null;
        }
    }
}

namespace Hawks.Arges
{
    public sealed class ArgesPreviewRestore : MonoBehaviour
    {
        public ArgesPreviewRestore(System.IntPtr ptr)
            : base(ptr) { }

        internal readonly List<MeshRenderer> Hidden = new List<MeshRenderer>();
        readonly Dictionary<MeshRenderer, Material[]> originals =
            new Dictionary<MeshRenderer, Material[]>();
        readonly Dictionary<Material, Material> copies = new Dictionary<Material, Material>();

        internal void ApplyTone(GameObject root)
        {
            foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (originals.ContainsKey(renderer) || renderer.name == "EquipTool")
                    continue;
                var materials = renderer.sharedMaterials;
                var toned = System.Linq.Enumerable.ToArray(materials);
                bool changed = false;
                for (int i = 0; i < materials.Length; i++)
                {
                    var material = materials[i];
                    if (!material || !material.HasProperty("_Color"))
                        continue;
                    if (!copies.TryGetValue(material, out var copy))
                    {
                        copy = new Material(material);
                        var color = material.color;
                        copy.color = new Color(
                            color.r * .78f,
                            color.g * .78f,
                            color.b * .78f,
                            color.a
                        );
                        if (copy.HasProperty("_Glossiness"))
                            copy.SetFloat("_Glossiness", material.GetFloat("_Glossiness") * .7f);
                        copies.Add(material, copy);
                    }
                    toned[i] = copy;
                    changed = true;
                }
                if (changed)
                {
                    originals.Add(renderer, materials);
                    renderer.sharedMaterials = toned;
                }
            }
        }

        void OnDisable()
        {
            foreach (var entry in originals)
                if (entry.Key)
                    entry.Key.sharedMaterials = entry.Value;
            originals.Clear();
            foreach (var copy in copies.Values)
                if (copy)
                    Destroy(copy);
            copies.Clear();
            foreach (var mesh in Hidden)
                if (mesh)
                    mesh.enabled = true;
            Hidden.Clear();
        }
    }
}
