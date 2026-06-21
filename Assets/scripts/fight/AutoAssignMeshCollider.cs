using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

[ExecuteAlways]
public class AutoAssignMeshCollider : MonoBehaviour
{
    public enum ColliderMode
    {
        StaticExactMesh,
        XRGrabbableConvex
    }

    [Header("Mode")]
    public ColliderMode colliderMode = ColliderMode.StaticExactMesh;

    [Header("Search")]
    public bool includeChildren = true;
    public bool fixExistingMeshCollidersWithMissingMesh = true;
    public bool addMeshColliderIfMissing = true;

    [Header("Rigidbody For XR")]
    public bool addRigidbodyToRootForXR = false;

    [Header("Trigger")]
    public bool isTrigger = false;

    [Header("Auto Run")]
    public bool runAutomaticallyInEditor = true;
    public bool removeThisScriptAfterSetup = false;

    private bool hasScheduledRun = false;

    private void Reset()
    {
        ScheduleEditorRun();
    }

    private void OnEnable()
    {
        ScheduleEditorRun();
    }

    private void ScheduleEditorRun()
    {
#if UNITY_EDITOR
        if (Application.isPlaying)
            return;

        if (!runAutomaticallyInEditor)
            return;

        if (hasScheduledRun)
            return;

        hasScheduledRun = true;

        EditorApplication.delayCall += () =>
        {
            if (this == null)
                return;

            hasScheduledRun = false;
            SetupNow();
        };
#endif
    }

    [ContextMenu("Setup / Fix Mesh Colliders Now")]
    public void SetupNow()
    {
        int meshFilterCount = 0;
        int skinnedMeshCount = 0;
        int colliderAddedCount = 0;
        int colliderFixedCount = 0;

        bool convex = colliderMode == ColliderMode.XRGrabbableConvex;

        if (includeChildren)
        {
            MeshFilter[] meshFilters = GetComponentsInChildren<MeshFilter>(true);

            foreach (MeshFilter meshFilter in meshFilters)
            {
                if (meshFilter == null || meshFilter.sharedMesh == null)
                    continue;

                meshFilterCount++;

                MeshCollider meshCollider = meshFilter.GetComponent<MeshCollider>();

                if (meshCollider == null)
                {
                    if (!addMeshColliderIfMissing)
                        continue;

                    meshCollider = meshFilter.gameObject.AddComponent<MeshCollider>();
                    colliderAddedCount++;
                }

                if (meshCollider.sharedMesh == null || fixExistingMeshCollidersWithMissingMesh)
                {
                    meshCollider.sharedMesh = meshFilter.sharedMesh;
                    colliderFixedCount++;
                }

                meshCollider.convex = convex;
                meshCollider.isTrigger = isTrigger;
            }

            SkinnedMeshRenderer[] skinnedMeshes = GetComponentsInChildren<SkinnedMeshRenderer>(true);

            foreach (SkinnedMeshRenderer skinnedMesh in skinnedMeshes)
            {
                if (skinnedMesh == null || skinnedMesh.sharedMesh == null)
                    continue;

                skinnedMeshCount++;

                MeshCollider meshCollider = skinnedMesh.GetComponent<MeshCollider>();

                if (meshCollider == null)
                {
                    if (!addMeshColliderIfMissing)
                        continue;

                    meshCollider = skinnedMesh.gameObject.AddComponent<MeshCollider>();
                    colliderAddedCount++;
                }

                if (meshCollider.sharedMesh == null || fixExistingMeshCollidersWithMissingMesh)
                {
                    meshCollider.sharedMesh = skinnedMesh.sharedMesh;
                    colliderFixedCount++;
                }

                meshCollider.convex = convex;
                meshCollider.isTrigger = isTrigger;
            }
        }
        else
        {
            MeshFilter meshFilter = GetComponent<MeshFilter>();

            if (meshFilter != null && meshFilter.sharedMesh != null)
            {
                meshFilterCount++;

                MeshCollider meshCollider = GetComponent<MeshCollider>();

                if (meshCollider == null)
                {
                    if (addMeshColliderIfMissing)
                    {
                        meshCollider = gameObject.AddComponent<MeshCollider>();
                        colliderAddedCount++;
                    }
                }

                if (meshCollider != null)
                {
                    if (meshCollider.sharedMesh == null || fixExistingMeshCollidersWithMissingMesh)
                    {
                        meshCollider.sharedMesh = meshFilter.sharedMesh;
                        colliderFixedCount++;
                    }

                    meshCollider.convex = convex;
                    meshCollider.isTrigger = isTrigger;
                }
            }

            SkinnedMeshRenderer skinnedMesh = GetComponent<SkinnedMeshRenderer>();

            if (skinnedMesh != null && skinnedMesh.sharedMesh != null)
            {
                skinnedMeshCount++;

                MeshCollider meshCollider = GetComponent<MeshCollider>();

                if (meshCollider == null)
                {
                    if (addMeshColliderIfMissing)
                    {
                        meshCollider = gameObject.AddComponent<MeshCollider>();
                        colliderAddedCount++;
                    }
                }

                if (meshCollider != null)
                {
                    if (meshCollider.sharedMesh == null || fixExistingMeshCollidersWithMissingMesh)
                    {
                        meshCollider.sharedMesh = skinnedMesh.sharedMesh;
                        colliderFixedCount++;
                    }

                    meshCollider.convex = convex;
                    meshCollider.isTrigger = isTrigger;
                }
            }
        }

        if (colliderMode == ColliderMode.XRGrabbableConvex && addRigidbodyToRootForXR)
            SetupRootRigidbody();

#if UNITY_EDITOR
        EditorUtility.SetDirty(gameObject);
#endif

        Debug.Log(
            "AutoAssignMeshCollider on " + gameObject.name +
            " | MeshFilters: " + meshFilterCount +
            " | SkinnedMeshes: " + skinnedMeshCount +
            " | Colliders added: " + colliderAddedCount +
            " | Colliders fixed: " + colliderFixedCount
        );

        if (meshFilterCount == 0 && skinnedMeshCount == 0)
        {
            Debug.LogWarning(
                "No MeshFilter or SkinnedMeshRenderer found on " + gameObject.name +
                ". This prefab probably stores the visual mesh deeper, or it is not a mesh object."
            );
        }

#if UNITY_EDITOR
        if (removeThisScriptAfterSetup && !Application.isPlaying)
            DestroyImmediate(this);
#endif
    }

    private void SetupRootRigidbody()
    {
        Rigidbody rb = GetComponent<Rigidbody>();

        if (rb == null)
            rb = gameObject.AddComponent<Rigidbody>();

        rb.useGravity = true;
        rb.isKinematic = false;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
    }
}