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
        public override string Description => "Adds wooden crates for carrying kilju. New crates appear near the player.";
        public override Game SupportedGames => Game.MyWinterCar;

        public List<GameObject> crates = new List<GameObject>();
        public GameObject cratePrefab;
        public static Vector3 SPAWN_ROTATION = new Vector3(270f, 89.34943f, 0f);

        //Settings
        SettingsSliderInt totalCrateCountSlider;
        bool resetPending;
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
            SaveUtility.Remove();
            resetPending = true;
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
            resetPending = false;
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
                GameObject player = GameObject.Find("PLAYER");
                if (player == null)
                {
                    ModConsole.Error("KiljuBox: PLAYER was not found; crates were not spawned.");
                    return;
                }
                for(int i = 0; i < (int)totalCrateCountSlider.GetValue(); i++)
                {
                    Vector3 offset = new Vector3((i % 5 - 2) * 0.6f, 0.5f, 1.5f + (i / 5) * 0.6f);
                    CreateCrate(player.transform.position + offset, SPAWN_ROTATION, new string[6], false);
                }
            }
            canSave = true;
        }

        public void OnSave()
        {
            if (resetPending)
                return;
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
