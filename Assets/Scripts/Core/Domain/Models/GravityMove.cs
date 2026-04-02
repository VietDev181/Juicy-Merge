/// <summary>
/// Mô tả một tile di chuyển xuống sau khi xóa match.
/// </summary>
public struct GravityMove
{
    public int       FromRow;
    public int       ToRow;
    public int       Col;
    public TileModel Tile;

    public GravityMove(int fromRow, int toRow, int col, TileModel tile)
    {
        FromRow = fromRow;
        ToRow   = toRow;
        Col     = col;
        Tile    = tile;
    }
}