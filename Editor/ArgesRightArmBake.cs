using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;

public static class ArgesRightArmBake
{
    private static readonly string Work = Path.GetFullPath(
        Environment.GetEnvironmentVariable("HAWKS_ARGES_BAKE_WORK") ?? "right-arm-bake"
    );
    private const string Source = "Assets/HawksArgesNative/Arges.controller";
    private const string Generated = "Assets/HawksArgesRightArmBake";
    private const string Inspect = "ppsh41_look";
    private const float InspectBlendSeconds = .15f;
    private static readonly Vector3 ActionOffset = new Vector3(.008f, .032f, -.018f);
    private static readonly Vector3 InspectOffset = new Vector3(.020f, .010f, 0f);
    private static readonly string[] TargetNames =
    {
        "Base HumanRUpperarm",
        "weapon_R_hand_marker",
        "weapon_R_IK_marker",
        "Bend_Goal_Right",
    };

    private sealed class Rig
    {
        public readonly GameObject Root;
        public readonly Transform[] Nodes;
        public readonly Transform[] Targets;
        public readonly Transform Space;
        private readonly Vector3[] positions,
            scales;
        private readonly Quaternion[] rotations;

        public Rig(GameObject prefab)
        {
            Root = Object.Instantiate(prefab);
            Nodes = Root.GetComponentsInChildren<Transform>(true);
            Space = Nodes.Single(t => t.name == "Weapon_root_anim");
            Targets = TargetNames.Select(name => Nodes.Single(t => t.name == name)).ToArray();
            positions = Nodes.Select(t => t.localPosition).ToArray();
            scales = Nodes.Select(t => t.localScale).ToArray();
            rotations = Nodes.Select(t => t.localRotation).ToArray();
        }

        public void Sample(AnimationClip clip, float time)
        {
            for (int index = 0; index < Nodes.Length; ++index)
            {
                Nodes[index].SetLocalPositionAndRotation(positions[index], rotations[index]);
                Nodes[index].localScale = scales[index];
            }
            clip.SampleAnimation(Root, time);
        }
    }

    public static void Run()
    {
        var bundle = AssetBundle.LoadFromFile(Work + "/before.bundle");
        if (!bundle)
            throw new InvalidOperationException(
                "The installed M135 input bundle could not be loaded."
            );
        var weapon = bundle
            .LoadAllAssets<GameObject>()
            .Select(item => item.GetComponent<WeaponPrefab>())
            .First(item => item);
        var rig = new Rig(weapon._weaponObject);
        var reference = new Rig(weapon._weaponObject);
        var source = AssetDatabase.LoadAssetAtPath<AnimatorController>(Source);
        var hands = source.layers.Single(layer => layer.name == "Hands");
        var handsClips = Clips(hands.stateMachine).Distinct().ToDictionary(clip => clip.name);
        var packedClips = weapon
            ._originalAnimatorController.animationClips.Distinct()
            .ToDictionary(clip => clip.name);
        var assets = new List<string>();
        var report = new List<string>();
        if (!AssetDatabase.IsValidFolder(Generated))
            AssetDatabase.CreateFolder("Assets", "HawksArgesRightArmBake");
        foreach (var pair in handsClips.OrderBy(pair => pair.Key))
        {
            // This controller helper writes only the weapon-root scale.
            if (pair.Key == "weapon_root_anim_fix")
                continue;
            if (!packedClips.TryGetValue(pair.Key, out var packed))
                throw new InvalidOperationException("Missing installed Hands clip: " + pair.Key);
            var sourceClip = pair.Value;
            if (Mathf.Abs(packed.length - sourceClip.length) > .0005f)
                throw new InvalidOperationException("Source length differs: " + pair.Key);
            float sourceError = 0f;
            foreach (float phase in new[] { 0f, .173f, .5f, .867f, 1f })
            {
                float time = packed.length * phase;
                rig.Sample(sourceClip, time);
                reference.Sample(packed, time);
                for (int i = 0; i < rig.Nodes.Length; ++i)
                    sourceError = Mathf.Max(
                        sourceError,
                        (rig.Nodes[i].position - reference.Nodes[i].position).magnitude
                    );
            }
            if (sourceError > .001f)
                Debug.LogWarning("SOURCE DIFF " + pair.Key + " max mm=" + sourceError * 1000f);
            var offsetClip = Bake(sourceClip, packed, rig);
            var path = Generated + "/" + offsetClip.name + ".anim";
            if (AssetDatabase.LoadAssetAtPath<AnimationClip>(path))
                AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(offsetClip, path);
            assets.Add(path);
            report.Add(
                pair.Key
                    + "\t"
                    + packed.length.ToString("R", System.Globalization.CultureInfo.InvariantCulture)
                    + "\t"
                    + sourceError.ToString("R", System.Globalization.CultureInfo.InvariantCulture)
            );
        }
        if (!packedClips.ContainsKey(Inspect) || assets.Count < 30)
            throw new InvalidOperationException("The M135 Hands controller is incomplete.");
        AssetDatabase.SaveAssets();
        File.WriteAllLines(Work + "/clips.tsv", report);
        Directory.CreateDirectory(Path.Combine(Work, "compiled"));
        var builds = new[]
        {
            new AssetBundleBuild
            {
                assetBundleName = "right_arm_clips.bundle",
                assetNames = assets.ToArray(),
            },
        };
        var result = BuildPipeline.BuildAssetBundles(
            Work + "/compiled",
            builds,
            BuildAssetBundleOptions.ChunkBasedCompression | BuildAssetBundleOptions.StrictMode,
            BuildTarget.StandaloneWindows64
        );
        if (!result)
            throw new InvalidOperationException("M135 offset clips failed to build.");
        Debug.Log("M135 baked total " + assets.Count + " Hands clips.");
    }

