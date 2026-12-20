using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;

[InitializeOnLoad]
public static class MichaelChangFormalSceneValidation
{
    const string Key = "MichaelChangFormalRunning";
    const string ScenePath = "Assets/_Project/Scenes/01_Game.unity";
    [Serializable] public class Finding { public string name; public bool passed; public string actual; public string expected; }
    [Serializable] public class Difficulty
    {
        public int level;
        public float proposalRock, actualRock, measuredRock, warningSeconds;
        public int proposalFloors, actualFloors;
        public float proposalBlink, actualBlink, measuredBlink;
        public bool differsFromProposal;
        public List<float> rockTimes = new List<float>();
        public List<float> zoneBRockTimes = new List<float>();
        public List<float> blinkTimes = new List<float>();
    }
    [Serializable] public class AudioCheck
    {
        public int level; public string action, clip; public int echoPlayCalls;
        public bool sourcePlaying; public float sourceVolume, rms, peak;
    }
    [Serializable] public class Result
    {
        public string version = "20261220.1";
        public string status = "running";
        public string scene = ScenePath;
        public string method = "正式場景 Play 模式，自動定位至教學區、卡片與門；不修改或儲存正式場景。不是人工走路、死亡、手機或五人試玩驗收。";
        public List<Finding> checks = new List<Finding>();
        public List<Difficulty> difficulty = new List<Difficulty>();
        public List<AudioCheck> audio = new List<AudioCheck>();
    }
    static Result result;
    static CorridorStageController stages;
    static EchoPresenter echo;
    static PlayerController player;
    static PlayerInventory inventory;
    static CharacterController capsule;
    static DoorTrigger[] doors;
    static EchoHintZone[] zones;
    static Dictionary<int, int> opened = new Dictionary<int, int>();
    static Dictionary<int, int> locked = new Dictionary<int, int>();
    static Dictionary<AudioClip, int> sounds = new Dictionary<AudioClip, int>();
    static HashSet<StylizedFallingRockBehaviour> seenRocks = new HashSet<StylizedFallingRockBehaviour>();
    static int phase, level, zoneIndex, soundBaseline, doorBaseline, lockedBaseline;
    static double next, deadline;
    static float studyEnd;
    static bool lastPower;
    static ElectricFloor observedTile;
    static Difficulty sample;
    static string reportPath;
    static readonly float[] audioBuffer = new float[1024];
    static AudioClip sampledClip;
    static float sampledRms, sampledPeak;

