using System;
using System.Collections.Generic;

public class Match3UseCase
{
    private readonly BoardModel _board;
    private readonly int _tileTypeCount;
    private readonly Random _rng = new Random();

    public Match3UseCase(BoardModel board, int tileTypeCount = 6)
    {
        _board = board;
        _tileTypeCount = tileTypeCount;
    }

    // ── Init ──────────────────────────────────────────────────────────────────

    public void InitializeBoard()
    {
        for (int r = 0; r < _board.Rows; r++)
            for (int c = 0; c < _board.Cols; c++)
                _board.SetTile(r, c, new TileModel(r, c, GetRandomTypeWithoutMatch(r, c)));
    }

    // ── Swap ──────────────────────────────────────────────────────────────────

    public bool TrySwap(int r1, int c1, int r2, int c2)
    {
        if (!_board.IsValidPosition(r1, c1) || !_board.IsValidPosition(r2, c2)) return false;
        if (!_board.AreAdjacent(r1, c1, r2, c2)) return false;

        SwapTiles(r1, c1, r2, c2);
        if (FindAllMatches().Count == 0) { SwapTiles(r1, c1, r2, c2); return false; }
        _board.UseMove();
        return true;
    }

    // ── Cascade steps ─────────────────────────────────────────────────────────

    public List<TileModel> FindAndClearMatches()
    {
        var matches = FindAllMatches();
        foreach (var t in matches) { t.Type = TileType.None; t.IsMatched = false; }
        return matches;
    }

    public List<GravityMove> StepGravity()
    {
        var moves = new List<GravityMove>();
        for (int c = 0; c < _board.Cols; c++)
        {
            int writeRow = _board.Rows - 1;
            for (int r = _board.Rows - 1; r >= 0; r--)
            {
                var tile = _board.GetTile(r, c);
                if (tile == null || tile.Type == TileType.None) continue;
                if (writeRow != r)
                {
                    int oldRow = tile.Row;
                    _board.SetTile(writeRow, c, tile);
                    _board.SetTile(r, c, new TileModel(r, c, TileType.None));
                    tile.Row = writeRow;
                    moves.Add(new GravityMove(oldRow, writeRow, c, tile));
                }
                writeRow--;
            }
        }
        return moves;
    }

    public List<TileModel> StepRefill()
    {
        var newTiles = new List<TileModel>();
        for (int r = 0; r < _board.Rows; r++)
            for (int c = 0; c < _board.Cols; c++)
            {
                var tile = _board.GetTile(r, c);
                if (tile != null && tile.Type != TileType.None) continue;
                var newTile = new TileModel(r, c, (TileType)(_rng.Next(_tileTypeCount) + 1));
                _board.SetTile(r, c, newTile);
                newTiles.Add(newTile);
            }
        return newTiles;
    }

    // ── Shuffle ───────────────────────────────────────────────────────────────

    /// <summary>
    /// Xáo ngẫu nhiên các tile hiện có trên board (Fisher-Yates).
    /// Đảm bảo sau shuffle có ít nhất 1 nước đi hợp lệ.
    /// </summary>
    public void ShuffleBoard()
    {
        // Thu thập tất cả tile không rỗng
        var tiles = new List<TileModel>();
        for (int r = 0; r < _board.Rows; r++)
            for (int c = 0; c < _board.Cols; c++)
            {
                var t = _board.GetTile(r, c);
                if (t != null && t.Type != TileType.None) tiles.Add(t);
            }

        // Fisher-Yates trên mảng types
        var types = new List<TileType>(tiles.Count);
        foreach (var t in tiles) types.Add(t.Type);

        for (int i = types.Count - 1; i > 0; i--)
        {
            int j = _rng.Next(i + 1);
            (types[i], types[j]) = (types[j], types[i]);
        }

        for (int i = 0; i < tiles.Count; i++)
            tiles[i].Type = types[i];

        // Nếu sau shuffle vẫn không có nước đi → gán lại random có kiểm soát
        int attempts = 0;
        while (!HasPossibleMoves() && attempts < 10)
        {
            for (int r = 0; r < _board.Rows; r++)
                for (int c = 0; c < _board.Cols; c++)
                {
                    var t = _board.GetTile(r, c);
                    if (t != null && t.Type != TileType.None)
                        t.Type = (TileType)(_rng.Next(_tileTypeCount) + 1);
                }
            attempts++;
        }
    }

