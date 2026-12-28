using System.Globalization;
using System.Net.Mail;
using System.Resources;
using System.Text;
using Application.Models;
using TrickTakingMissions.Rules.Rules;

namespace Infrastructure.Email
{
    /// <summary>Resolves each message with its own explicit culture; never mutates server-wide culture.</summary>
    internal static class TransactionalEmailComposer
    {
        private const byte RegistrationVerificationPurpose = 1;
        private const string ResourceBaseName = "Infrastructure.Email.Resources.TransactionalEmailTexts";
        private const string RegistrationVerificationSubjectKey = "Email_Subject_RegistrationVerification";
        private const string RegistrationVerificationBodyKey = "Email_Body_RegistrationVerification";
        private const string PasswordRecoverySubjectKey = "Email_Subject_PasswordRecovery";
        private const string PasswordRecoveryBodyKey = "Email_Body_PasswordRecovery";

        private static readonly ResourceManager EmailResources = new ResourceManager(
            ResourceBaseName, typeof(TransactionalEmailComposer).Assembly);

        internal static MailMessage Compose(TransactionalEmailMessage submission, string sender)
        {
            CultureInfo culture = CultureInfo.GetCultureInfo(submission.EmailCultureName);
            bool isRegistrationVerification = submission.Purpose == RegistrationVerificationPurpose;
            string subjectKey = isRegistrationVerification
                ? RegistrationVerificationSubjectKey
                : PasswordRecoverySubjectKey;
            string bodyKey = isRegistrationVerification
                ? RegistrationVerificationBodyKey
                : PasswordRecoveryBodyKey;
            return new MailMessage(sender, submission.RecipientAddress)
            {
                Subject = EmailResources.GetString(subjectKey, culture),
                Body = string.Format(culture, EmailResources.GetString(bodyKey, culture),
                    submission.VerificationCode, AccountCredentialRules.VerificationLifetimeMinutes),
                IsBodyHtml = false,
                BodyEncoding = Encoding.UTF8,
                SubjectEncoding = Encoding.UTF8
            };
        }
    }
}
