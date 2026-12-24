using System.Collections.Generic;
using EFT;
using SPTushonka.Reflection.Patching;
using UnityEngine;

namespace Hawks.Arges;

public sealed partial class SpinUp
{
    private static readonly Dictionary<nint, ArmPair> Portraits = new();
    private static readonly Dictionary<nint, ArmPair> Actors = new();

    private static void TrackPortrait(MenuPlayerPoser view, bool arges)
    {
        if (!view)
            return;
        Portraits.Remove(view.Pointer);
        if (!arges)
            return;
        if (Portraits.Count >= 32)
            Prune(Portraits);
        Portraits[view.Pointer] = new ArmPair(view);
    }

    private static void Prune(Dictionary<nint, ArmPair> cache)
    {
        var dead = new List<nint>();
        foreach (var entry in cache)
            if (!entry.Value.Owner)
                dead.Add(entry.Key);
        foreach (var key in dead)
            cache.Remove(key);
    }

    private sealed class HookMenuArms(System.Reflection.MethodBase target) : ModulePatch
    {
        protected override System.Reflection.MethodBase GetTargetMethod() => target;

        [PatchPostfix]
        static void Postfix(MenuPlayerPoser __instance)
        {
            if (Portraits.TryGetValue(__instance.Pointer, out var pair) && pair.Owner)
                pair.Apply(__instance.PBones, __instance._weaponAnimator);
        }
    }

    private sealed class HookWorldArms(System.Reflection.MethodBase target) : ModulePatch
    {
        protected override System.Reflection.MethodBase GetTargetMethod() => target;

        [PatchPostfix]
        static void Postfix(Player __instance)
        {
            var id = __instance.Pointer;
            if (
                __instance.PointOfView != EPointOfView.ThirdPerson
                || __instance.HandsController?.TryCast<Player.FirearmController>() is not { } gun
                || !IsArges(gun.Item?.TemplateId)
            )
            {
                instance?.RemovePeerBeam(id);
                Actors.Remove(id);
                return;
            }
            if (Headless)
                return;
            if (IsPlayback(gun))
                instance?.UpdatePeerBeam(__instance, gun);
            if (
                __instance.MovementContext?.StationaryWeapon != null
                || __instance.LeftHandInteractionTarget != null
                || gun.IsInInteraction()
                || __instance.IsInventoryOpened
            )
                return;
            if (!Actors.TryGetValue(id, out var pair) || !pair.Owner)
            {
                if (Actors.Count >= 64)
                    Prune(Actors);
                Actors[id] = pair = new ArmPair(__instance);
            }
            pair.Apply(
                __instance.PlayerBones,
                __instance.HandsAnimator?.Animator,
                gun.HandsHierarchy?.Self,
                gun.IsHandsProcessing()
            );
        }
    }

    private sealed class ArmPair(Component owner)
    {
        internal readonly Component Owner = owner;
        private Transform rig,
            chest;
        private Chain left,
            right;

        private bool Bind(PlayerBones bones, Transform weapon)
        {
            var palm = bones.LeftPalm;
            var other = bones.RightPalm;
            if (!palm || !other)
                return false;
            chest = palm;
            for (int i = 0; i < 6 && chest; i++)
                chest = chest.parent;
            if (!chest || chest.name != "Base HumanRibcage" || !other.IsChildOf(chest))
                return false;
            var model = chest.Find("weapon_m135_arges_container/arges_full(Clone)");
            if (!model)
                model = chest.Find("weapon_m135_arges_container(Clone)/arges_full(Clone)");
            if (!model && weapon)
            {
                model = weapon;
                for (int i = 0; model && i < 5 && model.name != "arges_full(Clone)"; i++)
                    model = model.parent;
                if (!model || model.name != "arges_full(Clone)")
                    model = weapon.Find("arges_full(Clone)");
            }
            if (!model)
                return false;
            var body = model.Find("Weapon_root/Weapon_root_anim/weapon/M135");
            if (!body)
                return false;
            left = Chain.Bind(palm, body, "L");
            right = Chain.Bind(other, body, "R");
            if (left == null || right == null)
                return false;
            rig = model;
            return true;
        }

