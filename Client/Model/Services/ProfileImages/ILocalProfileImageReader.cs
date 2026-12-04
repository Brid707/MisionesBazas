namespace Model.Services
{
    /// <summary>Reads and bounds a local profile image file according to shared upload limits.</summary>
    public interface ILocalProfileImageReader
    {
        LocalProfileImageReadResult ReadImageFile(string selectedImagePath);
    }
}
