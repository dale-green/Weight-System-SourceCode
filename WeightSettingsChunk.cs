using System;
using System.IO;
using Yukar.Common.Rom;

namespace Bakin
{
    public class WeightSettingsChunk : IChunk
    {
        public static Guid ChunkId = new Guid("2bc85296-8037-4dc2-83b2-eacc622c719a");

        public string CurrentWeightVariableName { get; set; } = string.Empty;
        public bool UsingDefaultCurrentWeightVariableName { get; set; }
        public string WeightCapacityVariableName { get; set; } = string.Empty;
        public bool UsingDefaultWeightCapacityVariableName { get; set; }
        public decimal StartingWeightCapacity { get; set; }
        public bool ChangingMovementSpeed { get; set; }
        public int ChangeMovementSpeedTo { get; set; }
        public bool DisableDash { get; set; }
        public bool SetSwitchIsUsed { get; set; }
        public string SetSwitchName { get; set; } = string.Empty;
        public string SetVariableName { get; set; } = string.Empty;
        public int SetVariableOption { get; set; }
        public decimal SetVariableValue { get; set; }

        public void load(BinaryReader reader)
        {
            CurrentWeightVariableName = reader.ReadString();
            UsingDefaultCurrentWeightVariableName = reader.ReadBoolean();
            WeightCapacityVariableName = reader.ReadString();
            UsingDefaultWeightCapacityVariableName = reader.ReadBoolean();
            StartingWeightCapacity = reader.ReadDecimal();
            ChangingMovementSpeed = reader.ReadBoolean();
            ChangeMovementSpeedTo = reader.ReadInt32();
            DisableDash = reader.ReadBoolean();
            SetSwitchIsUsed = reader.ReadBoolean();
            SetSwitchName = reader.ReadString();
            SetVariableName = reader.ReadString();
            SetVariableOption = reader.ReadInt32();
            SetVariableValue = reader.ReadDecimal();
        }

        public void save(BinaryWriter writer)
        {
            writer.Write(CurrentWeightVariableName);
            writer.Write(UsingDefaultCurrentWeightVariableName);
            writer.Write(WeightCapacityVariableName);
            writer.Write(UsingDefaultWeightCapacityVariableName);
            writer.Write(StartingWeightCapacity);
            writer.Write(ChangingMovementSpeed);
            writer.Write(ChangeMovementSpeedTo);
            writer.Write(DisableDash);
            writer.Write(SetSwitchIsUsed);
            writer.Write(SetSwitchName);
            writer.Write(SetVariableName);
            writer.Write(SetVariableOption);
            writer.Write(SetVariableValue);
        }

        public bool UsingWeightSystem()
        {
            var variableNamesSet = !string.IsNullOrWhiteSpace(CurrentWeightVariableName)
                                   && !string.IsNullOrWhiteSpace(WeightCapacityVariableName);

            if (!variableNamesSet)
            {
                return false;
            }

            return ChangingMovementSpeed
                   || DisableDash
                   || SetSwitchIsUsed
                   || !string.IsNullOrEmpty(SetVariableName);
        }

        public bool SetVarInUse() => SetVariableOption != -1;

        public enum VariableConfigOptions
        {
            OverwriteWithValue,
            OverwriteWithRandomNumber,
            Add,
            AddRandomNumber,
            Subtract,
            Multiply,
            Divide
        }
    }

    public static class WeightSettingsHelpers
    {
        public static WeightSettingsChunk.VariableConfigOptions FromInt(this int optionInt)
        {
            if (Enum.IsDefined(typeof(WeightSettingsChunk.VariableConfigOptions), optionInt))
            {
                return (WeightSettingsChunk.VariableConfigOptions)optionInt;
            }

            throw new ArgumentOutOfRangeException(nameof(optionInt), $"{optionInt} is not a valid option for VariableConfigOptions enum");
        }

        public static int TranslateToMoveSpeed(this int speedIndex)
        {
            switch (speedIndex)
            {
                case 0: return -3;
                case 1: return -2;
                case 2: return -1;
                case 3: return 0;
                case 4: return 1;
                case 5: return 2;
                case 6: return 3;
                default: return 0;
            }
        }
    }
}