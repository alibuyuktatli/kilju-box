using UnityEngine;

namespace KiljuBox
{
    class KiljuFreeze : MonoBehaviour
    {
        private Rigidbody rb;
        private Collider crateCollider;
        private Collider[] itemColliders;
        private Transform crate;
        private bool released;

        void Awake()
        {
            rb = GetComponent<Rigidbody>();
        }

        public void Attach(Transform crateTransform, Collider containerCollider)
        {
            crate = crateTransform;
            crateCollider = containerCollider;
            itemColliders = GetComponentsInChildren<Collider>();
            rb.isKinematic = true;
            rb.detectCollisions = true;
            foreach (Collider itemCollider in itemColliders)
            {
                if (itemCollider != null && crateCollider != null)
                    Physics.IgnoreCollision(itemCollider, crateCollider, true);
            }
        }

        void FixedUpdate()
        {
            if (!released && transform.parent == crate)
            {
                rb.detectCollisions = true;
                rb.isKinematic = true;
            }
        }

        public void Release()
        {
            if (released) return;
            released = true;
            foreach (Collider itemCollider in itemColliders)
            {
                if (itemCollider != null && crateCollider != null)
                    Physics.IgnoreCollision(itemCollider, crateCollider, false);
            }
            if (rb != null)
            {
                rb.isKinematic = false;
                rb.detectCollisions = true;
            }
        }

        void OnDestroy()
        {
            if (itemColliders != null)
                Release();
        }
    }
}