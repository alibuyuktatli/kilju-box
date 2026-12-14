using MSCLoader;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace KiljuBox
{
    public class KiljuBox : Mod
    {
        //Mod config
        public override string ID => "KiljuBox";
        public override string Name => "KiljuBox";
        public override string Author => "alibuyuktatli";
        public override string Version => "1.600";
        public override string Description => "This mod adds wooden crates to the entrance of the house that can be used to carry kilju. You can change crate count from settings";

        public List<GameObject> crates = new List<GameObject>();
        public GameObject cratePrefab;
        public static Vector3 SPAWN_POSITION = new Vector3(-14f, -0.3f, 12.2f);
        public static Vector3 SPAWN_ROTATION = new Vector3(270f, 89.34943f, 0f);

        //Settings
        SettingsSliderInt totalCrateCountSlider;
        bool canSave;

        public override void ModSetup()
        {
            SetupFunction(Setup.ModSettings, ModSettings);
            //SetupFunction(Setup.Update, Update);
            SetupFunction(Setup.OnLoad, OnLoad);
            SetupFunction(Setup.OnSave, OnSave);
        }

        public void ModSettings()
        {
            Settings.AddHeader("Total crate count");
            totalCrateCountSlider = Settings.AddSlider("totalCrateCount", "Total crate count", 1, 10, 5);
            Settings.AddHeader("Reset crate locations");
            Settings.AddButton("Reset", ResetCrateData);
        }

        public void ResetCrateData()
        {
            if (ModLoader.CurrentScene == CurrentScene.MainMenu)
            {
                SaveUtility.Remove();
                return;
            }

            if (!canSave || cratePrefab == null)
            {
                ModConsole.Error("KiljuBox: Cannot reset crates before the game is ready.");
                return;
            }
            if (crates.Any(crate => crate == null || crate.transform.parent != null ||
                crate.GetComponent<WoodenCrateBehaviour>() == null ||
                crate.GetComponent<WoodenCrateBehaviour>().loading ||
                crate.GetComponent<WoodenCrateBehaviour>().missingBottles))
            {
                ModConsole.Error("KiljuBox: Cannot reset crates while they are loading, missing bottles, or being held.");
                return;
            }

            int count = (int)totalCrateCountSlider.GetValue();
            while (crates.Count > count)
            {
                int index = crates.Count - 1;
                GameObject crate = crates[index];
                WoodenCrateBehaviour behaviour = crate.GetComponent<WoodenCrateBehaviour>();
                behaviour.enabled = false;
                while (behaviour.slots.Count > 0)
                    behaviour.RemoveKilju(behaviour.slots.Count - 1);
                crates.RemoveAt(index);
                UnityEngine.Object.Destroy(crate);
            }

            for (int i = 0; i < count; i++)
            {
                Vector3 position = GetSpawnPosition(i);
                if (i < crates.Count)
                {
                    GameObject crate = crates[i];
                    crate.transform.position = position;
                    crate.transform.eulerAngles = SPAWN_ROTATION;
                    Rigidbody body = crate.GetComponent<Rigidbody>();
                    if (body != null)
                    {
                        body.velocity = Vector3.zero;
                        body.angularVelocity = Vector3.zero;
                    }
                }
                else
                {
                    CreateCrate(position, SPAWN_ROTATION, new string[6], false);
                }
            }
            ModConsole.Print("KiljuBox: Crates reset by the family house.");
        }

        private static Vector3 GetSpawnPosition(int index)
        {
            return SPAWN_POSITION + new Vector3(0f, index * 0.27f, 0f);
        }

        public void CreateCrate(Vector3 position, Vector3 rotation, string[] bottleIDs, bool isSecured)
        {
            GameObject crate = UnityEngine.Object.Instantiate<GameObject>(cratePrefab);

            WoodenCrateBehaviour behaviour = crate.AddComponent<WoodenCrateBehaviour>();
            behaviour.bottleIDs = bottleIDs;
            behaviour.isSecured = isSecured;
            
            crate.name = "Wooden Crate(itemx)";
            crate.layer = 19;
            crate.tag = "PART";
            crate.transform.transform.localPosition = position;
            crate.transform.localEulerAngles = rotation;
            crates.Add(crate);

            behaviour.Init();
        }
        /*public void Update()
        {
            try
            {
                RaycastHit hitInfo;
                bool hit = (Physics.Raycast(
                    Camera.main.ScreenPointToRay(Input.mousePosition),
                    out hitInfo,
                    1,
                    1 << 19)
                    && hitInfo.transform.gameObject.GetComponent<WoodenCrateBehaviour>() != null);

                if (hit)
                {
                    WoodenCrateBehaviour crateBehaviour = hitInfo.transform.gameObject.GetComponent<WoodenCrateBehaviour>();
                    if (crateBehaviour != null) // smh
                    {
                        PlayMakerGlobals.Instance.Variables.FindFsmBool("GUIuse").Value = true;
                        PlayMakerGlobals.Instance.Variables.FindFsmString("GUIinteraction").Value = crateBehaviour.isSecured ? "Open lid" : "Close lid";

                        if (cInput.GetButtonDown("Use"))
                        {
                            crateBehaviour.SetLid(!crateBehaviour.isSecured);
                        }
                    }
                }
            } catch { }
        }*/

        public void OnLoad()
        {
            canSave = false;
            cratePrefab = null;
            AssetBundle woodCrateBundle = LoadAssets.LoadBundle(this, "kiljubox.unity3d");
            if (woodCrateBundle == null)
            {
                ModConsole.Error("KiljuBox: Could not load Assets\\KiljuBox\\kiljubox.unity3d.");
                return;
            }
            cratePrefab = woodCrateBundle.LoadAsset("woodencrate.prefab") as GameObject;
            woodCrateBundle.Unload(false);
            if (cratePrefab == null)
            {
                ModConsole.Error("KiljuBox: woodencrate.prefab was not found in the asset bundle.");
                return;
            }

            crates.Clear();
            List<WoodenCrateSaveData> crateSaveData = WoodenCrateSaveUtility.Load();
            if (crateSaveData == null)
            {
                ModConsole.Error("KiljuBox: Crate save could not be loaded; it will not be overwritten.");
                return;
            }
            if (crateSaveData.Count > 0)
            {
                for(int i = 0; i < crateSaveData.Count; i++)
                {
                    WoodenCrateSaveData data = crateSaveData[i];
                    CreateCrate(data.position, data.rotation, data.bottleIDs, data.isSecured);
                }
            } else {
                for(int i = 0; i < (int)totalCrateCountSlider.GetValue(); i++)
                {
                    CreateCrate(GetSpawnPosition(i), SPAWN_ROTATION, new string[6], false);
                }
            }
            canSave = true;
        }

        public void OnSave()
        {
            if (!canSave || crates.Count == 0 || crates.Any(crate =>
                crate.GetComponent<WoodenCrateBehaviour>().loading ||
                crate.GetComponent<WoodenCrateBehaviour>().missingBottles))
            {
                ModConsole.Error("KiljuBox: Crates are not ready or saved bottles were not found; keeping the previous crate save.");
                return;
            }
            WoodenCrateSaveUtility.Save(crates);
        }
    }
}
