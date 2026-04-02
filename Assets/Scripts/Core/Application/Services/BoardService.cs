using System;
using System.Collections.Generic;

public class BoardService : IBoardService
{
    public int MovesLeft => _boardModel.MovesLeft;

    public event Action<int> OnMovesChanged;
    public event Action OnNoMovesLeft;

    private const int ScorePerTile = 10;
    private const int BonusThreshold = 5;
    private const int BonusMultiplier = 2;

    private readonly BoardModel _boardModel;
    private readonly Match3UseCase _match3;
    private readonly ScoreUseCase _scoreUseCase;

    public BoardService(BoardModel boardModel, Match3UseCase match3, ScoreUseCase scoreUseCase)
    {
        _boardModel = boardModel;
        _match3 = match3;
        _scoreUseCase = scoreUseCase;
    }

    public void InitializeBoard() => _match3.InitializeBoard();

    public bool TrySwap(int r1, int c1, int r2, int c2)
    {
        bool ok = _match3.TrySwap(r1, c1, r2, c2);
        if (ok) OnMovesChanged?.Invoke(_boardModel.MovesLeft);
        return ok;
    }

    public List<TileModel> FindAndClearMatches()
    {
        var matches = _match3.FindAndClearMatches();
        if (matches.Count > 0)
        {
            int mult = matches.Count >= BonusThreshold ? BonusMultiplier : 1;
            _scoreUseCase.AddScore(matches.Count * ScorePerTile * mult);
        }
        return matches;
    }

    public List<GravityMove> StepGravity() => _match3.StepGravity();
    public List<TileModel> StepRefill() => _match3.StepRefill();
    public List<TileModel> GetAllTiles() => _match3.GetAllTiles();
    public bool HasPossibleMoves() => _match3.HasPossibleMoves();
    public void ShuffleBoard() => _match3.ShuffleBoard();

    public void NotifyIfNoMovesLeft()
    {
        if (!_boardModel.HasMovesLeft) OnNoMovesLeft?.Invoke();
    }
}