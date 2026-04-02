public class TileModel
{
    public int Row { get; set; }
    public int Col { get; set; }
    public TileType Type { get; set; }
    public bool IsMatched { get; set; }
    public bool IsEmpty => Type == TileType.None;

    public TileModel(int row, int col, TileType type)
    {
        Row = row;
        Col = col;
        Type = type;
        IsMatched = false;
    }
}