    // ── Utility ───────────────────────────────────────────────────────────────

    public List<TileModel> GetAllTiles()
    {
        var list = new List<TileModel>();
        for (int r = 0; r < _board.Rows; r++)
            for (int c = 0; c < _board.Cols; c++)
            {
                var t = _board.GetTile(r, c);
                if (t != null) list.Add(t);
            }
        return list;
    }

    public bool HasPossibleMoves()
    {
        for (int r = 0; r < _board.Rows; r++)
            for (int c = 0; c < _board.Cols; c++)
            {
                if (c + 1 < _board.Cols && WouldMatch(r, c, r, c + 1)) return true;
                if (r + 1 < _board.Rows && WouldMatch(r, c, r + 1, c)) return true;
            }
        return false;
    }

    // ── Private ───────────────────────────────────────────────────────────────

    private bool WouldMatch(int r1, int c1, int r2, int c2)
    {
        SwapTiles(r1, c1, r2, c2);
        bool result = FindAllMatches().Count > 0;
        SwapTiles(r1, c1, r2, c2);
        return result;
    }

    private List<TileModel> FindAllMatches()
    {
        var matched = new HashSet<TileModel>();

        for (int r = 0; r < _board.Rows; r++)
            for (int c = 0; c <= _board.Cols - 3; c++)
            {
                var t0 = _board.GetTile(r, c);
                if (t0 == null || t0.Type == TileType.None) continue;
                int run = 1;
                while (c + run < _board.Cols && _board.GetTile(r, c + run)?.Type == t0.Type) run++;
                if (run >= 3) { for (int i = 0; i < run; i++) matched.Add(_board.GetTile(r, c + i)); c += run - 1; }
            }

        for (int c = 0; c < _board.Cols; c++)
            for (int r = 0; r <= _board.Rows - 3; r++)
            {
                var t0 = _board.GetTile(r, c);
                if (t0 == null || t0.Type == TileType.None) continue;
                int run = 1;
                while (r + run < _board.Rows && _board.GetTile(r + run, c)?.Type == t0.Type) run++;
                if (run >= 3) { for (int i = 0; i < run; i++) matched.Add(_board.GetTile(r + i, c)); r += run - 1; }
            }

        return new List<TileModel>(matched);
    }

    private void SwapTiles(int r1, int c1, int r2, int c2)
    {
        var t1 = _board.GetTile(r1, c1);
        var t2 = _board.GetTile(r2, c2);
        _board.SetTile(r1, c1, t2);
        _board.SetTile(r2, c2, t1);
        if (t1 != null) { t1.Row = r2; t1.Col = c2; }
        if (t2 != null) { t2.Row = r1; t2.Col = c1; }
    }

    private TileType GetRandomTypeWithoutMatch(int row, int col)
    {
        var forbidden = new List<TileType>();
        var l1 = col >= 1 ? _board.GetTile(row, col - 1) : null;
        var l2 = col >= 2 ? _board.GetTile(row, col - 2) : null;
        if (l1 != null && l2 != null && l1.Type == l2.Type) forbidden.Add(l1.Type);
        var u1 = row >= 1 ? _board.GetTile(row - 1, col) : null;
        var u2 = row >= 2 ? _board.GetTile(row - 2, col) : null;
        if (u1 != null && u2 != null && u1.Type == u2.Type) forbidden.Add(u1.Type);

        TileType chosen; int tries = 0;
        do { chosen = (TileType)(_rng.Next(_tileTypeCount) + 1); tries++; }
        while (forbidden.Contains(chosen) && tries < 20);
        return chosen;
    }
}