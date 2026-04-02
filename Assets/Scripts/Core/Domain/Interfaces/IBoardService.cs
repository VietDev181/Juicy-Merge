using System;
using System.Collections.Generic;

public interface IBoardService
{
    int MovesLeft { get; }

    event Action<int> OnMovesChanged;
    event Action OnNoMovesLeft;

    void InitializeBoard();
    bool TrySwap(int r1, int c1, int r2, int c2);
    List<TileModel> FindAndClearMatches();
    List<GravityMove> StepGravity();
    List<TileModel> StepRefill();
    List<TileModel> GetAllTiles();
    bool HasPossibleMoves();
    void ShuffleBoard();
    void NotifyIfNoMovesLeft();
}