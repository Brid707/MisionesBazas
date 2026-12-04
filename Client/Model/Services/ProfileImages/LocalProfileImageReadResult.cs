namespace Model.Services
{
    public sealed class LocalProfileImageReadResult
    {
        public LocalProfileImageReadStatus Status { get; set; }

        public byte[] ImageBytes { get; set; }
    }
}
