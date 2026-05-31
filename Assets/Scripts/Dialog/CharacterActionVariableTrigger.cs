using System;
using System.Text.RegularExpressions;
using UnityEngine;

public class CharacterActionVariableTrigger : MonoBehaviour
{
    public enum VariableScope
    {
        CurrentDialog,
        SpecificNpc,
        Global
    }

    public enum VariableType
    {
        Bool,
        Int,
        Float,
        String
    }

    public enum ConditionOperator
    {
        IsTrue,
        IsFalse,
        Equals,
        NotEqual,
        GreaterThan,
        GreaterOrEqual,
        LessThan,
        LessOrEqual
    }

    [Header("Trigger")]
    [SerializeField] private CharacterActionSequence actionSequence;
    [SerializeField] private bool triggerOnce = true;
    [SerializeField] private bool triggerOnRisingEdgeOnly = true;
    [SerializeField] private float checkInterval = 0.2f;

    [Header("Ink Variable")]
    [SerializeField] private InkDialogController dialogController;
    [SerializeField] private VariableScope variableScope = VariableScope.CurrentDialog;
    [SerializeField] private string npcId = "";
    [SerializeField] private string variableName = "";
    [SerializeField] private VariableType variableType = VariableType.Bool;
    [SerializeField] private ConditionOperator conditionOperator = ConditionOperator.IsTrue;
    [SerializeField] private string expectedValue = "true";
    [SerializeField] private bool verboseLogging = true;

    private bool hasTriggered = false;
    private bool lastConditionState = false;
    private float elapsedSinceCheck = 0f;

    private void Start()
    {
        if (actionSequence == null)
            actionSequence = GetComponent<CharacterActionSequence>();

        if (dialogController == null)
            dialogController = FindObjectOfType<InkDialogController>();
    }

    private void Update()
    {
        elapsedSinceCheck += Time.deltaTime;
        if (elapsedSinceCheck < checkInterval)
            return;

        elapsedSinceCheck = 0f;
        bool isConditionMet = EvaluateCondition();

        if (verboseLogging)
        {
            Debug.Log($"[CharacterActionVariableTrigger] Check '{variableName}' for '{name}': met={isConditionMet}, scope={variableScope}, npc='{ResolveNpcId()}'");
        }

        if (!isConditionMet)
        {
            lastConditionState = false;
            return;
        }

        if (triggerOnce && hasTriggered)
            return;

        if (triggerOnRisingEdgeOnly && lastConditionState)
            return;

        lastConditionState = true;
        hasTriggered = true;

        if (actionSequence != null)
        {
            Debug.Log($"[CharacterActionVariableTrigger] Warunek spelniony dla '{variableName}'. Uruchamiam sekwencje '{actionSequence.name}'.");
            actionSequence.Play();
        }
        else
            Debug.LogWarning("[CharacterActionVariableTrigger] Brak przypisanej CharacterActionSequence.");
    }

    private bool EvaluateCondition()
    {
        if (string.IsNullOrWhiteSpace(variableName))
            return false;

        return variableType switch
        {
            VariableType.Bool => EvaluateBoolCondition(),
            VariableType.Int => EvaluateIntCondition(),
            VariableType.Float => EvaluateFloatCondition(),
            VariableType.String => EvaluateStringCondition(),
            _ => false
        };
    }

    private bool EvaluateBoolCondition()
    {
        bool currentValue = ReadBool();
        bool expected = ParseBool(expectedValue);

        if (verboseLogging)
            Debug.Log($"[CharacterActionVariableTrigger] Bool '{variableName}' current={currentValue}, expected={expected}");

        return conditionOperator switch
        {
            ConditionOperator.IsTrue => currentValue,
            ConditionOperator.IsFalse => !currentValue,
            ConditionOperator.Equals => currentValue == expected,
            ConditionOperator.NotEqual => currentValue != expected,
            _ => false
        };
    }

