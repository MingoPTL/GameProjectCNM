using System;
using System.Collections;
using UnityEngine;
using UnityEngine.AI;

namespace ForestSurvival
{
    public sealed partial class EmmaLabExpedition
    {
        readonly Vector3[] relays = new Vector3[2];
        public int RestoredRelays { get; private set; }
        public bool GateOpen { get; private set; }
        public bool Rescued { get; private set; }
        public bool Writing { get; private set; }
        string question="",customLine;
        bool transmitting;
        float distanceToRelay => RestoredRelays<2 ? Vector3.Distance(round.player.transform.position,relays[RestoredRelays]) : float.PositiveInfinity;
        static string L(string en,string vi)=>GameLanguage.Choose(en,vi);

        void BuildRelays()
        {
            float total=0;
            for(int i=1;i<Route.Length;i++)total+=Vector3.Distance(Route[i-1],Route[i]);
            for(int station=0;station<2;station++)
            {
                float remaining=total*(station==0?.32f:.68f);
                for(int i=1;i<Route.Length;i++)
                {
                    float length=Vector3.Distance(Route[i-1],Route[i]);
                    if(remaining>length){remaining-=length;continue;}
                    relays[station]=Vector3.Lerp(Route[i-1],Route[i],remaining/Mathf.Max(.01f,length));break;
                }
                var mast=new GameObject("Emergency repeater "+(station+1)).transform;
                mast.SetParent(transform,false);mast.position=relays[station]+Vector3.right*.75f;
                Block(mast,"Transceiver",Vector3.up*.7f,new Vector3(.55f,1.4f,.45f),metal,false);
                Block(mast,"Antenna",Vector3.up*2.3f,new Vector3(.055f,2,.055f),concrete,false);
                Block(mast,"Signal lamp",Vector3.up*3.4f,Vector3.one*.17f,lightMaterial,false);
            }
        }
        public bool TryRelay()
        {
            if(Inside||distanceToRelay>=3)return false;
            RestoredRelays++;useCooldown=1;round.GetComponent<MissionControl>()?.Relay(RestoredRelays);
            if(RestoredRelays==1)round.NightDirector.BeginNight();
            Guide();return true;
        }
        public bool GuardPosition(bool spider,out Vector3 position)
        {
            position=default;
            if(RestoredRelays!=2||Vector3.Distance(round.player.transform.position,Entrance)>32)return false;
            var filter=spider?round.NightDirector.Navigation.SpiderFilter:ForestNavigation.HumanoidFilter;
            if(!NavMesh.SamplePosition(round.player.transform.position,out var target,4,filter))return false;
            var path=new NavMeshPath();
            for(int i=0;i<16;i++)
            {
                var offset=Quaternion.Euler(0,22.5f*i,0)*exterior.forward*7;
                if(!NavMesh.SamplePosition(Entrance+offset,out var hit,3,filter))continue;
                if(Vector3.Distance(hit.position,target.position)<5||!NavMesh.CalculatePath(hit.position,target.position,filter,path)||path.status!=NavMeshPathStatus.PathComplete)continue;
                position=hit.position;return true;
            }
            return false;
        }
        void ClearGate(){if(RestoredRelays==2){GateOpen=true;Guide();}}
        string TrailObjective()
        {
            if(RestoredRelays<2)return L("Restore forest relay ","Khởi động trạm tiếp sóng ")+(RestoredRelays+1)+"/2";
            if(GateOpen)return L("B-17 unlocked. Enter the airlock.","B-17 đã mở. Vào cửa khử nhiễm.");
            if(round.NightDirector.CurrentPhase==FirstNightDirector.Phase.Waves)return L("Clear the forest waves before approaching B-17.","Diệt các đợt quái trong rừng trước khi tới B-17.");
            return L("Approach B-17 and defeat the gate guardian.","Tới B-17 và hạ con quái giữ cửa.");
        }
        [Serializable] sealed class Cue { public string id,en,vi; }
        [Serializable] sealed class Catalogue { public Cue[] lines; }
        Catalogue catalogue;
        public string LastIntent { get; private set; }
        string GuidanceKey()
        {
            if(Inside)return TerminalRecovered?"rescue":"terminal";
            if(RestoredRelays<2)return RestoredRelays==0?"relay1":"relay2";
            if(GateOpen)return "clear";
            return round.NightDirector.CurrentPhase==FirstNightDirector.Phase.Waves?"waves":"gate";
        }
        string Bearing()
        {
            Vector3 target = RestoredRelays < 2 ? relays[RestoredRelays] : Entrance;
            Vector3 position = round.player.transform.position;
            var path = new NavMeshPath();
            if (NavMesh.SamplePosition(position, out var start, 4f, ForestNavigation.HumanoidFilter)
                && NavMesh.CalculatePath(start.position, target, ForestNavigation.HumanoidFilter, path)
                && path.status == NavMeshPathStatus.PathComplete)
            {
                foreach (var corner in path.corners)
                    if (Vector3.Distance(position, corner) > 4f) { target = corner; break; }
            }
            var heading = Vector3.ProjectOnPlane(round.player.view.transform.forward, Vector3.up);
            var course = Vector3.ProjectOnPlane(target - position, Vector3.up);
            float angle = Vector3.SignedAngle(heading, course, Vector3.up);
            if (Mathf.Abs(angle) < 45) return "ahead";
            if (Mathf.Abs(angle) > 135) return "behind";
            return angle > 0 ? "right" : "left";
        }
        void Guide()=>PlayCue(GuidanceKey());
        Coroutine followupBearing;
        void RequestDirections()
        {
            Guide();
            if(!Inside)followupBearing=StartCoroutine(FinishBearing());
        }
        IEnumerator FinishBearing()
        {
            yield return null;
            while(!Rescued && (radio.isPlaying || !round.IsPlaying))yield return null;
            followupBearing=null;
            if(!Rescued && round.IsPlaying && !Inside)PlayCue("bearing_"+Bearing());
        }
        void PlayCue(string key,bool cached=false)
        {
            if(catalogue==null)catalogue=JsonUtility.FromJson<Catalogue>(Resources.Load<TextAsset>("BiologicalLab/Radio/Cues").text);
            var cue=Array.Find(catalogue.lines,item=>item.id==key);
            string prefix=cached?L("Signal lost. Saved message: ","Mất sóng. Tin đã lưu: "):"";
            Reply(prefix+L(cue.en,cue.vi));
            RecordRadioLine(cue.en,cue.vi,cached);
            var clip=Resources.Load<AudioClip>("BiologicalLab/Radio/"+key);
            if(clip!=null){radio.clip=clip;radio.Play();messageTime=Mathf.Max(9,clip.length+1);}
        }
        public bool TryRescueInteraction()
        {
            if(!Inside || !GateOpen || Rescued || !round.player.CanAct)return false;
            Vector3 p=round.player.transform.position;
            if(!TerminalRecovered && Vector3.Distance(p,Lab.Console)<2.8f)
            {
                TerminalRecovered=true;Lab.ReleaseIsolation();Guide();useCooldown=1;return true;
            }
            if(TerminalRecovered && Vector3.Distance(p,Lab.EmmaPosition)<2)
            {radio.Stop();Rescued=true;round.finished=true;return true;}
            return false;
        }
        void Reply(string line)
        {
            if(followupBearing!=null){StopCoroutine(followupBearing);followupBearing=null;}
            generatedSubtitle=false;radio.Stop();RadioCue=0;customLine=line;messageTime=12;
        }
    }
}
