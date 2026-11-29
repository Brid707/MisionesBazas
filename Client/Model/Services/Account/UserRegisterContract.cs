using System.Runtime.Serialization;

namespace Model.Services
{
    [DataContract(Name = "UserRegister",
        Namespace = "http://schemas.datacontract.org/2004/07/Services.DataContracts")]
    internal sealed class UserRegisterContract
    {
        [DataMember]
        public string Username { get; set; }

        [DataMember]
        public string Email { get; set; }

        [DataMember]
        public string PasswordHash { get; set; }
    }
}
