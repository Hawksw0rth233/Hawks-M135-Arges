using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using BepInEx.Unity.IL2CPP;
using EFT;
using EFT.InventoryLogic;
using UnityEngine;

namespace Hawks.Arges;

public sealed partial class SpinUp
{
    private static Type observed;
    private static Func<bool> headless;
    private static bool Headless => headless?.Invoke() == true;

    // Resolve only when Fika is loaded. Keep the single-player assembly independent.
    internal static void BindFika()
    {
        if (!IL2CPPChainloader.Instance.Plugins.TryGetValue("com.fika.core", out var plugin))
            return;
        var assembly = plugin.Instance.GetType().Assembly;
        observed = assembly.GetType(
            "Fika.Core.Main.ObservedClasses.HandsControllers.ObservedFirearmController"
        );
        headless = assembly
            .GetType("Fika.Core.Main.Utils.FikaBackendUtils")
            ?.GetProperty("IsHeadless")
            ?.GetMethod?.CreateDelegate<Func<bool>>();
        if (observed == null || headless == null)
            Bootstrap.Instance.Log.LogWarning("Arges could not resolve the Fika 3 playback API.");
        else
            Bootstrap.Instance.Log.LogInfo("Arges enabled Fika shot and laser playback.");
    }

    // A native callback may supply the base IL2CPP wrapper instead of the injected class.
    private sealed class Role(Player.FirearmController c)
    {
        internal readonly bool Remote =
            observed.IsInstanceOfType(c) || c.GetIl2CppType().Name == observed.Name;
    }

    private static readonly ConditionalWeakTable<Player.FirearmController, Role> roles = new();

    private static bool IsPlayback(Player.FirearmController c) =>
        observed != null && roles.GetValue(c, static value => new Role(value)).Remote;

    // The shooter already waited for spin-up. Never synthesize a second trigger or spend ammo here.
    private static void PlayRemoteShot(Player.FirearmController c, Weapon weapon)
    {
        var gate = PrepareSpin(c);
        if (gate == null)
            return;
        gate.Playback = true;
        gate.Charge = 1f;
        gate.ShotPending = true;
        gate.PlaybackUntil =
            Time.time
            + Mathf.Max(.14f, 75f / Mathf.Max(60, weapon.GetTemplate<WeaponTemplate>().bFirerate));
    }

    private sealed record PeerBeam(Transform Body, Vector3 Tip, LaserBeam Beam);

    private readonly Dictionary<nint, PeerBeam> peerBeams = new();

    private void RemovePeerBeam(nint id)
    {
        if (peerBeams.Remove(id, out var peer) && peer.Beam)
        {
            peer.Beam.gameObject.SetActive(false);
            Destroy(peer.Beam.gameObject);
        }
    }

    private void DisposePeers()
    {
        foreach (var key in new List<nint>(peerBeams.Keys))
            RemovePeerBeam(key);
    }

    // Fika routes its LightStatesPacket through SetLightsState. Render that state on the
    // corresponding third-person barrel without touching the local first-person beam.
    private void UpdatePeerBeam(Player player, Player.FirearmController c)
    {
        var id = player.Pointer;
        var rig = c.HandsHierarchy?.Self;
        if (!rig || !lights.TryGetValue(c.Item.Pointer, out var light) || !light.IsActive)
        {
            RemovePeerBeam(id);
            return;
        }
        if (
            !peerBeams.TryGetValue(id, out var peer)
            || !peer.Beam
            || !peer.Body
            || !peer.Body.IsChildOf(rig)
        )
        {
            RemovePeerBeam(id);
            if (!beamPrefab)
            {
                LoadNativeBeam();
                return;
            }
            if (!FindEmitter(c, rig, out var body, out var tip))
                return;
            if (peerBeams.Count >= 64)
                foreach (var key in new List<nint>(peerBeams.Keys))
                    if (!peerBeams[key].Beam)
                        RemovePeerBeam(key);
            var clone = Instantiate(beamPrefab.gameObject, body, false);
            clone.SetActive(false);
            var beam = clone.GetComponent<LaserBeam>();
            beam.RayStart = 0f;
            beam.SetOwner(false);
            peerBeams[id] = peer = new PeerBeam(body, tip, beam);
        }
        var axis = c.WeaponDirection.normalized;
        if (axis.sqrMagnitude < .99f)
        {
            peer.Beam.gameObject.SetActive(false);
            return;
        }
        peer.Beam.transform.SetPositionAndRotation(
            peer.Body.TransformPoint(peer.Tip),
            Quaternion.LookRotation(axis)
        );
        if (!peer.Beam.gameObject.activeSelf)
            peer.Beam.gameObject.SetActive(true);
    }
}