        // Hands layer hashes from the 5.0 controller trace. Only IDLE ARM owns the grip.
        private const int Armed = -1479210739,
            Patrol = -438486252,
            Draw = 1058993437;
        private static readonly int DrawPlain = Animator.StringToHash("Hands.OUT TO IDLE");
        private static readonly int Holster = Animator.StringToHash("Hands.IDLE TO OUT");
        private static readonly int FastHolster = Animator.StringToHash("Hands.FAST IDLE TO OUT");

        private static bool Switch(int hash) =>
            hash == Draw || hash == DrawPlain || hash == Holster || hash == FastHolster;

        private bool leftPatrol,
            sawDraw;
        private float weight;
        private int layer = -1;

        internal void Apply(
            PlayerBones bones,
            IAnimator animator,
            Transform weapon = null,
            bool busy = false
        )
        {
            if (bones == null || animator == null)
                return;
            if (layer < 0)
                layer = animator.GetLayerIndex("Hands");
            if (layer < 0 || layer >= animator.layerCount)
                return;
            var state = animator.GetCurrentAnimatorStateInfo(layer);
            if (state.fullPathHash == Draw || state.fullPathHash == DrawPlain)
                sawDraw = true;
            bool transition = animator.IsInTransition(layer);
            if (
                !transition
                && !leftPatrol
                && Owner is MenuPlayerPoser menu
                && (state.fullPathHash == Patrol || state.fullPathHash == Armed)
            )
            {
                leftPatrol = true;
                menu.SetWeaponPatrol(false);
                if (!sawDraw)
                {
                    animator.Play("OUT TO IDLE ARM", layer, 0f);
                    return;
                }
            }
            int current = state.fullPathHash;
            int next = transition ? animator.GetNextAnimatorStateInfo(layer).fullPathHash : current;
            bool switching =
                (Switch(current) && (Switch(next) || next == Armed))
                || (Switch(next) && (current == Armed || current == -1200126267));
            if (!switching && (busy || transition || current != Armed))
            {
                weight = 0f;
                return;
            }
            weight = switching ? 0f : Mathf.Min(1f, weight + Time.unscaledDeltaTime / .15f);
            if (
                !rig
                || !chest
                || (
                    !rig.IsChildOf(chest)
                    && (
                        !weapon
                        || !(rig == weapon || weapon.IsChildOf(rig) || rig.IsChildOf(weapon))
                    )
                )
                || !left.Valid
                || !right.Valid
                || left.Palm != bones.LeftPalm
                || right.Palm != bones.RightPalm
            )
            {
                rig = null;
                if (!Bind(bones, weapon))
                    return;
            }
            if (!rig.gameObject.activeInHierarchy)
                return;
            var lateral = (right.Shoulder.position - left.Shoulder.position).normalized;
            var up = Vector3.ProjectOnPlane(Owner.transform.up, lateral).normalized;
            if (up.sqrMagnitude < .9f || lateral.sqrMagnitude < .9f)
                return;
            var low = -up - Vector3.Cross(lateral, up) * .35f;
            left.Solve(low - lateral * .72f, -lateral, weight, switching);
            right.Solve(low + lateral * .72f, lateral, weight, switching);
        }
    }