    private static IEnumerable<AnimationClip> Clips(AnimatorStateMachine machine)
    {
        foreach (var child in machine.states)
        foreach (var clip in Clips(child.state.motion))
            yield return clip;
        foreach (var child in machine.stateMachines)
        foreach (var clip in Clips(child.stateMachine))
            yield return clip;
    }

    private static IEnumerable<AnimationClip> Clips(Motion motion)
    {
        if (motion is AnimationClip clip)
            yield return clip;
        if (motion is BlendTree blend)
            foreach (var entry in blend.children)
            foreach (var child in Clips(entry.motion))
                yield return child;
    }

    private static Vector3 OffsetAt(AnimationClip clip, float time)
    {
        if (clip.name != Inspect)
            return ActionOffset;
        // The installed controller cuts into LOOK and back to IDLE. Match the
        // adjacent pose at each endpoint and blend to the one inspection offset.
        float secondsFromBoundary = Mathf.Min(time, clip.length - time);
        float blend = Mathf.SmoothStep(0f, 1f, secondsFromBoundary / InspectBlendSeconds);
        return Vector3.LerpUnclamped(ActionOffset, InspectOffset, blend);
    }

    private static AnimationClip Bake(AnimationClip editable, AnimationClip packed, Rig rig)
    {
        var clip = Object.Instantiate(editable);
        clip.name = packed.name;
        var curves = rig
            .Targets.Select(_ =>
                new[] { new AnimationCurve(), new AnimationCurve(), new AnimationCurve() }
            )
            .ToArray();
        int steps = Mathf.Max(1, Mathf.CeilToInt(packed.length * 120f));
        for (int sample = 0; sample <= steps; ++sample)
        {
            float time = packed.length * sample / steps;
            rig.Sample(packed, time);
            Vector3 difference = rig.Space.rotation * OffsetAt(packed, time);
            for (int bone = 0; bone < rig.Targets.Length; ++bone)
            {
                Transform target = rig.Targets[bone];
                Vector3 position = target.parent.InverseTransformPoint(
                    target.position + difference
                );
                for (int axis = 0; axis < 3; ++axis)
                    curves[bone][axis].AddKey(time, position[axis]);
            }
        }
        var bindings = new List<EditorCurveBinding>();
        var positions = new List<AnimationCurve>();
        for (int bone = 0; bone < rig.Targets.Length; ++bone)
        {
            string path = AnimationUtility.CalculateTransformPath(
                rig.Targets[bone],
                rig.Root.transform
            );
            for (int axis = 0; axis < 3; ++axis)
            {
                bindings.Add(
                    EditorCurveBinding.FloatCurve(
                        path,
                        typeof(Transform),
                        "m_LocalPosition." + "xyz"[axis]
                    )
                );
                positions.Add(curves[bone][axis]);
            }
        }
        AnimationUtility.SetEditorCurves(clip, bindings.ToArray(), positions.ToArray());
        return clip;
    }

