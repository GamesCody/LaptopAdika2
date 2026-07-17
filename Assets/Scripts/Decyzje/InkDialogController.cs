using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Ink.Runtime;
using UnityEngine.InputSystem;
using System;

public class InkDialogController : MonoBehaviour
{
    [SerializeField] private bool verboseLogging = false;

    private PlayerInteraction playerInteractionRef = null;

    // ===== EVENT SYSTEM =====
    public delegate void OnDialogLineChanged(string line, string speaker);
    public static event OnDialogLineChanged dialogLineChanged;

    public delegate void OnDialogStartedEvent();
    public static event OnDialogStartedEvent OnDialogStarted;

    public delegate void OnDialogEndedEvent();
    public static event OnDialogEndedEvent OnDialogEnded;

    // 🔥 GLOBALNA FLAGA
    public static bool IsAnyDialogActive = false;

    [Header("UI")]
    public GameObject panel;
    public TextMeshProUGUI textBox;
    public Button[] choiceButtons = new Button[4];
    public TextMeshProUGUI[] choiceLabels = new TextMeshProUGUI[4];

    [Header("Speaker UI")]
    public TextMeshProUGUI speakerNameText;

    [Header("Settings")]
    public float textSpeed = 0.03f;
    public float autoAdvanceDelay = 1.5f;
    public bool pauseWorldDuringDialog = true;

    // =========================================================
    // 🔥 NOWE: SYSTEM AUDIO (Dodane bez usuwania reszty)
    // =========================================================
    [Header("Audio System")]
    public AudioSource audioSource; // Przeciągnij tu AudioSource z inspektora

    [System.Serializable]
    public class DialogueAudioEntry
    {
        public string id;       // Np. "windows" (używane w tagu #audio:windows)
        public AudioClip clip;  // Plik dźwiękowy
    }
    public List<DialogueAudioEntry> audioClips = new List<DialogueAudioEntry>();
    // =========================================================

    [Header("Ink")]
    public TextAsset inkJSONAsset;

    private Story story;
    private Dictionary<string, object> pendingVariables = new Dictionary<string, object>();
    
    [System.Serializable]
    public class InkVariableEntry
    {
        public string name;
        public string type;
        public string value;
    }

    [System.Serializable]
    public class InkVariableCollection
    {
        public List<InkVariableEntry> variables = new List<InkVariableEntry>();
    }

    
    [Header("Dialog Identity")]
    public string dialogId = "defaultDialog";
    private  string PLAYER_PREFS_KEY => $"InkVariables_{dialogId}_v1";
    private  string GLOBAL_KEY = "InkVariables_global_v1";
    [System.Serializable]
    public class DefaultInkVariable
    {
        public string name;
        public string value;
    }

    [System.Serializable]
    public class SpeakerDefinition
    {
        public string id;          // np. "blacksmith"
        public string displayName; // np. "Kowal"
    }

    [Header("Defaults")]
    public List<DefaultInkVariable> defaultVariables = new List<DefaultInkVariable>();

    [Header("Speakers")]
    public List<SpeakerDefinition> speakers = new List<SpeakerDefinition>();

    private Dictionary<string, string> speakerMap;
    private string currentSpeaker = "";

    [Header("Persistence")]
    public bool clearSavedOnStart = true;
    [Header("Game Start")]
    public bool clearOnGameStart = true;
    private bool isTyping = false;
    private Coroutine typingCoroutine;
    private Coroutine autoAdvanceRoutine;
    private string lastLine = "";

    private bool prevCursorVisible = false;
    private CursorLockMode prevCursorLockState = CursorLockMode.None;
    private float prevTimeScale = 1f;
    private float prevFixedDeltaTime = 0.02f;
    private bool worldWasPausedForCurrentDialog = false;

    // GLOBALNA BLOKADA INTERAKCJI
    public bool IsDialogActive => panel != null && panel.activeSelf;