    private bool EvaluateIntCondition()
    {
        int currentValue = ReadInt();
        int expected = ParseInt(expectedValue);
        if (verboseLogging)
            Debug.Log($"[CharacterActionVariableTrigger] Int '{variableName}' current={currentValue}, expected={expected}");
        return CompareNumbers(currentValue, expected);
    }

    private bool EvaluateFloatCondition()
    {
        float currentValue = ReadFloat();
        float expected = ParseFloat(expectedValue);
        if (verboseLogging)
            Debug.Log($"[CharacterActionVariableTrigger] Float '{variableName}' current={currentValue}, expected={expected}");
        return CompareNumbers(currentValue, expected);
    }

    private bool EvaluateStringCondition()
    {
        string currentValue = ReadString() ?? "";
        string expected = expectedValue ?? "";

        if (verboseLogging)
            Debug.Log($"[CharacterActionVariableTrigger] String '{variableName}' current='{currentValue}', expected='{expected}'");

        return conditionOperator switch
        {
            ConditionOperator.Equals => string.Equals(currentValue, expected, StringComparison.OrdinalIgnoreCase),
            ConditionOperator.NotEqual => !string.Equals(currentValue, expected, StringComparison.OrdinalIgnoreCase),
            _ => false
        };
    }

    private bool ReadBool()
    {
        return variableScope == VariableScope.Global
            ? InkVariableTransfer.ReadGlobalVariableBool(variableName)
            : InkVariableTransfer.ReadVariableBool(ResolveNpcId(), variableName);
    }

    private int ReadInt()
    {
        return variableScope == VariableScope.Global
            ? ParseInt(InkVariableTransfer.ReadGlobalVariableString(variableName))
            : InkVariableTransfer.ReadVariableInt(ResolveNpcId(), variableName);
    }

    private float ReadFloat()
    {
        return variableScope == VariableScope.Global
            ? ParseFloat(InkVariableTransfer.ReadGlobalVariableString(variableName))
            : InkVariableTransfer.ReadVariableFloat(ResolveNpcId(), variableName);
    }

    private string ReadString()
    {
        return variableScope == VariableScope.Global
            ? InkVariableTransfer.ReadGlobalVariableString(variableName)
            : InkVariableTransfer.ReadVariableString(ResolveNpcId(), variableName);
    }

    private string ResolveNpcId()
    {
        if (variableScope == VariableScope.CurrentDialog && dialogController != null && !string.IsNullOrWhiteSpace(dialogController.dialogId))
            return dialogController.dialogId;

        return NormalizeNpcId(npcId);
    }

    private string NormalizeNpcId(string rawNpcId)
    {
        if (string.IsNullOrWhiteSpace(rawNpcId))
            return rawNpcId;

        string trimmed = rawNpcId.Trim();

        if (trimmed.StartsWith("npc_", StringComparison.OrdinalIgnoreCase))
            return $"npc_{trimmed.Substring(4).Trim()}";

        Match numberMatch = Regex.Match(trimmed, @"\d+");
        if (numberMatch.Success)
            return $"npc_{numberMatch.Value}";

        return trimmed;
    }

    private bool CompareNumbers<T>(T currentValue, T expected) where T : IComparable<T>
    {
        int result = currentValue.CompareTo(expected);
        return conditionOperator switch
        {
            ConditionOperator.Equals => result == 0,
            ConditionOperator.NotEqual => result != 0,
            ConditionOperator.GreaterThan => result > 0,
            ConditionOperator.GreaterOrEqual => result >= 0,
            ConditionOperator.LessThan => result < 0,
            ConditionOperator.LessOrEqual => result <= 0,
            _ => false
        };
    }

    private static bool ParseBool(string value)
    {
        return !string.IsNullOrWhiteSpace(value) &&
               (value.Equals("true", StringComparison.OrdinalIgnoreCase) || value == "1");
    }

    private static int ParseInt(string value)
    {
        return int.TryParse(value, out int result) ? result : 0;
    }

    private static float ParseFloat(string value)
    {
        return float.TryParse(value, out float result) ? result : 0f;
    }
}
