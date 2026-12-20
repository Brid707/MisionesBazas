namespace TrickTakingMissions.Rules.Rules
{
    /// <summary>Defines the UTF-16 biography capacity and valid character invariants.</summary>
    public static class PlayerBiographyPolicy
    {
        public const int MaximumBiographyLength = 300;
        private const int FirstCharacterIndex = 0;
        private const int AdjacentCharacterOffset = 1;
        private const char HorizontalTabCharacter = '\t';
        private const char LineFeedCharacter = '\n';
        private const char CarriageReturnCharacter = '\r';
        private const char FirstPrintableCharacter = '\u0020';
        private const char LastBasicMultilingualCharacter = '\uD7FF';
        private const char FirstPrivateUseCharacter = '\uE000';
        private const char LastAllowedCharacter = '\uFFFD';

        public static bool IsBiographyValid(string biography)
        {
            bool isValidBiography = biography != null && biography.Length <= MaximumBiographyLength;
            if (isValidBiography)
            {
                for (int characterIndex = FirstCharacterIndex;
                    isValidBiography && characterIndex < biography.Length; characterIndex++)
                {
                    isValidBiography = IsBiographyCharacterValid(biography, characterIndex);
                }
            }

            return isValidBiography;
        }

        private static bool IsBiographyCharacterValid(string biography, int characterIndex)
        {
            char character = biography[characterIndex];
            bool isValidCharacter = IsAllowedScalarCharacter(character);
            if (char.IsHighSurrogate(character))
            {
                int nextIndex = characterIndex + AdjacentCharacterOffset;
                isValidCharacter = nextIndex < biography.Length && char.IsLowSurrogate(biography[nextIndex]);
            }
            else if (char.IsLowSurrogate(character))
            {
                int previousIndex = characterIndex - AdjacentCharacterOffset;
                isValidCharacter = characterIndex > FirstCharacterIndex &&
                    char.IsHighSurrogate(biography[previousIndex]);
            }

            return isValidCharacter;
        }

        private static bool IsAllowedScalarCharacter(char character)
        {
            bool isAllowedWhitespace = character == HorizontalTabCharacter ||
                character == LineFeedCharacter || character == CarriageReturnCharacter;
            bool isInPrimaryRange = character >= FirstPrintableCharacter &&
                character <= LastBasicMultilingualCharacter;
            bool isInUpperRange = character >= FirstPrivateUseCharacter &&
                character <= LastAllowedCharacter;

            return isAllowedWhitespace || isInPrimaryRange || isInUpperRange;
        }
    }
}