    // 🔥 Flaga statyczna - współdzielona przez wszystkie instancje skryptu
    private static bool _globalGameStarted = false;
    
    // 🔥 Flaga do śledzenia czy już robiliśmy reset dla tego NPC w tej sesji
    private static HashSet<string> _resetNPCsThisSession = new HashSet<string>();
    private const int MaxNpcResetRange = 200;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticStateForPlayMode()
    {
        IsAnyDialogActive = false;
        _globalGameStarted = false;
        _resetNPCsThisSession.Clear();
    }

    private void Log(string message)
    {
        if (verboseLogging)
            Debug.Log(message);
    }

    private void LogWarning(string message)
    {
        if (verboseLogging)
            Debug.LogWarning(message);
    }

    void Awake()
    {
        // 🔥 ZAWSZE odblokuj graczowi kontrolę gdy scena się załaduje
        GameObject player = GameObject.FindWithTag("Player");
        if (player != null)
        {
            if (player.TryGetComponent<PlayerMovement>(out var movement)) movement.enabled = true;
            if (player.TryGetComponent<CharacterController>(out var controller)) controller.enabled = true;
            if (player.TryGetComponent<PlayerInteraction>(out var pi)) pi.enabled = true;
        }
        
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
        
        // Czyścimy wszystko tylko raz na cały proces uruchomienia gry
        if (clearOnGameStart && !_globalGameStarted)
        {
            Log("[InkDialogController] Wykryto start gry. Czyszczenie wszystkich zapisanych stanów Ink...");
            
            // 1. Czyścimy zmienne globalne
            PlayerPrefs.DeleteKey(GLOBAL_KEY);

            // 2. Czyścimy konkretne ID tego obiektu
            PlayerPrefs.DeleteKey(PLAYER_PREFS_KEY);

            // 3. 🔥 CZYŚCIMY SZERSZY ZAKRES KLUCZY NPC (np. Grzegorz ma npc_99)
            for (int i = 1; i <= MaxNpcResetRange; i++)
            {
                PlayerPrefs.DeleteKey($"InkVariables_npc_{i}_v1");
            }
            
            PlayerPrefs.Save();
            _globalGameStarted = true; // Zaznaczamy, że reset już się odbył
            _resetNPCsThisSession.Clear(); // Resetujemy tracking NPCów
            
            // #TODO - look into pending Varaibles
            // Clear in-memory saved/pending variables
            inkVariables.Clear();
            pendingVariables.Clear();
        }
    }

    private Variables inkVariables = new Variables();
    void Start()
    {
        // Build speaker map
        BuildSpeakerMap();

        //Initaialize Ink Variables
        RefreshVariableKeys();
        inkVariables.Load();
        
        panel.SetActive(false);
        foreach (var btn in choiceButtons)
            btn.gameObject.SetActive(false);
    }


    private class Variables {
        private Dictionary<string, InkVariableEntry> _value;
        private string playerPrefsKey;
        private string globalKey;

        public Variables() {
            playerPrefsKey = "";
            globalKey = "";
            _value = new Dictionary<string, InkVariableEntry>();
        }

        public void SetKeys(string playerPrefsKey, string globalKey) {
            this.playerPrefsKey = playerPrefsKey;
            this.globalKey = globalKey;
        }

        public void Set(string key, InkVariableEntry value) {
            _value[key] = value;
        }
        public void Set(string key, object value) {
            if (string.IsNullOrEmpty(key)) return;

            var entry = new InkVariableEntry { name = key };

            (entry.type, entry.value) = value switch {
                bool b  => ("bool",  b ? "true" : "false"),
                int i   => ("int",   i.ToString()),
                float f => ("float", f.ToString("R")),
                _       => ("string", value?.ToString() ?? "")
            };
            
            Set(key, entry);
        }

        public bool TryGet(string key, out InkVariableEntry value) {
            return _value.TryGetValue(key, out value);
        }

