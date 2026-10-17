using UnityEngine;

namespace ForestSurvival
{
    // Samples the same rig and timing as combat, without spawning AI or a player.
    public sealed class BossAnimationLab : MonoBehaviour
    {
        public CreatureRig rig;
        public Camera view;
        public FirstNightConfig config;
        public bool playing=true, showBones, showAura, showControls=true;
        [Range(.05f,1.5f)] public float playbackSpeed=.6f;
        public float time, yaw=35, elevation=12, distance=12;
        public ForestEnemy.State Stage { get; private set; }
        public float Phase { get; private set; }
        BossFistAura[] auras;
        public float Wind => config.dashWarning+.25f;
        public float Leap => 2*Mathf.Sqrt(2*config.leapHeight/config.leapGravity);
        public float Contact => config.smashStrikeTime*(1-CreatureRig.SmashLandingPhase);
        public float Duration => Wind+Leap+Contact+config.smashRecovery;
        void Start()
        {
            Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
            var prefab=Resources.Load<GameObject>("BossSmash/FistCharge");
            if(prefab!=null)foreach(int hand in new[]{8,11})Instantiate(prefab,rig.bones[hand],false);
            auras=rig.GetComponentsInChildren<BossFistAura>();
            rig.GetComponent<LODGroup>()?.ForceLOD(0);
            Sample();
        }
        void Update()
        {
            if(playing)time=Mathf.Repeat(time+Time.unscaledDeltaTime*playbackSpeed,Duration+.5f);
            Sample();
        }
        public void Seek(float seconds){playing=false;time=Mathf.Clamp(seconds,0,Duration);Sample();}
        public void Sample()
        {
            if(rig==null || config==null || view==null)return;
            float t=Mathf.Min(time,Duration),height=0;
            if(t<Wind){Stage=ForestEnemy.State.DashWarning;Phase=t/Wind;}
            else if(t<Wind+Leap){Stage=ForestEnemy.State.Dash;Phase=(t-Wind)/Leap;height=4*config.leapHeight*Phase*(1-Phase);}
            else if(t<Wind+Leap+Contact){Stage=ForestEnemy.State.GroundSmash;Phase=CreatureRig.SmashLandingPhase+(t-Wind-Leap)/Contact*(1-CreatureRig.SmashLandingPhase);}
            else{Stage=ForestEnemy.State.SmashRecovery;Phase=Mathf.Clamp01((t-Wind-Leap-Contact)/config.smashRecovery);}
            rig.transform.position=Vector3.up*height;
            rig.SmashGroundTarget=Vector3.forward*1.2f*config.bossScale;
            rig.Sample(0,Stage,Phase,0,0);
            if(auras!=null)foreach(var aura in auras)
                aura.SetPower(!showAura?0:Stage==ForestEnemy.State.Dash?1:Stage==ForestEnemy.State.DashWarning?Phase*.75f:0,Stage==ForestEnemy.State.Dash?2.5f:1);
            Vector3 focus=Vector3.up*(2.3f+height*.9f);
            view.transform.position=focus+Quaternion.Euler(elevation,yaw,0)*new Vector3(0,0,distance+height*.45f);
            view.transform.LookAt(focus);
        }
        void OnGUI()
        {
            if(rig==null)return;
            if(showBones)DrawBones();
            if(!showControls)return;
            float scale=Mathf.Clamp(Screen.width/1100f,.7f,1.4f);
            GUI.matrix=Matrix4x4.Scale(Vector3.one*scale);
            GUILayout.BeginArea(new Rect(12,12,270,330),GUI.skin.box);
            GUILayout.Label("BOSS NAI / ANIMATION LAB");
            GUILayout.Label(Stage+"  "+Phase.ToString("0.00"));
            GUILayout.BeginHorizontal();
            if(GUILayout.Button(playing?"Pause":"Play"))playing=!playing;
            if(GUILayout.Button("Restart")){time=0;playing=true;}
            GUILayout.EndHorizontal();
            float next=GUILayout.HorizontalSlider(Mathf.Min(time,Duration),0,Duration);
            if(Mathf.Abs(next-Mathf.Min(time,Duration))>.001f)Seek(next);
            GUILayout.BeginHorizontal();
            if(GUILayout.Button("Lay da"))Seek(Wind*.75f);
            if(GUILayout.Button("Tren khong"))Seek(Wind+Leap*.5f);
            if(GUILayout.Button("Dap dat"))Seek(Wind+Leap+config.smashStrikeTime*(CreatureRig.SmashContactPhase-CreatureRig.SmashLandingPhase)+.001f);
            GUILayout.EndHorizontal();
            GUILayout.Label("Toc do  "+playbackSpeed.ToString("0.00")+"x");
            playbackSpeed=GUILayout.HorizontalSlider(playbackSpeed,.05f,1.5f);
            GUILayout.BeginHorizontal();
            if(GUILayout.Button("Truoc"))yaw=0;
            if(GUILayout.Button("Ben"))yaw=90;
            if(GUILayout.Button("Sau"))yaw=180;
            GUILayout.EndHorizontal();
            GUILayout.Label("Xoay goc nhin");yaw=GUILayout.HorizontalSlider(yaw,-180,180);
            GUILayout.Label("Do cao camera");elevation=GUILayout.HorizontalSlider(elevation,-5,50);
            GUILayout.Label("Zoom");distance=GUILayout.HorizontalSlider(distance,5,18);
            GUILayout.BeginHorizontal();showBones=GUILayout.Toggle(showBones,"Khung xuong");showAura=GUILayout.Toggle(showAura,"Aura");GUILayout.EndHorizontal();
            GUILayout.EndArea();GUI.matrix=Matrix4x4.identity;
        }
        void DrawBones()
        {
            int[] ids={0,21,38,1,18,39,2,3,6,7,8,9,10,11,12,13,14,15,16,17};
            Color previous=GUI.color;GUI.color=new Color(.25f,1,.75f,.85f);
            foreach(int id in ids)
            {
                Transform b=rig.bones[id];if(b.parent==rig.transform)continue;
                Vector3 a=view.WorldToScreenPoint(b.position),c=view.WorldToScreenPoint(b.parent.position);
                if(a.z<=0||c.z<=0)continue;
                Vector2 start=new Vector2(a.x,Screen.height-a.y),end=new Vector2(c.x,Screen.height-c.y);
                var matrix=GUI.matrix;GUIUtility.RotateAroundPivot(Mathf.Atan2(end.y-start.y,end.x-start.x)*Mathf.Rad2Deg,start);
                GUI.DrawTexture(new Rect(start.x,start.y,Vector2.Distance(start,end),2),Texture2D.whiteTexture);GUI.matrix=matrix;
                GUI.DrawTexture(new Rect(start.x-3,start.y-3,6,6),Texture2D.whiteTexture);
            }
            GUI.color=previous;
        }
    }
}
