using System;
using System.Collections;
using System.Net.Http;
using System.Text;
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
        static readonly HttpClient receiver = new HttpClient(new HttpClientHandler{UseProxy=false}){Timeout=TimeSpan.FromSeconds(5)};
        [Serializable] sealed class Transmission { public string question; }
        [Serializable] sealed class Reception { public string intent; }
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
            RestoredRelays++;useCooldown=1;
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
            if(RestoredRelays<2)return L("Restore forest relay ","Khởi động trạm tiếp sóng ")+(RestoredRelays+1)+"/2 · "+Mathf.RoundToInt(distanceToRelay)+" m";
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
        void Guide()=>PlayCue(GuidanceKey());
        void PlayCue(string key,bool cached=false)
        {
            if(catalogue==null)catalogue=JsonUtility.FromJson<Catalogue>(Resources.Load<TextAsset>("BiologicalLab/Radio/Cues").text);
            var cue=Array.Find(catalogue.lines,item=>item.id==key);
            string prefix=cached?L("Signal lost. Saved message: ","Mất sóng. Tin đã lưu: "):"";
            Reply(prefix+L(cue.en,cue.vi));
            var clip=Resources.Load<AudioClip>("BiologicalLab/Radio/"+key);
            if(clip!=null){radio.clip=clip;radio.Play();messageTime=Mathf.Max(9,clip.length+1);}
        }
        public bool TryRescueInteraction()
        {
            if(!Inside)return false;
            Vector3 p=round.player.transform.position;
            if(!TerminalRecovered && Vector3.Distance(p,Lab.Console)<2.8f)
            {
                TerminalRecovered=true;Lab.ReleaseIsolation();Guide();useCooldown=1;return true;
            }
            if(TerminalRecovered && Vector3.Distance(p,Lab.EmmaPosition)<2)
            {Rescued=true;round.finished=true;return true;}
            return false;
        }
        void Reply(string line){radio.Stop();RadioCue=0;customLine=line;messageTime=12;}
        void OpenRadio(){if(transmitting)return;Writing=true;question="";}
        public void CloseRadio(){Writing=false;}
        bool DrawRadio()
        {
            if(!Writing)return false;
            float w=Mathf.Min(680,Screen.width-30);var rect=new Rect((Screen.width-w)/2,Screen.height*.6f,w,110);
            GUI.Box(rect,L("EMMA / Type a question · Enter to send · Esc to cancel","EMMA / Nhập câu hỏi · Enter gửi · Esc đóng"));
            GUI.SetNextControlName("EmmaQuestion");
            question=GUI.TextField(new Rect(rect.x+16,rect.y+42,w-32,38),question,300);
            GUI.FocusControl("EmmaQuestion");
            var e=Event.current;
            if(e.type==EventType.KeyUp&&(e.keyCode==KeyCode.Return||e.keyCode==KeyCode.KeypadEnter)&&question.Trim().Length>0)
            {CloseRadio();StartCoroutine(Transmit(question.Trim()));e.Use();}
            return true;
        }
        IEnumerator Transmit(string input)
        {
            transmitting=true;
            using(var body=new StringContent(JsonUtility.ToJson(new Transmission{question=input}),Encoding.UTF8,"application/json"))
            {
                var task=receiver.PostAsync("http://127.0.0.1:8017/radio",body);
                while(!task.IsCompleted)yield return null;
                string intent=null;
                if(task.Status==System.Threading.Tasks.TaskStatus.RanToCompletion)
                {
                    using(var response=task.Result)
                    {
                        if(response.IsSuccessStatusCode)
                        {
                            var read=response.Content.ReadAsStringAsync();
                            while(!read.IsCompleted)yield return null;
                            if(read.Status==System.Threading.Tasks.TaskStatus.RanToCompletion)
                                intent=JsonUtility.FromJson<Reception>(read.Result)?.intent;
                        }
                    }
                }
                else if(task.IsFaulted)Debug.LogWarning("Emma radio: "+task.Exception.GetBaseException().Message);
                transmitting=false;
                LastIntent=intent;
                switch(intent)
                {
                    case "route":Guide();break;
                    case "soldiers":PlayCue("squad");break;
                    case "emma":PlayCue(Inside?GuidanceKey():"location");break;
                    case "combat":PlayCue(round.NightDirector.CurrentPhase==FirstNightDirector.Phase.Boss&&round.NightDirector.IsSpiderBoss?"spider":"fight");break;
                    case "clarify":PlayCue("repeat");break;
                    default:PlayCue(GuidanceKey(),true);break;
                }
            }
        }
    }
}
