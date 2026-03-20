using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 역할:
/// - 10x20 보드(설정 가능) 상태를 관리한다.
/// - 고정 블록 저장, 라인 삭제, 충돌 검사, 고스트 피스 렌더링을 담당한다.
/// </summary>
public class BoardManager : MonoBehaviour
{
    [Header("Board Size")]
    [SerializeField] private int width = 10;
    [SerializeField] private int height = 20;

    [Header("Rendering")]
    [SerializeField] private Transform placedBlockPrefab;
    [SerializeField] private Transform ghostBlockPrefab;
    [SerializeField] private Transform placedBlockRoot;
    [SerializeField] private Transform ghostBlockRoot;

    private Transform[,] placedBlocks;
    private readonly List<Transform> ghostBlocks = new List<Transform>(4);

    public int Width => width;
    public int Height => height;
    public Vector2Int SpawnPosition => new Vector2Int(width / 2, height - 2);

    private void Awake()
    {
        placedBlocks = new Transform[width, height];
    }

    public void ResetBoard()
    {
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (placedBlocks[x, y] != null)
                {
                    Destroy(placedBlocks[x, y].gameObject);
                    placedBlocks[x, y] = null;
                }
            }
        }

        ClearGhost();
    }

    public bool IsInside(Vector2Int cell)
    {
        return cell.x >= 0 && cell.x < width && cell.y >= 0 && cell.y < height;
    }

    public bool IsValidPosition(Vector2Int[] cells, Vector2Int position)
    {
        for (int i = 0; i < cells.Length; i++)
        {
            Vector2Int boardCell = cells[i] + position;
            if (!IsInside(boardCell))
            {
                return false;
            }

            if (placedBlocks[boardCell.x, boardCell.y] != null)
            {
                return false;
            }
        }

        return true;
    }

    public Vector2Int FindDropPosition(Vector2Int[] cells, Vector2Int fromPosition)
    {
        Vector2Int test = fromPosition;

        while (IsValidPosition(cells, test + Vector2Int.down))
        {
            test += Vector2Int.down;
        }

        return test;
    }

    public void DrawGhost(Vector2Int[] cells, Vector2Int position, Color color)
    {
        EnsureGhostObjects();

        Color ghostColor = new Color(color.r, color.g, color.b, 0.25f);
        Vector2Int drop = FindDropPosition(cells, position);

        for (int i = 0; i < cells.Length; i++)
        {
            Vector2Int c = cells[i] + drop;
            ghostBlocks[i].gameObject.SetActive(true);
            ghostBlocks[i].position = new Vector3(c.x, c.y, 0f);

            SpriteRenderer renderer = ghostBlocks[i].GetComponent<SpriteRenderer>();
            if (renderer != null)
            {
                renderer.color = ghostColor;
            }
        }
    }

    public void ClearGhost()
    {
        for (int i = 0; i < ghostBlocks.Count; i++)
        {
            if (ghostBlocks[i] != null)
            {
                ghostBlocks[i].gameObject.SetActive(false);
            }
        }
    }

    public bool PlacePiece(Vector2Int[] cells, Vector2Int position, Color color)
    {
        for (int i = 0; i < cells.Length; i++)
        {
            Vector2Int boardCell = cells[i] + position;
            if (!IsInside(boardCell))
            {
                return false;
            }

            Transform block = Instantiate(placedBlockPrefab, new Vector3(boardCell.x, boardCell.y, 0f), Quaternion.identity, placedBlockRoot);
            SpriteRenderer renderer = block.GetComponent<SpriteRenderer>();
            if (renderer != null)
            {
                renderer.color = color;
            }

            placedBlocks[boardCell.x, boardCell.y] = block;
        }

        return true;
    }

    public int ClearLines()
    {
        int cleared = 0;

        for (int y = 0; y < height; y++)
        {
            if (!IsFullLine(y))
            {
                continue;
            }

            ClearLine(y);
            ShiftDownFrom(y + 1);
            y--;
            cleared++;
        }

        return cleared;
    }

    private bool IsFullLine(int y)
    {
        for (int x = 0; x < width; x++)
        {
            if (placedBlocks[x, y] == null)
            {
                return false;
            }
        }

        return true;
    }

    private void ClearLine(int y)
    {
        for (int x = 0; x < width; x++)
        {
            if (placedBlocks[x, y] != null)
            {
                Destroy(placedBlocks[x, y].gameObject);
                placedBlocks[x, y] = null;
            }
        }
    }

    private void ShiftDownFrom(int startY)
    {
        for (int y = startY; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                Transform block = placedBlocks[x, y];
                if (block == null)
                {
                    continue;
                }

                placedBlocks[x, y - 1] = block;
                placedBlocks[x, y] = null;
                block.position += Vector3.down;
            }
        }
    }

    private void EnsureGhostObjects()
    {
        if (ghostBlocks.Count >= 4)
        {
            return;
        }

        Transform sourcePrefab = ghostBlockPrefab != null ? ghostBlockPrefab : placedBlockPrefab;

        while (ghostBlocks.Count < 4)
        {
            Transform ghost = Instantiate(sourcePrefab, Vector3.zero, Quaternion.identity, ghostBlockRoot);
            ghost.gameObject.SetActive(false);
            ghostBlocks.Add(ghost);
        }
    }
}