    static MichaelChangFormalSceneValidation() { EditorApplication.update += Tick; }
    [MenuItem("G13/張智瑜/驗證正式場景提示音效與難度（不儲存場景）")]
    public static void Run()
    {
        if (EditorApplication.isPlaying) throw new Exception("Please leave Play mode before starting.");
        if (EditorSceneManager.GetSceneManagerSetup().Any(s => s.isLoaded) &&
            Enumerable.Range(0, UnityEngine.SceneManagement.SceneManager.sceneCount).Any(i => UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty))
            throw new Exception("Unsaved scene detected; save or discard it manually before testing.");
        result = new Result(); phase = 0; level = 0; zoneIndex = 0;
        opened.Clear(); locked.Clear(); sounds.Clear(); seenRocks.Clear(); sample = null;
        reportPath = Environment.GetEnvironmentVariable("MichaelChang_FORMAL_REPORT");
        if (string.IsNullOrEmpty(reportPath)) reportPath = Path.GetFullPath("../FormalSceneValidation.json");
        next = 0; deadline = EditorApplication.timeSinceStartup + 180;
        EditorSceneManager.OpenScene(ScenePath);
        SessionState.SetBool(Key, true);
        EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        if (!SessionState.GetBool(Key, false) || !EditorApplication.isPlaying || EditorApplication.isCompiling) return;
        if (result == null)
        {
            // EnterPlaymode 的網域重載會清掉 static；SessionState 保留執行要求。
            result = new Result(); phase = 0; level = 0; zoneIndex = 0; sample = null;
            opened.Clear(); locked.Clear(); sounds.Clear(); seenRocks.Clear();
            reportPath = Environment.GetEnvironmentVariable("MichaelChang_FORMAL_REPORT");
            if (string.IsNullOrEmpty(reportPath)) reportPath = Path.GetFullPath("../FormalSceneValidation.json");
            next = 0; deadline = EditorApplication.timeSinceStartup + 180;
        }
        try
        {
            if (EditorApplication.timeSinceStartup > deadline) throw new Exception("Formal validation timed out.");
            if (echo != null && echo.soundSource != null) SampleAudio(echo.soundSource);
            if (sample != null) ObserveDifficulty();
            if (EditorApplication.timeSinceStartup < next) return;
            switch (phase)
            {
                case 0:
                    stages = UnityEngine.Object.FindAnyObjectByType<CorridorStageController>();
                    player = UnityEngine.Object.FindAnyObjectByType<PlayerController>();
                    if (stages == null || player == null) throw new Exception("Formal scene is missing stage controller or player.");
                    echo = stages.echoPresenter;
                    if (echo == null) throw new Exception("Formal ECHO reference is missing.");
                    inventory = player.GetComponent<PlayerInventory>(); capsule = player.GetComponent<CharacterController>();
                    if (inventory == null || capsule == null) throw new Exception("Player inventory or collider is missing.");
                    player.InputEnabled = false; player.lockCursor = false; Cursor.lockState = CursorLockMode.None;
                    doors = new DoorTrigger[3];
                    var allDoors = UnityEngine.Object.FindObjectsByType<DoorTrigger>();
                    string[] methods = { "EnterStage2", "EnterStage3", "CompleteGame" };
                    for (int i = 0; i < 3; i++)
                    {
                        int index = i;
                        doors[i] = allDoors.FirstOrDefault(d => Enumerable.Range(0, d.onLevelComplete.GetPersistentEventCount())
                            .Any(j => d.onLevelComplete.GetPersistentTarget(j) == stages && d.onLevelComplete.GetPersistentMethodName(j) == methods[index]));
                        if (doors[i] == null) throw new Exception("Cannot identify formal door for " + methods[i]);
                        opened[i] = 0; locked[i] = 0;
                        doors[i].onDoorOpened.AddListener(() => opened[index]++);
                        doors[i].onLockedAttempt.AddListener(_ => locked[index]++);
                    }
                    echo.SoundPlayedForValidation += clip => { sounds[clip] = SoundCount(clip) + 1; sampledClip=clip; sampledRms=0; sampledPeak=0; };
                    SampleAudio(echo.soundSource); // 先啟動輸出取樣，避免第一次呼叫尚無音訊歷史。
                    zones = UnityEngine.Object.FindObjectsByType<EchoHintZone>().OrderBy(z => (int)z.hint).ToArray();
                    Check("formal_core_managers", GameManager.Instance != null && UnityEngine.Object.FindAnyObjectByType<LevelManager>() != null, "runtime references", "GameManager and LevelManager");
                    Check("formal_three_configs", stages.stageConfigs.Length == 3 && stages.stageHazards.Length == 3, stages.stageConfigs.Length.ToString(), "3");
                    Advance(1, .4);
                    break;
                case 1:
                    Check("arrival_text", echo.CurrentMessage.Contains("甦醒"), echo.CurrentMessage, echo.hints.arrival);
                    Check("hint_object_visible", echo.hintText != null && echo.hintText.enabled && echo.hintText.gameObject.activeInHierarchy, "TMP active state", "visible object");
                    if (zones.Length >= 3) { MoveTo(zones[0].GetComponent<Collider>()); Advance(2, .2); }
                    else { Check("three_teaching_zones", false, zones.Length.ToString(), "3"); BeginStudy(); Advance(3, 0); }
                    break;
                case 2:
                    string expected = zones[zoneIndex].hint == EchoHintZone.Hint.Rock ? echo.hints.rock : zones[zoneIndex].hint == EchoHintZone.Hint.Floor ? echo.hints.floor : inventory.HasKeyCard ? echo.hints.pickedUp : echo.hints.beforeDoor;
                    Check("formal_teaching_" + zones[zoneIndex].hint, echo.CurrentMessage == expected, echo.CurrentMessage, expected);
                    zoneIndex++;
                    if (zoneIndex < 3) { MoveTo(zones[zoneIndex].GetComponent<Collider>()); Advance(2, .2); }
                    else { inventory.ResetForLevel(); MoveSafe(); BeginStudy(); Advance(3, 0); }
                    break;
                case 3:
                    if (Time.time < studyEnd) return;
                    FinishStudy();
                    Check("L" + (level+1) + "_empty_inventory", !inventory.HasKeyCard, inventory.HasKeyCard.ToString(), "false");
                    Check("L" + (level+1) + "_door_initially_closed", !doors[level].IsOpen, doors[level].IsOpen.ToString(), "false");
                    lockedBaseline = locked[level];
                    MoveTo(doors[level].GetComponent<Collider>()); Advance(4, .2);
                    break;
                case 4:
                    Check("L" + (level+1) + "_locked_trigger_once", locked[level] - lockedBaseline == 1 && !doors[level].IsOpen, (locked[level] - lockedBaseline).ToString(), "1 and closed");
                    Check("L" + (level+1) + "_locked_text", echo.CurrentMessage == echo.hints.needKeyCard, echo.CurrentMessage, echo.hints.needKeyCard);
                    MoveSafe(); Advance(5, .2);
                    break;
                case 5:
                    soundBaseline = SoundCount(echo.pickupSound);
                    MoveTo(stages.stageHazards[level].stageKeyCard.GetComponent<Collider>()); Advance(6, .15);
                    break;
                case 6:
                    var card = stages.stageHazards[level].stageKeyCard;
                    Check("L" + (level+1) + "_real_card_pickup", inventory.HasKeyCard && !card.gameObject.activeSelf, inventory.HasKeyCard.ToString(), "card held and hidden");
                    bool ownPickup = card.pickupSound == null;
                    RecordAudio("pickup", ownPickup ? echo.pickupSound : card.pickupSound, SoundCount(echo.pickupSound) - soundBaseline, ownPickup ? 1 : 0, ownPickup ? echo.soundSource : UnityEngine.Object.FindObjectsByType<AudioSource>().FirstOrDefault(s => s.clip == card.pickupSound));
                    string pickedText = level == 2 ? "" : echo.hints.pickedUp;
                    Check("L" + (level+1) + "_pickup_text_policy", echo.CurrentMessage == pickedText, echo.CurrentMessage, pickedText);
                    MoveSafe(); Advance(7, .2);
                    break;
                case 7:
                    soundBaseline = SoundCount(echo.doorSound); doorBaseline = opened[level];
                    MoveTo(doors[level].GetComponent<Collider>()); Advance(8, .15);
                    break;
                case 8:
                    Check("L" + (level+1) + "_real_door_open_once", doors[level].IsOpen && opened[level] - doorBaseline == 1, (opened[level] - doorBaseline).ToString(), "1 and open");
                    RecordAudio("door", echo.doorSound, SoundCount(echo.doorSound) - soundBaseline, 1, echo.soundSource);
                    Check("L" + (level+1) + "_door_text_policy", echo.CurrentMessage == (level == 2 ? "" : echo.hints.doorOpened), echo.CurrentMessage, level == 2 ? "empty" : echo.hints.doorOpened);
                    var animation = Enumerable.Range(0, doors[level].onDoorOpened.GetPersistentEventCount()).Select(i => doors[level].onDoorOpened.GetPersistentTarget(i)).OfType<CorridorDoorAnimator>().FirstOrDefault();
                    Check("L" + (level+1) + "_sound_and_animation_started", animation != null && animation.IsOpen, animation == null ? "no animator" : animation.IsOpen.ToString(), "animation open");
                    Advance(9, doors[level].levelCompleteDelay + .25);
                    break;
                case 9:
                    if (level == 2)
                    {
                        Check("formal_result_panel", stages.resultPanel != null && stages.resultPanel.activeSelf, "result state", "shown");
                        Finish(); return;
                    }
                    level++;
                    Check("L" + (level+1) + "_formal_stage_transition", stages.CurrentStageIndex == level, stages.CurrentStageIndex.ToString(), level.ToString());
                    Check("L" + (level+1) + "_echo_current_config", echo.ActiveConfig == stages.stageConfigs[level], echo.ActiveConfig == null ? "null" : echo.ActiveConfig.levelNumber.ToString(), (level+1).ToString());
                    Check("L" + (level+1) + "_level_label", echo.levelText.text == stages.stageConfigs[level].levelDisplayName, echo.levelText.text, stages.stageConfigs[level].levelDisplayName);
                    if (level == 1) Check("level_two_arrival", echo.CurrentMessage == echo.hints.levelTwo, echo.CurrentMessage, echo.hints.levelTwo);
                    else Check("level_three_teaching_cleared", echo.CurrentMessage == "", echo.CurrentMessage, "empty");
                    MoveSafe(); BeginStudy(); Advance(3, 0);
                    break;
            }
        }
        catch (Exception e) { Check("fatal_test_error", false, e.Message, "no fatal error"); Debug.LogException(e); Finish(); }
    }
    static void Advance(int value, double seconds) { phase = value; next = EditorApplication.timeSinceStartup + seconds; }
    static void MoveSafe() { player.Teleport(stages.stageSpawnPoints[level].position, stages.stageSpawnPoints[level].rotation); }
    static void MoveTo(Collider target) { if (target == null) throw new Exception("Target collider missing."); player.Teleport(target.bounds.center - player.transform.TransformVector(capsule.center), Quaternion.identity); Physics.SyncTransforms(); }
    static int SoundCount(AudioClip clip) { if (clip == null) return 0; return sounds.TryGetValue(clip, out int n) ? n : 0; }
    static void SampleAudio(AudioSource source)
    {
        source.GetOutputData(audioBuffer,0);
        sampledRms=Mathf.Max(sampledRms,Mathf.Sqrt(audioBuffer.Sum(v=>v*v)/audioBuffer.Length));
        sampledPeak=Mathf.Max(sampledPeak,audioBuffer.Max(v=>Mathf.Abs(v)));
    }
    static void RecordAudio(string action, AudioClip clip, int count, int expectedCalls, AudioSource source)
    {
        float[] buffer = new float[1024];
        if (source != null) source.GetOutputData(buffer, 0);
        float rms = Mathf.Sqrt(buffer.Sum(v => v*v) / buffer.Length), peak = buffer.Max(v => Mathf.Abs(v));
        if(source==echo.soundSource && sampledClip==clip) { rms=Mathf.Max(rms,sampledRms); peak=Mathf.Max(peak,sampledPeak); }
        var a = new AudioCheck { level=level+1, action=action, clip=clip == null ? "null" : clip.name, echoPlayCalls=count, sourcePlaying=source != null && source.isPlaying, sourceVolume=source == null ? 0 : source.volume, rms=rms, peak=peak };
        result.audio.Add(a);
        Check("L"+(level+1)+"_"+action+"_sound_calls", count == expectedCalls, count.ToString(), expectedCalls.ToString());
        Check("L"+(level+1)+"_"+action+"_audio_playing", a.sourcePlaying, a.sourcePlaying.ToString(), "true");
        Check("L"+(level+1)+"_"+action+"_audio_signal", rms > .000001f && peak < .99f, "rms="+rms+" peak="+peak, "nonzero, not clipping");
    }
    static void BeginStudy()
    {
        var h = stages.stageHazards[level]; var c = stages.stageConfigs[level];
        sample = new Difficulty { level=level+1, proposalRock=c.rockSpawnInterval, actualRock=h.rockIntervalOverride>0?h.rockIntervalOverride:c.rockSpawnInterval, warningSeconds=h.warningSeconds, proposalFloors=c.activeElectricFloorCount, actualFloors=h.electricTiles.Count(t => t != null && t.IsEnabledTile), proposalBlink=c.electricFloorBlinkInterval, actualBlink=h.blinkIntervalOverride>0?h.blinkIntervalOverride:c.electricFloorBlinkInterval };
        if (sample.actualBlink <= 0 && h.blinkWhenConfigZero>0) sample.actualBlink=h.blinkWhenConfigZero;
        sample.differsFromProposal = sample.actualRock != sample.proposalRock || sample.actualFloors != sample.proposalFloors || sample.actualBlink != sample.proposalBlink;
        result.difficulty.Add(sample);
        float[] expectedRocks = {6f, 4f, 2.5f}; int[] expectedFloors = {2, 5, 8}; float[] expectedBlinks = {0f, 3f, 2f};
        Check("L"+(level+1)+"_proposal_values", Mathf.Approximately(sample.actualRock,expectedRocks[level]) && sample.actualFloors==expectedFloors[level] && Mathf.Approximately(sample.actualBlink,expectedBlinks[level]), sample.actualRock+"/"+sample.actualFloors+"/"+sample.actualBlink, expectedRocks[level]+"/"+expectedFloors[level]+"/"+expectedBlinks[level]);
        Check("L"+(level+1)+"_proposal_warning", Mathf.Approximately(sample.warningSeconds,1f),sample.warningSeconds.ToString(),"1 second");
        observedTile = h.electricTiles.FirstOrDefault(t => t != null && t.IsEnabledTile); lastPower=observedTile != null && observedTile.IsPowered;
        studyEnd=Time.time+Mathf.Max(sample.actualRock*3+h.warningSeconds+.8f,sample.actualBlink*2+.8f);
        Check("L"+(level+1)+"_active_floor_count", sample.actualFloors == (h.activeElectricCountOverride>0?h.activeElectricCountOverride:c.activeElectricFloorCount), sample.actualFloors.ToString(), "scene setting");
        Check("L"+(level+1)+"_active_hazards", h.rockSpawningActive, h.rockSpawningActive.ToString(), "true");
        foreach(var rock in UnityEngine.Object.FindObjectsByType<StylizedFallingRockBehaviour>()) seenRocks.Add(rock);
    }
    static void ObserveDifficulty()
    {
        if (observedTile != null && observedTile.IsPowered != lastPower) { sample.blinkTimes.Add(Time.time); lastPower=observedTile.IsPowered; }
        var h=stages.stageHazards[level];
        var bounds=h.rockZoneA.bounds;
        foreach(var rock in UnityEngine.Object.FindObjectsByType<StylizedFallingRockBehaviour>())
        {
            if(!seenRocks.Add(rock)) continue;
            Vector3 p=rock.transform.position;
            if(p.x>=bounds.min.x && p.x<=bounds.max.x && p.z>=bounds.min.z && p.z<=bounds.max.z)
                if(sample.rockTimes.Count==0 || Time.time-sample.rockTimes.Last()>sample.actualRock*.5f) sample.rockTimes.Add(Time.time);
            if(h.rockZoneB != null)
            {
                var b=h.rockZoneB.bounds;
                if(p.x>=b.min.x && p.x<=b.max.x && p.z>=b.min.z && p.z<=b.max.z)
                    if(sample.zoneBRockTimes.Count==0 || Time.time-sample.zoneBRockTimes.Last()>sample.actualRock*.5f) sample.zoneBRockTimes.Add(Time.time);
            }
        }
    }
    static void FinishStudy()
    {
        if(sample.rockTimes.Count>=2) sample.measuredRock=(sample.rockTimes.Last()-sample.rockTimes.First())/(sample.rockTimes.Count-1);
        if(sample.blinkTimes.Count>=2) sample.measuredBlink=(sample.blinkTimes.Last()-sample.blinkTimes.First())/(sample.blinkTimes.Count-1);
        Check("L"+sample.level+"_measured_rock_interval", sample.rockTimes.Count>=2 && Mathf.Abs(sample.measuredRock-sample.actualRock)<.3f, sample.measuredRock.ToString(), sample.actualRock.ToString());
        Check("L"+sample.level+"_measured_blink_interval", (sample.actualBlink<=0 && sample.blinkTimes.Count==0 && observedTile != null && observedTile.IsPowered) || (sample.actualBlink>0 && sample.blinkTimes.Count>=2 && Mathf.Abs(sample.measuredBlink-sample.actualBlink)<.3f), sample.measuredBlink.ToString(), sample.actualBlink.ToString());
        bool expectZoneB=stages.stageConfigs[level].enableRockZoneB;
        Check("L"+sample.level+"_zone_b_switch", expectZoneB ? sample.zoneBRockTimes.Count>0 : sample.zoneBRockTimes.Count==0, sample.zoneBRockTimes.Count.ToString(), expectZoneB?"spawned":"no spawns");
        sample=null;
    }
    static void Check(string name,bool passed,string actual,string expected)
    {
        result.checks.Add(new Finding { name=name,passed=passed,actual=actual,expected=expected });
        Debug.Log("MichaelChang_FORMAL_"+(passed?"PASS: ":"FINDING: ")+name+" actual="+actual+" expected="+expected);
    }
    static void Finish()
    {
        SessionState.SetBool(Key,false); sample=null;
        if(result.difficulty.Count==3)
        {
            var a=result.difficulty[0];var b=result.difficulty[1];var c=result.difficulty[2];
            Check("difficulty_progression", a.actualRock>b.actualRock && b.actualRock>c.actualRock && a.actualFloors<b.actualFloors && b.actualFloors<c.actualFloors && a.actualBlink==0 && b.actualBlink>c.actualBlink && c.actualBlink>0, "scene values", "three stages become harder");
        }
        result.status=result.checks.All(c => c.passed)?"passed":"completed_with_findings";
        Directory.CreateDirectory(Path.GetDirectoryName(reportPath)); File.WriteAllText(reportPath,JsonUtility.ToJson(result,true));
        Debug.Log("MichaelChang_FORMAL_COMPLETE: "+result.status+"; "+reportPath);
        if(Application.isBatchMode) EditorApplication.Exit(0); else EditorApplication.ExitPlaymode();
    }
}

