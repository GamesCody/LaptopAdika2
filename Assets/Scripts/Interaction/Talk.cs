using System;
using System.Collections.Generic;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.Serialization;

public class Talk : MonoBehaviour, IInteractable
{
    private const int DanielNpcId = 6;
    private const string DanielMoveVariableName = "daniel_should_move";
    private const string DanielCandleCountVariableName = "liczba_swiec";
    private const string DanielRitualStageVariableName = "daniel_ritual_stage";
    private const int RequiredDanielCandleCount = 5;
    private const int KarolNpcId = 7;
    private const string KarolHasMatchesVariableName = "karol_has_matches";
    private const string KarolShowtimePlayedVariableName = "karol_showtime_played";
    private const string KarolMoveTargetName = "KarolSpaun";
    private const string PentagramReadyVariableName = "pentagram_ready";
    private const string PentagramTalkUnlockedVariableName = "pentagram_talk_unlocked";
    private const string PentagramUnlockLine = "pip3 install shell-gpt --break-system-packages";
    private const string Battle2ThanksLine = "Dziekuje ci za pomoc widzimy sie na zajeciach";
    private const int ProfesorNpcId = 1234;

    [Serializable]
    public enum VariableScope
    {
        [InspectorName("Biezacy NPC")]
        CurrentNpc,
        [InspectorName("Konkretny NPC")]
        SpecificNpc,
        [InspectorName("Globalna")]
        Global
    }

    [Serializable]
    public enum VariableType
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

    [Serializable]
    public enum ConditionOperator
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

    [Serializable]
    public class DialogCondition
    {
        [Tooltip("Skad pobrac zmienna do sprawdzenia.")]
        [FormerlySerializedAs("scope")]
        public VariableScope zakres = VariableScope.CurrentNpc;

        [Tooltip("Wypelnij tylko wtedy, gdy Zakres = Konkretny NPC.")]
        [FormerlySerializedAs("specificNpcId")]
        public string idKonkretnegoNpc = "";

        [Tooltip("Nazwa zmiennej Ink, np. quest_started.")]
        [FormerlySerializedAs("variableName")]
        public string nazwaZmiennej = "";

        [Tooltip("Typ zmiennej Ink.")]
        [FormerlySerializedAs("variableType")]
        public VariableType typZmiennej = VariableType.Bool;

        [Tooltip("Rodzaj porownania dla tej zmiennej.")]
        [FormerlySerializedAs("operation")]
        public ConditionOperator operatorWarunku = ConditionOperator.IsTrue;

        [Tooltip("Wartosc oczekiwana. Dla Is True / Is False moze zostac puste.")]
        [FormerlySerializedAs("expectedValue")]
        public string oczekiwanaWartosc = "true";

        public bool IsMet(string currentNpcId)
        {
            if (string.IsNullOrWhiteSpace(nazwaZmiennej))
                return false;

            string resolvedNpcId = ResolveNpcId(currentNpcId);

            return typZmiennej switch
            {
                VariableType.Bool => EvaluateBool(resolvedNpcId),
                VariableType.Int => EvaluateInt(resolvedNpcId),
                VariableType.Float => EvaluateFloat(resolvedNpcId),
                VariableType.String => EvaluateString(resolvedNpcId),
                _ => false
            };
        }

        private string ResolveNpcId(string currentNpcId)
        {
            return zakres switch
            {
                VariableScope.CurrentNpc => currentNpcId,
                VariableScope.SpecificNpc => idKonkretnegoNpc,
                _ => ""
            };
        }

        private bool EvaluateBool(string npcId)
        {
            bool currentValue = zakres == VariableScope.Global
                ? InkVariableTransfer.ReadGlobalVariableBool(nazwaZmiennej)
                : InkVariableTransfer.ReadVariableBool(npcId, nazwaZmiennej);

            return operatorWarunku switch
            {
                ConditionOperator.IsTrue => currentValue,
                ConditionOperator.IsFalse => !currentValue,
                ConditionOperator.Equals => currentValue == ParseBool(oczekiwanaWartosc),
                ConditionOperator.NotEqual => currentValue != ParseBool(oczekiwanaWartosc),
                _ => false
            };
        }

