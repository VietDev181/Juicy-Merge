using UnityEngine;
using System.Collections.Generic;

public class GameBootstrapper : MonoBehaviour
{
    [SerializeField] private AudioService audioServiceMono;
    [SerializeField] private GameController gameController;
    [SerializeField] private UIGame uiGame;
    [SerializeField] private UISetting uiSetting;
    [SerializeField] private BoardView boardView;

    [Header("Board Configuration")]
    [SerializeField] private int boardRows = 8;
    [SerializeField] private int boardCols = 8;
    [SerializeField] private int startingMoves = 20;
    [SerializeField] private int tileTypeCount = 10;             // Red…Orange

    private void Awake()
    {
        // Infrastructure
        IAudioService audio = audioServiceMono;
        SaveSystem saveSystem = new SaveSystem();

        // Domain
        ScoreModel scoreModel = new ScoreModel(saveSystem.LoadHighScore());
        ScoreUseCase scoreUseCase = new ScoreUseCase(scoreModel);

        // ── Match-3 pipeline ──────────────────────────────────────────────────
        BoardModel boardModel = new BoardModel(boardRows, boardCols, startingMoves);
        Match3UseCase match3UseCase = new Match3UseCase(boardModel, tileTypeCount);
        BoardService boardService = new BoardService(boardModel, match3UseCase, scoreUseCase);

        // Core
        GameService gameService = new GameService(scoreUseCase);

        // State machine
        var states = new Dictionary<GameStateType, IGameState>
        {
            { GameStateType.Playing, new PlayingState(gameService) },
            { GameStateType.GameOver, new GameOverState() }
        };

        GameStateMachine stateMachine = new GameStateMachine(states);
        gameService.SetStateMachine(stateMachine);

        // No moves left on the board → trigger game over
        boardService.OnNoMovesLeft  += gameService.GameOver;

        // Moves counter → UIGame
        boardService.OnMovesChanged += uiGame.UpdateMoves;

        // Inject
        gameController.Initialize(gameService, saveSystem, audio);
        uiGame.Initialize(audio);
        uiSetting.Initialize(audio);
        boardView.Initialize(boardService, boardRows, boardCols, audio);

        uiGame.UpdateMoves(startingMoves);
        // Start game
        stateMachine.ChangeState(GameStateType.Playing);
    }
}