    // Local digit rotations sampled from the packaged ppsh41_idle_armed, left then right.
    private static readonly Quaternion[] FingerPose =
    {
        new Quaternion(0.5211716f, 0.3655819f, 0.0142677f, 0.7710555f), // LDigit11
        new Quaternion(0.0032071f, -0.1556954f, 0.0971684f, 0.9830092f), // LDigit12
        new Quaternion(-0.0006928f, -0.1107411f, 0.2322357f, 0.9663346f), // LDigit13
        new Quaternion(0.0462147f, -0.1246603f, 0.4935894f, 0.8594728f), // LDigit21
        new Quaternion(0.0448350f, -0.1271998f, 0.5583633f, 0.8185601f), // LDigit22
        new Quaternion(0.0221997f, -0.0634048f, 0.4355965f, 0.8976318f), // LDigit23
        new Quaternion(-0.0447071f, -0.1373941f, 0.5620118f, 0.8144120f), // LDigit31
        new Quaternion(0.0389249f, -0.0790408f, 0.4869643f, 0.8689668f), // LDigit32
        new Quaternion(0.0263110f, -0.0464660f, 0.5476413f, 0.8350076f), // LDigit33
        new Quaternion(-0.0955761f, -0.1204723f, 0.6073222f, 0.7794302f), // LDigit41
        new Quaternion(0.0285073f, -0.0508349f, 0.5543560f, 0.8302365f), // LDigit42
        new Quaternion(0.0097333f, -0.0198958f, 0.4290759f, 0.9029968f), // LDigit43
        new Quaternion(-0.1363216f, -0.1597525f, 0.5869188f, 0.7819347f), // LDigit51
        new Quaternion(0.0477808f, -0.0703868f, 0.5282549f, 0.8448133f), // LDigit52
        new Quaternion(0.0143594f, -0.0179583f, 0.2943014f, 0.9554361f), // LDigit53
        new Quaternion(-0.7413284f, -0.3667749f, 0.1274813f, 0.5474094f), // RDigit11
        new Quaternion(-0.0941021f, 0.0153157f, 0.2614578f, 0.9604947f), // RDigit12
        new Quaternion(-0.0536512f, 0.1251543f, 0.3731213f, 0.9177356f), // RDigit13
        new Quaternion(0.0444137f, 0.1241002f, 0.1012884f, 0.9860868f), // RDigit21
        new Quaternion(-0.0336649f, 0.2004017f, 0.5523313f, 0.8084776f), // RDigit22
        new Quaternion(-0.0410016f, 0.0835421f, 0.3100340f, 0.9461599f), // RDigit23
        new Quaternion(0.0206987f, 0.2029849f, 0.3048407f, 0.9302908f), // RDigit31
        new Quaternion(-0.0714425f, 0.1218165f, 0.7087733f, 0.6911564f), // RDigit32
        new Quaternion(0.0322736f, 0.0349093f, 0.3424471f, 0.9383335f), // RDigit33
        new Quaternion(0.0636060f, 0.1947832f, 0.3807991f, 0.9016684f), // RDigit41
        new Quaternion(-0.0551068f, 0.0890353f, 0.7160812f, 0.6901186f), // RDigit42
        new Quaternion(0.0443343f, 0.0313993f, 0.3432593f, 0.9376682f), // RDigit43
        new Quaternion(0.1481783f, 0.1982938f, 0.3641971f, 0.8978214f), // RDigit51
        new Quaternion(-0.0257521f, 0.1926457f, 0.6735520f, 0.7131284f), // RDigit52
        new Quaternion(0.0437318f, 0.0773785f, 0.2612548f, 0.9611691f), // RDigit53
    };

