using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class PapierKamienNozyce : MonoBehaviour
{
    [SerializeField] private bool verboseLogging = false;
    [SerializeField] private float computerShuffleDuration = 1.2f;
    [SerializeField] private float computerShuffleInterval = 0.12f;
    [SerializeField] private float revealDelay = 0.45f;
    public Animator computerAnimator;
    public TextMeshProUGUI resultText;
    public TextMeshProUGUI choicesText;
    public TextMeshProUGUI instructionsText;
    public TextMeshProUGUI playerScoreText;

    private Animator animator;

    private const int Idle = 0;
    private const int Kamien = 1;
    private const int Nozyce = 2;
    private const int Papier = 3;
    private const int WinScore = 3;

    private int playerChoice = Idle;
    private int computerChoice = Idle;
    private bool waitingForResult = false;
    private int playerScore = 0;
    private int computerScore = 0;

    private void Log(string message)
    {
        if (verboseLogging)
            Debug.Log(message);
    }

    void Start()
    {
        animator = GetComponent<Animator>();

        if (instructionsText != null)
            instructionsText.text = "K - Kamien | N - Nozyce | P - Papier";

        UpdateScoreUI();
        StartNewRound();
    }

    void Update()
    {
        if (waitingForResult)
            return;

        if (Keyboard.current.kKey.wasPressedThisFrame)
            PlayerChoose(Kamien);
        else if (Keyboard.current.nKey.wasPressedThisFrame)
            PlayerChoose(Nozyce);
        else if (Keyboard.current.pKey.wasPressedThisFrame)
            PlayerChoose(Papier);
    }

    public void PlayerChoose(int choice)
    {
        if (waitingForResult)
            return;

        playerChoice = choice;
        StartCoroutine(PlayRound());
    }

    private IEnumerator PlayRound()
    {
        waitingForResult = true;

        animator.SetInteger("Stan", playerChoice);
        computerChoice = Idle;

        yield return StartCoroutine(PlayComputerShuffle());

        computerChoice = Random.Range(1, 4);
        if (computerAnimator != null)
            computerAnimator.SetInteger("Stan", computerChoice);

        yield return new WaitForSeconds(revealDelay);

        DetermineWinner();

        yield return new WaitForSeconds(0.7f);

        animator.SetInteger("Stan", Idle);
        if (computerAnimator != null)
            computerAnimator.SetInteger("Stan", Idle);

        yield return new WaitForSeconds(0.5f);

        waitingForResult = false;

        if (playerScore >= WinScore)
        {
            Log("GRACZ WYGRAL MECZ!");
            InkVariableTransfer.WriteGlobalVariableBool("karol_has_matches", true);
            Log("[PapierKamienNozyce] Ustawiono globalna zmienna karol_has_matches = true");

            if (GameStateManager.Instance != null)
            {
                GameStateManager.Instance.SetPlayerWonPapierKamienNozyce(true);
                Log("[PapierKamienNozyce] Zapisano playerWonPapierKamienNozyce = true do GSM");
            }

            yield return new WaitForSeconds(2f);

            if (SzymekBossFight.Instance != null)
            {
                SzymekBossFight.Instance.CompleteMinigameAndReturn();
            }
            else
            {
                Debug.LogWarning("[PapierKamienNozyce] Nie znaleziono SzymekBossFight.Instance, wracam awaryjnie do sceny Game.");
                SceneManager.LoadScene("Game");
            }
        }
        else if (computerScore >= WinScore)
        {
            Log("KOMPUTER WYGRAL MECZ! Reset...");
            playerScore = 0;
            computerScore = 0;
            UpdateScoreUI();
            yield return new WaitForSeconds(2f);
            StartNewRound();
        }
        else
        {
            StartNewRound();
        }
    }

    private IEnumerator PlayComputerShuffle()
    {
        if (computerAnimator == null)
        {
            yield return new WaitForSeconds(computerShuffleDuration);
            yield break;
        }

        float elapsed = 0f;
        int lastShownChoice = Idle;

        while (elapsed < computerShuffleDuration)
        {
            int previewChoice = Random.Range(1, 4);
            if (previewChoice == lastShownChoice)
                previewChoice = previewChoice % 3 + 1;

            computerAnimator.SetInteger("Stan", previewChoice);
            lastShownChoice = previewChoice;

            yield return new WaitForSeconds(computerShuffleInterval);
            elapsed += computerShuffleInterval;
        }

        computerAnimator.SetInteger("Stan", Idle);
    }

    private void DetermineWinner()
    {
        if (choicesText != null)
            choicesText.text = $"Gracz: {GetChoiceName(playerChoice)} | Komputer: {GetChoiceName(computerChoice)}";

        string result;
        if (playerChoice == computerChoice)
        {
            result = "REMIS!";
        }
        else if (IsPlayerWinning(playerChoice, computerChoice))
        {
            result = "WYGRALES!";
            playerScore++;
        }
        else
        {
            result = "PRZEGRALES!";
            computerScore++;
        }

        if (resultText != null)
            resultText.text = result;

        UpdateScoreUI();
        Log($"Gracz: {GetChoiceName(playerChoice)}, Komputer: {GetChoiceName(computerChoice)}");
    }

    private static bool IsPlayerWinning(int player, int computer)
    {
        if (player == Kamien && computer == Nozyce) return true;
        if (player == Nozyce && computer == Papier) return true;
        if (player == Papier && computer == Kamien) return true;
        return false;
    }

    private static string GetChoiceName(int choice)
    {
        return choice switch
        {
            Kamien => "Kamien",
            Nozyce => "Nozyce",
            Papier => "Papier",
            _ => "Idle"
        };
    }

    private void StartNewRound()
    {
        playerChoice = Idle;
        computerChoice = Idle;
        animator.SetInteger("Stan", Idle);

        if (computerAnimator != null)
            computerAnimator.SetInteger("Stan", Idle);

        if (resultText != null)
            resultText.text = string.Empty;

        if (choicesText != null)
            choicesText.text = string.Empty;
    }

    private void UpdateScoreUI()
    {
        if (playerScoreText != null)
            playerScoreText.text = $"(Komputer) {computerScore}:{playerScore} (Gracz)";
    }
}