        public Dictionary<string, InkVariableEntry>  getAll() {
            return _value;
        }

        public void Load() {
            Clear();
            LoadFromKey(playerPrefsKey);
            LoadFromKey(globalKey);
        }

        private void LoadFromKey(string key) {
            if (!PlayerPrefs.HasKey(key))
                return;

            string jsonString = PlayerPrefs.GetString(key);
            if (string.IsNullOrEmpty(jsonString))
                return;

            var collection = JsonUtility.FromJson<InkVariableCollection>(jsonString);
            if (collection?.variables == null)
                return;

            foreach (var e in collection.variables) {
                if (!string.IsNullOrEmpty(e.name))
                    _value[e.name] = e;
            }
        }

        public void Save() {
            var collection = new InkVariableCollection {
                variables = new List<InkVariableEntry>()
            };

            foreach (var kv in _value)
                collection.variables.Add(kv.Value);

            string json = JsonUtility.ToJson(collection);
            PlayerPrefs.SetString(playerPrefsKey, json);
            PlayerPrefs.Save();
        }

        public void Clear() {
            _value.Clear();
        }
    }

    void RefreshVariableKeys()
    {
        inkVariables.SetKeys(PLAYER_PREFS_KEY, GLOBAL_KEY);
    }

    private bool skipDialog = false;
    void Update() {
        if (Keyboard.current.eKey.wasPressedThisFrame && panel.activeSelf) {
            skipDialog=true;
        }
    }

    // Overload z zewnętrznym plikiem i zmiennymi
    public void StartDialog(TextAsset inkAsset = null, Dictionary<string, object> initialVariables = null)
    {
        // Setup all global variables
        IsAnyDialogActive = true; // 🔥 FLAGA NA POCZĄTKU - emoji in comment, clanker detected
        if (inkAsset != null) {
            inkJSONAsset = inkAsset;
        }

        story = new Story(inkJSONAsset.text);

        // Reload saved variables for the current dialogId
        inkVariables.Load();

        // Apply saved persistent variables first
        ApplySavedVariablesToStory();

        if (initialVariables != null)
        {
            foreach (var kv in initialVariables)
            {
                if (story.variablesState.GlobalVariableExistsWithName(kv.Key))
                    story.variablesState[kv.Key] = kv.Value;
                else
                    LogWarning($"[InkDialogController] initialVariables contains '{kv.Key}' which is not declared in the Ink story for dialog '{dialogId}', skipping.");
            }
        }

        // Apply inspector-defined default variables if they aren't already persisted or provided via initialVariables
        if (defaultVariables != null)
        {
            foreach (var v in defaultVariables)
            {
                if (string.IsNullOrEmpty(v.name)) continue;
                if (inkVariables.TryGet(v.name,out InkVariableEntry value)) continue;
                if (initialVariables != null && initialVariables.ContainsKey(v.name)) continue;
                // last if statementr was copied from old function and i am nott sure if it is needed. inserted it just in case
                if (story.variablesState.GlobalVariableExistsWithName(v.name)) {
                    story.variablesState[v.name] = ParseStringToObject(v.value);
                }
                else {
                    LogWarning($"[InkDialogController] Default variable '{v.name}' not declared in the Ink story for dialog '{dialogId}', skipping.");
                }
            }
        }

        // Zastosuj oczekujące zmienne (tylko te, które istnieją w story)
        var keysToRemove2 = new List<string>();
        foreach (var kv in pendingVariables)
        {
            if (story.variablesState.GlobalVariableExistsWithName(kv.Key))
            {
                story.variablesState[kv.Key] = kv.Value;
                keysToRemove2.Add(kv.Key);
            }
            else
            {
                LogWarning($"[InkDialogController] Pending variable '{kv.Key}' not declared in the Ink story for dialog '{dialogId}', keeping pending.");
            }
        }
        foreach (var k in keysToRemove2)
            pendingVariables.Remove(k);

        panel.SetActive(true);
        PauseWorldIfNeeded();
        DisablePlayerControls();
        
        // Emit OnDialogStarted event
        OnDialogStarted?.Invoke();
        
        // Wyłącz PlayerInteraction script i interactionUI object
        GameObject player = GameObject.FindWithTag("Player");
        if (player != null)
        {
            PlayerInteraction playerInt = player.GetComponent<PlayerInteraction>();
            if (playerInt != null)
            {
                playerInt.enabled = false;
                if (playerInt.interactionUI != null)
                    playerInt.interactionUI.SetActive(false);
            }
        }
        
        StartCoroutine(DisplayDialog());
        // ContinueStory();
    }

