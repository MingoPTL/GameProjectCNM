using UnityEngine;
namespace ForestSurvival
{
    public sealed class ToxicBallLab : MonoBehaviour
    {
        public ToxicBallController prefab;
        public Camera view;
        public Transform muzzle;
        public ToxicLabTarget target;
        public int mode;
        public float speed=16.2f,size=1.35f,fireInterval=4.5f,yaw=100,elevation=12,zoom=6;
        public bool autoFire=true,showControls=true,putTargetInPool;
        public bool core=true,water=true,vines=true,smoke=true,drops=true,haze=true,lightOn=true;
        ToxicBallController preview;
        float timer;
        float shake;
        Vector3 trackedPosition;
        ToxicBallController flying;
        ToxicBallController chargingShot;
        Vector3 pendingAim;
        Vector2 panelScroll;
        bool previousBackground;
        void OnEnable(){ToxicEffectLifetime.Impact+=OnImpact;}
        void OnDisable(){ToxicEffectLifetime.Impact-=OnImpact;}
        void OnImpact(Vector3 position){if(Vector3.Distance(view.transform.position,position)<25)shake=.24f;}
        void Start(){previousBackground=Application.runInBackground;Application.runInBackground=true;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;SetMode(0);}
        void OnDestroy(){if(Application.isPlaying)Application.runInBackground=previousBackground;}
        public void SetMode(int next)
        {
            Clear();mode=next;timer=.25f;putTargetInPool=false;trackedPosition=muzzle.position;
            target.transform.position=new Vector3(mode==2?0:2,.9f,4);target.ResetHealth();
            if(mode==0){preview=Instantiate(prefab,new Vector3(0,1.6f,0),Quaternion.identity);preview.SetPreview(true);preview.transform.localScale=Vector3.one*size;}
        }
        public void Fire()
        {
            if(mode==0||chargingShot!=null)return;
            Vector3 aim=mode==3?new Vector3(0,0,3):mode==2?target.transform.position:new Vector3(0,1.5f,9);
            var ball=Instantiate(prefab,muzzle.position,Quaternion.identity);ball.speed=speed;ball.transform.localScale=Vector3.one*size;ball.BeginCharge(muzzle);flying=ball;chargingShot=ball;pendingAim=aim;
        }
        public void Clear()
        {
            foreach(var b in FindObjectsByType<ToxicBallController>(FindObjectsSortMode.None))if(b.gameObject.scene==gameObject.scene)Destroy(b.gameObject);
            foreach(var p in FindObjectsByType<AcidPool>(FindObjectsSortMode.None))if(p.gameObject.scene==gameObject.scene)Destroy(p.gameObject);
            foreach(var e in FindObjectsByType<ToxicEffectLifetime>(FindObjectsSortMode.None))if(e.gameObject.scene==gameObject.scene)Destroy(e.gameObject);
            foreach(var w in FindObjectsByType<ToxicSmokeWisps>(FindObjectsSortMode.None))if(w.transform.parent==null&&w.gameObject.scene==gameObject.scene)Destroy(w.gameObject);
            foreach(var p in FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None))if(p.transform.parent==null&&p.gameObject.scene==gameObject.scene)Destroy(p.gameObject);
            preview=null;chargingShot=null;flying=null;
        }
        void Update()
        {
            timer-=Time.deltaTime;if(mode>0 && autoFire && timer<=0){Fire();timer=fireInterval;}
            if(Input.GetKeyDown(KeyCode.Space))Fire();
            if(chargingShot!=null&&chargingShot.ChargeProgress>=1){chargingShot.Release(pendingAim-chargingShot.transform.position);chargingShot=null;}
            if(preview!=null)
            {
                preview.transform.localScale=Vector3.one*size;
                SetLayer("Core",core);SetLayer("Transparent acid shell",water);SetLayer("Rotting Vine Cage",vines);SetLayer("Noxious Smoke",smoke);SetLayer("Grey vapor wake",smoke);SetLayer("Enveloping black green mist",smoke);SetLayer("Coiling smoke strands",smoke);SetLayer("Acid Droplets",drops);SetLayer("Toxic Haze",haze);
                if(preview.toxicLight!=null)preview.toxicLight.enabled=lightOn;
            }
            if(putTargetInPool)
            {var pools=FindObjectsByType<AcidPool>(FindObjectsSortMode.None);if(pools.Length>0)target.transform.position=pools[0].transform.position+Vector3.up*.9f;}
            if(flying!=null&&!flying.Spent)trackedPosition=flying.transform.position;
            bool close=mode==0||mode==4;
            float tail=flying!=null&&flying.liquidVisual!=null?flying.liquidVisual.Stretch:.8f;
            Vector3 focus=mode==0?new Vector3(0,1.65f,0):mode==4?trackedPosition+Vector3.back*(tail*.9f): new Vector3(0,1.3f,2);
            float d=close?zoom:zoom+5;
            // Observe shots from the muzzle side, keeping the impact wall behind them.
            view.transform.position=focus+Quaternion.Euler(-(close?elevation:Mathf.Max(22,elevation)),close?yaw:yaw+180,0)*new Vector3(0,0,d);
            if(shake>0){shake=Mathf.Max(0,shake-Time.deltaTime);view.transform.position+=new Vector3(Mathf.Sin(Time.time*83),Mathf.Sin(Time.time*107),0)*shake*.22f;}
            view.transform.LookAt(focus);
        }
        void SetLayer(string name,bool enabled){var t=preview.transform.Find(name);if(t!=null&&t.gameObject.activeSelf!=enabled)t.gameObject.SetActive(enabled);}
        void OnGUI()
        {
            if(!showControls)return;float s=Mathf.Clamp(Screen.width/1200f,.65f,1.5f);GUI.matrix=Matrix4x4.Scale(Vector3.one*s);
            GUILayout.BeginArea(new Rect(12,12,260,Mathf.Min(600,Screen.height/s-24)),GUI.skin.box);panelScroll=GUILayout.BeginScrollView(panelScroll);GUILayout.Label("CAU DOC GAI / VFX LAB");
            int next=GUILayout.SelectionGrid(mode,new[]{"Xem tu luc","Ban tuong","Ban bia","Ban san","Tu luc -> bay"},2);if(next!=mode)SetMode(next);
            GUILayout.BeginHorizontal();if(GUILayout.Button("Ban [Space]"))Fire();if(GUILayout.Button("Don hieu ung"))SetMode(mode);GUILayout.EndHorizontal();
            autoFire=GUILayout.Toggle(autoFire,"Tu dong ban");putTargetInPool=GUILayout.Toggle(putTargetInPool,"Cho bia dung trong vung acid");
            GUILayout.Label("Bia "+target.health.ToString("0")+" HP | Damage "+target.totalDamage.ToString("0.0"));if(GUILayout.Button("Reset HP"))target.ResetHealth();
            var shown=preview!=null?preview:flying;
            if(shown!=null)GUILayout.Label(shown.IsCharging?"Tu luc "+(shown.ChargeProgress*100).ToString("0")+"% | Hinh cau":"Van toc "+shown.Velocity.magnitude.ToString("0.0")+" m/s | Gian "+shown.liquidVisual.Stretch.ToString("0.00"));
            GUILayout.Label("Toc do "+speed.ToString("0.0"));speed=GUILayout.HorizontalSlider(speed,2,24);
            GUILayout.Label("Kich thuoc "+size.ToString("0.00"));size=GUILayout.HorizontalSlider(size,.6f,2);
            GUILayout.Label("Xoay camera");yaw=GUILayout.HorizontalSlider(yaw,-180,180);
            GUILayout.Label("Do cao");elevation=GUILayout.HorizontalSlider(elevation,0,65);
            GUILayout.Label("Zoom");zoom=GUILayout.HorizontalSlider(zoom,2.5f,7);
            GUILayout.BeginHorizontal();core=GUILayout.Toggle(core,"Loi");vines=GUILayout.Toggle(vines,"Re gai");smoke=GUILayout.Toggle(smoke,"Khoi");GUILayout.EndHorizontal();
            water=GUILayout.Toggle(water,"Lop nuoc axit trong suot");
            GUILayout.BeginHorizontal();drops=GUILayout.Toggle(drops,"Giot acid");haze=GUILayout.Toggle(haze,"Meo khi");lightOn=GUILayout.Toggle(lightOn,"Den");GUILayout.EndHorizontal();
            GUILayout.Label("Lop bat/tat: Xem tu luc.\nCharge 2s; khi bay moi keo dai.\nVung acid: 6s, 8 damage/s.");GUILayout.EndScrollView();GUILayout.EndArea();GUI.matrix=Matrix4x4.identity;
        }
    }
}
