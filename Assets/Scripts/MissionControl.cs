using System;
using System.IO;
using UnityEngine;

namespace ForestSurvival
{
    [DefaultExecutionOrder(200)]
    public sealed class MissionControl : MonoBehaviour
    {
        [Serializable] class Sample
        {
            public string run, stage, kind, boss, command;
            public int seconds, fight, hp, relays, best;
            public bool demo;
        }

        ForestRound round;
        string folder, stage, boss="", command, run;
        float elapsed, fightStart, nextPoll;
        int relays, serial;
        bool started, ended, entered, released;
        string RecordKey => Application.isBatchMode ? "B17.Test.BestSeconds" : "B17.MissionControl.BestSeconds";
        string RequestFile => Path.Combine(folder,"request.txt");

        void Awake()
        {
            if(Application.platform!=RuntimePlatform.WindowsEditor && Application.platform!=RuntimePlatform.WindowsPlayer) { enabled=false; return; }
            round=GetComponent<ForestRound>();
            folder=Environment.GetEnvironmentVariable("B17_SPOOL_DIR") ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Bloodwood","MissionControl");
            try {
                Directory.CreateDirectory(folder);
                command=File.Exists(RequestFile)?File.ReadAllText(RequestFile):null;
            } catch(SystemException ex) { Debug.LogWarning(ex.Message);enabled=false;return; }
            run=Guid.NewGuid().ToString("N").Substring(0,10);
            round.NightDirector.BossDefeated+=BossDown;
        }

        public void Begin()
        {
            if(!enabled || started || round.NightDirector.IsBossPractice)return;
            started=true;
            Publish("start",round.Expedition.EndingPreview?"Ending preview":"Crash site");
        }

        public void Relay(int count)
        {
            if(!started || relays==count)return;
            relays=count; Publish("relay","Relay "+relays+"/2 online");
        }

        public void Encounter()
        {
            if(!started || boss!="")return;
            boss=round.NightDirector.BossName; fightStart=elapsed;
            Publish("encounter","Engaged "+boss);
        }

        void Update()
        {
            if(!started && round.IsPlaying)Begin();
            if(!started)return;
            var mission=round.Expedition;
            if(!ended) {
                if(round.IsPlaying && !released) elapsed+=Time.deltaTime;
                Relay(mission.RestoredRelays);
                if(!entered && mission.Inside) {entered=true; Publish("entry","Inside B-17");}
                if(!released && mission.TerminalRecovered) {released=true; Publish("seal","Isolation door released");}
                if(mission.Rescued) {
                    ended=true;
                    int time=Mathf.CeilToInt(elapsed);
                    if(!mission.EndingPreview && time<PlayerPrefs.GetInt(RecordKey,int.MaxValue)) {
                        PlayerPrefs.SetInt(RecordKey,time); PlayerPrefs.Save();
                    }
                    Publish("rescue","Emma rescued");
                } else if(round.player.health<=0 || round.finished) {
                    ended=true; Publish("end",round.player.health<=0?"Bale fell":"Mission ended");
                }
            }
            if(Time.unscaledTime<nextPoll)return;
            nextPoll=Time.unscaledTime+1;
            try {
                if(!File.Exists(RequestFile))return;
                string id=File.ReadAllText(RequestFile);
                if(id!=command) {command=id; Publish("sitrep",stage);}
            } catch(IOException) { /* Bridge may be replacing the command file. */ }
        }
        void BossDown() {if(started && !ended)Publish("boss","Defeated "+boss);}

        void Publish(string kind,string label)
        {
            stage=label;
            var item=new Sample {run=run,stage=stage,kind=kind,boss=boss,seconds=Mathf.CeilToInt(elapsed),
                fight=Mathf.CeilToInt(elapsed-fightStart),hp=Mathf.CeilToInt(round.player.health),relays=relays,
                demo=round.Expedition.EndingPreview,best=PlayerPrefs.GetInt(RecordKey,0),command=command};
            string path=Path.Combine(folder,DateTime.UtcNow.Ticks.ToString("D19")+"-"+run+"-"+(++serial).ToString("D5"));
            try {
                File.WriteAllText(path+".tmp",JsonUtility.ToJson(item));
                File.Move(path+".tmp",path+".json");
            } catch(IOException ex) {Debug.LogWarning("Mission Control: "+ex.Message);}
        }

        void OnDestroy()
        {
            if(round!=null && round.NightDirector!=null)round.NightDirector.BossDefeated-=BossDown;
        }
    }
}