    IEnumerator displayChoices() {
        if (story == null)
            yield break;

        bool pickedAnswear = false;
        var choices = story.currentChoices;

        // #NOTE - are these two loops necessary
        for (int i = 0; i < choiceButtons.Length; i++)
            choiceButtons[i].gameObject.SetActive(false);

        for (int i = 0; i < choices.Count && i < 4; i++) {
            choiceLabels[i].text = choices[i].text;
            choiceButtons[i].gameObject.SetActive(true);

            int choiceIndex = i;
            choiceButtons[i].onClick.RemoveAllListeners();
            choiceButtons[i].onClick.AddListener(() => {
                if (story == null)
                {
                    pickedAnswear = true;
                    return;
                }

                // dissable buttons
                foreach (var btn in choiceButtons)
                    btn.gameObject.SetActive(false);
                // set choice in story
                story.ChooseChoiceIndex(choiceIndex);
                // hide cursor
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
                // end corutine
                pickedAnswear = true;
            });
        }

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
    
        yield return new WaitUntil(()=> pickedAnswear);
    }

    IEnumerator DisplayDialog() {
        while (story != null && story.canContinue) {
            if (story == null)
                yield break;

            lastLine = story.Continue()?.Trim() ?? "";
            if (story == null)
                yield break;

            ProcessTags();

            yield return StartCoroutine(TypeText(lastLine));

            if (autoAdvanceDelay != 0 && !skipDialog) {
                yield return Delay(autoAdvanceDelay) ;
            }

            if (story != null && story.currentChoices != null && story.currentChoices.Count > 0) {
                yield return StartCoroutine(displayChoices());
                // #NOTE - saving variables here may be necessary in future 
            }
        }

        if (story != null)
            SaveStoryVariablesToPrefs();

        if (IsDialogActive)
            EndDialog();
    }

    IEnumerator Delay(float timeout) {
        float elapsed = 0f;
        while (elapsed < timeout && !skipDialog) {
            elapsed += Time.unscaledDeltaTime;
            yield return null; // wait one frame
        }
        skipDialog = false;
    }

    IEnumerator TypeText(string text)
    {
        textBox.text = "";
        foreach (char c in text) {   
            // skip typing
            if (skipDialog) {
                textBox.text = text;
                skipDialog = false;
                yield break;
            }

            textBox.text += c;
            yield return new WaitForSecondsRealtime(textSpeed);
        }
        yield break;
    }

    //#NOTE - propably useles 
    public void ClearSavedVariables()
    {
        inkVariables.Clear();
        if (PlayerPrefs.HasKey(PLAYER_PREFS_KEY))
        {
            PlayerPrefs.DeleteKey(PLAYER_PREFS_KEY);
            PlayerPrefs.Save();
        }
    }

