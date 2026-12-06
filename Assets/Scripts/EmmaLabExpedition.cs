using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace ForestSurvival
{
    /// <summary>Gated rescue mission with contextual LLM radio conversation.
    /// Authored voice slots use English audio; text follows the selected language.</summary>
    public sealed partial class EmmaLabExpedition : MonoBehaviour
    {
        public BiologicalLaboratory Lab { get; private set; }
        public bool Inside { get; private set; }
        public bool TerminalRecovered { get; private set; }
        public Vector3 Entrance { get; private set; }
        public Vector3[] Route { get; private set; }
        public bool Ready { get; private set; }
        public int RadioCue { get; private set; }=-1;
        ForestRound round;
        Transform exterior;
        public Transform SurfaceDoor => exterior;
        AudioSource radio;
        Material concrete,metal,lightMaterial;
        float messageTime, elapsed, useCooldown;
        bool savedFog;float savedFogDensity;
        Color savedAmbient;
        RenderingPath savedRendering;
        B17CameraLook look;
        readonly List<Mesh> clearedMeshes=new List<Mesh>();
        GUIStyle text,heading;
        void Start()
        {
            round=GetComponent<ForestRound>();
            if(round==null||!round.crashSiteOpening||GetComponent<BossPracticeArena>()!=null||GetComponent<SpiderBossArena>()!=null){enabled=false;return;}
            Build();
        }
        public void Build()
        {
            if(Ready)return;
            round=GetComponent<ForestRound>();
            var path=new NavMeshPath();Vector3 start=round.player.transform.position;
            if(!NavMesh.SamplePosition(start,out var startHit,4,ForestNavigation.HumanoidFilter))return;
            // Choose a physically clear, fully reachable entrance, not a point hidden
            // inside the large combined forest mesh. Existing terrain is not destroyed.
            bool found=false;
            for(int i=0;i<240&&!found;i++)
            {
                float angle=(135+(i%4)*90+(i/4%11-5)*2)*Mathf.Deg2Rad;
                float distance=round.Landscape.PlayLimit*(1.18f-.015f*(i/44));
                var p=new Vector3(Mathf.Sin(angle)*distance,0,Mathf.Cos(angle)*distance);p.y=round.Landscape.Height(p.x,p.z);
                if(Mathf.Max(Mathf.Abs(p.x),Mathf.Abs(p.z))>round.Landscape.PlayLimit-4)continue;
                if(!NavMesh.SamplePosition(p,out var hit,3,ForestNavigation.HumanoidFilter))continue;
                if(Physics.CheckSphere(hit.position+Vector3.up*2.8f,2.5f,~(1<<2),QueryTriggerInteraction.Ignore))continue;
                if(!NavMesh.CalculatePath(startHit.position,hit.position,ForestNavigation.HumanoidFilter,path)||path.status!=NavMeshPathStatus.PathComplete)continue;
                Entrance=hit.position;Route=path.corners;found=true;
            }
            if(!found){Debug.LogError("B17: no reachable airlock clearing found");return;}
            concrete=Material("Bunker concrete",new Color(.22f,.27f,.25f));metal=Material("Bunker frame",new Color(.08f,.12f,.12f));
            lightMaterial=Material("Service beacon",new Color(.1f,.7f,.6f));lightMaterial.EnableKeyword("_EMISSION");lightMaterial.SetColor("_EmissionColor",new Color(.1f,1,.75f)*2);
            exterior=new GameObject("B-17 surface airlock").transform;exterior.SetParent(transform,false);exterior.position=Entrance;
            Vector3 approach=Route.Length>1?Route[Route.Length-2]-Entrance:Vector3.forward;approach.y=0;
            exterior.rotation=Quaternion.LookRotation(approach.sqrMagnitude>.01f?approach:Vector3.forward);
            ClearEntranceVegetation();
            Block(exterior,"Concrete blast shelter",new Vector3(0,1.8f,-2.4f),new Vector3(5,3.6f,2.5f),concrete,true);
            Block(exterior,"Armoured lift door",new Vector3(0,1.35f,-1.1f),new Vector3(2,2.7f,.15f),metal,true);
            Block(exterior,"Overhanging blast roof",new Vector3(0,3.65f,-2),new Vector3(5.5f,.3f,3.6f),concrete,true);
            foreach(int side in new[]{-1,1})
            {
                Block(exterior,"Door frame",new Vector3(side*1.12f,1.45f,-.95f),new Vector3(.17f,2.9f,.2f),metal,false);
                Block(exterior,"Concrete buttress",new Vector3(side*2.2f,1.3f,-1.25f),new Vector3(.4f,3.6f,.65f),concrete,true);
                for(int i=0;i<8;i++)Block(exterior,"Vent slat",new Vector3(side*1.7f,2+i*.08f,-1.08f),new Vector3(.55f,.035f,.06f),metal,false);
            }
            Block(exterior,"Emergency lamp",new Vector3(0,3,-.9f),new Vector3(.7f,.12f,.15f),lightMaterial,false);
            BiologicalLaboratory.Sign(exterior,new Vector3(0,2.65f,-.95f),180,"BLACKTHORN\nB-17 / BIOLOGICAL RESEARCH",.09f,Color.white);
            BiologicalLaboratory.Sign(exterior,new Vector3(0,1.4f,-.94f),180,"RESTRICTED\nDECONTAMINATION LIFT",.065f,new Color(1,.7f,.2f));
            var light=new GameObject("Airlock red beacon").AddComponent<Light>();light.transform.SetParent(exterior,false);light.transform.localPosition=new Vector3(0,3,0);light.color=new Color(1,.1f,.04f);light.range=7;light.intensity=2;
            var go=new GameObject("B-17 underground research wing");go.transform.SetParent(transform,false);go.transform.position=new Vector3(0,-65,0);
            Lab=go.AddComponent<BiologicalLaboratory>();Lab.Build();
            radio=gameObject.AddComponent<AudioSource>();radio.spatialBlend=0;radio.volume=.8f;radio.playOnAwake=false;
            BuildRelays();round.NightDirector.BossDefeated+=ClearGate;Ready=true;Physics.SyncTransforms();
        }
        Material Material(string name,Color c){var m=new Material(Shader.Find("Standard")){name=name,color=c};m.SetFloat("_Glossiness",.25f);return m;}
        void ClearEntranceVegetation()
        {
            // Original forest vegetation is combined into large meshes. Clear only
            // triangles in the bunker footprint on runtime mesh copies, never source assets.
            foreach(var filter in round.Landscape.GetComponentsInChildren<MeshFilter>())
            {
                if(!filter.gameObject.activeInHierarchy||filter.sharedMesh==null||filter.name.IndexOf("ground",System.StringComparison.OrdinalIgnoreCase)>=0)continue;
                var mesh=filter.sharedMesh;var vertices=mesh.vertices;var indices=mesh.triangles;var kept=new List<int>(indices.Length);bool changed=false;
                for(int i=0;i<indices.Length;i+=3)
                {
                    Vector3 center=filter.transform.TransformPoint((vertices[indices[i]]+vertices[indices[i+1]]+vertices[indices[i+2]])/3);
                    var local=exterior.InverseTransformPoint(center);
                    if(Mathf.Abs(local.x)<3.3f&&local.z>-4.4f&&local.z<3.5f){changed=true;continue;}
                    kept.Add(indices[i]);kept.Add(indices[i+1]);kept.Add(indices[i+2]);
                }
                if(!changed)continue;
                var copy=Instantiate(mesh);copy.name=mesh.name+" B17 clearing";copy.triangles=kept.ToArray();copy.RecalculateBounds();clearedMeshes.Add(copy);filter.sharedMesh=copy;
                var collider=filter.GetComponent<MeshCollider>();if(collider!=null)collider.sharedMesh=copy;
            }
        }
        static void Block(Transform parent,string name,Vector3 p,Vector3 scale,Material mat,bool collision)
        {
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=name;g.transform.SetParent(parent,false);g.transform.localPosition=p;g.transform.localScale=scale;g.GetComponent<Renderer>().sharedMaterial=mat;
            if(!collision){g.GetComponent<Collider>().enabled=false;Destroy(g.GetComponent<Collider>());}
        }
        void Update()
        {
            if(!Ready)return;
            if(Writing){radio.UnPause();return;}
            if(!round.SimulationRunning){if(radio.isPlaying)radio.Pause();return;}
            if(messageTime>0)radio.UnPause();
            float dt=Time.deltaTime;elapsed+=dt;messageTime=Mathf.Max(0,messageTime-dt);useCooldown=Mathf.Max(0,useCooldown-dt);
            float distance=Vector3.Distance(round.player.transform.position,Entrance);
            if(RadioCue<0&&elapsed>4)Guide();
            
            
            if(GameplayInput.Down(KeyCode.T)){OpenRadio();return;}
            if(GameplayInput.Down(KeyCode.E)&&useCooldown<=0)
            {
                if(!Inside&&TryRelay())return;
                if(!Inside&&distance<3){if(GateOpen)Enter();else Guide();}
                else if(Inside&&Vector3.Distance(round.player.transform.position,Lab.Exit)<2.5f)Leave();
                else if(Inside)TryRescueInteraction();
            }
        }
        public void Enter()
        {
            if(!Ready||Inside||!GateOpen)return;
            EnterAt(Lab.Entry);
        }

        public bool EndingPreview { get; private set; }
        internal bool TryEnterEndingCheckpoint()
        {
            if (!Ready || Inside || !round.player.CanAct || !round.NightDirector.TrySkipToAfterGuardian())
                return false;
            EndingPreview = true;
            RestoredRelays = relays.Length;
            GateOpen = true;
            EnterAt(Lab.Console - Lab.transform.forward * 1.6f + Vector3.up * .1f);
            round.player.FaceDirection(Lab.transform.forward);
            useCooldown = 0;
            return true;
        }

        void EnterAt(Vector3 position)
        {
            savedFog=RenderSettings.fog;savedFogDensity=RenderSettings.fogDensity;savedAmbient=RenderSettings.ambientLight;
            savedRendering=round.player.view.renderingPath;round.player.view.renderingPath=RenderingPath.DeferredShading;
            if(look==null)look=round.player.view.gameObject.AddComponent<B17CameraLook>();look.enabled=true;
            Inside=true;Teleport(position);Guide();useCooldown=1;
        }
        public void Leave()
        {
            if(!Ready||!Inside)return;Inside=false;
            RenderSettings.fog=savedFog;RenderSettings.fogDensity=savedFogDensity;RenderSettings.ambientLight=savedAmbient;
            round.player.view.renderingPath=savedRendering;
            if(look!=null)look.enabled=false;
            Teleport(Entrance+exterior.forward*.65f+Vector3.up*.15f);Guide();useCooldown=1;
        }
        void Teleport(Vector3 position)
        {
            var motor=round.player.GetComponent<CharacterController>();bool enabled=motor.enabled;motor.enabled=false;round.player.transform.position=position;motor.enabled=enabled;Physics.SyncTransforms();
        }
        void LateUpdate()
        {
            if(!Inside)return;RenderSettings.fog=false;RenderSettings.ambientLight=new Color(.16f,.20f,.21f);
        }
        public string MobileObjective => TerminalRecovered ? GameLanguage.Choose("Reach Emma in isolation", "Tới buồng cách ly của Emma")
            : Inside ? GameLanguage.Choose("Find Emma’s terminal", "Tìm máy tính của Emma") : TrailObjective();

        public string InteractionPrompt()
        {
            if (!Ready) return "";
            Vector3 position = round.player.transform.position;
            if (Inside && TerminalRecovered)
                return Vector3.Distance(position, Lab.EmmaPosition) < 2 ? L("[E] Help Emma evacuate", "[E] Giúp Emma sơ tán") : "";
            if (Inside && Vector3.Distance(position, Lab.Console) < 2.8f) return L("[E] Open isolation chamber", "[E] Mở buồng cách ly");
            if (Inside && Vector3.Distance(position, Lab.Exit) < 2.5f) return L("[E] Return to the forest", "[E] Trở lại khu rừng");
            if (!Inside)
            {
                bool atEntrance = Vector3.Distance(position, Entrance) < 3;
                if (atEntrance && !GateOpen) return TrailObjective();
                if (distanceToRelay < 3) return L("[E] Restore relay", "[E] Khởi động trạm");
                if (atEntrance) return L("[E] Enter decontamination lift", "[E] Vào thang máy khử nhiễm");
            }
            return "";
        }

        void OnGUI()
        {
            if(!Ready||round.Menu==null||!round.Menu.IsPlaying||round.player.InventoryOpen)return;
            if(DrawRadio())return;
            bool mobile = GameplayInput.Mobile;
            if (mobile && (messageTime <= 0 || RadioCue < 0 || Event.current.type != EventType.Repaint)) return;
            if(text==null){text=new GUIStyle(GUI.skin.label){fontSize=20,wordWrap=true,alignment=TextAnchor.MiddleCenter};text.normal.textColor=Color.white;heading=new GUIStyle(text){fontSize=14};heading.normal.textColor=new Color(.35f,.9f,.75f);}
            float width=mobile?Screen.safeArea.width*.51f:Mathf.Min(1100,Screen.width-40),x=(Screen.width-width)/2;
            text.fontSize=mobile?Mathf.Clamp(Screen.height/32,14,21):Mathf.Clamp(Screen.height/32,22,32);
            heading.fontSize=mobile?Mathf.Clamp(Screen.height/47,11,16):Mathf.Clamp(Screen.height/48,17,22);
            if (!mobile)
            {
                string objective=Inside?GameLanguage.Choose("B-17 / Find Emma's emergency terminal","B-17 / Tìm máy tính khẩn cấp của Emma"):TrailObjective();
                if(TerminalRecovered)objective=GameLanguage.Choose("Isolation open / Reach Emma","Đã mở cửa cách ly / Tới chỗ Emma");
                GUI.Label(new Rect(Screen.width-475,110,460,80),objective+"\n"+GameLanguage.Choose("[T] Radio Emma","[T] Bộ đàm Emma"),heading);
                GUI.Label(new Rect(x,Screen.height*.60f,width,45),InteractionPrompt(),text);
            }
            if(messageTime<=0||RadioCue<0)return;
            string subtitle=generatedSubtitle?L(LastGeneratedEnglish,LastGeneratedVietnamese):customLine;
            float headingHeight=mobile?28f:42f;
            float subtitleHeight=text.CalcHeight(new GUIContent(subtitle),width-32)+(mobile?40f:64f);
            float subtitleY=Screen.height-subtitleHeight-(mobile?Screen.height*.16f:24f);
            Color old=GUI.color;GUI.color=new Color(0,0,0,.9f);GUI.DrawTexture(new Rect(x-12,subtitleY,width+24,subtitleHeight),Texture2D.whiteTexture);GUI.color=old;
            GUI.Label(new Rect(x,subtitleY+(mobile?5f:8f),width,mobile?25f:30f),"DR. EMMA BALE  /  RADIO CHANNEL 04",heading);
            GUI.Label(new Rect(x+16,subtitleY+headingHeight,width-32,subtitleHeight-headingHeight-(mobile?6f:8f)),subtitle,text);
        }
        void OnDestroy(){DisposeRadioChat();if(round!=null&&round.NightDirector!=null)round.NightDirector.BossDefeated-=ClearGate;foreach(var mesh in clearedMeshes)if(mesh!=null)Destroy(mesh);if(concrete!=null)Destroy(concrete);if(metal!=null)Destroy(metal);if(lightMaterial!=null)Destroy(lightMaterial);}
    }
}
