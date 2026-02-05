using System;
using System.Collections.Generic;
using System.Linq;
using ThatDaleDudesLibrary;
using Yukar.Common.GameData;
using Yukar.Common.Rom;
using Yukar.Engine;

// @@link ThatDaleDudesLibrary.NET.dll
// @@include WeightSettingsChunk.cs

namespace Bakin
{
    public class WeightSystem : BakinObject
    {
        private const string WeightTag = "$weight";
        private const string WeightCapacityTag = "$increaseweight";
        
        private readonly HelperClass _helper = new HelperClass();
        private WeightSettingsChunk _weightSystem = new WeightSettingsChunk();
        private SystemData _system;
        private Party _party;
        
        private bool _isEncumbered;
        private bool _encumbermentApplied;
        private bool _encumbermentMessageDisplayed;
        private int _inventoryAndEquipmentCount = -1;

        private bool _weightSystemInUse;
        private bool _dashUsedInGame;
        private double? _defaultVariableValue;
        private int _defaultMoveSpeed;

        private double _currentWeight;
        private double _weightCapacity;

        public override void Start()
        {
            _weightSystem = _helper.GetChunkData<WeightSettingsChunk>(catalog, WeightSettingsChunk.ChunkId);
            _weightSystemInUse = _weightSystem?.UsingWeightSystem() ?? false;

            if (!_weightSystemInUse)
            {
                _helper.PushLog("Weight System not in use");
            }
        }

        public override void Update()
        {
            if (!_weightSystemInUse)
            {
                return;
            }

            if (!InitialisationFinished())
            {
                return;
            }
            
            CheckForInventoryAndEquipmentChanges();

            if (_isEncumbered && !_encumbermentApplied)
            {
                _encumbermentApplied = true;
                ApplyEncumberment();
            }
            else if (!_isEncumbered && _encumbermentApplied)
            {
                _encumbermentApplied = false;
                RemoveEncumberment();
            }
        }

        private bool InitialisationFinished()
        {
            if (_system == null)
            {
                _system = GameMain.instance?.data?.system;
                return false;
            }

            if (_party == null)
            {
                _party = GameMain.instance?.data?.party;
                return false;
            }

            if (mapChr.isCommonEvent && mapScene == null)
            {
                mapScene = GameMain.instance?.mapScene;
                return false;
            }

            if (_inventoryAndEquipmentCount == -1)
            {
                _defaultMoveSpeed = _system.moveSpeed;
                _dashUsedInGame = _system.dashAvailable;
                CheckForInventoryAndEquipmentChanges();
            }

            return true;
        }

        private void CheckForInventoryAndEquipmentChanges()
        {
            var currentInventoryAndEquipmentCount = GetInventoryAndEquipmentCount();

            if (_inventoryAndEquipmentCount == currentInventoryAndEquipmentCount)
            {
                return;
            }

            _inventoryAndEquipmentCount = currentInventoryAndEquipmentCount;
            UpdateEncumberment();
        }

        private void UpdateWeightCapacity()
        {
            _weightCapacity = (double) _weightSystem.StartingWeightCapacity;
            
            var capacityAffectingItems = _helper.GetItemsWithTag(_party.Items.Select(x => x.item), WeightCapacityTag);
            capacityAffectingItems.AddRange(_helper.GetItemsWithTag(GetEquippedItems(), WeightCapacityTag));
            
            var capacityStrings = capacityAffectingItems.Select(item => _helper.GetTagContents(item, WeightCapacityTag));
            
            foreach (var capacityString in capacityStrings)
            {
                if (!double.TryParse(capacityString, out var capacity))
                {
                    continue;
                }

                _weightCapacity += capacity;
            }

            _system.SetVariable(_weightSystem.WeightCapacityVariableName, _weightCapacity);
        }

        private void UpdateEncumberment()
        {
            UpdateWeightCapacity();
            _currentWeight = CalculateWeight();
            _system.SetVariable(_weightSystem.CurrentWeightVariableName, _currentWeight);

            var wasEncumbered = _isEncumbered;
            _isEncumbered = _currentWeight > _weightCapacity;
            
            if (wasEncumbered && !_isEncumbered && _encumbermentMessageDisplayed)
            {
                _encumbermentMessageDisplayed = false;
            }
            
            if (!mapScene.IsVisibleDialogue() && _isEncumbered && !_encumbermentMessageDisplayed)
            {
                _encumbermentMessageDisplayed = true;
                _helper.ShowMessage(mapScene, "You are over-encumbered", MessagePosition.BottomMiddle);
            }
        }

