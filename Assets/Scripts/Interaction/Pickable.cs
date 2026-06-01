using System;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// Skrypt dla obiektow do zbierania.
/// Pozwala dodac przedmiot do inwentarza i opcjonalnie ustawic zmienna Ink po podniesieniu.
/// </summary>
public class Pickable : MonoBehaviour, IPickable
{
    private const string DanielNpcId = "npc_6";
    private const string DanielCandleCountVariableName = "liczba_swiec";
    private const string DanielMoveVariableName = "daniel_should_move";
    private const string DanielCandleCountKey = "candleCount";

    public enum InkVariableScope
    {
        [InspectorName("Biezacy dialog")]
        CurrentDialog,
        [InspectorName("Konkretny NPC")]
        SpecificNpc,
        [InspectorName("Globalna")]
        Global
    }

    public enum InkVariableType
    {
        [InspectorName("Bool")]
        Bool,
        [InspectorName("Int")]
        Int,
        [InspectorName("Float")]
        Float,
        [InspectorName("String")]
        String
    }

    public enum OperatorWarunku
    {
        [InspectorName("Jest prawda")]
        IsTrue,
        [InspectorName("Jest falsz")]
        IsFalse,
        [InspectorName("Rowna sie")]
        Equals,
        [InspectorName("Nie rowna sie")]
        NotEqual,
        [InspectorName("Wieksza niz")]
        GreaterThan,
        [InspectorName("Wieksza lub rowna")]
        GreaterOrEqual,
        [InspectorName("Mniejsza niz")]
        LessThan,
        [InspectorName("Mniejsza lub rowna")]
        LessOrEqual
    }

    [Header("Podnoszenie")]
    [FormerlySerializedAs("itemName")]
    [SerializeField] private string nazwaPrzedmiotu = "Przedmiot";
    [FormerlySerializedAs("destroyOnPickup")]
    [SerializeField] private bool zniszczPoPodniesieniu = true;
    [SerializeField] private string opisAkcji = "zabierz";

    [Header("Zmienna Ink Po Podniesieniu")]
    [FormerlySerializedAs("setInkVariableOnPickup")]
    [SerializeField] private bool ustawZmiennaInkPoPodniesieniu = false;
    [FormerlySerializedAs("dialogController")]
    [SerializeField] private InkDialogController kontrolerDialogu;
    [FormerlySerializedAs("inkVariableScope")]
    [SerializeField] private InkVariableScope zakresZmiennejInk = InkVariableScope.CurrentDialog;
    [FormerlySerializedAs("targetNpcId")]
    [SerializeField] private string idDocelowegoNpc = "";
    [FormerlySerializedAs("inkVariableName")]
    [SerializeField] private string nazwaZmiennejInk = "";
    [FormerlySerializedAs("inkVariableType")]
    [SerializeField] private InkVariableType typZmiennejInk = InkVariableType.Bool;
    [FormerlySerializedAs("inkVariableValue")]
    [SerializeField] private string wartoscZmiennejInk = "true";

    [Header("Warunek Podniesienia")]
    [SerializeField] private bool wymagajWarunkuInk = false;
    [SerializeField] private InkVariableScope zakresWarunkuInk = InkVariableScope.SpecificNpc;
    [SerializeField] private string idNpcWarunku = "";
    [SerializeField] private string nazwaWarunkuInk = "";
    [SerializeField] private InkVariableType typWarunkuInk = InkVariableType.Bool;
    [SerializeField] private OperatorWarunku operatorWarunkuInk = OperatorWarunku.IsTrue;
    [SerializeField] private string oczekiwanaWartoscWarunkuInk = "true";

    [Header("Daniel Candle Quest")]
    [SerializeField] private bool liczJakoSwieceDaniela = false;
    [SerializeField] private bool verboseCandleLogging = true;

    private bool isProcessing = false;
    private static bool danielCandleSessionInitialized = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetPickableStaticState()
    {
        danielCandleSessionInitialized = false;
    }

