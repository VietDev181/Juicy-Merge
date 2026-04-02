using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;

public class BoardView : MonoBehaviour
{
    [Header("Prefab")]
    [SerializeField] private GameObject tilePrefab;

    [Header("Layout (world units)")]
    [SerializeField] private float cellSize = 1.1f;

    [Header("Tile Sprites  (index = (int)TileType, [0] để trống)")]
    [SerializeField] private Sprite[] tileSprites;

    [Header("Animation (giây)")]
    [SerializeField] private float swapDuration = 0.20f;
    [SerializeField] private float fallDuration = 0.28f;
    [SerializeField] private float spawnDuration = 0.28f;

    private IBoardService _boardService;
    private IAudioService _audioService;
    private TileView[,] _views;
    private TileView _selectedTile;
    private bool _inputLocked;
    private int _rows, _cols;

    // ── Init ──────────────────────────────────────────────────────────────────

    public void Initialize(IBoardService service, int rows, int cols, IAudioService audio = null)
    {
        _boardService = service;
        _audioService = audio;
        _rows = rows; _cols = cols;
        _views = new TileView[rows, cols];
        _boardService.InitializeBoard();
        BuildBoard(_boardService.GetAllTiles());
    }

    // ── Build ─────────────────────────────────────────────────────────────────

    private void BuildBoard(List<TileModel> tiles)
    {
        foreach (var t in tiles) SpawnTileView(t, animate: false);
    }

    private TileView SpawnTileView(TileModel tile, bool animate)
    {
        if (_views[tile.Row, tile.Col] != null)
        {
            Debug.LogWarning($"[BoardView] ({tile.Row},{tile.Col}) đã có view.");
            return _views[tile.Row, tile.Col];
        }

        Vector3 target = WorldPos(tile.Row, tile.Col);
        Vector3 start = animate ? WorldPos(-1, tile.Col) : target;

        var go = Instantiate(tilePrefab, start, Quaternion.identity, transform);
        var view = go.GetComponent<TileView>();
        view.Setup(tile.Row, tile.Col, tile.Type, tileSprites);
        view.OnTileClicked += HandleTileClicked;

        if (animate)
            go.transform.DOMove(target, spawnDuration).SetEase(Ease.OutBounce);

        _views[tile.Row, tile.Col] = view;
        return view;
    }

    private Vector3 WorldPos(int row, int col)
    {
        float x = (col - (_cols - 1) * 0.5f) * cellSize;
        float y = ((_rows - 1) * 0.5f - row) * cellSize;
        return transform.position + new Vector3(x, y, 0f);
    }

    // ── Input ─────────────────────────────────────────────────────────────────

    private void HandleTileClicked(TileView clicked)
    {
        if (_inputLocked) return;

        if (_selectedTile == null)
        {
            _selectedTile = clicked;
            clicked.SetSelected(true);
            return;
        }

        if (_selectedTile == clicked)
        {
            clicked.SetSelected(false);
            _selectedTile = null;
            return;
        }

        _selectedTile.SetSelected(false);
        int r1 = _selectedTile.Row, c1 = _selectedTile.Col;
        int r2 = clicked.Row, c2 = clicked.Col;
        _selectedTile = null;

        StartCoroutine(PerformSwapAndCascade(r1, c1, r2, c2));
    }

    // ── Swap ──────────────────────────────────────────────────────────────────