        private void ApplyEncumberment()
        {
            if (_weightSystem.ChangingMovementSpeed)
            {
                mapScene.GetHero().ChangeSpeed(_weightSystem.ChangeMovementSpeedTo.TranslateToMoveSpeed());
                _system.moveSpeed = _weightSystem.ChangeMovementSpeedTo.TranslateToMoveSpeed();
            }

            if (_dashUsedInGame && _system.dashAvailable)
            {
                _system.dashAvailable = false;
            }

            if (_weightSystem.SetSwitchIsUsed)
            {
                _system.SetSwitch(_weightSystem.SetSwitchName, true);
            }

            if (_weightSystem.SetVarInUse())
            {
                if (!_defaultVariableValue.HasValue)
                {
                    _defaultVariableValue = _system.GetVariable(_weightSystem.SetVariableName);
                }
                
                ApplyEncumbermentVariableSettings();
            }
        }

        private void RemoveEncumberment()
        {
            if (_weightSystem.ChangingMovementSpeed)
            {
                mapScene.GetHero().ChangeSpeed(_defaultMoveSpeed);
                _system.moveSpeed = _defaultMoveSpeed;
            }

            if (_dashUsedInGame && !_system.dashAvailable)
            {
                _system.dashAvailable = true;
            }

            if (_weightSystem.SetSwitchIsUsed)
            {
                _system.SetSwitch(_weightSystem.SetSwitchName, false);
            }

            if (_weightSystem.SetVarInUse() && _defaultVariableValue.HasValue)
            {
                _system.SetVariable(_weightSystem.SetVariableName, _defaultVariableValue.Value);
            }
            
            // TODO V2: Need to update UI and chunk data to determine if the user WANTS to revert the variable changes when no longer encumbered
            // Same applies to switch too.
            // MVP will revert regardless
        }

        private int GetInventoryAndEquipmentCount()
        {
            var inventoryCount = _party.Items.Sum(x => x.num);
            var equipmentCount = _party.GetPlayer(0).equipments.ToArray().Count(x => x != null);

            return inventoryCount + equipmentCount;
        }

        private double CalculateWeight()
        {
            //TODO V2: Think about a way to cache the data so we're not checking every item every time
            var itemsToCalculate = _helper.GetItemsWithTag(_party.Items.Select(x => x.item), WeightTag);
            itemsToCalculate.AddRange(_helper.GetItemsWithTag(GetEquippedItems(), WeightTag));

            var totalWeight = 0.0;

            foreach (var item in itemsToCalculate.Distinct())
            {
                var weightString = _helper.GetTagContents(item, WeightTag);

                if (!double.TryParse(weightString, out var weight))
                {
                    continue;
                }
                
                if (ItemIsEquipped(item))
                {
                    totalWeight += weight;
                }

                totalWeight += weight * _party.GetItemStack(item.guId)?.num ?? 0;
            }

            return totalWeight;
        }

        private bool ItemIsEquipped(RomItem item) => GetEquippedItems().Select(x => x.guId).Contains(item.guId);

        private IEnumerable<NItem> GetEquippedItems() => _party.GetPlayer(0).equipments.ToArray().Where(x => x != null);

        private void ApplyEncumbermentVariableSettings()
        {
            var currentValue = _system.GetVariable(_weightSystem.SetVariableName);
            var random = new Random();
            double valueToSet;
            switch (_weightSystem.SetVariableOption.FromInt())
            {
                case WeightSettingsChunk.VariableConfigOptions.Add:
                    valueToSet = currentValue + (double)_weightSystem.SetVariableValue;
                    break;
                
                case WeightSettingsChunk.VariableConfigOptions.Subtract:
                    valueToSet = currentValue - (double)_weightSystem.SetVariableValue;
                    break;
                
                case WeightSettingsChunk.VariableConfigOptions.Multiply:
                    valueToSet = currentValue - (double)_weightSystem.SetVariableValue;
                    break;
                
                case WeightSettingsChunk.VariableConfigOptions.Divide:
                    if (_weightSystem.SetVariableValue == 0)
                    {
                        _helper.PushLog("Cannot divide by 0");
                        valueToSet = 0;
                        break;
                    }
                    valueToSet = currentValue / (double)_weightSystem.SetVariableValue;
                    break;
                
                case WeightSettingsChunk.VariableConfigOptions.AddRandomNumber:
                    var randomNumber = random.Next(0, (int)_weightSystem.SetVariableValue);
                    valueToSet = currentValue + randomNumber;
                    break;
                
                case WeightSettingsChunk.VariableConfigOptions.OverwriteWithValue:
                    valueToSet = (double)_weightSystem.SetVariableValue;
                    break;
                
                case WeightSettingsChunk.VariableConfigOptions.OverwriteWithRandomNumber:
                    valueToSet = random.Next(0, (int)_weightSystem.SetVariableValue);
                    break;

                default:
                    _helper.PushLog("Cannot parse variable config option when apply encumberment",
                        "Weight System Plugin", DebugDialog.LogEntry.LogType.EVENT);
                    return;
            }

            _system.SetVariable(_weightSystem.SetVariableName, valueToSet);
        }
    }
}