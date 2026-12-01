using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public class Pad : MonoBehaviour, IBounceSurface
{
	private const string LeftVerticalAxis = "Vertical_1";
	private const string RightVerticalAxis = "Vertical_2";

	private const float MoveSpeed = 15.0f;
	private const float VerticalLimit = 4.85f;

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

		float padHalfHeight = padCollider.bounds.extents.y;

		maxAllowedY = VerticalLimit - padHalfHeight;
		minAllowedY = -maxAllowedY;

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

		float targetY = Mathf.Clamp(
			currentY + verticalInput * MoveSpeed * Time.fixedDeltaTime,
			minAllowedY,
			maxAllowedY
		);

		padRigidbody.linearVelocity = new Vector2(0.0f, (targetY - currentY) / Time.fixedDeltaTime);
	}

	public Vector2 CalculateDirection(ContactPoint2D contact)
	{
		Vector2 padCenter = padCollider.bounds.center;
		Vector2 padCenterToBallCenter = (Vector2)contact.otherCollider.bounds.center - padCenter;

		float courtDirection = padCenter.x < 0.0f ? 1.0f : -1.0f;

		// Back-face contacts are left to Unity's physics
		if (padCenterToBallCenter.x * courtDirection <= 0.0f)
			return Vector2.zero;

		return padCenterToBallCenter.normalized;
	}
}