    private sealed class Chain(
        Transform shoulder,
        Transform elbow,
        Transform palm,
        Transform body,
        Vector3 grip,
        Quaternion orientation
    )
    {
        internal readonly Transform Shoulder = shoulder,
            Palm = palm;
        private readonly Transform[] digits = new Transform[15];
        private int first;
        private Transform mid,
            distal;

        private Chain BindDigits(string prefix, int offset)
        {
            first = offset;
            distal = Palm.parent;
            mid = distal.parent;
            for (int digit = 1; digit <= 5; digit++)
            {
                var joint = Palm;
                for (int segment = 1; segment <= 3; segment++)
                {
                    joint = joint.Find(prefix + "Digit" + digit + segment);
                    if (!joint)
                        break;
                    digits[(digit - 1) * 3 + segment - 1] = joint;
                }
            }
            return this;
        }

        internal bool Valid => Shoulder && elbow && mid && distal && Palm && body;

        internal static Chain Bind(Transform hand, Transform rig, string side)
        {
            string prefix = "Base Human" + side;
            Transform joint = hand;
            foreach (var suffix in new[] { "Forearm3", "Forearm2", "Forearm1" })
            {
                joint = joint.parent;
                if (!joint || joint.name != prefix + suffix)
                    return null;
            }
            var upper = joint.parent;
            if (!upper || upper.name != prefix + "Upperarm" || hand.IsChildOf(rig))
                return null;
            // Sampled in M135 local space from the packed idle. The animation rig's
            // duplicate palms stay behind when MenuPlayerPoser moves the weapon.
            return side == "L"
                ? new Chain(
                    upper,
                    joint,
                    hand,
                    rig,
                    new Vector3(-.20622f, .00602f, -.10779f),
                    new Quaternion(.44356f, -.27721f, -.11337f, -.84472f).normalized
                ).BindDigits(prefix, 0)
                : new Chain(
                    upper,
                    joint,
                    hand,
                    rig,
                    new Vector3(.14999f, -.02020f, .04173f),
                    new Quaternion(.70775f, .09605f, .13089f, .68756f).normalized
                ).BindDigits(prefix, 15);
        }

        private Vector3 lastBend,
            lastUpper;
        private float lastRoll;
        private int lastFrame = -10;

        // Only the contact pose comes from the weapon. Keep the body's own segment lengths.
        internal void Solve(Vector3 pole, Vector3 outward, float weight, bool switching)
        {
            var wrist = Palm.position;
            var goalRotation = Palm.rotation;
            if (!switching)
            {
                wrist = Vector3.Lerp(wrist, body.TransformPoint(grip), weight);
                goalRotation = Quaternion.Slerp(goalRotation, body.rotation * orientation, weight);
            }
            Vector3 origin = Shoulder.position,
                upper = elbow.position - origin,
                lower = Palm.position - elbow.position,
                reach = wrist - origin;
            float a = upper.magnitude,
                b = lower.magnitude,
                distance = reach.magnitude;
            if (!(a > .01f && b > .01f && distance > .001f))
                return;
            // During the menu flourish the grip can pass through the shoulder.
            // Yield to the original pose before the elbow reaches a singularity.
            float blend = switching
                ? 1f
                : Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.20f, .35f, distance / (a + b)));
            if (blend <= 0f)
                return;
            var baseUpper = Shoulder.localRotation;
            var baseLower = elbow.localRotation;
            var basePalm = Palm.localRotation;
            var axis = reach / distance;
            var bend = Vector3.ProjectOnPlane(pole, axis);
            if (bend.sqrMagnitude < .01f)
                bend = Vector3.ProjectOnPlane(outward, axis);
            bend.Normalize();
            // Transport the pole in the character frame so turning the preview cannot cause lag.
            var parent = Shoulder.parent;
            int frame = Time.frameCount;
            bool continuous = frame - lastFrame <= 1;
            if (continuous)
            {
                var previous = Vector3.ProjectOnPlane(parent.rotation * lastBend, axis);
                if (previous.sqrMagnitude > .01f)
                {
                    previous.Normalize();
                    float angle = Vector3.SignedAngle(previous, bend, axis);
                    float step = Mathf.Min(12f, 300f * Time.unscaledDeltaTime);
                    bend = Quaternion.AngleAxis(Mathf.Clamp(angle, -step, step), axis) * previous;
                }
            }