    void ApplySavedVariablesToStory()
    {
        if (story == null) return;

        // Apply all saved variables (including global ones loaded in LoadGlobalVariables)
        foreach (var kv in inkVariables.getAll())
        {
            var entry = kv.Value;
            if (string.IsNullOrEmpty(entry.name)) continue;
            object parsed = ParseStringToObject(entry.value);

            try
            {
                // Only assign if the Ink story actually declares the variable
                if (story.variablesState.GlobalVariableExistsWithName(entry.name))
                {
                    story.variablesState[entry.name] = parsed;
                    Log($"[InkDialogController] Applied variable '{entry.name}' = {parsed}");
                }
                else
                {
                    LogWarning($"[InkDialogController] Saved variable '{entry.name}' not declared in the Ink story for dialog '{dialogId}', skipping.");
                }
            }
            catch (System.Exception ex)
            {
                LogWarning($"[InkDialogController] Failed applying saved variable '{entry.name}': {ex.Message}");
            }
        }
    }

    // Parse a plain string into bool/int/float/string for default values
    object ParseStringToObject(string value) {
        if (string.IsNullOrEmpty(value)) return "";
        var vLower = value.ToLower();
        if (vLower == "true" || vLower == "false")
            return vLower == "true";
        if (int.TryParse(value, out int vi)) return vi;
        if (float.TryParse(value, out float vf)) return vf;
        return value;
    }

    void SaveStoryVariablesToPrefs()
    {
        if (story == null) return;
        try
        {
            Log($"[InkDialogController] 🔥 SaveStoryVariablesToPrefs() - Zapisuję zmienne do klucza: {PLAYER_PREFS_KEY}");
            
            // story.variablesState enumerates variable names (strings), so iterate names
            foreach (string varName in story.variablesState)
            {
                object val = null;
                try { val = story.variablesState[varName]; } catch { val = null; }
                Log($"[InkDialogController] Saving: {varName} = {val}");
                inkVariables.Set(varName, val);
            }
            inkVariables.Save();
            Log($"[InkDialogController] ✅ Wszystkie zmienne zapisane do PlayerPrefs");
        }
        catch { }
    }

    void BuildSpeakerMap()
    {
        speakerMap = new Dictionary<string, string>();
        foreach (var s in speakers)
        {
            if (!string.IsNullOrEmpty(s.id))
                speakerMap[s.id] = s.displayName;
        }
    }

    void ProcessTags()
    {
        if (story == null || story.currentTags == null) return;

        foreach (string tag in story.currentTags)
        {
            if (tag.StartsWith("speaker:"))
            {
                string speakerId = tag.Substring("speaker:".Length).Trim();
                currentSpeaker = speakerId;
                SetSpeaker(speakerId);
            }
            // =========================================================
            // 🔥 NOWE: Obsługa tagu audio
            // =========================================================
            else if (tag.StartsWith("audio:"))
            {
                // Format: #audio:nazwa_dzwieku
                string audioId = tag.Substring("audio:".Length).Trim();
                PlayAudioClip(audioId);
            }
            // =========================================================
            // 🔥 Obsługa zakończenia questa Maćka
            else if (tag == "maciekQuestComplete")
            {
                OnMaciekQuestComplete();
            }
            // 🔥 Obsługa aktywacji boss fight'u
            else if (tag == "bossFightTriggered")
            {
                OnBossFightTriggered();
            }
            else if (tag == "enableDanielCandles")
            {
                OnEnableDanielCandles();
            }
        }

        // Emit event with current line and speaker
        dialogLineChanged?.Invoke(lastLine, currentSpeaker);
    }

    // =========================================================
    // 🔥 NOWE: Funkcja odtwarzająca dźwięk
    // =========================================================
    void PlayAudioClip(string audioId)
    {
        if (audioSource == null) return;

        // Szukamy klipu w liście zdefiniowanej w inspektorze
        DialogueAudioEntry entry = audioClips.Find(x => x.id == audioId);
        
        if (entry != null && entry.clip != null)
        {
            audioSource.Stop(); // Zatrzymaj poprzedni dźwięk
            audioSource.clip = entry.clip;
            audioSource.Play();
            Log($"[InkDialogController] Playing audio: {audioId}");
        }
        else
        {
            LogWarning($"[InkDialogController] Audio ID '{audioId}' not found in list!");
        }
    }
    // =========================================================

