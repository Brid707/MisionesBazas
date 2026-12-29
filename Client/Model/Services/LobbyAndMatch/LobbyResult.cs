using System.Runtime.Serialization;

namespace Model.GameServices
{
    /// <summary>
    /// Extends the WCF-generated <see cref="LobbyResult"/> contract (Rule 6.1 justified partial extension) with the
    /// guest identity, without modifying the auto-generated <c>Reference.cs</c>. Remove this file when the proxy is
    /// regenerated, because the generated class will already include the member.
    /// </summary>
    public partial class LobbyResult
    {
        [DataMember]
        public int GuestUserId { get; set; }
    }
}
