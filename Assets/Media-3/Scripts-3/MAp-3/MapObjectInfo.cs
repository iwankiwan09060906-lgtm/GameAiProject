
using UnityEngine;

/// <summary>
/// 맵 오브젝트의 종류와 Grid 위치, 크기 정보를 제공한다.
/// 실제 플레이어 및 적 AI 시스템 연결은 별도로 진행한다.
/// </summary>
[DisallowMultipleComponent]
public class MapObjectInfo : MonoBehaviour
{
    public enum ObjectType
    {
        Wall,        // 벽
        Window,      // 창문
        Door,        // 문
        CoverLow,    // 낮은 엄폐물
        CoverHigh,   // 높은 엄폐물
        Furniture,   // 가구
        PlayerStart, // 플레이어 시작 위치
        EnemySpawn,  // 적 생성 위치
        Target,      // 목표물
        Exit,        // 탈출 지점
        Other        // 기타
    }

    [Header("오브젝트 정보")]
    [SerializeField]
    private ObjectType objectType = ObjectType.Other;

    private Grid mapGrid;
    private Collider2D objectCollider;
    private SpriteRenderer spriteRenderer;

    public ObjectType Type => objectType;

    // 오브젝트가 차지하는 영역의 시작 셀
    public Vector2Int GridPosition
    {
        get
        {
            if (mapGrid == null)
                return Vector2Int.zero;

            Vector3Int cell = mapGrid.WorldToCell(GetBounds().min);

            return new Vector2Int(cell.x, cell.y);
        }
    }

    // 오브젝트가 차지하는 Grid 셀 크기
    public Vector2Int GridSize
    {
        get
        {
            if (mapGrid == null)
                return Vector2Int.one;

            Bounds bounds = GetBounds();

            Vector3 min = bounds.min;
            Vector3 max = bounds.max - new Vector3(0.0001f, 0.0001f, 0f);

            Vector3Int minCell = mapGrid.WorldToCell(min);
            Vector3Int maxCell = mapGrid.WorldToCell(max);

            return new Vector2Int(
                Mathf.Max(1, maxCell.x - minCell.x + 1),
                Mathf.Max(1, maxCell.y - minCell.y + 1)
            );
        }
    }

    private void Awake()
    {
        objectCollider = GetComponent<Collider2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();

        // 부모에서 Grid를 찾고, 없으면 씬에서 찾는다.
        mapGrid = GetComponentInParent<Grid>();

        if (mapGrid == null)
            mapGrid = FindObjectOfType<Grid>();
    }

    // 크기 계산에 사용할 영역
    private Bounds GetBounds()
    {
        if (objectCollider != null)
            return objectCollider.bounds;

        if (spriteRenderer != null)
            return spriteRenderer.bounds;

        return new Bounds(transform.position, Vector3.zero);
    }
}
