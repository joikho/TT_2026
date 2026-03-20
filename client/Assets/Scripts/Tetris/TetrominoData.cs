using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 역할:
/// - 테트로미노(7종)의 기본 셀 좌표/색상 데이터를 정의한다.
/// - PieceController는 이 데이터를 이용해 회전/렌더링한다.
/// </summary>
public enum TetrominoType
{
    I, O, T, S, Z, J, L
}

[Serializable]
public class TetrominoDefinition
{
    public TetrominoType type;
    public Color color = Color.white;
    public Vector2Int[] cells = new Vector2Int[4];
}

public static class TetrominoData
{
    private static readonly Dictionary<TetrominoType, TetrominoDefinition> Definitions = new Dictionary<TetrominoType, TetrominoDefinition>
    {
        {
            TetrominoType.I,
            new TetrominoDefinition
            {
                type = TetrominoType.I,
                color = new Color(0.30f, 0.85f, 0.95f),
                cells = new[] { new Vector2Int(-1, 0), new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(2, 0) }
            }
        },
        {
            TetrominoType.O,
            new TetrominoDefinition
            {
                type = TetrominoType.O,
                color = new Color(0.95f, 0.85f, 0.30f),
                cells = new[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(0, 1), new Vector2Int(1, 1) }
            }
        },
        {
            TetrominoType.T,
            new TetrominoDefinition
            {
                type = TetrominoType.T,
                color = new Color(0.75f, 0.50f, 0.95f),
                cells = new[] { new Vector2Int(-1, 0), new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(0, 1) }
            }
        },
        {
            TetrominoType.S,
            new TetrominoDefinition
            {
                type = TetrominoType.S,
                color = new Color(0.35f, 0.90f, 0.45f),
                cells = new[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(-1, 1), new Vector2Int(0, 1) }
            }
        },
        {
            TetrominoType.Z,
            new TetrominoDefinition
            {
                type = TetrominoType.Z,
                color = new Color(0.95f, 0.35f, 0.35f),
                cells = new[] { new Vector2Int(-1, 0), new Vector2Int(0, 0), new Vector2Int(0, 1), new Vector2Int(1, 1) }
            }
        },
        {
            TetrominoType.J,
            new TetrominoDefinition
            {
                type = TetrominoType.J,
                color = new Color(0.35f, 0.45f, 0.95f),
                cells = new[] { new Vector2Int(-1, 0), new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(-1, 1) }
            }
        },
        {
            TetrominoType.L,
            new TetrominoDefinition
            {
                type = TetrominoType.L,
                color = new Color(0.95f, 0.60f, 0.25f),
                cells = new[] { new Vector2Int(-1, 0), new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(1, 1) }
            }
        }
    };

    public static TetrominoDefinition Get(TetrominoType type)
    {
        return Definitions[type];
    }
}
