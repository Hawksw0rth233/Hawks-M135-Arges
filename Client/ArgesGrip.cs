using System.Collections.Generic;
using Comfort.Common;
using EFT;
using EFT.CameraControl;
using SPTushonka.Reflection.Patching;
using UnityEngine;

namespace Hawks.Arges
{
    public sealed partial class SpinUp
    {
        Camera poseCamera;
        static readonly Quaternion GripRotation = Quaternion.Euler(-11f, 0f, 12f);
        static readonly Vector3 GripTranslation = new Vector3(0, .10f, .15f);
        readonly List<Transform> gripRoots = new List<Transform>(5);
        readonly List<Pose> originalGrip = new List<Pose>(5);

        // EFT maps 50 FOV to a viewmodel compensation scale of one.
        const float ReferenceGripScale = 1f;
        Player gripFovOwner;
        Player.FirearmController gripFovHands;
        ICameraManager gripFovCamera;

        void SetGripFov()
        {
            // This feeds the native procedural pose, camera-depth compensation and the
            // end-of-frame FOV pass. The user's camera FOV and native saved scale stay intact.
            gripFovOwner.RestoreRibcageScale();
            gripFovOwner.RibcageScaleCurrent = ReferenceGripScale;
            gripFovOwner.ProceduralWeaponAnimation.SetFovParams(ReferenceGripScale);

            var bones = gripFovOwner.PlayerBones;
            ResetGripDepth(bones.Ribcage.Original);
            ResetGripDepth(gripFovHands.HandsHierarchy?.Self);
            ResetGripDepth(bones.Weapon_Root_Third);
        }

        static void ResetGripDepth(Transform root)
        {
            if (!root)
                return;

            var scale = root.localScale;
            if (!Mathf.Approximately(scale.z, ReferenceGripScale))
                root.localScale = new Vector3(scale.x, scale.y, ReferenceGripScale);
        }

        void UpdateGripFov()
        {
            var player = Singleton<GameWorld>.Instantiated
                ? Singleton<GameWorld>.Instance.MainPlayer
                : null;
            var gun =
                player && player.PointOfView == EPointOfView.FirstPerson
                    ? player.HandsController?.TryCast<Player.FirearmController>()
                    : null;

            if (
                !IsArges(gun?.Item?.TemplateId)
                || !(gun.HandsHierarchy?.Self)
                || !player.ProceduralWeaponAnimation
            )
            {
                ReleaseGripFov();
                return;
            }

            if (ReferenceEquals(gripFovOwner, player) && ReferenceEquals(gripFovHands, gun))
            {
                if (
                    !Mathf.Approximately(player.RibcageScaleCurrentTarget, ReferenceGripScale)
                    || !Mathf.Approximately(player.RibcageScaleCurrent, ReferenceGripScale)
                )
                    SetGripFov();
                return;
            }

            ReleaseGripFov();
            gripFovOwner = player;
            gripFovHands = gun;
            gripFovCamera = CameraManager.Instance;
            player.OnHandsControllerChanged += GripHandsChanged;
            if (gripFovCamera != null)
                gripFovCamera.FoVUpdateAction += GripCameraFovChanged;
            SetGripFov();
        }

        void GripHandsChanged(
            Player.AbstractHandsController previous,
            Player.AbstractHandsController current
        ) => UpdateGripFov();

        void GripCameraFovChanged(int fov)
        {
            // The player's native FOV listener runs first and records the new setting.
            // Keep its saved value available for the next weapon.
            if (gripFovOwner && ReferenceEquals(gripFovOwner.HandsController, gripFovHands))
                SetGripFov();
        }

        void ReleaseGripFov()
        {
            var player = gripFovOwner;
            gripFovOwner = null;
            gripFovHands = null;
            if (gripFovCamera != null)
            {
                gripFovCamera.FoVUpdateAction -= GripCameraFovChanged;
                gripFovCamera = null;
            }

            if (!player)
                return;

            player.OnHandsControllerChanged -= GripHandsChanged;
            if (player.ProceduralWeaponAnimation)
                player.SetCompensationScale(
                    force: player.FirstPersonPointOfView
                        && player.HandsController?.HandsHierarchy?.Self != null
                );
        }

        static Matrix4x4 GripPose(Transform camera, Vector3 pivot)
        {
            var turn = camera.rotation * GripRotation * Quaternion.Inverse(camera.rotation);
            return Matrix4x4.TRS(
                pivot + camera.rotation * GripTranslation - turn * pivot,
                turn,
                Vector3.one
            );
        }

        void AddGripRoot(Transform node, Transform camera)
        {
            if (!node || node == camera || camera.IsChildOf(node))
                return;
            for (int i = gripRoots.Count - 1; i >= 0; i--)
            {
                if (node == gripRoots[i] || node.IsChildOf(gripRoots[i]))
                    return;
                if (gripRoots[i].IsChildOf(node))
                    gripRoots.RemoveAt(i);
            }
            gripRoots.Add(node);
        }

