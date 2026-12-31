using System.ServiceModel;
using System.Threading;

using Model.AccountCredentialService;

namespace Model.Services
{
    /// <summary>Owns local credential request state; it is never serialized or shared with another request.</summary>
    internal sealed class AccountCredentialRequestContext
    {
        internal AccountCredentialRequestContext(AccountCredentialOperation operation,
            AccountCredentialSubmission submission, CancellationToken cancellationToken)
        {
            Operation = operation;
            Submission = submission;
            CancellationToken = cancellationToken;
        }

        internal AccountCredentialOperation Operation { get; }

        internal AccountCredentialSubmission Submission { get; }

        internal CancellationToken CancellationToken { get; }

        internal string Stage { get; set; }

        internal ChannelFactory<IAccountCredentialService> Factory { get; set; }
    }
}