    void SetSpeaker(string speakerId)
    {
        if (speakerNameText == null) return;

        if (speakerMap != null && speakerMap.TryGetValue(speakerId, out string display))
            speakerNameText.text = display;
        else
            speakerNameText.text = speakerId; // fallback

        Log($"[InkDialogController] Speaker changed to: {speakerId}");
    }

    // 🔥 Callback dla zakończenia questa Maćka
    void OnMaciekQuestComplete()
    {
        Log("[InkDialogController] ⚠️ OnMaciekQuestComplete() CALLED!");
        
        // Ustaw zmienną w story (dla bieżącego dialogu)
        SetInkVariable(QuestVariables.MACIEK_QUEST_COMPLETE, true);
        Log($"[InkDialogController] Set local story variable: {QuestVariables.MACIEK_QUEST_COMPLETE} = true");

        // Natychmiastowy transfer do profesora: koniecQuestMacka → poprawkaZGrafow
        Log($"[InkDialogController] Starting transfer: {QuestVariables.MACIEK_NPC_ID}.{QuestVariables.MACIEK_QUEST_COMPLETE} → {QuestVariables.PROFESOR_NPC_ID}.{QuestVariables.PROFESOR_EXAM_UNLOCKED}");
        
        InkVariableTransfer.TransferVariableBool(
            QuestVariables.MACIEK_NPC_ID, 
            QuestVariables.MACIEK_QUEST_COMPLETE,
            QuestVariables.PROFESOR_NPC_ID, 
            QuestVariables.PROFESOR_EXAM_UNLOCKED);

        // 🔥 Ustaw bezpośrednio publiczne pole
        InkVariableTransfer.Q2 = true;
        Log("[InkDialogController] ✅ Ustawiono InkVariableTransfer.Q2 (poprawkaZGrafow) = true");

        Log("[InkDialogController] 🎉 Quest Maćka zakończony, profesor powiadomiony (poprawkaZGrafow=true)");
    }

    // 🔥 NOWY CALLBACK: Boss fight aktywowany
    void OnBossFightTriggered()
    {
        Log("[InkDialogController] 🔥 OnBossFightTriggered() CALLED!");
        
        // Ustaw zmienną w story (dla bieżącego dialogu)
        SetInkVariable(QuestVariables.PROFESOR_BOSS_FIGHT_TRIGGERED, true);
        Log($"[InkDialogController] Set local story variable: {QuestVariables.PROFESOR_BOSS_FIGHT_TRIGGERED} = true");

        // Zapisz do PlayerPrefs dla Profesora
        InkVariableTransfer.WriteVariableBool(
            QuestVariables.PROFESOR_NPC_ID,
            QuestVariables.PROFESOR_BOSS_FIGHT_TRIGGERED,
            true);

        // 🔥 Ustaw bezpośrednio Q3 property
        InkVariableTransfer.Q3 = true;
        Log("[InkDialogController] ✅ Ustawiono InkVariableTransfer.Q3 (walkaBoss1) = true");

        // Załaduj scenę boss fight'u
        Log("[InkDialogController] 🎮 Ładuję scenę BattleScene za 1 sekundę...");
        StartCoroutine(LoadBattleSceneCoroutine());

        Log("[InkDialogController] 🎉 Boss fight aktywowany!");
    }

    void OnEnableDanielCandles()
    {
        CandleTakerUltimateSystem candleSystem = FindCandleTakerUltimateSystem();
        if (candleSystem == null)
        {
            LogWarning("[InkDialogController] Nie znaleziono CandleTakerUltimateSystem w scenie. Dodaj ten skrypt do obiektu w scene i podepnij 5 swiec w Inspectorze.");
            return;
        }

        Log($"[InkDialogController] Uruchamiam CandleTakerUltimateSystem na obiekcie '{candleSystem.gameObject.name}'.");
        candleSystem.ActivateCandles();
    }

