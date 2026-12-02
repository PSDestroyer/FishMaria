using HalvaStudio.Save;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HappyFishing
{
    internal sealed partial class FishingGame : MonoBehaviour
    {
        private enum Screen
        {
            Title, Worlds, Levels, Cast, Waiting, Hook, Catch, Escaped, OutOfBait,
            Pause, Results, Settings, WorldUnlocked, Shop, Rods, Bait, Collection, Fish, Credits, Finished
        }

        private const float MasterPhaseTime = 14f;
        private const int ReelPhase = 2;
        private const float ReelSafeTension = .12f;
        private const float ReelRedTension = .75f;

        private SaveManager saveManager;
        private FishingProfile profile;
        private readonly FishingLocalization language = new FishingLocalization();
        private Screen screen;
        private Screen pausedScreen;
        private Screen shopReturn;
        private Screen baitReturn;
        private Screen rodReturn;
        private Screen settingsReturn;
        private Screen collectionReturn;
        private int world;
        private int level;
        private int inspectedWorld;
        private int inspectedLevel;
        private int inspectedFish;
        private int inspectedRod;
        private int inspectedBait;
        private int species;
        private int castCapacity;
        private float weight;
        private int value;
        private int phase;
        private float elapsed;
        private float indicator;
        private float target;
        private float zoneWidth;
        private float reelProgress;
        private float lineTension;
        private bool fishSurging;
        private float biteDelay;
        private float totalPlayTime;
        private float nextSave;
        private bool dirty;
        private string notice;
        private Gamepad pad;
        private float vibrationEnd;

        private LevelRecord Progress => profile.levels[world * 6 + level];
        private bool IsMaster => species == 15;
        private bool IsFirstCatch
        {
            get
            {
                FishRecord fish = profile.fish[world * 16 + species];
                return fish.caught == 0 && !fish.discovered;
            }
        }
        private bool IsFirstLevel => world == 0 && level == 0;
        private bool IsReeling => phase == ReelPhase;
        private bool ReelNeedsRelease => lineTension >= ReelRedTension;
        private bool ReelHeld => (pad?.rightTrigger.isPressed ?? false) ||
            (Keyboard.current?.rightShiftKey.isPressed ?? false);
        private bool IsFishing => screen == Screen.Cast || screen == Screen.Waiting || screen == Screen.Hook;
        private string CurrentWorld => FishingContent.Worlds[world];
        private string CurrentLocation => FishingContent.Locations[world][level];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void StartGame()
        {
            var root = new GameObject("Happy Fishing");
            DontDestroyOnLoad(root);
            root.AddComponent<FishingGame>();
        }

        private void Awake()
        {
            saveManager = SaveManager.Instance;
            profile = saveManager.saveData.fishing;
            if (profile == null)
            {
                profile = new FishingProfile();
                profile.baitStock[0] = 10;
                saveManager.saveData.fishing = profile;
                MarkDirty();
            }
            profile.Initialize();
            language.Select(profile.language);
            world = inspectedWorld = Mathf.Clamp(profile.selectedWorld, 0, 3);
            CreateView();
            CreateAudio();
            Show(Screen.Title);
        }

        private void Update()
        {
            float delta = Time.unscaledDeltaTime;
            Gamepad currentPad = Gamepad.current;
            if (pad != currentPad)
            {
                if (pad != null && currentPad == null && IsFishing)
                    OpenPause();
                pad?.ResetHaptics();
                pad = currentPad;
            }
            if (vibrationEnd > 0 && Time.unscaledTime >= vibrationEnd)
            {
                pad?.ResetHaptics();
                vibrationEnd = 0;
            }
            if (screen != Screen.Title && screen != Screen.Pause)
                totalPlayTime += delta;
            if (totalPlayTime >= 15)
            {
                RecordPlayTime();
                MarkDirty();
            }
            if (dirty && Time.unscaledTime >= nextSave) Save(false);
            ReadControls();
            UpdateAmbience(delta);
            if (screen == Screen.Waiting)
            {
                elapsed += delta;
                UpdateFigmaWaiting();
                if (elapsed >= biteDelay + BiteDuration) BeginHook();
            }
            else if (screen == Screen.Hook)
            {
                AdvanceHook(delta);
            }
        }

        private void OnApplicationPause(bool paused)
        {
            if (!paused || profile == null) return;
            pad?.ResetHaptics();
            if (IsFishing) OpenPause();
            Save(true);
        }

        private void OnApplicationQuit() => Save(true);

        private void RecordPlayTime()
        {
            int seconds = Mathf.FloorToInt(totalPlayTime);
            profile.playSeconds += seconds;
            totalPlayTime -= seconds;
            dirty |= seconds > 0;
        }

        private void MarkDirty()
        {
            if (!dirty) nextSave = Mathf.Max(nextSave, Time.unscaledTime + 1);
            dirty = true;
        }

        private void Save(bool force)
        {
            if (profile == null) return;
            if (force) RecordPlayTime();
            if (!dirty) return;
            dirty = !saveManager.Save(force);
#if UNITY_SWITCH && !UNITY_EDITOR
            nextSave = Time.unscaledTime + 5.1f;
#else
            nextSave = Time.unscaledTime + 2f;
#endif
        }

        private void OpenPause()
        {
            pausedScreen = screen;
            Show(Screen.Pause);
        }

        private void Show(Screen destination, string message = null)
        {
            screen = destination;
            notice = message;
            SelectMusic();
            SelectAmbience();
            BuildView();
        }

        private void EnterLevel(int requestedLevel)
        {
            fromMap = false;
            world = inspectedWorld;
            level = requestedLevel;
            profile.selectedWorld = world;
            if (profile.bait / 6 != world) profile.bait = world * 6;
            MarkDirty();
            if (!CheckFishingGear()) return;
            if (!CompleteLevelIfReady()) Show(Screen.Cast);
        }

        private string Tr(string source) => language.Text(source);
        private string Tr(string source, params object[] args) => language.Format(source, args);

        private bool CheckFishingGear()
        {
            int rod = FishingContent.RequiredRod(world, level);
            if (profile.rod < rod || !profile.ownedRods[profile.rod])
            {
                rodReturn = Screen.Cast;
                inspectedRod = rod;
                string action = profile.ownedRods[rod] ? "Equip" : "Buy";
                Show(Screen.Rods, Tr("{0} the {1} to fish at {2}.", Tr(action), Tr(FishingContent.Rods[rod]), Tr(CurrentLocation)));
                return false;
            }

            const int marlinBait = 23;
            if (world == 3 && level == 5 && profile.Discovered(world) >= 15 &&
                (profile.bait != marlinBait || profile.baitStock[marlinBait] == 0))
            {
                baitReturn = Screen.Cast;
                inspectedBait = marlinBait;
                string action = profile.baitStock[marlinBait] == 0 ? "Refill" : "Equip";
                Show(Screen.Bait, Tr("{0} Marlin Bait to fish for the Abyssal Marlin.", Tr(action)));
                return false;
            }
            return true;
        }

        private void Cast()
        {
            if (!CheckFishingGear()) return;
            if (profile.bait / 6 != world || profile.baitStock[profile.bait] <= 0)
            {
                Show(Screen.OutOfBait);
                return;
            }
            if (!ChooseFish())
            {
                Show(Screen.Cast, IsFirstLevel ? "Choose bait for Roach or Perch." :
                    "Choose bait and a rod suited to this location.");
                return;
            }
            profile.baitStock[profile.bait]--;
            MarkDirty();
            elapsed = 0;
            biteDelay = Random.Range(1.45f, 4.1f);
            Show(Screen.Waiting);
        }

        private bool ChooseFish()
        {
            int capacity = castCapacity = FishingContent.Capacity[profile.rod];
            int remaining = profile.Discovered(world);
            if (level == 5 && remaining >= 15 && (!Progress.masterKept || Random.value < .2f) &&
                FishingContent.Compatible(profile.bait, world, 15) && capacity >= FishingContent.MinWeight(world, 15))
            {
                species = 15;
            }
            else
            {
                int choices = 0;
                int freshChoices = 0;
                int limit = IsFirstLevel ? 2 : Mathf.Min(15, (level + 1) * 3);
                species = -1;
                for (int i = 0; i < limit; i++)
                {
                    if (!FishingContent.Compatible(profile.bait, world, i) ||
                        capacity < FishingContent.MinWeight(world, i)) continue;
                    if (!profile.fish[world * 16 + i].discovered)
                    {
                        freshChoices++;
                        if (Random.Range(0, freshChoices) == 0) species = i;
                    }
                    else if (freshChoices == 0)
                    {
                        choices++;
                        if (Random.Range(0, choices) == 0) species = i;
                    }
                }
                if (species < 0) return false;
            }
            float max = Mathf.Min(capacity, FishingContent.MaxWeight(world, species));
            float min = FishingContent.MinWeight(world, species);
            if (Progress.best <= FishingContent.WeightGoal(world, level) && max > FishingContent.WeightGoal(world, level) + .1f)
                min = Mathf.Max(min, FishingContent.WeightGoal(world, level) + .1f);
            weight = Mathf.Min(capacity, Mathf.Round(Random.Range(min, max) * 10f) / 10f);
            value = FishingContent.FishValue(world, species, weight);
            return true;
        }

        // The bite begins at the end of the approach. The hook timer starts after the tug.
        private const float BiteDuration = .84f;

        private void BeginHook()
        {
            phase = 0;
            StartHookPhase();
            PlayCue(2);
            Pulse(.14f, .24f);
        }

        private void StartHookPhase()
        {
            elapsed = 0;
            indicator = phase == 1 ? 1f : 0f;
            target = phase == 0 ? Random.Range(.37f, .65f) : .5f;
            if (IsMaster)
            {
                zoneWidth = (phase == 1 ? .36f : .40f) + (profile.easy ? .08f : 0f);
            }
            else
            {
                float relativeWeight = weight / castCapacity;
                zoneWidth = Mathf.Clamp(.35f - .12f * relativeWeight - .014f * level
                    + (profile.easy ? .09f : 0), .13f, .42f);
            }
            Show(Screen.Hook);
        }

        private void AdvanceHook(float delta)
        {
            elapsed += delta;
            if (IsReeling)
            {
                AdvanceReel(delta);
                return;
            }
            float timeLimit = IsMaster ? MasterPhaseTime : 7f;
            float speed = IsMaster
                ? (profile.easy ? .29f : .36f) + .04f * phase
                : (profile.easy ? .61f : .80f) + .075f * level;
            float travel = Mathf.PingPong(elapsed * speed, 1f);
            indicator = phase == 1 ? 1f - travel : travel;
            if (phase == 1) target = .5f + .07f * Mathf.Sin(elapsed * 1.2f);
            RepaintMeter(1f - elapsed / timeLimit);
            if (elapsed >= timeLimit) Escape();
        }

        private void AdvanceReel(float delta)
        {
            const float reactionTime = .40f;
            const float slackDrift = .08f;
            float cycle = elapsed % 5.1f;
            bool shortBursts = species % 2 == 1;
            float timeSinceTug = shortBursts
                ? cycle - (cycle >= 3f ? 3f : 1.20f)
                : cycle - 1.35f;
            float tugDuration = shortBursts ? .95f : 1.40f;
            bool surging = timeSinceTug >= 0f && timeSinceTug < tugDuration;
            if (surging && !fishSurging) Pulse(.20f, .38f);
            fishSurging = surging;

            bool reeling = ReelHeld;
            if (!reeling)
            {
                lineTension = Mathf.Max(0f, lineTension - delta * .8f);
                reelProgress = Mathf.Max(0f, reelProgress - delta * slackDrift);
            }
            else
            {
                if (fishSurging && timeSinceTug >= reactionTime)
                    lineTension = Mathf.Min(1f, lineTension + delta * (profile.easy ? .72f : 1.12f));
                if (!ReelNeedsRelease)
                    reelProgress = Mathf.Min(1f, reelProgress + delta * (fishSurging ? .14f : .34f));
            }

            if (lineTension >= 1f) Escape();
            else if (reelProgress >= 1f)
            {
                Pulse(.19f, .4f);
                PlayCatchCue();
                Show(Screen.Catch);
            }
            else PaintReel(reeling);
        }

        private bool InsideZone => Mathf.Abs(indicator - target) <= zoneWidth * .5f;

        private void Strike()
        {
            if (IsReeling) return;
            if (!InsideZone)
            {
                if (IsMaster) Pulse(.10f, .10f);
                else Escape();
                return;
            }

            Pulse(.19f, .4f);
            if (IsMaster && phase == 0)
            {
                phase = 1;
                StartHookPhase();
                return;
            }

            phase = ReelPhase;
            elapsed = reelProgress = lineTension = 0f;
            fishSurging = false;
            Show(Screen.Hook);
        }

        private void Escape()
        {
            PlayCue(4);
            Pulse(.21f, .16f);
            Show(Screen.Escaped);
        }

        private void ResolveCatch(bool keep)
        {
            FishRecord fish = profile.fish[world * 16 + species];
            fish.caught++;
            fish.best = Mathf.Max(fish.best, weight);
            profile.totalFish++;
            Progress.caught++;
            Progress.best = Mathf.Max(Progress.best, weight);
            if (keep)
            {
                if (!fish.discovered)
                {
                    fish.discovered = true;
                    fish.showDiscovery = true;
                    Progress.newSpecies++;
                }
                fish.stored++;
                if (IsMaster) Progress.masterKept = true;
            }
            else
            {
                profile.coins += value;
                Progress.coins += value;
            }
            MarkDirty();
            if (!CompleteLevelIfReady() && !TryShowFinale()) Show(Screen.Cast);
        }

        private bool CompleteLevelIfReady()
        {
            if (Progress.complete || FishingContent.CompletedObjectives(Progress, world, level) != LevelObjectives.All)
                return false;
            Progress.complete = true;
            if (level < 5) profile.levels[world * 6 + level + 1].showUnlock = true;
            int reward = FishingContent.Reward(world, level);
            profile.coins += reward;
            Progress.coins += reward;
            MarkDirty();
            Save(true);
            Show(Screen.Results);
            effectsSource.PlayOneShot(levelCompleteCue);
            return true;
        }

        private void ContinueAfterResults()
        {
            if (TryShowFinale()) return;
            if (world < 3 && profile.Discovered(world) == 16 && !profile.announced[world])
            {
                Show(Screen.WorldUnlocked);
                return;
            }
            ReturnToLevels();
        }

        private void OpenWorlds()
        {
            for (int previousWorld = 0; previousWorld < 3; previousWorld++)
            {
                if (profile.Discovered(previousWorld) < 16 || profile.announced[previousWorld] ||
                    !profile.levels[previousWorld * 6 + 5].complete) continue;
                world = previousWorld;
                Show(Screen.WorldUnlocked);
                return;
            }
            if (!TryShowFinale()) Show(Screen.Worlds);
        }

        private bool TryShowFinale()
        {
            if (profile.announced[3] || !profile.levels[23].complete) return false;
            foreach (FishRecord fish in profile.fish)
                if (!fish.discovered) return false;
            world = 3;
            Show(Screen.Finished);
            return true;
        }

        private void CloseFinale()
        {
            profile.announced[world] = true;
            inspectedWorld = world;
            MarkDirty();
            Save(true);
            Show(Screen.Worlds);
        }

        private void ReturnToLevels()
        {
            inspectedWorld = world;
            inspectedLevel = level < 5 && Progress.complete ? level + 1 : level;
            Show(Screen.Levels);
        }

        private void OpenShop(Screen origin, string message = null)
        {
            shopReturn = origin;
            Show(Screen.Shop, message);
        }

        private void OpenRods(Screen origin)
        {
            rodReturn = origin;
            inspectedRod = profile.rod;
            Show(Screen.Rods);
        }

        private void CloseBait()
        {
            bool ready = profile.bait / 6 == world && profile.baitStock[profile.bait] > 0;
            Show(baitReturn == Screen.OutOfBait && ready ? Screen.Cast : baitReturn);
        }

        private void NextBaitWorld()
        {
            inspectedBait = (inspectedBait / 6 + 1) % 4 * 6;
            Show(Screen.Bait);
        }

        private void OpenBait(Screen origin)
        {
            baitReturn = origin;
            inspectedBait = origin != Screen.Shop && profile.bait / 6 != world ? world * 6 : profile.bait;
            Show(Screen.Bait);
        }

        private void OpenCollection(Screen origin)
        {
            collectionReturn = origin;
            collectionFilter = -1;
            collectionPage = 0;
            inspectedFish = 0;
            inspectedWorld = 0;
            Show(Screen.Collection);
        }

        private void Pulse(float seconds, float strength)
        {
            if (!profile.vibration || pad == null) return;
            pad.SetMotorSpeeds(strength, strength * .7f);
            vibrationEnd = Time.unscaledTime + seconds;
        }
    }
}
