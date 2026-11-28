using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

// Tilemap을 감싸는 그리드 레이어. "걷기 가능"은 칠해진 Walkable 타일로 정적으로 결정되고,
// Castle/Spawn은 타일이 아니라 씬의 CastleMarker/SpawnPoint 오브젝트 위치로 결정한다
// (HP 등 게임 로직을 가질 성/스폰 지점을 타일맵과 이중으로 관리하지 않기 위함).
// occupied(벽 점유 여부)는 런타임에 별도로 관리한다.
public class TileGrid : MonoBehaviour
{
    public Tilemap tilemap;
    // 걷기 가능한 타일로 취급할 타일 종류 목록 — 잔디/흙 등 여러 비주얼을 섞어 칠해도
    // 전부 walkable로 인식시키고 싶을 때 여기에 여러 개를 등록한다.
    public TileBase[] walkableTiles;

    readonly Dictionary<Vector3Int, bool> occupied = new();
    HashSet<TileBase> walkableSet;
    Vector3Int? castleCell;
    readonly List<Vector3Int> spawnCells = new();
    readonly Dictionary<SpawnPoint.Entrance, List<Vector3Int>> entrances = new();
    BoundsInt bounds;

    void Awake()
    {
        walkableSet = new HashSet<TileBase>(walkableTiles ?? System.Array.Empty<TileBase>());

        tilemap.CompressBounds();
        bounds = tilemap.cellBounds;

        var castle = FindFirstObjectByType<CastleMarker>();
        if (castle != null) castleCell = WorldToCell(castle.transform.position);

        foreach (var sp in FindObjectsByType<SpawnPoint>(FindObjectsSortMode.None))
        {
            var cell = WorldToCell(sp.transform.position);
            spawnCells.Add(cell);
            if (sp.entrance == SpawnPoint.Entrance.Any) continue;

            if (!entrances.TryGetValue(sp.entrance, out var cells))
            {
                cells = new List<Vector3Int>();
                entrances.Add(sp.entrance, cells);
            }
            cells.Add(cell);
        }
    }

    public bool InBounds(Vector3Int cell) => bounds.Contains(cell);

    bool HasBaseTile(Vector3Int cell) => walkableSet.Contains(tilemap.GetTile(cell));

    // 벽이 놓인 칸도 바닥 타일 자체는 있다 — Pathfinder의 벽-통과 가중치 탐색이
    // 점유 여부와 무관하게 "이 칸이 그리드에 속하는지"만 판별할 때 쓴다.
    public bool HasTile(Vector3Int cell) => HasBaseTile(cell);

    public bool IsCastle(Vector3Int cell) => castleCell.HasValue && castleCell.Value == cell;
    public bool IsSpawn(Vector3Int cell) => spawnCells.Contains(cell);
    public bool IsOccupied(Vector3Int cell) => occupied.TryGetValue(cell, out var o) && o;
    public bool IsWalkable(Vector3Int cell) => HasBaseTile(cell) && !IsOccupied(cell);

    public void SetOccupied(Vector3Int cell, bool value) => occupied[cell] = value;

    public Vector3Int WorldToCell(Vector3 world) => tilemap.WorldToCell(world);
    public Vector3 CellToWorld(Vector3Int cell) => tilemap.GetCellCenterWorld(cell);

    public IEnumerable<Vector3Int> AllCells()
    {
        foreach (var p in bounds.allPositionsWithin)
            if (HasBaseTile(p)) yield return p;
    }

    public IEnumerable<Vector3Int> GetCastleCells()
    {
        if (castleCell.HasValue) yield return castleCell.Value;
    }

    public IReadOnlyList<Vector3Int> GetSpawnCells(SpawnPoint.Entrance entrance = SpawnPoint.Entrance.Any)
    {
        if (entrance == SpawnPoint.Entrance.Any) return spawnCells;
        if (entrances.TryGetValue(entrance, out var cells)) return cells;
        return System.Array.Empty<Vector3Int>();
    }

    static readonly Vector3Int[] Dirs4 = { Vector3Int.up, Vector3Int.down, Vector3Int.left, Vector3Int.right };

    public IEnumerable<Vector3Int> GetNeighbors4(Vector3Int cell)
    {
        foreach (var d in Dirs4) yield return cell + d;
    }
}