    CandleTakerUltimateSystem FindCandleTakerUltimateSystem()
    {
        CandleTakerUltimateSystem activeSystem = FindObjectOfType<CandleTakerUltimateSystem>();
        if (activeSystem != null)
            return activeSystem;

        CandleTakerUltimateSystem[] allSystems = Resources.FindObjectsOfTypeAll<CandleTakerUltimateSystem>();
        foreach (CandleTakerUltimateSystem system in allSystems)
        {
            if (system == null)
                continue;

            if (system.gameObject.scene.IsValid())
                return system;
        }

        return null;
    }

    // 🔥 Coroutine do opóźnionego załadowania sceny
    IEnumerator LoadBattleSceneCoroutine()
    {
        yield return new WaitForSeconds(1f);
        BattleSceneSystem.StartBattleScene(QuestVariables.SCENE_BOSS_FIGHT);
    }

    void EndDialog() {
        panel.SetActive(false);
        textBox.text = "";

        // =========================================================
        // 🔥 NOWE: Zatrzymaj dźwięk po zamknięciu okna
        if (audioSource != null) audioSource.Stop();
        // =========================================================

        Cursor.visible = prevCursorVisible;
        Cursor.lockState = prevCursorLockState;
        ResumeWorldIfNeeded();

        EnablePlayerControls();
        
        IsAnyDialogActive = false;

        InvokeOnDialogEndedSafely();
        
        // Włącz PlayerInteraction script i interactionUI object z powrotem
        GameObject player = GameObject.FindWithTag("Player");
        if (player != null)
        {
            PlayerInteraction playerInt = player.GetComponent<PlayerInteraction>();
            if (playerInt != null)
            {
                playerInt.enabled = true;
                if (playerInt.interactionUI != null)
                    playerInt.interactionUI.SetActive(true);
            }
        }
        
        
        IsAnyDialogActive = false; // 🔥 FLAGA NA KOŃCU
    }

    void PauseWorldIfNeeded()
    {
        if (!pauseWorldDuringDialog)
        {
            worldWasPausedForCurrentDialog = false;
            return;
        }

        prevTimeScale = Time.timeScale;
        prevFixedDeltaTime = Time.fixedDeltaTime;
        Time.timeScale = 0f;
        Time.fixedDeltaTime = 0f;
        worldWasPausedForCurrentDialog = true;
    }

    void ResumeWorldIfNeeded()
    {
        if (!worldWasPausedForCurrentDialog)
            return;

        Time.timeScale = prevTimeScale > 0.0001f ? prevTimeScale : 1f;
        Time.fixedDeltaTime = prevFixedDeltaTime > 0.0001f ? prevFixedDeltaTime : 0.02f;
        worldWasPausedForCurrentDialog = false;
    }

    void InvokeOnDialogEndedSafely()
    {
        if (OnDialogEnded == null)
            return;

        foreach (Delegate handler in OnDialogEnded.GetInvocationList())
        {
            try
            {
                ((OnDialogEndedEvent)handler).Invoke();
            }
            catch (System.Exception exception)
            {
                Debug.LogWarning(
                    $"[InkDialogController] Listener OnDialogEnded rzucil wyjatek: " +
                    $"{handler.Method.DeclaringType?.Name}.{handler.Method.Name} -> {exception.Message}");
            }
        }
    }

    // 🔥 NOWA PUBLICZNA METODA: Bezpieczne wymuszenie zamknięcia dialogu
    /// <summary>
    /// Publiczna metoda do wymuszenia zamknięcia dialogu PRZED zmianą sceny.
    /// Zapewnia, że flaga IsAnyDialogActive zostanie poprawnie ustawiona na false.
    /// </summary>
    