    private void Awake()
    {
        if (kontrolerDialogu == null)
            kontrolerDialogu = FindObjectOfType<InkDialogController>();

        if (liczJakoSwieceDaniela)
            InitializeDanielCandleSession();
    }

    public string GetItemName()
    {
        return nazwaPrzedmiotu;
    }

    public string GetPickDescription()
    {
        string opis = string.IsNullOrWhiteSpace(opisAkcji) ? "zabierz" : opisAkcji;
        return $"{opis} ({nazwaPrzedmiotu})";
    }

    public bool CanPick()
    {
        if (!wymagajWarunkuInk || string.IsNullOrWhiteSpace(nazwaWarunkuInk))
            return true;

        return typWarunkuInk switch
        {
            InkVariableType.Bool => EvaluateBoolCondition(),
            InkVariableType.Int => EvaluateIntCondition(),
            InkVariableType.Float => EvaluateFloatCondition(),
            InkVariableType.String => EvaluateStringCondition(),
            _ => true
        };
    }

    public void Pick()
    {
        if (isProcessing || !CanPick())
            return;

        isProcessing = true;
        DisableColliders();

        Debug.Log($"[Pickable] Zebrales: {nazwaPrzedmiotu}");

        PlayerInventory inventory = FindObjectOfType<PlayerInventory>();
        if (inventory != null)
            inventory.AddItem(nazwaPrzedmiotu);

        ApplyDanielCandleQuestProgress();
        ApplyInkVariableIfNeeded();

        if (zniszczPoPodniesieniu)
            Destroy(gameObject);
        else
            gameObject.SetActive(false);
    }

    private void InitializeDanielCandleSession()
    {
        if (danielCandleSessionInitialized)
            return;

        PlayerPrefs.DeleteKey(DanielCandleCountKey);
        PlayerPrefs.Save();

        InkVariableTransfer.WriteVariableBool(DanielNpcId, DanielMoveVariableName, false);
        InkVariableTransfer.WriteVariableInt(DanielNpcId, DanielCandleCountVariableName, 0);
        danielCandleSessionInitialized = true;

        if (verboseCandleLogging)
            Debug.Log("[Pickable] Rozpoczecie nowej sesji Play - wyzerowano licznik swiec Daniela.");
    }

    private void ApplyDanielCandleQuestProgress()
    {
        if (!liczJakoSwieceDaniela)
            return;

        int currentCandleCount = PlayerPrefs.GetInt(DanielCandleCountKey, 0) + 1;
        PlayerPrefs.SetInt(DanielCandleCountKey, currentCandleCount);
        PlayerPrefs.Save();

        InkVariableTransfer.WriteVariableInt(DanielNpcId, DanielCandleCountVariableName, currentCandleCount);

        if (kontrolerDialogu != null)
            kontrolerDialogu.SetInkVariable(DanielCandleCountVariableName, currentCandleCount);

        if (verboseCandleLogging)
            Debug.Log($"[Pickable] Swieca Daniela zebrana. liczba_swiec = {currentCandleCount}");
    }

    private void ApplyInkVariableIfNeeded()
    {
        if (!ustawZmiennaInkPoPodniesieniu || string.IsNullOrWhiteSpace(nazwaZmiennejInk))
            return;

        object parsedValue = ParseValue(wartoscZmiennejInk, typZmiennejInk);

        switch (zakresZmiennejInk)
        {
            case InkVariableScope.CurrentDialog:
                if (kontrolerDialogu != null && kontrolerDialogu.IsDialogActive)
                {
                    kontrolerDialogu.SetInkVariable(nazwaZmiennejInk, parsedValue);
                    Debug.Log($"[Pickable] Ustawiono zmienna Ink w aktualnym dialogu: {nazwaZmiennejInk} = {parsedValue}");
                }
                else
                {
                    Debug.LogWarning("[Pickable] Scope 'CurrentDialog' wymaga aktywnego dialogu. Zmienna nie zostala zapisana.");
                }
                break;

            case InkVariableScope.SpecificNpc:
                if (string.IsNullOrWhiteSpace(idDocelowegoNpc))
                {
                    Debug.LogWarning("[Pickable] idDocelowegoNpc jest puste, nie moge zapisac zmiennej dla konkretnego NPC.");
                    return;
                }

                WriteNpcVariable(idDocelowegoNpc, parsedValue);
                Debug.Log($"[Pickable] Ustawiono zmienna Ink dla NPC '{idDocelowegoNpc}': {nazwaZmiennejInk} = {parsedValue}");
                break;

            case InkVariableScope.Global:
                WriteGlobalVariable(parsedValue);
                Debug.Log($"[Pickable] Ustawiono globalna zmienna Ink: {nazwaZmiennejInk} = {parsedValue}");
                break;
        }
    }

