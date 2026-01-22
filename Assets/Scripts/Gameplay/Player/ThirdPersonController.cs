using UnityEngine;

namespace SealcoatGame.Gameplay.Player
{
    [RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider))]
    public class ThirdPersonController : MonoBehaviour
    {
        public float maxSpeed = 4.5f;
        public float acceleration = 18f;
        public float turnSpeed = 8f;
        public float airControl = 0.35f;
        public float groundedDrag = 4f;
        public float airDrag = 0.5f;
        public float jumpImpulse = 5f;
        public float groundCheckDistance = 0.2f;
        public LayerMask groundMask = ~0;

        public float uprightStrength = 25f;
        public float uprightDamping = 4f;

        private Rigidbody body;
        private Camera mainCamera;
        private Vector3 inputMove;
        private bool jumpRequested;
        private bool isGrounded;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            body.mass = 70f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        }

        private void Start()
        {
            mainCamera = Camera.main;
        }

        private void Update()
        {
            inputMove = new Vector3(Input.GetAxis("Horizontal"), 0f, Input.GetAxis("Vertical"));
            inputMove = Vector3.ClampMagnitude(inputMove, 1f);

            if (Input.GetButtonDown("Jump"))
            {
                jumpRequested = true;
            }
        }

        private void FixedUpdate()
        {
            UpdateGrounded();
            ApplyMovement();
            ApplyUprightTorque();
            ApplyJump();
        }

        private void UpdateGrounded()
        {
            Vector3 origin = transform.position + Vector3.up * 0.1f;
            isGrounded = Physics.SphereCast(origin, 0.25f, Vector3.down, out _, groundCheckDistance, groundMask, QueryTriggerInteraction.Ignore);
            body.drag = isGrounded ? groundedDrag : airDrag;
        }

        private void ApplyMovement()
        {
            Vector3 moveDir = GetCameraRelativeDirection(inputMove);
            float control = isGrounded ? 1f : airControl;

            Vector3 velocity = body.velocity;
            Vector3 lateralVelocity = new Vector3(velocity.x, 0f, velocity.z);
            Vector3 desiredVelocity = moveDir * maxSpeed;
            Vector3 velocityDelta = desiredVelocity - lateralVelocity;
            Vector3 clampedDelta = Vector3.ClampMagnitude(velocityDelta, acceleration * control * Time.fixedDeltaTime);
            body.AddForce(clampedDelta, ForceMode.VelocityChange);

            if (moveDir.sqrMagnitude > 0.001f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(moveDir, Vector3.up);
                body.MoveRotation(Quaternion.Slerp(body.rotation, targetRotation, turnSpeed * Time.fixedDeltaTime));
            }
        }

        private Vector3 GetCameraRelativeDirection(Vector3 input)
        {
            if (mainCamera == null)
            {
                return input;
            }

            Vector3 forward = mainCamera.transform.forward;
            forward.y = 0f;
            forward.Normalize();
            Vector3 right = mainCamera.transform.right;
            right.y = 0f;
            right.Normalize();
            return forward * input.z + right * input.x;
        }

        private void ApplyUprightTorque()
        {
            Vector3 currentUp = transform.up;
            Vector3 torqueAxis = Vector3.Cross(currentUp, Vector3.up);
            float angle = Mathf.Asin(Mathf.Clamp(torqueAxis.magnitude, 0f, 1f));
            Vector3 torque = torqueAxis.normalized * (angle * uprightStrength) - body.angularVelocity * uprightDamping;
            body.AddTorque(torque, ForceMode.Acceleration);
        }

        private void ApplyJump()
        {
            if (!jumpRequested)
            {
                return;
            }

            if (isGrounded)
            {
                body.AddForce(Vector3.up * jumpImpulse, ForceMode.VelocityChange);
            }

            jumpRequested = false;
        }
    }
}
