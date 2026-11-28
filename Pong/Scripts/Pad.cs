using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public class Pad : MonoBehaviour, IBounceSurface
{
	private const string LeftVerticalAxis = "Vertical_1";
	private const string RightVerticalAxis = "Vertical_2";

	private const int ImpactZoneCount = 7;

	private const float MaxBounceRadians = Mathf.PI * 0.4f;
	
	private const float BounceAngleScale = 0.6f;
	private const float PaddleVelocityTransfer = 0.25f;
	private const float FrontFaceNormalThreshold = 0.5f;

	private float moveSpeed = 15.0f;
	private float verticalLimit = 4.85f;

	private float maxAllowedY;
	private float minAllowedY;
	private float verticalInput;

	private string inputAxisName;

	private Rigidbody2D padRigidbody;
	private Collider2D padCollider;

	private void Awake()
	{
		padRigidbody = GetComponent<Rigidbody2D>();
		padCollider = GetComponent<Collider2D>();

		float halfHeight = padCollider.bounds.extents.y;

		maxAllowedY = verticalLimit - halfHeight;
		minAllowedY = -verticalLimit + halfHeight;

		inputAxisName = transform.position.x < 0.0f
			? LeftVerticalAxis
			: RightVerticalAxis;
	}

	private void Update()
	{
		verticalInput = Input.GetAxisRaw(inputAxisName);
	}

	private void FixedUpdate()
	{
		float currentY = padRigidbody.position.y;
		float targetVelocityY = verticalInput * moveSpeed;

		float predictedY = currentY + targetVelocityY * Time.fixedDeltaTime;
		float clampedY = Mathf.Clamp(predictedY, minAllowedY, maxAllowedY);

		targetVelocityY = (clampedY - currentY) / Time.fixedDeltaTime;

		padRigidbody.linearVelocity = new Vector2(0.0f, targetVelocityY);
	}

	public bool TryCalculateDirection(ContactPoint2D contact, float correctionRadians, out Vector2 bounceDirection, out int impactZone, out float transferredPadVelocityY)
	{
		Vector2 padCenter = padCollider.bounds.center;
		float courtDirection = padCenter.x < 0.0f ? 1.0f : -1.0f;

		transferredPadVelocityY = 0.0f;

		if (contact.normal.x * courtDirection <= FrontFaceNormalThreshold)
		{
			bounceDirection = Vector2.zero;
			impactZone = -1;
			return false;
		}

		Vector2 padCenterToBallCenter = (Vector2)contact.otherCollider.bounds.center - padCenter;

		float normalizedHitHeight = Mathf.Clamp(
			padCenterToBallCenter.y / padCollider.bounds.extents.y,
			-1.0f,
			1.0f
		);

		impactZone = Mathf.Clamp(
			Mathf.FloorToInt((normalizedHitHeight + 1.0f) * 0.5f * ImpactZoneCount),
			0,
			ImpactZoneCount - 1
		);

		float bounceRadians = Mathf.Atan2(
			padCenterToBallCenter.y,
			Mathf.Abs(padCenterToBallCenter.x)
		) * BounceAngleScale;

		bounceRadians = Mathf.Clamp(
			bounceRadians + correctionRadians,
			-MaxBounceRadians,
			MaxBounceRadians
		);

		bounceDirection = new Vector2(
			courtDirection * Mathf.Cos(bounceRadians),
			Mathf.Sin(bounceRadians)
		);

		transferredPadVelocityY = padRigidbody.linearVelocity.y * PaddleVelocityTransfer;

		return true;
	}

	public float GetSpeed()
	{
		return moveSpeed;
	}

	public float GetVerticalLimit()
	{
		return verticalLimit;
	}

	public Vector2 GetMoveDirection()
	{
		return new Vector2(0.0f, verticalInput);
	}
}
