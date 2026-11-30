using System.Globalization;
using System.Net.Mail;
using System.Resources;
using Application.Models;
using TrickTakingMissions.Rules.Rules;

namespace Infrastructure.Email
{
    /// <summary>Resolves each message with its own explicit culture; never mutates server-wide culture.</summary>
    internal static class TransactionalEmailComposer
    {
        private static readonly ResourceManager EmailResources = new ResourceManager(
            "Infrastructure.Email.Resources.TransactionalEmailTexts", typeof(TransactionalEmailComposer).Assembly);
        internal static MailMessage Compose(TransactionalEmailMessage submission, string sender)
        {
            CultureInfo culture = CultureInfo.GetCultureInfo(submission.EmailCultureName);
            string prefix = submission.Purpose == 1 ? "RegistrationVerification_" : "PasswordRecovery_";
            return new MailMessage(sender, submission.RecipientAddress)
            {
                Subject = EmailResources.GetString(prefix + "Subject", culture),
                Body = string.Format(culture, EmailResources.GetString(prefix + "Body", culture),
                    submission.VerificationCode, AccountCredentialRules.VerificationLifetimeMinutes),
                IsBodyHtml = false,
                BodyEncoding = System.Text.Encoding.UTF8,
                SubjectEncoding = System.Text.Encoding.UTF8
            };
        }
    }
}