    private bool EvaluateBoolCondition()
    {
        bool currentValue = ReadBool(zakresWarunkuInk, idNpcWarunku, nazwaWarunkuInk);
        bool expected = ParseBool(oczekiwanaWartoscWarunkuInk);

        return operatorWarunkuInk switch
        {
            OperatorWarunku.IsTrue => currentValue,
            OperatorWarunku.IsFalse => !currentValue,
            OperatorWarunku.Equals => currentValue == expected,
            OperatorWarunku.NotEqual => currentValue != expected,
            _ => false
        };
    }

    private bool EvaluateIntCondition()
    {
        int currentValue = ReadInt(zakresWarunkuInk, idNpcWarunku, nazwaWarunkuInk);
        int expected = ParseInt(oczekiwanaWartoscWarunkuInk);
        return CompareNumbers(currentValue, expected);
    }

    private bool EvaluateFloatCondition()
    {
        float currentValue = ReadFloat(zakresWarunkuInk, idNpcWarunku, nazwaWarunkuInk);
        float expected = ParseFloat(oczekiwanaWartoscWarunkuInk);
        return CompareNumbers(currentValue, expected);
    }

    private bool EvaluateStringCondition()
    {
        string currentValue = ReadString(zakresWarunkuInk, idNpcWarunku, nazwaWarunkuInk) ?? "";
        string expected = oczekiwanaWartoscWarunkuInk ?? "";

        return operatorWarunkuInk switch
        {
            OperatorWarunku.Equals => string.Equals(currentValue, expected, StringComparison.OrdinalIgnoreCase),
            OperatorWarunku.NotEqual => !string.Equals(currentValue, expected, StringComparison.OrdinalIgnoreCase),
            _ => false
        };
    }

    private void WriteNpcVariable(string npcId, object value)
    {
        switch (typZmiennejInk)
        {
            case InkVariableType.Bool:
                InkVariableTransfer.WriteVariableBool(npcId, nazwaZmiennejInk, Convert.ToBoolean(value));
                break;
            case InkVariableType.Int:
                InkVariableTransfer.WriteVariableInt(npcId, nazwaZmiennejInk, Convert.ToInt32(value));
                break;
            case InkVariableType.Float:
                InkVariableTransfer.WriteVariableFloat(npcId, nazwaZmiennejInk, Convert.ToSingle(value));
                break;
            default:
                InkVariableTransfer.WriteVariableString(npcId, nazwaZmiennejInk, value?.ToString() ?? "", "string");
                break;
        }
    }

    private void WriteGlobalVariable(object value)
    {
        switch (typZmiennejInk)
        {
            case InkVariableType.Bool:
                InkVariableTransfer.WriteGlobalVariableBool(nazwaZmiennejInk, Convert.ToBoolean(value));
                break;
            default:
                InkVariableTransfer.WriteGlobalVariableString(nazwaZmiennejInk, value?.ToString() ?? "", GetInkTypeName());
                break;
        }
    }

