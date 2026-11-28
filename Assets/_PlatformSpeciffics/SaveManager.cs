using System;
using System.Collections.Generic;
using UnityEngine;
using _Assets._PlatformSpeciffics.Switch;
using System.IO;

namespace HalvaStudio.Save
{
    public class SaveManager : Singleton<SaveManager>
    {
        public SaveData saveData;
        [SerializeField] private SaveData defaultSaveData;

        public override void AwakeInit()
        {
            Debug.Log("Initializing SaveManager...");
            Load();
        }

        private void Load()
        {
#if UNITY_SWITCH && !UNITY_EDITOR
            NintendoSave.Initialize();
            saveData = (SaveData)LoadSwitch(typeof(SaveData));
#else
            saveData = (SaveData)LoadEditor(typeof(SaveData));
#endif
        }

        public bool Save(bool forceSave = false)
        {
#if UNITY_SWITCH && !UNITY_EDITOR
            return SaveSwitch(saveData, forceSave);
#else
            return SaveEditor(saveData);
#endif
        }

        #region Local file

        public bool SaveEditor(object saveObject)
        {
            try
            {
                string jsonFile = JsonUtility.ToJson(saveObject);
                string savePath = GetSavePath();

                string temporaryPath = savePath + ".tmp";
                File.WriteAllText(temporaryPath, jsonFile);
                if (File.Exists(savePath))
                    File.Replace(temporaryPath, savePath, null);
                else
                    File.Move(temporaryPath, savePath);

                return true;
            }
            catch (Exception e)
            {
                Debug.LogError("Error saving data: " + e.Message);
                return false;
            }
        }

        private string GetSavePath()
        {
            return Path.Combine(Application.persistentDataPath, "save.json");
        }

        public object LoadEditor(System.Type objectType)
        {
            string savePath = GetSavePath();
            object returnObject = null;

            if (File.Exists(savePath))
            {
                try
                {
                    string jsonFile = File.ReadAllText(savePath);
                    returnObject = JsonUtility.FromJson(jsonFile, objectType);
                }
                catch (Exception e)
                {
                    Debug.LogError("Error loading data: " + e.Message);
                    returnObject = defaultSaveData ?? new SaveData();
                }
            }
            else
            {
                Debug.Log("Save file not found. Using default data.");
                returnObject = defaultSaveData ?? new SaveData();
            }

            return returnObject ?? defaultSaveData ?? new SaveData();
        }

        #endregion
#if UNITY_SWITCH && !UNITY_EDITOR
        #region Switch

        public bool SaveSwitch(object saveObject, bool forceSave = false)
        {
            try
            {
                string jsonFile = JsonUtility.ToJson(saveObject);
                return NintendoSave.Save(jsonFile, forceSave);
            }
            catch (Exception e)
            {
                Debug.LogError("Error saving data: " + e.Message);
                return false;
            }
        }

        public object LoadSwitch(System.Type objectType)
        {
            bool successful = false;
            string jsonFile = NintendoSave.Load(ref successful);

            if (jsonFile == null)
            {
                Debug.Log("Save file not found. Using default data.");
                return defaultSaveData ?? new SaveData();
            }

            try
            {
                return JsonUtility.FromJson(jsonFile, objectType) ?? defaultSaveData ?? new SaveData();
            }
            catch (Exception e)
            {
                Debug.LogError("Error deserializing data: " + e.Message);
                return defaultSaveData ?? new SaveData();
            }
        }

        #endregion
#endif
        [System.Serializable]
        public class SaveData : ISerializationCallbackReceiver
        {
            public HappyFishing.FishingProfile fishing;
            [Header("Player Data")]
            public int money;
            public int currentWeaponID;

            [Header("Settings")]
            public int lookSensitivity;
            public string difficulty;
            public float soundLevel;
            public float musicLevel;
            public bool vibrationsState;
            public bool indicatorState;

            public int currentLevel;
            public int GiftCount;
            // public List<int> giftColected;
            // public List<int> missionStars;
            public float averagRating;
            public int[] rating;
    
            //Player Data
            public bool canAirHit;
            public bool canSwim;
            public bool canDash;
            public bool canParachute;
            public bool canJetPack;
            
            
            
            [NonSerialized] public Dictionary<string, bool> boughtCars = new Dictionary<string, bool>();
            [SerializeField] private List<string> boughtCarNames = new List<string>();
            [SerializeField] private List<bool> boughtCarValues = new List<bool>();

            public void OnBeforeSerialize()
            {
                boughtCarNames ??= new List<string>();
                boughtCarValues ??= new List<bool>();
                boughtCarNames.Clear();
                boughtCarValues.Clear();
                if (boughtCars == null) return;
                foreach (var car in boughtCars)
                {
                    boughtCarNames.Add(car.Key);
                    boughtCarValues.Add(car.Value);
                }
            }

            public void OnAfterDeserialize()
            {
                boughtCars = new Dictionary<string, bool>();
                if (boughtCarNames == null || boughtCarValues == null) return;
                for (int i = 0; i < Math.Min(boughtCarNames.Count, boughtCarValues.Count); i++)
                    boughtCars[boughtCarNames[i]] = boughtCarValues[i];
            }
        }

        #region Custom Methods

        public void SaveCar(string carName, bool isBought)
        {
            if (saveData.boughtCars == null)
            {
                saveData.boughtCars = new Dictionary<string, bool>();
            }

            saveData.boughtCars[carName] = isBought;
        }

        public bool IsCarBought(string carName)
        {
            return saveData.boughtCars.ContainsKey(carName) && saveData.boughtCars[carName];
        }

        #endregion
    }
}
