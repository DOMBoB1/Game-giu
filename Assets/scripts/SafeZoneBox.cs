using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(BoxCollider))]
public class SafeZoneBox : MonoBehaviour
{
    [Header("Player")]
    public Transform player;
    public string playerTag = "Player";

    [Header("Safe Zone Box")]
    public Vector3 boxCenter = new Vector3(0f, 1.5f, 0f);
    public Vector3 boxSize = new Vector3(6f, 3f, 6f);

    [Header("Monster Rules")]
    public float monsterKeepOutDistance = 3f;
    public float monsterRoamDistance = 6f;
    public float navMeshSampleRadius = 4f;

    [Header("Runtime")]
    public bool playerInside;

    [Header("Debug")]
    public bool drawGizmos = true;
    public Color safeBoxColor = new Color(0f, 1f, 0f, 0.25f);
    public Color keepOutColor = new Color(1f, 0.8f, 0f, 0.25f);
    public Color roamColor = new Color(1f, 0f, 0f, 0.2f);

    private BoxCollider boxCollider;

    private void Awake()
    {
        SetupCollider();
    }

    private void Reset()
    {
        SetupCollider();
    }

    private void OnValidate()
    {
        if (boxSize.x < 0.1f)
            boxSize.x = 0.1f;

        if (boxSize.y < 0.1f)
            boxSize.y = 0.1f;

        if (boxSize.z < 0.1f)
            boxSize.z = 0.1f;

        if (monsterKeepOutDistance < 0f)
            monsterKeepOutDistance = 0f;

        if (monsterRoamDistance < monsterKeepOutDistance)
            monsterRoamDistance = monsterKeepOutDistance + 0.5f;

        SetupCollider();
    }

    private void SetupCollider()
    {
        if (boxCollider == null)
            boxCollider = GetComponent<BoxCollider>();

        if (boxCollider == null)
            return;

        boxCollider.isTrigger = true;
        boxCollider.center = boxCenter;
        boxCollider.size = boxSize;
    }

    private void Update()
    {
        if (player != null)
            playerInside = IsPointInsideBox(player.position, 0f);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (IsPlayerCollider(other))
            playerInside = true;
    }

    private void OnTriggerExit(Collider other)
    {
        if (IsPlayerCollider(other))
            playerInside = false;
    }

    public bool IsPlayerSafe(Transform targetPlayer)
    {
        if (targetPlayer != null)
            return IsPointInsideBox(targetPlayer.position, 0f);

        if (player != null)
            return IsPointInsideBox(player.position, 0f);

        return playerInside;
    }

    public bool IsPointInsideBox(Vector3 worldPoint, float extraWorldDistance)
    {
        Vector3 local = transform.InverseTransformPoint(worldPoint);
        Vector3 scale = GetSafeScale();

        float extraX = extraWorldDistance / scale.x;
        float extraY = extraWorldDistance / scale.y;
        float extraZ = extraWorldDistance / scale.z;

        Vector3 half = boxSize * 0.5f;

        Vector3 min = boxCenter - half - new Vector3(extraX, extraY, extraZ);
        Vector3 max = boxCenter + half + new Vector3(extraX, extraY, extraZ);

        return local.x >= min.x &&
               local.x <= max.x &&
               local.y >= min.y &&
               local.y <= max.y &&
               local.z >= min.z &&
               local.z <= max.z;
    }

    public float DistanceToBoxXZ(Vector3 worldPoint)
    {
        Vector3 local = transform.InverseTransformPoint(worldPoint);
        Vector3 scale = GetSafeScale();

        Vector3 half = boxSize * 0.5f;

        float dxLocal = Mathf.Max(Mathf.Abs(local.x - boxCenter.x) - half.x, 0f);
        float dzLocal = Mathf.Max(Mathf.Abs(local.z - boxCenter.z) - half.z, 0f);

        float dxWorld = dxLocal * scale.x;
        float dzWorld = dzLocal * scale.z;

        return Mathf.Sqrt(dxWorld * dxWorld + dzWorld * dzWorld);
    }

    public bool IsPointInsideMonsterKeepOutZone(Vector3 worldPoint)
    {
        return IsPointInsideBox(worldPoint, monsterKeepOutDistance);
    }

    public bool TryGetRandomRoamPoint(out Vector3 point)
    {
        point = transform.position;

        for (int i = 0; i < 25; i++)
        {
            Vector3 localPoint = GetRandomLocalPointAroundBox(monsterRoamDistance);
            Vector3 worldPoint = transform.TransformPoint(localPoint);

            if (NavMesh.SamplePosition(worldPoint, out NavMeshHit hit, navMeshSampleRadius, NavMesh.AllAreas))
            {
                point = hit.position;
                return true;
            }
        }

        return false;
    }

