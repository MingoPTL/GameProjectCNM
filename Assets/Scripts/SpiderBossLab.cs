using UnityEngine;

namespace ForestSurvival
{
    public sealed class SpiderBossLab : MonoBehaviour
    {
        public SpiderBossRig rig;
        public Camera view;
        public Transform dummy;
        public Renderer dummyRenderer;
        public Vector3 targetOffset;
        public SpiderBossRig.Motion motion;
        public float time,speed=.75f,yaw=30,elevation=12,distance=9;
        public bool playing=true,showBones,showControls=true,rightAttack;
        public int health=100,hitCount;
        int lastCycle=-1;
        Vector3 previousTip;
        float flash;
        bool priorRunInBackground;
        public float Phase=>Mathf.Repeat(time/SpiderBossRig.Duration(motion),1);
        void Start(){priorRunInBackground=Application.runInBackground;Application.runInBackground=true;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;rig.autoAnimate=false;Sample();previousTip=rig.StrikeTip.position;}
        void OnDestroy(){if(Application.isPlaying)Application.runInBackground=priorRunInBackground;}
        void Update()=>Advance(Time.unscaledDeltaTime);
        public void Advance(float deltaTime)
        {
            if(playing)time+=Mathf.Clamp(deltaTime,0,.05f)*speed;
            Sample();
            Physics.SyncTransforms();
            if(playing && motion==SpiderBossRig.Motion.Attack)
            {
                int cycle=Mathf.FloorToInt(time/SpiderBossRig.AttackDuration);
                if(Phase>=SpiderBossRig.ContactStart && Phase<=SpiderBossRig.ContactEnd && lastCycle!=cycle)
                {
                    foreach(var hit in Physics.OverlapCapsule(previousTip,rig.StrikeTip.position,.55f))
                        if(hit.transform==dummy){lastCycle=cycle;health=Mathf.Max(0,health-20);hitCount++;flash=.2f;break;}
                }
            }
            previousTip=rig.StrikeTip.position;flash=Mathf.Max(0,flash-deltaTime);
            if(dummyRenderer!=null){var block=new MaterialPropertyBlock();block.SetColor("_Color",flash>0?new Color(1,.3f,.12f):new Color(.35f,.43f,.48f));dummyRenderer.SetPropertyBlock(block);}
        }
        public void Sample()
        {
            if(rig==null||view==null)return;
            rig.autoAnimate=false;rig.Sample(motion,time,rightAttack);
            Vector3 focus=new Vector3(0,1.9f,0);
            view.transform.position=focus+Quaternion.Euler(-elevation,yaw,0)*new Vector3(0,0,distance);view.transform.LookAt(focus);
            if(dummy!=null)dummy.position=new Vector3(rightAttack?.25f:-.25f,.65f,2.68f)+targetOffset;
        }
        public void Select(SpiderBossRig.Motion state){motion=state;time=0;lastCycle=-1;playing=true;Sample();previousTip=rig.StrikeTip.position;}
        public void Seek(float phase){playing=false;time=phase*SpiderBossRig.Duration(motion);Sample();previousTip=rig.StrikeTip.position;lastCycle=-1;}
        void OnGUI()
        {
            if(showBones)DrawBones();if(!showControls)return;
            float s=Mathf.Clamp(Screen.width/1200f,.65f,1.5f);GUI.matrix=Matrix4x4.Scale(Vector3.one*s);
            GUILayout.BeginArea(new Rect(12,12,255,420),GUI.skin.box);
            GUILayout.Label("BOSS NHEN / ANIMATION LAB");
            GUILayout.Label(motion+"  "+Phase.ToString("0.00"));
            GUILayout.BeginHorizontal();if(GUILayout.Button(playing?"Pause":"Play"))playing=!playing;if(GUILayout.Button("Restart")){time=0;lastCycle=-1;playing=true;}GUILayout.EndHorizontal();
            float p=GUILayout.HorizontalSlider(Phase,0,.9999f);if(Mathf.Abs(p-Phase)>.001f)Seek(p);
            string[] labels={"Nghi","Di bo","Chay","Xoay","Danh thuong","Trung don","Tu doc","Phun doc","Ha guc"};
            int selected=GUILayout.SelectionGrid((int)motion,labels,3);if(selected!=(int)motion)Select((SpiderBossRig.Motion)selected);
            GUILayout.Label("Toc do "+speed.ToString("0.00")+"x");speed=GUILayout.HorizontalSlider(speed,.05f,1.5f);
            GUILayout.BeginHorizontal();if(GUILayout.Button("Truoc"))yaw=0;if(GUILayout.Button("Ben"))yaw=90;if(GUILayout.Button("Sau"))yaw=180;GUILayout.EndHorizontal();
            GUILayout.Label("Goc nhin");yaw=GUILayout.HorizontalSlider(yaw,-180,180);
            GUILayout.Label("Do cao");elevation=GUILayout.HorizontalSlider(elevation,-5,60);
            GUILayout.Label("Khoang cach");distance=GUILayout.HorizontalSlider(distance,6,14);
            showBones=GUILayout.Toggle(showBones,"Hien khung xuong");
            bool r=GUILayout.Toggle(rightAttack,"Danh bang chan truoc ben phai");if(r!=rightAttack){rightAttack=r;lastCycle=-1;Sample();previousTip=rig.StrikeTip.position;}
            GUILayout.Label("Bia: "+health+" HP | Trung: "+hitCount);
            if(GUILayout.Button("Reset bia")){health=100;hitCount=0;lastCycle=-1;}
            GUILayout.Label("Lab pose. Danh boss: SpiderBossArena.");
            GUILayout.EndArea();GUI.matrix=Matrix4x4.identity;
        }
        void DrawBones()
        {
            Color old=GUI.color;GUI.color=new Color(.2f,1,.6f);
            foreach(var b in rig.bones)
            {
                if(b.parent==rig.transform)continue;
                Vector3 a=view.WorldToScreenPoint(b.position),c=view.WorldToScreenPoint(b.parent.position);if(a.z<=0||c.z<=0)continue;
                Vector2 from=new Vector2(a.x,Screen.height-a.y),to=new Vector2(c.x,Screen.height-c.y);Matrix4x4 matrix=GUI.matrix;
                GUIUtility.RotateAroundPivot(Mathf.Atan2(to.y-from.y,to.x-from.x)*Mathf.Rad2Deg,from);GUI.DrawTexture(new Rect(from.x,from.y,Vector2.Distance(from,to),2),Texture2D.whiteTexture);GUI.matrix=matrix;
                GUI.DrawTexture(new Rect(from.x-3,from.y-3,6,6),Texture2D.whiteTexture);
            }
            GUI.color=old;
        }
    }
}
