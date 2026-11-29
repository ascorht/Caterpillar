using System.Collections.Generic;
using UnityEngine;

namespace CaterpillarPrototype
{
    // Visual-only poses: the Rigidbody2D, collider and silk anchor stay on the unchanged parent.
    [DefaultExecutionOrder(-100)]
    public sealed class PlayerVisualAnimator : MonoBehaviour
    {
        [SerializeField] private Transform visualRoot;
        [SerializeField] private PlayerController player;
        [SerializeField] private SilkController silk;
        [SerializeField] private Transform silkEmissionPoint;
        [SerializeField] private Vector3 modelLengthAxis = Vector3.back;
        private Transform[] bones;
        private Quaternion[] restRotations;
        private Quaternion restRotation;
        private Vector3 restScale, restPosition;
        private float phase, facing = 1f;
        private Quaternion silkPoseRotation;
        private bool wasHanging;

        private void Awake()
        {
            if (visualRoot == null || player == null || silk == null)
            {
                Debug.LogError("PlayerVisualAnimator is missing scene references.", this);
                enabled = false;
                return;
            }
            restRotation = visualRoot.localRotation;
            restScale = visualRoot.localScale;
            restPosition = visualRoot.localPosition;
            // These nodes form one contiguous chain in the imported rig; do not animate
            // the unidentified leaf bones, which may control the face or appendages.
            string[] chainNames = { "bone_5", "bone_6", "bone_7", "bone_8", "bone_9", "bone_10", "bone_11" };
            var allTransforms = visualRoot.GetComponentsInChildren<Transform>(true);
            var found = new List<Transform>();
            foreach (string name in chainNames)
            {
                foreach (var item in allTransforms)
                    if (item.name == name) { found.Add(item); break; }
            }
            bones = found.ToArray();
            restRotations = new Quaternion[bones.Length];
            for (int i = 0; i < bones.Length; i++) restRotations[i] = bones[i].localRotation;
        }

        private void LateUpdate()
        {
            if (player.Body == null) return;
            Vector2 velocity = player.Body.linearVelocity;
            if (Mathf.Abs(velocity.x) > 0.15f) facing = Mathf.Sign(velocity.x);
            bool moving = !silk.Attached && player.Grounded && Mathf.Abs(velocity.x) > 0.15f;
            bool rising = !player.Grounded && !silk.Attached && velocity.y > 0.15f;
            bool falling = !player.Grounded && !silk.Attached && velocity.y < -0.15f;
            bool hanging = silk.Attached;
            float frequency = moving ? 11f : hanging ? 4f : 2.5f;
            phase += Time.deltaTime * frequency;
            float wave = Mathf.Sin(phase);
            float lean = moving ? -wave * 4f : rising ? -9f : falling ? 12f : 0f;
            float squash = moving ? wave * 0.045f : rising ? 0.08f : falling ? -0.06f : 0f;
            float bob = moving ? Mathf.Abs(wave) * 0.045f : 0f;
            if (hanging && !wasHanging) silkPoseRotation = visualRoot.rotation;
            // The authored facing is retained; reverse the model around the vertical axis when travelling left.
            visualRoot.localRotation = Quaternion.Euler(0f, facing < 0 ? 180f : 0f, lean * facing) * restRotation;
            visualRoot.localScale = Vector3.Scale(restScale, new Vector3(1f - squash * 0.35f, 1f + squash, 1f - squash * 0.35f));
            visualRoot.localPosition = restPosition + Vector3.up * bob;
            float amplitude = moving ? 2f : rising || falling ? 1f : 0.25f;
            for (int i = 0; i < bones.Length; i++)
                bones[i].localRotation = restRotations[i] * Quaternion.Euler(Mathf.Sin(phase - i * 0.3f) * amplitude, 0f, 0f);
            if (hanging && silkEmissionPoint != null && modelLengthAxis.sqrMagnitude > 0.0001f)
            {
                // Near the anchor, the marker can surround it and alignment may have no stable solution.
                // Keep the last valid pose until the anchor is safely beyond the marker's orbit.
                Vector2 origin = visualRoot.position;
                Vector2 mouth = silkEmissionPoint.position;
                float markerRadius = Vector2.Distance(origin, mouth);
                float anchorDistance = Vector2.Distance(origin, silk.Anchor);
                if (anchorDistance > markerRadius + 0.05f)
                {
                    for (int iteration = 0; iteration < 3; iteration++)
                    {
                        Vector3 axis = visualRoot.TransformDirection(modelLengthAxis);
                        Vector3 towardAnchor = (Vector3)silk.Anchor - silkEmissionPoint.position;
                        axis.z = 0f; towardAnchor.z = 0f;
                        if (axis.sqrMagnitude < 0.0001f || towardAnchor.sqrMagnitude < 0.0001f) break;
                        float angle = Vector2.SignedAngle(axis, towardAnchor);
                        visualRoot.rotation = Quaternion.AngleAxis(angle, Vector3.forward) * visualRoot.rotation;
                    }
                    silkPoseRotation = Quaternion.RotateTowards(silkPoseRotation, visualRoot.rotation, 540f * Time.deltaTime);
                }
                visualRoot.rotation = silkPoseRotation;
            }
            wasHanging = hanging;
        }
    }
}