    public static void Verify()
    {
        var before = AssetBundle.LoadFromFile(Work + "/before.bundle");
        if (!before)
            throw new InvalidOperationException("Missing baseline bundle.");
        var input = before
            .LoadAllAssets<GameObject>()
            .Select(item => item.GetComponent<WeaponPrefab>())
            .First(item => item);
        var baseline = new Rig(input._weaponObject);
        var inputClips = input
            ._originalAnimatorController.animationClips.Distinct()
            .ToDictionary(clip => clip.name);
        before.Unload(false);
        var after = AssetBundle.LoadFromFile(Work + "/after.bundle");
        if (!after)
            throw new InvalidOperationException("Missing baked bundle.");
        var output = after
            .LoadAllAssets<GameObject>()
            .Select(item => item.GetComponent<WeaponPrefab>())
            .First(item => item);
        var edited = new Rig(output._weaponObject);
        var outputClips = output
            ._originalAnimatorController.animationClips.Distinct()
            .ToDictionary(clip => clip.name);
        var names = File.ReadAllLines(Work + "/clips.tsv")
            .Select(row => row.Split('\t')[0])
            .ToArray();
        var kept = new[]
        {
            "weapon",
            "Camera_animated",
            "Base HumanLUpperarm",
            "Base HumanLPalm",
            "ArgesFireRotor",
            "weapon_bolt",
        };
        var keepA = kept.Select(name => baseline.Nodes.Single(t => t.name == name)).ToArray();
        var keepB = kept.Select(name => edited.Nodes.Single(t => t.name == name)).ToArray();
        float maxOffset = 0f,
            maxUnrelated = 0f,
            maxUnrelatedAngle = 0f;
        foreach (var name in names)
        {
            var oldClip = inputClips[name];
            var newClip = outputClips[name];
            float offsetError = 0f,
                unrelatedError = 0f,
                unrelatedAngle = 0f;
            if (Mathf.Abs(oldClip.length - newClip.length) > .0005f)
                throw new InvalidOperationException("Baked clip changed its length: " + name);
            int count = Mathf.Max(1, Mathf.CeilToInt(oldClip.length * 60f));
            for (int i = 0; i <= count; ++i)
            {
                float time = oldClip.length * i / count;
                baseline.Sample(oldClip, time);
                edited.Sample(newClip, time);
                Vector3 displacement = baseline.Space.rotation * OffsetAt(oldClip, time);
                for (int j = 0; j < baseline.Targets.Length; ++j)
                {
                    var observed = edited.Targets[j].position - baseline.Targets[j].position;
                    offsetError = Mathf.Max(offsetError, (observed - displacement).magnitude);
                }
                for (int j = 0; j < keepA.Length; ++j)
                {
                    unrelatedError = Mathf.Max(
                        unrelatedError,
                        Vector3.Distance(keepA[j].position, keepB[j].position)
                    );
                    unrelatedAngle = Mathf.Max(
                        unrelatedAngle,
                        Quaternion.Angle(keepA[j].rotation, keepB[j].rotation)
                    );
                }
            }
            maxOffset = Mathf.Max(maxOffset, offsetError);
            maxUnrelated = Mathf.Max(maxUnrelated, unrelatedError);
            maxUnrelatedAngle = Mathf.Max(maxUnrelatedAngle, unrelatedAngle);
            Debug.Log(
                $"VERIFY {name} {count + 1} frames offsetErrorMm={offsetError * 1000f:F3} unchangedMm={unrelatedError * 1000f:F3} unchangedDegrees={unrelatedAngle:F3}"
            );
        }
        if (maxOffset > .001f || maxUnrelated > .001f || maxUnrelatedAngle > .1f)
            throw new InvalidOperationException(
                $"Right arm bake mismatch {maxOffset * 1000f:F3} / {maxUnrelated * 1000f:F3} mm, {maxUnrelatedAngle:F3} degrees."
            );
        Debug.Log(
            $"M135 VERIFY {names.Length} clips, max right arm error {maxOffset * 1000f:F3} mm."
        );
    }
}
