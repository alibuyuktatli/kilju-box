using UnityEngine;

namespace KiljuBox
{
    class KiljuFreeze : MonoBehaviour
    {
        private Rigidbody rb;
        private Collider crateCollider;
        private Collider[] itemColliders;
        private bool[] originalTriggerStates;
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
            itemColliders = GetComponentsInChildren<Collider>(true);
            originalTriggerStates = new bool[itemColliders.Length];
            rb.isKinematic = true;
            rb.detectCollisions = true;
            for (int i = 0; i < itemColliders.Length; i++)
            {
                Collider itemCollider = itemColliders[i];
                if (itemCollider == null) continue;
                originalTriggerStates[i] = itemCollider.isTrigger;
                // Keep bottles raycastable for pickup without pushing the car or other crates.
                itemCollider.isTrigger = true;
                if (crateCollider != null)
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
            for (int i = 0; i < itemColliders.Length; i++)
            {
                Collider itemCollider = itemColliders[i];
                if (itemCollider == null) continue;
                itemCollider.isTrigger = originalTriggerStates[i];
                if (crateCollider != null)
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