using System.Collections.Generic;
using ViewModel.Base;

namespace ViewModel.ViewModels
{
    public sealed class MatchInstructionsViewModel : ViewModelBase
    {
        private const int MissionFiveNumber = 5;
        private const int MissionSixNumber = 6;
        private const int MissionSevenNumber = 7;
        private const int MissionEightNumber = 8;
        private const int MissionNineNumber = 9;
        private const int MissionTenNumber = 10;
        private const int MissionElevenNumber = 11;
        private const int MissionTwelveNumber = 12;
        private const int MissionThirteenNumber = 13;
        private const int MissionFourteenNumber = 14;
        private const int MissionFifteenNumber = 15;
        private const int MissionSixteenNumber = 16;
        private const int MissionSeventeenNumber = 17;
        private const int MissionEighteenNumber = 18;
        private const int MissionNineteenNumber = 19;
        private const int MissionTwentyNumber = 20;
        private const int MissionTwentyOneNumber = 21;
        private const int MissionTwentyTwoNumber = 22;
        private const int MissionTwentyThreeNumber = 23;
        private const int MissionTwentyFourNumber = 24;
        private const int MissionTwentyFiveNumber = 25;
        private const int MissionTwentySixNumber = 26;
        private const int MissionTwentySevenNumber = 27;
        private const int MissionTwentyEightNumber = 28;
        private const int MissionTwentyNineNumber = 29;
        private const int MissionThirtyNumber = 30;
        private const int MissionThirtyOneNumber = 31;
        private const int MissionThirtyTwoNumber = 32;
        private const int MissionThirtyThreeNumber = 33;
        private const int MissionThirtyFourNumber = 34;
        private const int MissionThirtyFiveNumber = 35;
        private const int MissionThirtySixNumber = 36;
        private const int MissionThirtySevenNumber = 37;
        private const int MissionThirtyEightNumber = 38;
        private const int MissionThirtyNineNumber = 39;
        private const int MissionFortyNumber = 40;
        private const int MissionFortyOneNumber = 41;
        private const int MissionFortyTwoNumber = 42;
        private const int MissionFortyThreeNumber = 43;
        private const int MissionFortyFourNumber = 44;
        private const int MissionFortyFiveNumber = 45;
        private const int MissionFortySixNumber = 46;
        private const int MissionFortySevenNumber = 47;
        private const int MissionFortyEightNumber = 48;
        private const int MissionFortyNineNumber = 49;
        private const int MissionFiftyNumber = 50;

        private static readonly IReadOnlyDictionary<int, string> MissionInstructions =
            new Dictionary<int, string>
            {
                { MissionFiveNumber, "MissionInstruction_Label_MissionFive" },
                { MissionSixNumber, "MissionInstruction_Label_MissionSix" },
                { MissionSevenNumber, "MissionInstruction_Label_MissionSeven" },
                { MissionEightNumber, "MissionInstruction_Label_MissionEight" },
                { MissionNineNumber, "MissionInstruction_Label_MissionNine" },
                { MissionTenNumber, "MissionInstruction_Label_MissionTen" },
                { MissionElevenNumber, "MissionInstruction_Label_MissionEleven" },
                { MissionTwelveNumber, "MissionInstruction_Label_MissionTwelve" },
                { MissionThirteenNumber, "MissionInstruction_Label_MissionThirteen" },
                { MissionFourteenNumber, "MissionInstruction_Label_MissionFourteen" },
                { MissionFifteenNumber, "MissionInstruction_Label_MissionFifteen" },
                { MissionSixteenNumber, "MissionInstruction_Label_MissionSixteen" },
                { MissionSeventeenNumber, "MissionInstruction_Label_MissionSeventeen" },
                { MissionEighteenNumber, "MissionInstruction_Label_MissionEighteen" },
                { MissionNineteenNumber, "MissionInstruction_Label_MissionNineteen" },
                { MissionTwentyNumber, "MissionInstruction_Label_MissionTwenty" },
                { MissionTwentyOneNumber, "MissionInstruction_Label_MissionTwentyOne" },
                { MissionTwentyTwoNumber, "MissionInstruction_Label_MissionTwentyTwo" },
                { MissionTwentyThreeNumber, "MissionInstruction_Label_MissionTwentyThree" },
                { MissionTwentyFourNumber, "MissionInstruction_Label_MissionTwentyFour" },
                { MissionTwentyFiveNumber, "MissionInstruction_Label_MissionTwentyFive" },
                { MissionTwentySixNumber, "MissionInstruction_Label_MissionTwentySix" },
                { MissionTwentySevenNumber, "MissionInstruction_Label_MissionTwentySeven" },
                { MissionTwentyEightNumber, "MissionInstruction_Label_MissionTwentyEight" },
                { MissionTwentyNineNumber, "MissionInstruction_Label_MissionTwentyNine" },
                { MissionThirtyNumber, "MissionInstruction_Label_MissionThirty" },
                { MissionThirtyOneNumber, "MissionInstruction_Label_MissionThirtyOne" },
                { MissionThirtyTwoNumber, "MissionInstruction_Label_MissionThirtyTwo" },
                { MissionThirtyThreeNumber, "MissionInstruction_Label_MissionThirtyThree" },
                { MissionThirtyFourNumber, "MissionInstruction_Label_MissionThirtyFour" },
                { MissionThirtyFiveNumber, "MissionInstruction_Label_MissionThirtyFive" },
                { MissionThirtySixNumber, "MissionInstruction_Label_MissionThirtySix" },
                { MissionThirtySevenNumber, "MissionInstruction_Label_MissionThirtySeven" },
                { MissionThirtyEightNumber, "MissionInstruction_Label_MissionThirtyEight" },
                { MissionThirtyNineNumber, "MissionInstruction_Label_MissionThirtyNine" },
                { MissionFortyNumber, "MissionInstruction_Label_MissionForty" },
                { MissionFortyOneNumber, "MissionInstruction_Label_MissionFortyOne" },
                { MissionFortyTwoNumber, "MissionInstruction_Label_MissionFortyTwo" },
                { MissionFortyThreeNumber, "MissionInstruction_Label_MissionFortyThree" },
                { MissionFortyFourNumber, "MissionInstruction_Label_MissionFortyFour" },
                { MissionFortyFiveNumber, "MissionInstruction_Label_MissionFortyFive" },
                { MissionFortySixNumber, "MissionInstruction_Label_MissionFortySix" },
                { MissionFortySevenNumber, "MissionInstruction_Label_MissionFortySeven" },
                { MissionFortyEightNumber, "MissionInstruction_Label_MissionFortyEight" },
                { MissionFortyNineNumber, "MissionInstruction_Label_MissionFortyNine" },
                { MissionFiftyNumber, "MissionInstruction_Label_MissionFifty" }
            };

        private int? _currentMissionNumber;

        public bool IsMissionInstructionVisible =>
            _currentMissionNumber.HasValue && MissionInstructions.ContainsKey(_currentMissionNumber.Value);

        public string MissionInstructionResourceKey => IsMissionInstructionVisible
            ? MissionInstructions[_currentMissionNumber.Value]
            : string.Empty;

        public void UpdateMissionNumber(int? missionNumber)
        {
            _currentMissionNumber = missionNumber;
            NotifyMissionInstructionProperties();
        }

        public void NotifyMissionInstructionProperties()
        {
            OnPropertyChanged(nameof(IsMissionInstructionVisible));
            OnPropertyChanged(nameof(MissionInstructionResourceKey));
        }
    }
}
