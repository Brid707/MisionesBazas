using Application.Models;

namespace Application.Ports
{
    /// <summary>Accepts a bounded transactional-email job without exposing SMTP to application workflows.</summary>
    public interface ITransactionalEmailSender
    {
        bool IsConfigured { get; }

        bool HasEnqueued(TransactionalEmailMessage message);
    }
}
