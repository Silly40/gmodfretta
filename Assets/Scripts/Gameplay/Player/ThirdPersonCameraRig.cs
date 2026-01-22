using UnityEngine;

namespace SealcoatGame.Gameplay.Player
{
    [DisallowMultipleComponent]
    public class ThirdPersonCameraRig : MonoBehaviour
    {
        public Transform target;
        public Vector3 offset = new Vector3(0f, 3.25f, -5.5f);
        public float followSmooth = 8f;
        public float rotationSmooth = 12f;
        public float lookHeight = 1.4f;
        public bool allowMouseLook = true;
        public float mouseSensitivity = 2.5f;
        public float minPitch = -10f;
        public float maxPitch = 55f;

        private float yaw;
        private float pitch = 18f;

        private void LateUpdate()
        {
            if (target == null)
            {
                return;
            }

            if (allowMouseLook)
            {
                yaw += Input.GetAxis("Mouse X") * mouseSensitivity;
                pitch -= Input.GetAxis("Mouse Y") * mouseSensitivity;
                pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
            }

            Quaternion orbit = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 desiredPosition = target.position + orbit * offset;
            transform.position = Vector3.Lerp(transform.position, desiredPosition, followSmooth * Time.deltaTime);

            Vector3 lookTarget = target.position + Vector3.up * lookHeight;
            Quaternion desiredRotation = Quaternion.LookRotation(lookTarget - transform.position, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, desiredRotation, rotationSmooth * Time.deltaTime);
        }
    }
}