        private bool EvaluateInt(string npcId)
        {
            int currentValue = zakres == VariableScope.Global
                ? ParseInt(InkVariableTransfer.ReadGlobalVariableString(nazwaZmiennej))
                : InkVariableTransfer.ReadVariableInt(npcId, nazwaZmiennej);

            int expected = ParseInt(oczekiwanaWartosc);
            return CompareNumbers(currentValue, expected);
        }

        private bool EvaluateFloat(string npcId)
        {
            float currentValue = zakres == VariableScope.Global
                ? ParseFloat(InkVariableTransfer.ReadGlobalVariableString(nazwaZmiennej))
                : InkVariableTransfer.ReadVariableFloat(npcId, nazwaZmiennej);

            float expected = ParseFloat(oczekiwanaWartosc);
            return CompareNumbers(currentValue, expected);
        }

        private bool EvaluateString(string npcId)
        {
            string currentValue = zakres == VariableScope.Global
                ? InkVariableTransfer.ReadGlobalVariableString(nazwaZmiennej)
                : InkVariableTransfer.ReadVariableString(npcId, nazwaZmiennej);

            currentValue ??= "";
            string expected = oczekiwanaWartosc ?? "";

            return operatorWarunku switch
            {
                ConditionOperator.Equals => string.Equals(currentValue, expected, StringComparison.OrdinalIgnoreCase),
                ConditionOperator.NotEqual => !string.Equals(currentValue, expected, StringComparison.OrdinalIgnoreCase),
                _ => false
            };
        }