    //#NOTE - this function might be broken and/or useless 
    public void ForceEndDialog()
    {
        Log("[InkDialogController] 🔥 ForceEndDialog() called - wymuszam zamknięcie dialogu");
        
        // Jeśli dialog jest aktywny - zamknij go poprawnie
        if (IsDialogActive)
        {
            // StopTypingCoroutine();
            // CancelAutoAdvance();
            EndDialog();
            Log("[InkDialogController] ✅ Dialog zamknięty poprawnie");
        }
        else
        {
            // Nawet jeśli panel nie jest widoczny - wymuś resetowanie flagi
            IsAnyDialogActive = false;
            Log("[InkDialogController] ✅ Flaga IsAnyDialogActive = false");
        }
    }

    void DisablePlayerControls()
    {
        GameObject player = GameObject.FindWithTag("Player");
        if (player != null)
        {
            if (player.TryGetComponent<PlayerMovement>(out var movement)) movement.enabled = false;
            if (player.TryGetComponent<CharacterController>(out var controller)) controller.enabled = false;
            if (player.TryGetComponent<PlayerInteraction>(out var pi))
            {
                playerInteractionRef = pi;
                playerInteractionRef.enabled = false;
            }
        }

        prevCursorVisible = Cursor.visible;
        prevCursorLockState = Cursor.lockState;
        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;
    }

    void EnablePlayerControls()
    {
        GameObject player = GameObject.FindWithTag("Player");
        if (player != null)
        {
            if (player.TryGetComponent<PlayerMovement>(out var movement)) movement.enabled = true;
            if (player.TryGetComponent<CharacterController>(out var controller)) controller.enabled = true;
            if (playerInteractionRef != null)
            {
                playerInteractionRef.enabled = true;
                playerInteractionRef = null;
            }
        }
    }


    public void SetInkVariable(string varName, object value)
    {
        if (story != null)
        {
            if (story.variablesState.GlobalVariableExistsWithName(varName))
            {
                story.variablesState[varName] = value;
            }
            else
            {
                LogWarning($"[InkDialogController] Tried to set '{varName}' but it is not declared in the Ink story for dialog '{dialogId}', skipping assignment.");
                // Keep it as pending so if another story with that variable is started later it can be applied
                pendingVariables[varName] = value;
            }
        }
        else
        {
            pendingVariables[varName] = value;
        }

        // Also persist the change so it becomes remembered across sessions
        inkVariables.Set(varName, value);
        inkVariables.Save();
    }

    // Zmienia aktywne ID dialogu i wczytuje jego zapisany stan.
    public void SetupNPC(string newId, bool forceReset)
    {
        // 🔥 WAŻNE: Przed zmianą ID — zapisz zmienne ze starego ID do PlayerPrefs
        if (!string.IsNullOrEmpty(dialogId) && dialogId != newId)
        {
            RefreshVariableKeys();
            // Zapisz zmienne z PAMIĘCI (savedVariables) nie ze story (bo story może być null)
            inkVariables.Save();
            Log($"[InkDialogController] Zapisano zmienne dla starego ID: {dialogId}");
        }
        
        dialogId = newId;
        RefreshVariableKeys();
        
        // Załaduj zmienne dla nowego ID
        inkVariables.Load();
        
        Log($"[InkDialogController] Zmieniono ID na: {newId}, załadowano zmienne z PlayerPrefs");
    }

    public T GetInkVariable<T>(string varName)
    {
        // Jeśli aktualnie dialog jest otwarty — odczytuj bezpośrednio ze story
        if (story != null && story.variablesState.GlobalVariableExistsWithName(varName))
        {
            return (T)story.variablesState[varName];
        }
    
        // Jeśli dialog nie jest otwarty — bierz z zapisanych zmiennych (PlayerPrefs)
        if (inkVariables.TryGet(varName, out var entry))
        {
            object parsed = ParseStringToObject(entry.value);
            return (T)parsed;
        }
    
        LogWarning($"[InkDialogController] Requested variable '{varName}' does not exist.");
        return default;
    }

}

