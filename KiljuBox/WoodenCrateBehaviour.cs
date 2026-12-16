using HutongGames.PlayMaker;
using MSCLoader;
using MSCLoader.Helper;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace KiljuBox
{
    public class WoodenCrateBehaviour : MonoBehaviour
    {
        public static readonly Vector3 NO_SECURE_COLLIDER_CENTER = new Vector3(-0.001619838f, 0.006906725f, 0.08727966f);
        public static readonly Vector3 NO_SECURE_COLLIDER_SIZE = new Vector3(0.4230931f, 0.2580905f, 0.1740216f);

        public static readonly Vector3 SECURE_COLLIDER_CENTER = new Vector3(-0.001620293f, 0.006906748f, 0.1298048f);
        public static readonly Vector3 SECURE_COLLIDER_SIZE = new Vector3(0.4230931f, 0.2580905f, 0.2590722f);

        public static readonly List<Vector3> SLOT_POSITIONS = new List<Vector3>
        {
            new Vector3(-0.12f, -0.045f, slotHeight),
            new Vector3(-0.12f, 0.075f, slotHeight),
            new Vector3(0f, -0.045f, slotHeight),
            new Vector3(0f, 0.073f, slotHeight),
            new Vector3(0.12f, -0.045f, slotHeight),
            new Vector3(0.12f, 0.075f, slotHeight)
        };

        public bool isSecured = false;
        const float slotHeight = 0.13f;
        public List<GameObject> slots = new List<GameObject>();
        public GameObject lid;
        public Collider collider;

        // bottle save states
        public string[] bottleIDs = new string[6];
        public bool loading = true;
        private List<GameObject> allCrates;

        int GetEmptySlot()
        {
            for (int i = 0; i < SLOT_POSITIONS.Count; i++)
            {
                Vector3 position = SLOT_POSITIONS[i];
                if (!slots.Any(item => item != null &&
                    (item.transform.localPosition - position).sqrMagnitude < 0.0001f))
                {
                    return i;
                }
            }
            return -1;
        }

        public void SetKiljuFreeze(GameObject obj, bool set, float destroyDelay = 0f)
        {
            if (set)
            {
                obj.AddComponent<KiljuFreeze>().Attach(transform, collider);
            }
            else
            {
                KiljuFreeze freezeComponent = obj.GetComponent<KiljuFreeze>();
                if (freezeComponent != null)
                {
                    freezeComponent.Release();
                    Destroy(freezeComponent, destroyDelay);
                }
            }
        }

        public void RemoveKilju(int index, bool spilling = false)
        {
            GameObject kilju = slots[index];
            kilju.tag = "ITEM";
            kilju.layer = 19;
            SetKiljuFreeze(kilju, false, spilling ? 1f : 0f);
            kilju.transform.parent = null;
            slots.RemoveAt(index);
        }

        public void SetLid(bool action)
        {
            lid.GetComponent<MeshRenderer>().enabled = action;
            this.isSecured = action;
            foreach (GameObject item in slots)
            {
                if (item != null && item.transform.parent == transform)
                {
                    item.tag = action ? "Untagged" : "ITEM";
                    item.layer = action ? 2 : 19;
                }
            }
            if (this.isSecured == true)
            {
                this.gameObject.GetComponent<BoxCollider>().center = SECURE_COLLIDER_CENTER;
                this.gameObject.GetComponent<BoxCollider>().size = SECURE_COLLIDER_SIZE;
            }
            else
            {
                this.gameObject.GetComponent<BoxCollider>().center = NO_SECURE_COLLIDER_CENTER;
                this.gameObject.GetComponent<BoxCollider>().size = NO_SECURE_COLLIDER_SIZE;
            }
        }

        public void Init(List<GameObject> crates)
        {
            allCrates = crates;
            collider = GetComponent<Collider>();
            lid = this.transform.Find("lid").gameObject;
            SetLid(isSecured);
            StartCoroutine(LoadBottles());
        }

        IEnumerator LoadBottles()
        {
            List<string> remainingIDs = bottleIDs.Where(id => !string.IsNullOrEmpty(id)).ToList();
            if (remainingIDs.Count > 0)
            {
                //yield return new WaitForSeconds(1f);
                foreach (GameObject gameObject in GameObject.FindGameObjectsWithTag("ITEM"))
                {
                    if (CanProcessItem(gameObject))
                    {
                        FsmString id = gameObject.GetFsmID();
                        if (id != null && remainingIDs.Contains(id.Value) && AddKilju(gameObject) >= 0)
                        {
                            remainingIDs.Remove(id.Value);
                        }
                    }
                    yield return null;
                }
            }
            yield return new WaitForFixedUpdate();
            this.loading = false;
            bottleIDs = new string[6];
            yield break;
        }

        void Update()
        {
            for (int i = slots.Count - 1; i >= 0; i--)
            {
                GameObject item = slots[i];
                if (item == null)
                {
                    slots.RemoveAt(i);
                }
                else if (item.transform.parent != transform)
                {
                    SetKiljuFreeze(item, false);
                    if (item.transform.parent == null)
                    {
                        item.tag = "ITEM";
                        item.layer = 19;
                    }
                    slots.RemoveAt(i);
                }
            }

            if (!loading && !isSecured && IsUpsideDown())
            {
                while (slots.Count > 0)
                    RemoveKilju(slots.Count - 1, true);
            }

            if (this.collider != null && UnifiedRaycast.GetHit(this.collider))
            {
                PlayMakerGlobals.Instance.Variables.FindFsmBool("GUIuse").Value = true;
                PlayMakerGlobals.Instance.Variables.FindFsmString("GUIinteraction").Value = this.isSecured ? "Open lid" : "Close lid";

                if (cInput.GetButtonDown("Use"))
                {
                    this.SetLid(!this.isSecured);
                }
            }
        }

        private bool IsUpsideDown()
        {
            return Vector3.Dot(transform.forward, Vector3.up) < -0.5f;
        }

        public static bool CanProcessItem(GameObject gameObject)
        {
            return gameObject.name.Contains("kilju") || gameObject.name.Contains("plastic can") || gameObject.name.Contains("juice");
        }

        private int AddKilju(GameObject gameObject)
        {
            if (gameObject.GetComponent<KiljuFreeze>() != null ||
                (gameObject.transform.parent != null &&
                 gameObject.transform.parent.GetComponent<WoodenCrateBehaviour>() != null))
                return -1;

            FsmString id = gameObject.GetFsmID();
            if (id == null || string.IsNullOrEmpty(id.Value) || gameObject.GetComponent<Rigidbody>() == null)
            {
                ModConsole.Error("KiljuBox: Cannot store " + gameObject.name + " without a valid item ID and Rigidbody.");
                return -1;
            }
            int emptySlot = GetEmptySlot();
            if (emptySlot >= 0)
            {
                gameObject.transform.position = this.transform.position + this.transform.rotation * (SLOT_POSITIONS[emptySlot]);
                gameObject.transform.rotation = this.transform.rotation;
                gameObject.tag = isSecured ? "Untagged" : "ITEM";
                gameObject.layer = isSecured ? 2 : 19;
                gameObject.transform.parent = this.transform;
                SetKiljuFreeze(gameObject, true);
                slots.Add(gameObject);
            }
            return emptySlot;
        }

        private void OnCollisionEnter(Collision other)
        {
            if (loading) return;
            if (allCrates.Any(crate => crate != null && crate.GetComponent<WoodenCrateBehaviour>().loading)) return;
            if (isSecured) return;
            if (IsUpsideDown()) return;
            if (slots.Count >= 6) return;
            if (slots.Contains(other.gameObject)) return;
            GameObject player = GameObject.Find("PLAYER");
            if (player != null && other.gameObject.transform.root == player.transform) return;

            if (CanProcessItem(other.gameObject))
            {
                AddKilju(other.gameObject);
            }
        }
    }
}