    private IEnumerator PerformSwapAndCascade(int r1, int c1, int r2, int c2)
    {
        _inputLocked = true;

        var viewA = _views[r1, c1];
        var viewB = _views[r2, c2];

        // Lưu vị trí gốc
        Vector3 posA = WorldPos(r1, c1);
        Vector3 posB = WorldPos(r2, c2);

        // Snap về đúng vị trí trước (phòng tween cũ chưa xong)
        if (viewA != null) { viewA.transform.DOKill(); viewA.transform.position = posA; viewA.transform.localScale = Vector3.one; }
        if (viewB != null) { viewB.transform.DOKill(); viewB.transform.position = posB; viewB.transform.localScale = Vector3.one; }

        // Animate swap
        viewA?.transform.DOMove(posB, swapDuration).SetEase(Ease.OutQuad);
        viewB?.transform.DOMove(posA, swapDuration).SetEase(Ease.OutQuad);
        yield return new WaitForSeconds(swapDuration);

        bool success = _boardService.TrySwap(r1, c1, r2, c2);

        if (!success)
        {
            // ─ Revert ─────────────────────────────────────────────────────
            // Kill tween swap trước, rồi mới revert về đúng vị trí gốc
            if (viewA != null) { viewA.transform.DOKill(); viewA.transform.DOMove(posA, swapDuration).SetEase(Ease.OutQuad); }
            if (viewB != null) { viewB.transform.DOKill(); viewB.transform.DOMove(posB, swapDuration).SetEase(Ease.OutQuad); }

            // PlayShake dùng DOPunchScale (KHÔNG conflict với DOMove position)
            viewA?.PlayShake();
            viewB?.PlayShake();

            yield return new WaitForSeconds(swapDuration);

            // Snap chắc chắn sau revert (position + scale)
            if (viewA != null) { viewA.transform.position = posA; viewA.transform.localScale = Vector3.one; }
            if (viewB != null) { viewB.transform.position = posB; viewB.transform.localScale = Vector3.one; }
        }
        else
        {
            _views[r2, c2] = viewA;
            _views[r1, c1] = viewB;
            viewA?.UpdatePosition(r2, c2);
            viewB?.UpdatePosition(r1, c1);

            yield return StartCoroutine(RunCascade());
        }

        _inputLocked = false;
    }

    // ── Cascade ───────────────────────────────────────────────────────────────

    private IEnumerator RunCascade()
    {
        while (true)
        {
            // Step 1: Match
            var matches = _boardService.FindAndClearMatches();
            if (matches.Count == 0) break;

            _audioService?.PlayMatch();

            // Lấy view TRƯỚC khi null
            var matchViews = new List<TileView>(matches.Count);
            foreach (var tile in matches)
            {
                matchViews.Add(_views[tile.Row, tile.Col]);
                _views[tile.Row, tile.Col] = null;
            }

            // Destroy (WaitUntil đảm bảo xong hẳn)
            int pending = 0;
            foreach (var v in matchViews)
            {
                if (v == null) continue;
                pending++;
                v.SetInteractable(false);
                v.PlayDestroyAnimation(() => pending--);
            }
            yield return new WaitUntil(() => pending <= 0);
            yield return null; // 1 frame Unity xử lý Destroy

            // Step 2: Gravity
            var gravityMoves = _boardService.StepGravity();
            foreach (var move in gravityMoves)
            {
                var view = _views[move.FromRow, move.Col];
                if (view == null) continue;
                _views[move.ToRow, move.Col] = view;
                _views[move.FromRow, move.Col] = null;
                view.UpdatePosition(move.ToRow, move.Col);
                view.transform.DOKill();
                view.transform.DOMove(WorldPos(move.ToRow, move.Col), fallDuration).SetEase(Ease.InQuad);
            }
            if (gravityMoves.Count > 0)
                yield return new WaitForSeconds(fallDuration + 0.05f);

            // Step 3: Refill
            var newTiles = _boardService.StepRefill();
            foreach (var tile in newTiles)
                SpawnTileView(tile, animate: true);
            if (newTiles.Count > 0)
                yield return new WaitForSeconds(spawnDuration + 0.1f);
        }

        // Kiểm tra hết lượt (game over)
        _boardService.NotifyIfNoMovesLeft();

        // Kiểm tra hết nước đi → shuffle
        if (_boardService.MovesLeft > 0 && !_boardService.HasPossibleMoves())
            yield return StartCoroutine(DoShuffle());
    }

    // ── Shuffle ───────────────────────────────────────────────────────────────

    private IEnumerator DoShuffle()
    {
        // Flash nhẹ để báo hiệu cho người chơi
        yield return new WaitForSeconds(0.3f);

        _boardService.ShuffleBoard();

        // Cập nhật sprite tất cả view theo type mới
        var tiles = _boardService.GetAllTiles();
        foreach (var tile in tiles)
        {
            var view = _views[tile.Row, tile.Col];
            if (view == null) continue;
            view.SetType(tile.Type);
            view.PlayBounce(); // bounce nhẹ báo hiệu shuffle
        }

        yield return new WaitForSeconds(0.5f);

        // Xử lý match nếu shuffle vô tình tạo ra
        yield return StartCoroutine(RunCascade());
    }
}