    public bool TryGetRetreatPoint(Vector3 monsterPosition, out Vector3 point)
    {
        point = transform.position;

        Vector3 localMonster = transform.InverseTransformPoint(monsterPosition);
        Vector3 scale = GetSafeScale();

        Vector3 direction = localMonster - boxCenter;
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.001f)
            direction = new Vector3(0f, 0f, -1f);

        direction.Normalize();

        float padX = monsterRoamDistance / scale.x;
        float padZ = monsterRoamDistance / scale.z;

        Vector3 half = boxSize * 0.5f;
        float extentX = half.x + padX;
        float extentZ = half.z + padZ;

        float tx = Mathf.Abs(direction.x) > 0.001f ? extentX / Mathf.Abs(direction.x) : float.MaxValue;
        float tz = Mathf.Abs(direction.z) > 0.001f ? extentZ / Mathf.Abs(direction.z) : float.MaxValue;

        float t = Mathf.Min(tx, tz);

        Vector3 localTarget = boxCenter + direction * t;
        localTarget.y = boxCenter.y;

        Vector3 worldTarget = transform.TransformPoint(localTarget);

        if (NavMesh.SamplePosition(worldTarget, out NavMeshHit hit, navMeshSampleRadius, NavMesh.AllAreas))
        {
            point = hit.position;
            return true;
        }

        return TryGetRandomRoamPoint(out point);
    }

    private Vector3 GetRandomLocalPointAroundBox(float worldDistance)
    {
        Vector3 scale = GetSafeScale();

        float padX = worldDistance / scale.x;
        float padZ = worldDistance / scale.z;

        Vector3 half = boxSize * 0.5f;

        float xMin = boxCenter.x - half.x - padX;
        float xMax = boxCenter.x + half.x + padX;
        float zMin = boxCenter.z - half.z - padZ;
        float zMax = boxCenter.z + half.z + padZ;

        int side = Random.Range(0, 4);

        float x = boxCenter.x;
        float z = boxCenter.z;

        if (side == 0)
        {
            x = Random.Range(xMin, xMax);
            z = zMin;
        }
        else if (side == 1)
        {
            x = Random.Range(xMin, xMax);
            z = zMax;
        }
        else if (side == 2)
        {
            x = xMin;
            z = Random.Range(zMin, zMax);
        }
        else
        {
            x = xMax;
            z = Random.Range(zMin, zMax);
        }

        return new Vector3(x, boxCenter.y, z);
    }

    private bool IsPlayerCollider(Collider other)
    {
        if (other == null)
            return false;

        if (player != null)
        {
            if (other.transform == player)
                return true;

            if (other.transform.IsChildOf(player))
                return true;

            if (player.IsChildOf(other.transform))
                return true;
        }

        if (other.CompareTag(playerTag))
            return true;

        if (other.transform.root != null && other.transform.root.CompareTag(playerTag))
            return true;

        return false;
    }

    private Vector3 GetSafeScale()
    {
        Vector3 s = transform.lossyScale;

        s.x = Mathf.Max(Mathf.Abs(s.x), 0.001f);
        s.y = Mathf.Max(Mathf.Abs(s.y), 0.001f);
        s.z = Mathf.Max(Mathf.Abs(s.z), 0.001f);

        return s;
    }

    private void OnDrawGizmosSelected()
    {
        if (!drawGizmos)
            return;

        Vector3 scale = GetSafeScale();

        Gizmos.matrix = transform.localToWorldMatrix;

        Gizmos.color = safeBoxColor;
        Gizmos.DrawCube(boxCenter, boxSize);
        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(boxCenter, boxSize);

        Vector3 keepOutExtra = new Vector3(
            monsterKeepOutDistance / scale.x * 2f,
            0f,
            monsterKeepOutDistance / scale.z * 2f
        );

        Vector3 roamExtra = new Vector3(
            monsterRoamDistance / scale.x * 2f,
            0f,
            monsterRoamDistance / scale.z * 2f
        );

        Vector3 flatBox = new Vector3(boxSize.x, 0.1f, boxSize.z);

        Gizmos.color = keepOutColor;
        Gizmos.DrawWireCube(new Vector3(boxCenter.x, boxCenter.y, boxCenter.z), flatBox + keepOutExtra);

        Gizmos.color = roamColor;
        Gizmos.DrawWireCube(new Vector3(boxCenter.x, boxCenter.y, boxCenter.z), flatBox + roamExtra);

        Gizmos.matrix = Matrix4x4.identity;
    }
}