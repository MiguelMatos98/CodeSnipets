using System;
using System.Collections;
using UnityEngine;

public class GameManager : MonoBehaviour
{
	public static GameManager Instance { get; private set; }

	public event Action OnGameStarted;
	public event Action<int, int> OnScoresChanged;
	public event Action<string> OnNotificationRequested;

	[SerializeField] private Ball ball;

	[SerializeField] private int winningScore = 9;
	[SerializeField] private float roundDelayTime = 1.0f;

	private int player1Score;
	private int player2Score;

	private bool isGameOver;
	private bool hasScored = true;
	private bool hasGameStarted;

	private Coroutine roundCoroutine;

	private void Awake()
	{
		if (Instance != null && Instance != this)
		{
			Destroy(gameObject);
			return;
		}

		Instance = this;
	}

	private void Start()
	{
		// Preventing the ball from spawning before Play is pressed.
		if (ball != null)
			ball.Despawn();
		else
			Debug.LogError("[GameManager] Ball reference is missing!");
	}

	private void OnDestroy()
	{
		if (Instance == this)
			Instance = null;
	}

	private void ResetGame()
	{
		StopAllCoroutines();
		roundCoroutine = null;

		player1Score = 0;
		player2Score = 0;

		isGameOver = false;
		hasScored = true;
		hasGameStarted = false;

		ball.Despawn();

		OnScoresChanged?.Invoke(player1Score, player2Score);
	}

	public void StartGame()
	{
		if (hasGameStarted)
			return;

		if (ball == null)
		{
			Debug.LogError("[GameManager] Ball reference is missing!");
			return;
		}

		ResetGame();

		hasGameStarted = true;

		StartRound(0.1f);

		OnGameStarted?.Invoke();
	}

	public void RestartGame()
	{
		if (ball == null)
			return;

		ResetGame();

		hasGameStarted = true;

		StartRound(0.0f);

		OnGameStarted?.Invoke();
	}

	private void StartRound(float delay)
	{
		if (roundCoroutine != null)
			StopCoroutine(roundCoroutine);

		roundCoroutine = StartCoroutine(RunRoundIntro(delay));
	}

	private IEnumerator RunRoundIntro(float delay)
	{
		hasScored = false;

		ball.Spawn();

		yield return new WaitForSeconds(delay);

		ball.Launch(PickRoundDirection());

		roundCoroutine = null;
	}

	public void AwardPointToPlayer1()
	{
		AwardPoint(true);
	}

	public void AwardPointToPlayer2()
	{
		AwardPoint(false);
	}

	private void AwardPoint(bool player1Scored)
	{
		if (hasScored || isGameOver || !hasGameStarted)
			return;

		hasScored = true;

		if (player1Scored)
			player1Score++;
		else
			player2Score++;

		OnScoresChanged?.Invoke(player1Score, player2Score);

		BeginPointSequence();
	}

	private void BeginPointSequence()
	{
		if (SFXManager.Instance != null)
			SFXManager.Instance.PlaySoundEffect(SFXType.Score);

		StartCoroutine(RunPointSequence());
	}

	private IEnumerator RunPointSequence()
	{
		// Allow the ghost trail to fade before despawning the ball.
		yield return ball.ExitGoal();

		ball.Despawn();

		if (IsGameWon())
		{
			EndGame();
			yield break;
		}

		yield return new WaitForSeconds(roundDelayTime);

		StartRound(0.0f);
	}

	private Vector2 PickRoundDirection()
	{
		float x = UnityEngine.Random.value < 0.5f ? -1.0f : 1.0f;
		float y = UnityEngine.Random.Range(-0.35f, 0.35f);

		return new Vector2(x, y).normalized;
	}

	private bool IsGameWon()
	{
		return player1Score >= winningScore || player2Score >= winningScore;
	}

	private void EndGame()
	{
		isGameOver = true;
		hasGameStarted = false;

		int winner = player1Score >= winningScore ? 1 : 2;

		OnNotificationRequested?.Invoke($"Player {winner} Wins!");
	}

	public int GetPlayer1Score()
	{
		return player1Score;
	}

	public int GetPlayer2Score()
	{
		return player2Score;
	}
}
