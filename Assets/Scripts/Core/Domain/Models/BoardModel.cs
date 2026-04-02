using System;

public class BoardModel
{
    public int Rows { get; }
    public int Cols { get; }
    public int MovesLeft { get; private set; }

    private TileModel[,] _grid;

    public BoardModel(int rows, int cols, int moves)
    {
        Rows = rows;
        Cols = cols;
        MovesLeft = moves;
        _grid = new TileModel[rows, cols];
    }

    public TileModel GetTile(int row, int col) => _grid[row, col];
    public void SetTile(int row, int col, TileModel tile) => _grid[row, col] = tile;

    public bool IsValidPosition(int row, int col)
        => row >= 0 && row < Rows && col >= 0 && col < Cols;

    public bool AreAdjacent(int r1, int c1, int r2, int c2)
        => (r1 == r2 && Math.Abs(c1 - c2) == 1)
        || (c1 == c2 && Math.Abs(r1 - r2) == 1);

    public void UseMove() => MovesLeft = Math.Max(0, MovesLeft - 1);
    public bool HasMovesLeft => MovesLeft > 0;
}