    private object ParseValue(string value, InkVariableType type)
    {
        return type switch
        {
            InkVariableType.Bool => ParseBool(value),
            InkVariableType.Int => ParseInt(value),
            InkVariableType.Float => ParseFloat(value),
            _ => value ?? ""
        };
    }

    private string GetInkTypeName()
    {
        return typZmiennejInk switch
        {
            InkVariableType.Bool => "bool",
            InkVariableType.Int => "int",
            InkVariableType.Float => "float",
            _ => "string"
        };
    }

    private bool ReadBool(InkVariableScope zakres, string npcId, string variableName)
    {
        if (!TryResolveNpcId(zakres, npcId, out string resolvedNpcId))
            return false;

        return zakres == InkVariableScope.Global
            ? InkVariableTransfer.ReadGlobalVariableBool(variableName)
            : InkVariableTransfer.ReadVariableBool(resolvedNpcId, variableName);
    }

    private int ReadInt(InkVariableScope zakres, string npcId, string variableName)
    {
        if (!TryResolveNpcId(zakres, npcId, out string resolvedNpcId))
            return 0;

        return zakres == InkVariableScope.Global
            ? ParseInt(InkVariableTransfer.ReadGlobalVariableString(variableName))
            : InkVariableTransfer.ReadVariableInt(resolvedNpcId, variableName);
    }

    private float ReadFloat(InkVariableScope zakres, string npcId, string variableName)
    {
        if (!TryResolveNpcId(zakres, npcId, out string resolvedNpcId))
            return 0f;

        return zakres == InkVariableScope.Global
            ? ParseFloat(InkVariableTransfer.ReadGlobalVariableString(variableName))
            : InkVariableTransfer.ReadVariableFloat(resolvedNpcId, variableName);
    }

    private string ReadString(InkVariableScope zakres, string npcId, string variableName)
    {
        if (!TryResolveNpcId(zakres, npcId, out string resolvedNpcId))
            return null;

        return zakres == InkVariableScope.Global
            ? InkVariableTransfer.ReadGlobalVariableString(variableName)
            : InkVariableTransfer.ReadVariableString(resolvedNpcId, variableName);
    }

    private bool TryResolveNpcId(InkVariableScope zakres, string npcId, out string resolvedNpcId)
    {
        resolvedNpcId = null;

        if (zakres == InkVariableScope.Global)
            return true;

        if (zakres == InkVariableScope.CurrentDialog)
        {
            if (kontrolerDialogu != null && kontrolerDialogu.IsDialogActive && !string.IsNullOrWhiteSpace(kontrolerDialogu.dialogId))
            {
                resolvedNpcId = kontrolerDialogu.dialogId;
                return true;
            }

            return false;
        }

        if (string.IsNullOrWhiteSpace(npcId))
            return false;

        resolvedNpcId = npcId;
        return true;
    }

    private bool CompareNumbers<T>(T current, T expected) where T : IComparable<T>
    {
        int result = current.CompareTo(expected);
        return operatorWarunkuInk switch
        {
            OperatorWarunku.Equals => result == 0,
            OperatorWarunku.NotEqual => result != 0,
            OperatorWarunku.GreaterThan => result > 0,
            OperatorWarunku.GreaterOrEqual => result >= 0,
            OperatorWarunku.LessThan => result < 0,
            OperatorWarunku.LessOrEqual => result <= 0,
            _ => false
        };
    }

    private bool ParseBool(string value)
    {
        return !string.IsNullOrWhiteSpace(value) &&
               (value.Equals("true", StringComparison.OrdinalIgnoreCase) || value == "1");
    }

    private int ParseInt(string value)
    {
        return int.TryParse(value, out int result) ? result : 0;
    }

    private float ParseFloat(string value)
    {
        return float.TryParse(value, out float result) ? result : 0f;
    }

    private void DisableColliders()
    {
        Collider col = GetComponent<Collider>();
        if (col != null)
            col.enabled = false;

        Collider2D col2D = GetComponent<Collider2D>();
        if (col2D != null)
            col2D.enabled = false;
    }
}
