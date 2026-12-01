using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(CircleCollider2D))]
[RequireComponent(typeof(Trail))]
public class Ball : MonoBehaviour
{
	public const int MinSpeed = 6;
	public const int MaxSpeed = 15;
	private const int SpeedIncreasePerPadHit = 1;

	private float currentSpeed = MinSpeed;
	private int wallBounces;

	private Vector2 spawnPosition;

	private Rigidbody2D ballRigidbody;
	private CircleCollider2D circleCollider;
	private Trail trail;

	private void Awake()
	{
		spawnPosition = transform.position;

		ballRigidbody = GetComponent<Rigidbody2D>();
		circleCollider = GetComponent<CircleCollider2D>();
		trail = GetComponent<Trail>();

		trail.Initialize();
	}

	private void FixedUpdate()
	{
		Vector2 velocity = ballRigidbody.linearVelocity;

		if (velocity != Vector2.zero)
			ballRigidbody.linearVelocity = velocity.normalized * currentSpeed;
	}

	private void OnCollisionEnter2D(Collision2D collision)
	{
		IBounceSurface bounceSurface =
			collision.collider.GetComponentInParent<IBounceSurface>();

		if (bounceSurface != null)
			BounceOffPad(collision, bounceSurface);
		else
			BounceOffWall();

		if (SFXManager.Instance != null)
			SFXManager.Instance.PlaySoundEffect(SFXType.BallBounce);
	}

	private void BounceOffPad(Collision2D collision, IBounceSurface bounceSurface)
	{
		wallBounces = 0;
		currentSpeed = Mathf.Min(currentSpeed + SpeedIncreasePerPadHit, MaxSpeed);

		Vector2 direction = bounceSurface.CalculateDirection(collision.GetContact(0));

		float ballY = transform.position.y;
		bool nearWall = Mathf.Abs(ballY) > Camera.main.orthographicSize - circleCollider.bounds.size.x;

		if (direction == Vector2.zero)
		{
			direction = ballRigidbody.linearVelocity.normalized;
		}
		else if (nearWall && Mathf.Sign(direction.y) == Mathf.Sign(ballY))
		{
			// Leave the wall at a shallow angle instead of travelling along it or diving into it
			float tilt = 3.0f * circleCollider.bounds.size.x / Camera.main.orthographicSize;
			direction = new Vector2(Mathf.Sign(direction.x), -Mathf.Sign(ballY) * tilt).normalized;
		}

		ballRigidbody.linearVelocity = direction * currentSpeed;
	}

	private void BounceOffWall()
	{
		wallBounces++;

		Vector2 velocity = ballRigidbody.linearVelocity;

		// Two ball diameters of extra horizontal travel per bounce, relative to the court height
		float requiredXPerY = wallBounces * circleCollider.bounds.size.x / Camera.main.orthographicSize;

		if (Mathf.Abs(velocity.x) < requiredXPerY * Mathf.Abs(velocity.y))
			velocity = new Vector2(Mathf.Sign(velocity.x) * requiredXPerY, Mathf.Sign(velocity.y));

		ballRigidbody.linearVelocity = velocity.normalized * currentSpeed;
	}

	public void Spawn()
	{
		gameObject.SetActive(true);

		ballRigidbody.simulated = true;
		ballRigidbody.position = spawnPosition;
		transform.position = spawnPosition;

		Physics2D.SyncTransforms();

		trail.Clear();
		ballRigidbody.WakeUp();
	}

	public void Launch(Vector2 launchDirection)
	{
		circleCollider.enabled = true;
		ballRigidbody.bodyType = RigidbodyType2D.Dynamic;

		currentSpeed = MinSpeed;
		wallBounces = 0;

		Vector2 direction = launchDirection == Vector2.zero
			? Vector2.right
			: launchDirection.normalized;

		ballRigidbody.linearVelocity = direction * currentSpeed;

		trail.SetInitialPath(transform.position, direction);

		if (SFXManager.Instance != null)
			SFXManager.Instance.PlaySoundEffect(SFXType.BallRespawn);
	}

	public void Despawn()
	{
		ballRigidbody.linearVelocity = Vector2.zero;

		circleCollider.enabled = false;
		ballRigidbody.bodyType = RigidbodyType2D.Kinematic;

		trail.Hide();

		gameObject.SetActive(false);
	}

	public IEnumerator ExitGoal(Collider2D goalBarrier)
	{
		circleCollider.enabled = false;

		yield return trail.ExitGoal(goalBarrier);
	}
}
