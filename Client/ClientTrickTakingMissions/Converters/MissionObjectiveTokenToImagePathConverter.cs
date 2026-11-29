using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows.Data;
using Model.GameServices;

namespace View.Converters
{
    public sealed class MissionObjectiveTokenToImagePathConverter : IValueConverter
    {
        private const string TokenArtworkPathFormat =
            "/View;component/Assets/Images/Tokens/ObjectiveMarkers/Icon_Token_{0}.png";

        private static readonly IReadOnlyDictionary<MissionObjectiveToken, string> TokenFiles =
            new Dictionary<MissionObjectiveToken, string>
            {
                { MissionObjectiveToken.OrderOne, "Order_One" },
                { MissionObjectiveToken.OrderTwo, "Order_Two" },
                { MissionObjectiveToken.OrderThree, "Order_Three" },
                { MissionObjectiveToken.OrderFour, "Order_Four" },
                { MissionObjectiveToken.OrderFive, "Order_Five" },
                { MissionObjectiveToken.ArrowOne, "Arrow_One" },
                { MissionObjectiveToken.ArrowTwo, "Arrow_Two" },
                { MissionObjectiveToken.ArrowThree, "Arrow_Three" },
                { MissionObjectiveToken.ArrowFour, "Arrow_Four" },
                { MissionObjectiveToken.Omega, "Omega" }
            };

        // Exception to Rule 2.2.2: Method signature imposed by external WPF interface (IValueConverter).
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            string tokenPath = null;

            if (value is MissionObjectiveToken token && TokenFiles.TryGetValue(token, out string tokenFile))
            {
                tokenPath = string.Format(CultureInfo.InvariantCulture, TokenArtworkPathFormat, tokenFile);
            }

            return tokenPath;
        }

        // Exception to Rule 2.2.2: Method signature imposed by external WPF interface (IValueConverter).
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return Binding.DoNothing;
        }
    }
}
