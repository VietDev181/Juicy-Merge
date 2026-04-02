using System;
using UnityEngine;
using DG.Tweening;

[RequireComponent(typeof(SpriteRenderer))]
[RequireComponent(typeof(BoxCollider2D))]
public class TileView : MonoBehaviour
{
    [Header("Child Renderers")]
    [SerializeField] private SpriteRenderer bgRenderer;
    [SerializeField] private SpriteRenderer glowRenderer;

    public int Row { get; private set; }
    public int Col { get; private set; }
    public TileType TileType { get; private set; }

    public event Action<TileView> OnTileClicked;

    private SpriteRenderer _iconRenderer;
    private Sprite[] _sprites;
    private Tween _idleTween;
    private bool _interactable = true;

    public void Setup(int row, int col, TileType type, Sprite[] sprites)
    {
        Row = row; Col = col; _sprites = sprites;
        _iconRenderer = GetComponent<SpriteRenderer>();
        SetType(type);
        SetSelected(false);
    }

    public void SetType(TileType type) { TileType = type; RefreshSprite(); }
    public void UpdatePosition(int row, int col) { Row = row; Col = col; }
    public void SetInteractable(bool value) => _interactable = value;

    public void SetSelected(bool selected)
    {
        _idleTween?.Kill();
        if (glowRenderer != null) glowRenderer.gameObject.SetActive(selected);

        if (selected)
            _idleTween = transform.DOScale(1.1f, 0.35f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine);
        else
            transform.DOScale(Vector3.one, 0.15f);
    }

    public void PlayDestroyAnimation(Action onComplete = null)
    {
        _idleTween?.Kill();
        transform.DOKill();
        _interactable = false;
        transform.localScale = Vector3.one;
        transform.DOScale(0f, 0.18f).SetEase(Ease.InBack)
            .OnComplete(() => { onComplete?.Invoke(); Destroy(gameObject); });
    }

    /// <summary>
    /// Dùng DOPunchScale (scale) thay DOShakePosition (position)
    /// để KHÔNG conflict với DOMove đang revert.
    /// </summary>
    public void PlayShake()
        => transform.DOPunchScale(Vector3.one * 0.18f, 0.35f, 8, 0.5f);

    /// <summary>Bounce khi board được shuffle.</summary>
    public void PlayBounce()
        => transform.DOPunchScale(Vector3.one * 0.25f, 0.4f, 6, 0.3f);

    private void OnMouseDown() { if (_interactable) OnTileClicked?.Invoke(this); }

    private void RefreshSprite()
    {
        if (_iconRenderer == null) return;
        int idx = (int)TileType;
        bool valid = _sprites != null && idx > 0 && idx < _sprites.Length && _sprites[idx] != null;
        _iconRenderer.sprite = valid ? _sprites[idx] : null;
        _iconRenderer.enabled = valid;
    }

    private void OnDestroy() => _idleTween?.Kill();
}