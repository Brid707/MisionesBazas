using System;
using System.IO;
using System.Security.Cryptography;
using System.Xml;

namespace Infrastructure.Email
{
    /// <summary>Loads only local server SMTP settings and a DPAPI-protected application credential.</summary>
    public sealed class SmtpDeliveryOptions
    {
        private const int MaximumLocalSettingsCharacters = 4096;
        private const int MaximumProtectedCredentialBytes = 4096;
        private const string SettingsFileName = "smtp.config";
        private const string SecretFileName = "smtp-secret.bin";
        private const string SmtpRootElementName = "smtp";
        private const string UsernameAttributeName = "username";
        private const string SenderAddressAttributeName = "senderAddress";
        private const string MissingSmtpElementMessage = "Local SMTP configuration has no smtp element.";
        private const string InvalidCredentialSizeMessage = "Local SMTP credential size is invalid.";

        public string Username { get; private set; }

        public string SenderAddress { get; private set; }

        public string ApplicationPassword { get; private set; }

        public bool IsConfigured => !string.IsNullOrEmpty(ApplicationPassword) && !string.IsNullOrEmpty(
            Username) && !string.IsNullOrEmpty(SenderAddress);

        public static SmtpDeliveryOptions Load(string directory)
        {
            var options = new SmtpDeliveryOptions();
            string settingsPath = Path.Combine(directory, SettingsFileName);
            string secretPath = Path.Combine(directory, SecretFileName);
            if (File.Exists(settingsPath) && File.Exists(secretPath))
            {
                var settings = new XmlReaderSettings
                {
                    DtdProcessing = DtdProcessing.Prohibit,
                    XmlResolver = null,
                    MaxCharactersInDocument = MaximumLocalSettingsCharacters
                };
                var document = new XmlDocument
                {
                    XmlResolver = null
                };
                using (XmlReader reader = XmlReader.Create(settingsPath, settings))
                {
                    document.Load(reader);
                }

                if (document.DocumentElement == null || document.DocumentElement.Name != SmtpRootElementName)
                {
                    throw new FormatException(MissingSmtpElementMessage);
                }

                options.Username = new System.Net.Mail.MailAddress(document.DocumentElement.GetAttribute(
                    UsernameAttributeName)).Address;
                options.SenderAddress = new System.Net.Mail.MailAddress(document.DocumentElement.GetAttribute(
                    SenderAddressAttributeName)).Address;
                if (new FileInfo(secretPath).Length > MaximumProtectedCredentialBytes)
                {
                    throw new FormatException(InvalidCredentialSizeMessage);
                }

                byte[] secret = ProtectedData.Unprotect(File.ReadAllBytes(secretPath), null,
                    DataProtectionScope.CurrentUser);
                options.ApplicationPassword = System.Text.Encoding.UTF8.GetString(secret);
                Array.Clear(secret, 0, secret.Length);
            }

            return options;
        }
    }
}
