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
        AudioSource radio;
        Material concrete,metal,lightMaterial;
        float messageTime, elapsed, useCooldown;
        bool savedFog;float savedFogDensity;
        Color savedAmbient;
        RenderingPath savedRendering;
        B17CameraLook look;
        readonly List<Mesh> clearedMeshes=new List<Mesh>();
        GUIStyle text,heading;
        readonly string[] en={
            "Bale... I have your signal. Follow the cyan service markers away from the wreck. They lead to B-17's surface airlock.",
            "Stay on the service route. The red lamp marks the bunker. The research wing is below ground, behind the decontamination lock.",
            "You're close. Use the surface airlock. The lift still has emergency power. Don't touch any exposed roots.",
            "You're inside B-17. Follow the central aisle to the emergency terminal. I'm sealed deeper in containment. Do not open the specimen tanks.",
            "You found my terminal. Save the containment log. Those organisms were part of a military regeneration study... the infection spread through the root network.",
            "The surface route is still open. Follow the cyan markers back to the wreck if you need supplies."};
        readonly string[] vi={
            "Bale... em nhận được tín hiệu rồi. Đi theo các cọc đèn xanh rời khỏi xác máy bay. Chúng dẫn tới cửa trên mặt đất của B-17.",
            "Bám theo đường kỹ thuật. Đèn đỏ đánh dấu bunker. Khu nghiên cứu nằm dưới đất, sau buồng khử nhiễm.",
            "Anh tới gần rồi. Dùng cửa bunker. Thang máy vẫn còn điện dự phòng. Đừng chạm vào những rễ cây lộ ra.",
            "Anh đã vào B-17. Theo lối giữa đến máy tính khẩn cấp. Em bị kẹt sâu trong khu cách ly. Đừng mở các bồn mẫu vật.",
            "Anh tìm thấy máy của em rồi. Hãy lưu nhật ký cách ly. Những sinh vật đó thuộc nghiên cứu tái tạo mô của quân đội... mầm bệnh đã lan qua mạng rễ cây.",
            "Đường lên mặt đất vẫn mở. Theo các cọc đèn xanh về xác máy bay nếu anh cần tiếp tế."};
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
            // Resample NavMesh corners into recognizable, terrain-grounded route posts.
            float carry=0;int index=0;
            for(int i=1;i<Route.Length;i++)
            {
                Vector3 a=Route[i-1],b=Route[i];float length=Vector3.Distance(a,b);
                for(float d=carry;d<length;d+=9)
                {
                    var p=Vector3.Lerp(a,b,d/Mathf.Max(.01f,length));
                    var root=new GameObject("B-17 service marker "+index++).transform;root.SetParent(transform,false);root.position=p;
                    Block(root,"Beacon post",new Vector3(.75f,.55f,0),new Vector3(.08f,1.1f,.08f),metal,false);
                    Block(root,"Cyan band",new Vector3(.75f,1.07f,0),new Vector3(.13f,.12f,.13f),lightMaterial,false);
                }
                carry=(carry-length)%9;if(carry<0)carry+=9;
            }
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
            if(!round.SimulationRunning){if(radio.isPlaying)radio.Pause();return;}
            if(messageTime>0)radio.UnPause();
            float dt=Time.deltaTime;elapsed+=dt;messageTime=Mathf.Max(0,messageTime-dt);useCooldown=Mathf.Max(0,useCooldown-dt);
            float distance=Vector3.Distance(round.player.transform.position,Entrance);
            if(RadioCue<0&&elapsed>4)Guide();
            
            
            if(Input.GetKeyDown(KeyCode.T)){OpenRadio();return;}
            if(Input.GetKeyDown(KeyCode.E)&&useCooldown<=0)
            {
                if(!Inside&&TryRelay())return;
                if(!Inside&&distance<3){if(GateOpen)Enter();else Guide();}
                else if(Inside&&Vector3.Distance(round.player.transform.position,Lab.Exit)<2.5f)Leave();
                else if(Inside)TryRescueInteraction();
            }
        }
        public void Say(int cue)
        {
            generatedSubtitle=false;customLine=null;RadioCue=cue;radio.Stop();var clip=Resources.Load<AudioClip>("BiologicalLab/Voice/EMMA_LAB_"+(cue+1).ToString("00"));
            messageTime=clip!=null?Mathf.Max(9,clip.length+.5f):12;
            if(clip!=null){radio.clip=clip;radio.Play();}
        }
        public void Enter()
        {
            if(!Ready||Inside||!GateOpen)return;
            savedFog=RenderSettings.fog;savedFogDensity=RenderSettings.fogDensity;savedAmbient=RenderSettings.ambientLight;
            savedRendering=round.player.view.renderingPath;round.player.view.renderingPath=RenderingPath.DeferredShading;
            if(look==null)look=round.player.view.gameObject.AddComponent<B17CameraLook>();look.enabled=true;
            Inside=true;Teleport(Lab.Entry);Guide();useCooldown=1;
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
        void OnGUI()
        {
            if(!Ready||round.Menu==null||!round.Menu.IsPlaying||round.player.InventoryOpen)return;
            if(DrawRadio())return;
            if(text==null){text=new GUIStyle(GUI.skin.label){fontSize=20,wordWrap=true,alignment=TextAnchor.MiddleCenter};text.normal.textColor=Color.white;heading=new GUIStyle(text){fontSize=14};heading.normal.textColor=new Color(.35f,.9f,.75f);}
            float width=Mathf.Min(1100,Screen.width-40),x=(Screen.width-width)/2;
            text.fontSize=Mathf.Clamp(Screen.height/32,22,32);
            heading.fontSize=Mathf.Clamp(Screen.height/48,17,22);
            string objective=Inside?GameLanguage.Choose("B-17 / Find Emma's emergency terminal","B-17 / Tìm máy tính khẩn cấp của Emma"):GameLanguage.Choose("B-17 / Follow the cyan service markers","B-17 / Theo các cọc đèn xanh");
            if(!Inside)objective=TrailObjective();
            if(TerminalRecovered)objective=GameLanguage.Choose("Isolation open / Reach Emma","Đã mở cửa cách ly / Tới chỗ Emma");
            GUI.Label(new Rect(Screen.width-475,110,460,80),objective+"\n"+GameLanguage.Choose("[T] Radio Emma","[T] Bộ đàm Emma"),heading);
            string prompt="";Vector3 p=round.player.transform.position;
            if(!Inside&&Vector3.Distance(p,Entrance)<3)prompt=GameLanguage.Choose("[E] Enter decontamination lift","[E] Vào thang máy khử nhiễm");
            if(Inside&&Vector3.Distance(p,Lab.Exit)<2.5f)prompt=GameLanguage.Choose("[E] Return to the forest","[E] Trở lại khu rừng");
            if(Inside&&Vector3.Distance(p,Lab.Console)<2.8f)prompt=GameLanguage.Choose("[E] Recover containment log","[E] Lấy nhật ký cách ly");
            if(!Inside&&distanceToRelay<3)prompt=GameLanguage.Choose("[E] Restore relay","[E] Khởi động trạm");
            if(!Inside&&!GateOpen&&Vector3.Distance(p,Entrance)<3)prompt=TrailObjective();
            if(Inside&&TerminalRecovered)prompt=Vector3.Distance(p,Lab.EmmaPosition)<2 ? L("[E] Help Emma evacuate","[E] Giúp Emma sơ tán") : "";
            GUI.Label(new Rect(x,Screen.height*.60f,width,45),prompt,text);
            if(messageTime<=0||RadioCue<0)return;
            string subtitle=generatedSubtitle?L(LastGeneratedEnglish,LastGeneratedVietnamese):customLine??GameLanguage.Choose(en[RadioCue],vi[RadioCue]);
            float subtitleHeight=text.CalcHeight(new GUIContent(subtitle),width-32)+64;
            float subtitleY=Screen.height-subtitleHeight-24;
            Color old=GUI.color;GUI.color=new Color(0,0,0,.9f);GUI.DrawTexture(new Rect(x-12,subtitleY,width+24,subtitleHeight),Texture2D.whiteTexture);GUI.color=old;
            GUI.Label(new Rect(x,subtitleY+8,width,30),"DR. EMMA BALE  /  RADIO CHANNEL 04",heading);
            GUI.Label(new Rect(x+16,subtitleY+42,width-32,subtitleHeight-50),subtitle,text);
        }
        void OnDestroy(){DisposeRadioChat();if(round!=null&&round.NightDirector!=null)round.NightDirector.BossDefeated-=ClearGate;foreach(var mesh in clearedMeshes)if(mesh!=null)Destroy(mesh);if(concrete!=null)Destroy(concrete);if(metal!=null)Destroy(metal);if(lightMaterial!=null)Destroy(lightMaterial);}
    }
}