        void ApplyGrip(Camera camera)
        {
            if (poseCamera || camera != Camera.main || !Singleton<GameWorld>.Instantiated)
                return;
            var player = Singleton<GameWorld>.Instance.MainPlayer;
            if (
                !player
                || player.PointOfView != EPointOfView.FirstPerson
                || !(
                    player.HandsController?.TryCast<Player.FirearmController>()
                    is Player.FirearmController controller
                )
                || !IsArges(controller.Item?.TemplateId)
            )
                return;
            var weapon = player.ProceduralWeaponAnimation?.HandsContainer?.WeaponRoot;
            var bones = player.PlayerBones;
            if (!weapon || !bones.RightPalm)
                return;
            UpdateGripFov();
            var basis = camera.transform;
            RestoreMuzzleAnchors();
            var pose = GripPose(basis, bones.RightPalm.position);
            AddGripRoot(weapon, basis);
            if (bones.Upperarms != null)
                foreach (var arm in bones.Upperarms)
                    AddGripRoot(arm, basis);
            AddGripRoot(bones.LeftPalm, basis);
            AddGripRoot(bones.RightPalm, basis);
            poseCamera = camera;
            foreach (var root in gripRoots)
            {
                originalGrip.Add(new Pose(root.localPosition, root.localRotation));
                root.SetPositionAndRotation(
                    pose.MultiplyPoint3x4(root.position),
                    pose.rotation * root.rotation
                );
            }
            // The visual grip adds roll and pitch. Keep the zero-spread shot axis.
            if (visibleBeam && visibleBeam.gameObject.activeSelf && laserController == gripFovHands)
                SyncLaserOrigin(true);
        }

        void RestoreGrip()
        {
            for (int i = 0; i < originalGrip.Count; i++)
                if (gripRoots[i])
                {
                    gripRoots[i].localPosition = originalGrip[i].position;
                    gripRoots[i].localRotation = originalGrip[i].rotation;
                }
            gripRoots.Clear();
            originalGrip.Clear();
            poseCamera = null;
        }

        // Outside rendering, EFT reads the native fireport from the unposed rig.
        // Follow the visible muzzle centre without moving the rig or changing its firing axis.
        Transform gripPort;
        Vector3 portRest;
        Transform muzzleFx;
        Vector3 fxRest;
        Quaternion fxRestRotation;

        void RestoreMuzzleAnchors()
        {
            if (gripPort)
                gripPort.localPosition = portRest;
            if (muzzleFx)
                muzzleFx.SetLocalPositionAndRotation(fxRest, fxRestRotation);
        }

        void ReleaseGripPort()
        {
            RestoreMuzzleAnchors();
            gripPort = null;
            muzzleFx = null;
        }

        void UpdateGripPort()
        {
            if (poseCamera)
                return;
            var player = Singleton<GameWorld>.Instantiated
                ? Singleton<GameWorld>.Instance.MainPlayer
                : null;
            var gun = player ? player.HandsController?.TryCast<Player.FirearmController>() : null;
            var camera = Camera.main;
            var port =
                IsArges(gun?.Item?.TemplateId)
                && player.PointOfView == EPointOfView.FirstPerson
                && camera
                && player.PlayerBones.RightPalm
                    ? gun.CurrentFireport?.Original
                    : null;
            if (port != gripPort)
            {
                ReleaseGripPort();
                if (port)
                {
                    gripPort = port;
                    portRest = port.localPosition;
                    muzzleFx = port.parent ? port.parent.Find("ArgesMuzzleFX") : null;
                    if (muzzleFx)
                    {
                        fxRest = muzzleFx.localPosition;
                        fxRestRotation = muzzleFx.localRotation;
                    }
                }
            }
            if (!gripPort || !gripPort.parent)
                return;
            var original = gripPort.parent.TransformPoint(portRest);
            var pose = GripPose(camera.transform, player.PlayerBones.RightPalm.position);
            gripPort.position = pose.MultiplyPoint3x4(original);
            if (muzzleFx && muzzleFx.parent == gripPort.parent)
                muzzleFx.SetPositionAndRotation(
                    gripPort.position,
                    pose.rotation * gripPort.parent.rotation * fxRestRotation
                );
        }

        void AfterGrip(Camera camera)
        {
            if (poseCamera == camera)
            {
                RestoreGrip();
                UpdateGripPort();
                if (
                    visibleBeam
                    && visibleBeam.gameObject.activeSelf
                    && laserController == gripFovHands
                )
                    SyncLaserOrigin(false);
            }
        }

        Camera.CameraCallback preGrip,
            postGrip;

        void OnEnable()
        {
            if (Headless)
                return;
            preGrip ??= (System.Action<Camera>)ApplyGrip;
            postGrip ??= (System.Action<Camera>)AfterGrip;
            Camera.onPreCull += preGrip;
            Camera.onPostRender += postGrip;
        }

        void OnDisable()
        {
            Camera.onPreCull -= preGrip;
            Camera.onPostRender -= postGrip;
            RestoreGrip();
            ReleaseGripPort();
            ReleaseGripFov();
        }
    }
}
