namespace PokeApi.Data;

public class Pokemon
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Type1 { get; set; } = "";
    public string? Type2 { get; set; }
}