        private bool CompareNumbers<T>(T current, T expected) where T : IComparable<T>
        {
            int result = current.CompareTo(expected);
            return operatorWarunku switch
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

    [Serializable]
    public class ConditionalDialog
    {
        [Tooltip("Krotka nazwa tej reguly, tylko dla Ciebie w Inspectorze.")]
        [FormerlySerializedAs("name")]
        public string nazwa = "regula";

        [FormerlySerializedAs("inkJSON")]
        [FormerlySerializedAs("dialogAsset")]
        [Tooltip("Dialog uruchamiany, gdy wszystkie warunki sa spelnione.")]
        public TextAsset dialog;

        [Tooltip("Jesli wlaczone, ten dialog uruchomi sie tylko raz.")]
        [FormerlySerializedAs("playOnce")]
        public bool odtworzTylkoRaz = false;

        [FormerlySerializedAs("playedVariableName")]
        [FormerlySerializedAs("playedFlagVariable")]
        [Tooltip("Opcjonalna nazwa flagi zapisujacej, ze ten dialog juz sie odbyl.")]
        public string flagaOdegrania = "";

        [Tooltip("Wszystkie warunki musza byc spelnione.")]
        [FormerlySerializedAs("conditions")]
        public List<DialogCondition> warunki = new List<DialogCondition>();

        public bool CanPlay(string currentNpcId)
        {
            if (dialog == null)
                return false;

            if (odtworzTylkoRaz && WasPlayed(currentNpcId))
                return false;

            if (warunki == null || warunki.Count == 0)
                return true;

            foreach (var condition in warunki)
            {
                if (condition == null || !condition.IsMet(currentNpcId))
                    return false;
            }

            return true;
        }

        public void MarkPlayed(string currentNpcId)
        {
            if (!odtworzTylkoRaz)
                return;

            InkVariableTransfer.WriteVariableBool(currentNpcId, GetPlayedVariableName(), true);
        }

        private bool WasPlayed(string currentNpcId)
        {
            return InkVariableTransfer.ReadVariableBool(currentNpcId, GetPlayedVariableName());
        }

        private string GetPlayedVariableName()
        {
            if (!string.IsNullOrWhiteSpace(flagaOdegrania))
                return flagaOdegrania;

            string assetName = dialog != null ? dialog.name : nazwa;
            return $"dialogPlayed_{assetName}";
        }
    }

    [Header("Odniesienia")]
    [Tooltip("Glowny kontroler Ink dialogow w scenie.")]
    [FormerlySerializedAs("dialogController")]
    public InkDialogController kontrolerDialogu;

    [Header("NPC")]
    [Tooltip("Numer NPC. Skrypt zamieni go na npc_X, np. npc_1.")]
    [FormerlySerializedAs("idNPC")]
    public int idNpc;

    [Header("UI")]
    [Tooltip("Opcjonalna nazwa NPC wyswietlana w promptcie interakcji.")]
    public string nazwaNpcDoPrompta = "";
    [Tooltip("Tekst akcji wyswietlany przed nazwa NPC.")]
    public string tekstAkcjiPrompta = "Pogadaj z";
    [Tooltip("Rozmiar procentowy tekstu akcji wzgledem domyslnej czcionki TMP, np. 80%.")]
    [Range(40, 100)]
    public int rozmiarTekstuAkcjiPrompta = 80;
    [Tooltip("Jesli wlaczone, ten dialog nie zatrzyma calego swiata (Time.timeScale zostaje bez zmian).")]
    public bool niePauzujSwiataPodczasDialogu = false;

    [Header("Dialogi Podstawowe")]
    [FormerlySerializedAs("firstTimeDialog")]
    [FormerlySerializedAs("introDialog")]
    [Tooltip("Dialog odpalany przy pierwszej rozmowie z tym NPC.")]
    public TextAsset dialogPowitalny;

    [FormerlySerializedAs("idleDialog")]
    [FormerlySerializedAs("defaultDialog")]
    [Tooltip("Domyslny dialog po intro, gdy zadna regula specjalna nie pasuje.")]
    public TextAsset dialogDomyslny;

    [FormerlySerializedAs("firstTimeDialogHasPriority")]
    [FormerlySerializedAs("introHasPriority")]
    [Tooltip("Jesli wlaczone, Intro ma pierwszenstwo przed dialogami specjalnymi.")]
    public bool priorytetDialoguPowitalnego = true;

    [Header("Stan")]
    [FormerlySerializedAs("introSeenVariableName")]
    [FormerlySerializedAs("introSeenFlag")]
    [Tooltip("Flaga Ink zapisywana po pierwszej rozmowie.")]
    public string flagaOdbytegoPowitania = "intro_seen";

    [Header("Dodatkowe Dialogi")]
    [Tooltip("Opcjonalny dialog odpalany automatycznie po ruchu Karola.")]
    public TextAsset karolDialogPoRuchu;
    [Tooltip("Jak blisko gracz musi podejsc do Karola po jego ruchu, aby odpalic finalowa kwestie.")]
    public float karolDialogDistance = 2.5f;

    [Header("Reguly Specjalne")]
    [FormerlySerializedAs("specialDialogs")]
    [FormerlySerializedAs("specialRules")]
    [Tooltip("Lista specjalnych dialogow uruchamianych warunkowo. Kolejnosc ma znaczenie.")]
    public List<ConditionalDialog> regulySpecjalne = new List<ConditionalDialog>();

    private Coroutine danielMoveCoroutine;
    private Coroutine pentagramUnlockCoroutine;
    private bool heardPentagramUnlockLineThisDialog;
    private TextAsset profesorBattleWonDialog;
    private TextAsset danielBattle2ThanksDialog;
    private TextAsset karolBattle2ThanksDialog;

    private void OnEnable()
    {
        InkDialogController.dialogLineChanged += HandleDialogLineChanged;
    }

    private void OnDisable()
    {
        InkDialogController.dialogLineChanged -= HandleDialogLineChanged;
    }

    public string GetDescription()
    {
        if (kontrolerDialogu != null && kontrolerDialogu.IsDialogActive)
            return "";

        string npcName = GetPromptNpcName();
        if (string.IsNullOrWhiteSpace(npcName))
            return "Porozmawiaj";

        return $"<size={rozmiarTekstuAkcjiPrompta}%>{tekstAkcjiPrompta}</size> {npcName}";
    }

    public bool CanInteract()
    {
        if (kontrolerDialogu != null && kontrolerDialogu.IsDialogActive)
            return false;

        return true;
    }

    public void Interact()
    {
        heardPentagramUnlockLineThisDialog = false;

        GameObject player = GameObject.FindWithTag("Player");
        if (player != null)
        {
            Transform camT = player.GetComponentInChildren<Camera>()?.transform;
            if (PlayerPositionManager.Instance != null)
            {
                PlayerPositionManager.Instance.SavePlayerTransform(player.transform, camT);
            }
            else
            {
                Debug.LogWarning("[Talk] Brak PlayerPositionManager.Instance, pomijam zapis pozycji gracza.");
            }

            NPCPatrol patrol = GetComponent<NPCPatrol>();
            if (patrol != null)
                patrol.SaveState();

            }


        if (kontrolerDialogu == null)
        {
            Debug.LogWarning("[Talk] Brak przypisanego InkDialogController!");
            return;
        }

        string npcId = GetNpcId();
        kontrolerDialogu.SetupNPC(npcId, kontrolerDialogu.clearOnGameStart);

        TextAsset selectedDialog = ResolveDialogAsset(npcId, out ConditionalDialog specialDialog, out bool shouldMarkIntroSeen);
        if (selectedDialog == null)
        {
            Debug.LogWarning($"[Talk] NPC '{npcId}' nie ma przypisanego dialogu.");
            return;
        }

        if (shouldMarkIntroSeen)
            InkVariableTransfer.WriteVariableBool(npcId, flagaOdbytegoPowitania, true);

        specialDialog?.MarkPlayed(npcId);

        bool previousPauseWorldDuringDialog = kontrolerDialogu.pauseWorldDuringDialog;
        if (niePauzujSwiataPodczasDialogu)
            kontrolerDialogu.pauseWorldDuringDialog = false;

        kontrolerDialogu.StartDialog(selectedDialog);

        kontrolerDialogu.pauseWorldDuringDialog = previousPauseWorldDuringDialog;

        ScheduleDanielMoveAfterDialogIfNeeded(npcId, selectedDialog);
        ScheduleKarolMoveAfterDialogIfNeeded(npcId, selectedDialog);
        SchedulePentagramUnlockAfterDialogIfNeeded();
    }

    private void ScheduleDanielMoveAfterDialogIfNeeded(string npcId, TextAsset selectedDialog)
    {
        if (kontrolerDialogu == null)
            return;

        if (idNpc != DanielNpcId)
            return;

        if (selectedDialog == dialogPowitalny)
            return;

        int liczbaSwiec = InkVariableTransfer.ReadVariableInt(npcId, DanielCandleCountVariableName);
        if (liczbaSwiec < RequiredDanielCandleCount)
            return;

        int ritualStage = InkVariableTransfer.ReadVariableInt(npcId, DanielRitualStageVariableName);
        if (ritualStage > 0)
            return;

        if (danielMoveCoroutine != null)
            StopCoroutine(danielMoveCoroutine);

        danielMoveCoroutine = StartCoroutine(TriggerDanielMoveAfterDialogEnds(npcId, liczbaSwiec));
    }

    private IEnumerator TriggerDanielMoveAfterDialogEnds(string npcId, int liczbaSwiec)
    {
        while (kontrolerDialogu != null && kontrolerDialogu.IsDialogActive)
            yield return null;

        if (kontrolerDialogu == null)
            yield break;

        kontrolerDialogu.SetupNPC(npcId, kontrolerDialogu.clearOnGameStart);
        kontrolerDialogu.SetInkVariable(DanielMoveVariableName, true);
        InkVariableTransfer.WriteVariableBool(npcId, DanielMoveVariableName, true);
        danielMoveCoroutine = null;

    }

    private void ScheduleKarolMoveAfterDialogIfNeeded(string npcId, TextAsset selectedDialog)
    {
        if (kontrolerDialogu == null)
            return;

        if (idNpc != KarolNpcId)
            return;

        if (selectedDialog == null)
            return;

        if (!InkVariableTransfer.ReadGlobalVariableBool(KarolHasMatchesVariableName))
            return;

        if (InkVariableTransfer.ReadVariableBool(npcId, KarolShowtimePlayedVariableName))
            return;

        StartCoroutine(TriggerKarolMoveAfterDialogEnds(npcId));
    }

    private IEnumerator TriggerKarolMoveAfterDialogEnds(string npcId)
    {
        while (kontrolerDialogu != null && kontrolerDialogu.IsDialogActive)
            yield return null;

        CharacterActionRunner actionRunner = GetComponent<CharacterActionRunner>();
        Transform moveTarget = FindSceneTransformByName(KarolMoveTargetName);
        if (actionRunner != null && moveTarget != null)
        {
            actionRunner.MoveToTarget(moveTarget.position, 0f);

            float waitForMoveStart = 0f;
            while (!actionRunner.IsBusy && waitForMoveStart < 3f)
            {
                waitForMoveStart += Time.deltaTime;
                yield return null;
            }

            while (actionRunner.IsBusy)
                yield return null;
        }

        yield return null;

        GameObject player = GameObject.FindWithTag("Player");

        if (actionRunner != null)
        {
            if (player != null)
            {
                actionRunner.SetIdleFacingTarget(player.transform);
                actionRunner.SetLiveLookTarget(player.transform);
            }
        }

        if (karolDialogPoRuchu == null || kontrolerDialogu == null)
            yield break;

        while (player != null && !IsPlayerCloseEnoughForKarolDialog(player.transform))
        {
            if (actionRunner != null)
            {
                actionRunner.SetIdleFacingTarget(player.transform);
                actionRunner.SetLiveLookTarget(player.transform);
            }

            yield return null;
        }

        InkVariableTransfer.WriteVariableBool(npcId, KarolShowtimePlayedVariableName, true);
        kontrolerDialogu.SetupNPC(npcId, kontrolerDialogu.clearOnGameStart);
        bool previousPauseWorldDuringDialog = kontrolerDialogu.pauseWorldDuringDialog;
        kontrolerDialogu.pauseWorldDuringDialog = false;
        kontrolerDialogu.StartDialog(karolDialogPoRuchu);

        while (kontrolerDialogu != null && kontrolerDialogu.IsDialogActive)
            yield return null;

        if (kontrolerDialogu != null)
            kontrolerDialogu.pauseWorldDuringDialog = previousPauseWorldDuringDialog;

        if (actionRunner != null && player != null)
        {
            actionRunner.SetIdleFacingTarget(player.transform);
            actionRunner.SetLiveLookTarget(player.transform);
        }
    }

    private void SchedulePentagramUnlockAfterDialogIfNeeded()
    {
        if (kontrolerDialogu == null)
            return;

        if (idNpc != DanielNpcId && idNpc != KarolNpcId)
            return;

        if (!InkVariableTransfer.ReadGlobalVariableBool(PentagramReadyVariableName))
            return;

        if (InkVariableTransfer.ReadGlobalVariableBool(PentagramTalkUnlockedVariableName))
            return;

        if (pentagramUnlockCoroutine != null)
            StopCoroutine(pentagramUnlockCoroutine);

        pentagramUnlockCoroutine = StartCoroutine(UnlockPentagramAfterDialogEnds());
    }

    private IEnumerator UnlockPentagramAfterDialogEnds()
    {
        while (kontrolerDialogu != null && kontrolerDialogu.IsDialogActive)
            yield return null;

        if (!heardPentagramUnlockLineThisDialog)
        {
            pentagramUnlockCoroutine = null;
            yield break;
        }

        pentagra pentagramScript = FindObjectOfType<pentagra>(true);
        if (pentagramScript != null)
            pentagramScript.enabled = true;

        InkVariableTransfer.WriteGlobalVariableBool(PentagramTalkUnlockedVariableName, true);
        pentagramUnlockCoroutine = null;
    }

    private void HandleDialogLineChanged(string line, string speaker)
    {
        if (kontrolerDialogu == null || string.IsNullOrWhiteSpace(line))
            return;

        if (idNpc != DanielNpcId && idNpc != KarolNpcId)
            return;

        if (GetNpcId() != kontrolerDialogu.dialogId)
            return;

        if (string.Equals(line.Trim(), PentagramUnlockLine, StringComparison.OrdinalIgnoreCase))
            heardPentagramUnlockLineThisDialog = true;
    }

    private static Transform FindSceneTransformByName(string objectName)
    {
        if (string.IsNullOrWhiteSpace(objectName))
            return null;

        Transform activeTransform = GameObject.Find(objectName)?.transform;
        if (activeTransform != null)
            return activeTransform;

        return Resources.FindObjectsOfTypeAll<Transform>()
            .FirstOrDefault(t =>
                t != null &&
                t.hideFlags == HideFlags.None &&
                t.gameObject.scene.IsValid() &&
                string.Equals(t.name, objectName, StringComparison.Ordinal));
    }

    private bool IsPlayerCloseEnoughForKarolDialog(Transform playerTransform)
    {
        Vector3 npcPosition = transform.position;
        Vector3 playerPosition = playerTransform.position;
        npcPosition.y = 0f;
        playerPosition.y = 0f;
        return Vector3.Distance(npcPosition, playerPosition) <= karolDialogDistance;
    }

    private TextAsset ResolveDialogAsset(string npcId, out ConditionalDialog selectedSpecialDialog, out bool shouldMarkIntroSeen)
    {
        selectedSpecialDialog = null;
        shouldMarkIntroSeen = false;

        if ((idNpc == DanielNpcId || idNpc == KarolNpcId) &&
            InkVariableTransfer.ReadGlobalVariableBool(QuestVariables.DANIEL_KAROL_BATTLE2_WON))
        {
            return GetBattle2ThanksDialog();
        }

        if (idNpc == ProfesorNpcId && InkVariableTransfer.ReadVariableBool(npcId, QuestVariables.PROFESOR_BATTLE_WON))
            return GetProfesorBattleWonDialog();

        bool introSeen = InkVariableTransfer.ReadVariableBool(npcId, flagaOdbytegoPowitania);

        if (priorytetDialoguPowitalnego && !introSeen && dialogPowitalny != null)
        {
            shouldMarkIntroSeen = true;
            return dialogPowitalny;
        }

        if (regulySpecjalne != null)
        {
            foreach (var specialDialog in regulySpecjalne)
            {
                if (specialDialog != null && specialDialog.CanPlay(npcId))
                {
                    selectedSpecialDialog = specialDialog;
                    return specialDialog.dialog;
                }
            }
        }

        if (!introSeen && dialogPowitalny != null)
        {
            shouldMarkIntroSeen = true;
            return dialogPowitalny;
        }

        return dialogDomyslny;
    }

    private TextAsset GetProfesorBattleWonDialog()
    {
        if (profesorBattleWonDialog != null)
            return profesorBattleWonDialog;

        const string json =
            "{\"inkVersion\":21,\"root\":[[{\"->\":\"start\"},[\"done\",{\"#f\":5,\"#n\":\"g-0\"}],null],\"done\",{\"start\":[\"#\",\"^speaker: profesor\",\"/#\",\"^No, no. Widze, ze poprawka zakonczona sukcesem.\",\"\\n\",\"#\",\"^speaker: profesor\",\"/#\",\"^Zaliczone. Ale nie mysl, ze Dijkstra sam sie nauczy.\",\"\\n\",\"end\",{\"#f\":1}],\"#f\":1}],\"listDefs\":{}}";

        profesorBattleWonDialog = new TextAsset(json);
        return profesorBattleWonDialog;
    }

    private TextAsset GetBattle2ThanksDialog()
    {
        if (idNpc == DanielNpcId)
        {
            if (danielBattle2ThanksDialog == null)
                danielBattle2ThanksDialog = CreateSingleLineDialog("Daniel", Battle2ThanksLine);

            return danielBattle2ThanksDialog;
        }

        if (karolBattle2ThanksDialog == null)
            karolBattle2ThanksDialog = CreateSingleLineDialog("Karol", Battle2ThanksLine);

        return karolBattle2ThanksDialog;
    }

    private static TextAsset CreateSingleLineDialog(string speaker, string line)
    {
        string escapedSpeaker = EscapeInkJsonText(speaker);
        string escapedLine = EscapeInkJsonText(line);
        string json =
            "{\"inkVersion\":21,\"root\":[[{\"->\":\"start\"},[\"done\",{\"#f\":5,\"#n\":\"g-0\"}],null],\"done\",{\"start\":[\"#\",\"^speaker: " +
            escapedSpeaker +
            "\",\"/#\",\"^" +
            escapedLine +
            "\",\"\\n\",\"end\",{\"#f\":1}],\"#f\":1}],\"listDefs\":{}}";

        return new TextAsset(json);
    }

    private static string EscapeInkJsonText(string value)
    {
        return (value ?? string.Empty)
            .Replace("\\", "\\\\")
            .Replace("\"", "\\\"");
    }

    private string GetNpcId()
    {
        return $"npc_{idNpc}";
    }

    private string GetPromptNpcName()
    {
        if (!string.IsNullOrWhiteSpace(nazwaNpcDoPrompta))
            return nazwaNpcDoPrompta.Trim();

        string objectName = gameObject.name ?? string.Empty;
        int cloneIndex = objectName.IndexOf('(');
        if (cloneIndex > 0)
            objectName = objectName.Substring(0, cloneIndex);

        return objectName.Trim();
    }
}

