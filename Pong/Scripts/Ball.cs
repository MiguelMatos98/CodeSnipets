using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(CircleCollider2D))]
[RequireComponent(typeof(Trail))]
public class Ball : MonoBehaviour
{
	private const int MinSpeed = 6;
	private const int MaxSpeed = 15;
	private const int SpeedIncreasePerPadHit = 1;

	private const int ImpactZonesPerPad = 7;
	private const int CollisionHistoryLength = 8;

	private const float ExitDistance = 3.5f;
	private const float IncomingDirectionThreshold = 0.15f;
	private const float CycleDeflectionRadians = 0.12f;

	private float currentSpeed = MinSpeed;
	private float cycleDeflectionSign = 1.0f;

	private int[] collisionHistory = new int[CollisionHistoryLength];
	private int collisionHistoryCount;

	private Vector2 spawnPosition;
	private Vector2 moveDirection;

	private Rigidbody2D ballRigidbody;
	private CircleCollider2D circleCollider;
	private Trail trail;

	private void Awake()
	{
		spawnPosition = transform.position;

		ballRigidbody = GetComponent<Rigidbody2D>();
		circleCollider = GetComponent<CircleCollider2D>();
		trail = GetComponent<Trail>();

		trail.Initialize(MaxSpeed);
	}

	private void FixedUpdate()
	{
		if (ballRigidbody.bodyType == RigidbodyType2D.Kinematic)
			return;

		UpdateMovementState();

		trail.Record(ballRigidbody.position);
		trail.Refresh(currentSpeed);
	}

	private void OnCollisionEnter2D(Collision2D collision)
	{
		if (collision.contactCount == 0)
			return;

		ContactPoint2D contact = collision.GetContact(0);
		IBounceSurface bounceSurface = collision.collider.GetComponentInParent<IBounceSurface>();

		Vector2 bounceDirection = Vector2.zero;
		int impactZone = -1;
		float transferredPadVelocityY = 0.0f;

		bool hitPadCourtSide = bounceSurface != null &&
			bounceSurface.TryCalculateDirection(
				contact,
				0.0f,
				out bounceDirection,
				out impactZone,
				out transferredPadVelocityY
			);

		if (hitPadCourtSide)
		{
			int padSide = contact.normal.x > 0.0f ? 0 : 1;

			if (RecordCollisionState(padSide, impactZone))
			{
				float correctionRadians = cycleDeflectionSign * CycleDeflectionRadians;

				bounceSurface.TryCalculateDirection(
					contact,
					correctionRadians,
					out bounceDirection,
					out impactZone,
					out transferredPadVelocityY
				);

				cycleDeflectionSign *= -1.0f;
				collisionHistoryCount = 0;
			}

			float targetSpeed = Mathf.Min(
				currentSpeed + SpeedIncreasePerPadHit,
				MaxSpeed
			);

			Vector2 outgoingVelocity = bounceDirection * targetSpeed;
			outgoingVelocity.y += transferredPadVelocityY;

			currentSpeed = Mathf.Clamp(
				outgoingVelocity.magnitude,
				MinSpeed,
				MaxSpeed
			);

			moveDirection = outgoingVelocity.normalized;
			ballRigidbody.linearVelocity = moveDirection * currentSpeed;
		}

		UpdateMovementState();

		SFXManager.Instance.PlaySoundEffect(SFXType.BallBounce);
	}

	private void UpdateMovementState()
	{
		Vector2 velocity = ballRigidbody.linearVelocity;
		float speed = velocity.magnitude;

		if (speed > MaxSpeed)
		{
			velocity = velocity.normalized * MaxSpeed;
			ballRigidbody.linearVelocity = velocity;
			speed = MaxSpeed;
		}

		if (speed > 0.0001f)
		{
			moveDirection = velocity.normalized;
			currentSpeed = speed;
		}
	}

	private bool RecordCollisionState(int padSide, int impactZone)
	{
		int incomingDirectionZone;

		if (moveDirection.y < -IncomingDirectionThreshold)
			incomingDirectionZone = 0;
		else if (moveDirection.y > IncomingDirectionThreshold)
			incomingDirectionZone = 2;
		else
			incomingDirectionZone = 1;

		int collisionState = (padSide * ImpactZonesPerPad + impactZone) * 3
			+ incomingDirectionZone;

		if (collisionHistoryCount < CollisionHistoryLength)
		{
			collisionHistory[collisionHistoryCount] = collisionState;
			collisionHistoryCount++;
		}
		else
		{
			for (int i = 0; i < CollisionHistoryLength - 1; i++)
				collisionHistory[i] = collisionHistory[i + 1];

			collisionHistory[CollisionHistoryLength - 1] = collisionState;
		}

		return HasRepeatingPattern();
	}

	private bool HasRepeatingPattern()
	{
		for (int patternLength = 2; patternLength <= CollisionHistoryLength / 2; patternLength++)
		{
			if (collisionHistoryCount < patternLength * 2)
				continue;

			int firstPatternStart = collisionHistoryCount - patternLength * 2;
			bool patternMatches = true;

			for (int i = 0; i < patternLength; i++)
			{
				int firstState = collisionHistory[firstPatternStart + i];
				int secondState = collisionHistory[firstPatternStart + patternLength + i];

				if (firstState != secondState)
				{
					patternMatches = false;
					break;
				}
			}

			if (patternMatches)
				return true;
		}

		return false;
	}

	public void Spawn()
	{
		gameObject.SetActive(true);

		ballRigidbody.simulated = true;
		ballRigidbody.position = spawnPosition;
		transform.position = spawnPosition;

		Physics2D.SyncTransforms();

		trail.Clear();
		trail.ResetFade();

		ballRigidbody.WakeUp();
	}

	public void Launch(Vector2 launchDirection)
	{
		circleCollider.enabled = true;
		ballRigidbody.bodyType = RigidbodyType2D.Dynamic;

		currentSpeed = MinSpeed;
		moveDirection = launchDirection.normalized;

		collisionHistoryCount = 0;
		cycleDeflectionSign = 1.0f;

		ballRigidbody.linearVelocity = moveDirection * currentSpeed;

		trail.Record(ballRigidbody.position);

		SFXManager.Instance.PlaySoundEffect(SFXType.BallRespawn);
	}

	public void Despawn()
	{
		ballRigidbody.linearVelocity = Vector2.zero;

		circleCollider.enabled = false;
		ballRigidbody.bodyType = RigidbodyType2D.Kinematic;

		gameObject.SetActive(false);

		trail.Hide();
	}

	public IEnumerator ExitGoal()
	{
		circleCollider.enabled = false;

		yield return trail.FadeOut(ExitDistance / currentSpeed, currentSpeed);
	}
}