            float d = switching
                ? distance
                : Mathf.Clamp(distance, Mathf.Abs(a - b) + .001f, a + b - .001f);
            float x = (a * a - b * b + d * d) / (2 * d);
            float radius = Mathf.Sqrt(Mathf.Max(0, a * a - x * x));
            if (continuous && switching && radius > .001f)
            {
                // Closest feasible elbow on the new shoulder/wrist circle. Even when
                // the wrist jumps at equip, avoid crossing the body to chase the pole.
                var prior = parent.rotation * lastUpper;
                var nearest = Vector3.ProjectOnPlane(prior, axis);
                if (nearest.sqrMagnitude > .0001f)
                {
                    nearest.Normalize();
                    float arc = Vector3.SignedAngle(nearest, bend, axis);
                    float budget = Mathf.Min(
                        15f,
                        2.4f * Mathf.Rad2Deg * Time.unscaledDeltaTime / radius
                    );
                    bend = Quaternion.AngleAxis(Mathf.Clamp(arc, -budget, budget), axis) * nearest;
                }
            }
            var desired = axis * x + bend * radius;
            if (continuous && switching)
            {
                var prior = parent.rotation * lastUpper;
                float budget = Mathf.Min(10f, 440f * Time.unscaledDeltaTime);
                float arc = Vector3.Angle(prior, desired);
                if (arc > budget && arc > .001f)
                {
                    desired = Vector3.Slerp(prior.normalized, desired.normalized, budget / arc) * a;
                    var remaining = reach - desired;
                    if (remaining.sqrMagnitude > 1e-6f)
                    {
                        var eased = desired + remaining.normalized * b;
                        axis = eased.normalized;
                        d = eased.magnitude;
                    }
                }
            }
            lastFrame = frame;
            lastBend = Quaternion.Inverse(parent.rotation) * bend;
            lastUpper = Quaternion.Inverse(parent.rotation) * desired;
            var hinge = Vector3
                .ProjectOnPlane(Vector3.Cross(bend, reach.normalized), desired)
                .normalized;
            // No incoming roll is used as a reference. The PMC arm extends along
            // local -X and flexes around approximately -Z on both sides.
            var neutral = Quaternion.Inverse(Quaternion.LookRotation(Vector3.left, Vector3.back));
            Shoulder.rotation =
                Quaternion.LookRotation(desired, hinge)
                * Quaternion.Inverse(Quaternion.LookRotation(elbow.localPosition, Vector3.back));
            var foreFrame =
                Quaternion.LookRotation(origin + axis * d - elbow.position, hinge) * neutral;
            var delta = Quaternion.Inverse(foreFrame) * goalRotation;
            // Remove the palm's own rest roll before distributing pronation.
            float rest = first == 0 ? -81.7f : 82.7f;
            float roll = Mathf.DeltaAngle(rest, 2f * Mathf.Rad2Deg * Mathf.Atan2(delta.x, delta.w));
            roll = Mathf.Clamp(roll, -80f, 80f);
            if (continuous)
                roll = Mathf.MoveTowards(
                    lastRoll,
                    roll,
                    Mathf.Min(10f, 320f * Time.unscaledDeltaTime)
                );
            lastRoll = roll;
            var midBase = mid.localRotation;
            var endBase = distal.localRotation;
            mid.localRotation = Quaternion.AngleAxis(roll * .33f, Vector3.right);
            distal.localRotation = Quaternion.AngleAxis(roll * .67f, Vector3.right);
            elbow.rotation = foreFrame;
            // Account for the small off-axis offsets of the helper bones.
            elbow.rotation =
                Quaternion.FromToRotation(
                    Palm.position - elbow.position,
                    origin + axis * d - elbow.position
                ) * elbow.rotation;
            if (blend < 1f)
            {
                mid.localRotation = Quaternion.Slerp(midBase, mid.localRotation, blend);
                distal.localRotation = Quaternion.Slerp(endBase, distal.localRotation, blend);
            }
            Palm.rotation = goalRotation;
            if (switching)
                return;
            for (int i = 0; i < digits.Length; i++)
            {
                var joint = digits[i];
                if (joint)
                    joint.localRotation = Quaternion.Slerp(
                        joint.localRotation,
                        FingerPose[first + i],
                        blend * weight
                    );
            }
            if (blend < 1f)
            {
                Shoulder.localRotation = Quaternion.Slerp(baseUpper, Shoulder.localRotation, blend);
                elbow.localRotation = Quaternion.Slerp(baseLower, elbow.localRotation, blend);
                Palm.localRotation = Quaternion.Slerp(basePalm, Palm.localRotation, blend);
            }
        }
    }
}
