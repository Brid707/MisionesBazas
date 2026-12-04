using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows.Data;

using ViewModel.Models;

namespace View.Converters
{
    public sealed class MissionObjectiveTokenToImagePathConverter : IValueConverter
    {
        private const string TokenArtworkPathFormat =
            "/View;component/Assets/Images/Icons/Icon_Token_{0}.png";

        private static readonly IReadOnlyDictionary<MissionObjectiveTokenKind, string> TokenFiles =
            new Dictionary<MissionObjectiveTokenKind, string>
            {
                { MissionObjectiveTokenKind.OrderOne, "Order_One" },
                { MissionObjectiveTokenKind.OrderTwo, "Order_Two" },
                { MissionObjectiveTokenKind.OrderThree, "Order_Three" },
                { MissionObjectiveTokenKind.OrderFour, "Order_Four" },
                { MissionObjectiveTokenKind.OrderFive, "Order_Five" },
                { MissionObjectiveTokenKind.ArrowOne, "Arrow_One" },
                { MissionObjectiveTokenKind.ArrowTwo, "Arrow_Two" },
                { MissionObjectiveTokenKind.ArrowThree, "Arrow_Three" },
                { MissionObjectiveTokenKind.ArrowFour, "Arrow_Four" },
                { MissionObjectiveTokenKind.Omega, "Omega" }
            };

        // Exception to Rule 2.2.2: Method signature imposed by external WPF interface (IValueConverter).
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            string tokenPath = null;

            if (value is MissionObjectiveTokenKind token && TokenFiles.TryGetValue(token, out string tokenFile))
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
