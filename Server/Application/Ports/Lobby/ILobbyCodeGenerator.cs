namespace Application.Ports
{
    /// <summary>Generates candidate lobby invitation codes using domain format rules.</summary>
    public interface ILobbyCodeGenerator
    {
        string GenerateCode();
    }
}
