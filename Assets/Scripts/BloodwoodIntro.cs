using System;
using System.Collections.Generic;
using UnityEngine;

namespace ForestSurvival
{
    [Serializable] public sealed class IntroLine
    { public string id, speaker, text, textVi, voice; public int rate; public float start, end; }
    [Serializable] public sealed class IntroDialogue
    { public float duration=144; public IntroLine[] cues; }

    // Unscaled opening: cinematic props never run combat or physics scripts.
    [DefaultExecutionOrder(500)]
    public sealed class BloodwoodIntro : MonoBehaviour
    {
        public const float Duration=144;
        public const float ImpactTime=84;
        public const float FlightDuration=4f/3f;
        public const float LaunchTime=ImpactTime-FlightDuration;
        static readonly Vector3 ImpactLocal=new Vector3(6.8f,-.1f,-1.6f);
        static readonly float[] sceneStarts={0,14,38,55,64,LaunchTime,ImpactTime,86.5f,104,119,130,138};
        public int SceneIndex {get {int index=0;for(int i=1;i<sceneStarts.Length;i++)if(Elapsed>=sceneStarts[i])index=i;return index;}}
        public int SceneCount=>sceneStarts.Length;
        public bool Playing {get;private set;}
        public float Elapsed {get;private set;}
        public int CompletedCount {get;private set;}
        public IntroDialogue Dialogue {get;private set;}
        public AircraftSet Aircraft {get;private set;}
        public bool ImpactShown {get;private set;}
        ForestRound round; Action completed; Camera view;
        AudioSource voice, engine, radio, effects, lab;
        int labSegment=-1;
        public bool LabRecordingActive=>labSegment>=0;
        AudioClip[] clips;
        bool focused=true; int lineIndex=-1; float skipHeld;
        Vector3 savedPosition; Quaternion savedRotation; float savedFov;
        Color savedAmbient,savedFog,savedBackground; float savedDensity,savedSunIntensity;
        Material savedSky,cinematicSky; Light sun;
        Renderer[] playerRenderers; bool[] rendererStates;
        GameObject setRoot,eyes,projectile,blast,engineFire; Transform plane;
        public float ProjectileScale => projectile != null ? projectile.transform.localScale.x : 0;
        public Vector3 ProjectilePosition => projectile != null ? projectile.transform.position : Vector3.zero;
        Vector3 planeOrigin,eyePosition; IntroForestWatcher watcher;
        GUIStyle subtitle,speaker,title,small;
        bool crashSoundPlayed,impactSoundPlayed;
        int inputArmedFrame;
        IntroFireball cinematicFire;
        AudioSource Source(float volume,bool loop=false)
        {
            var source=gameObject.AddComponent<AudioSource>();source.playOnAwake=false;
            source.spatialBlend=0;source.volume=volume;source.loop=loop;return source;
        }
        public void Play(ForestRound owner,Action onComplete)
        {
            if(Playing)return;
            if(owner==null||owner.player==null||owner.player.view==null){onComplete?.Invoke();return;}
            round=owner;completed=onComplete;view=owner.player.view;
            var data=Resources.Load<TextAsset>("Intro/MissionDialogue");
            Dialogue=data!=null?JsonUtility.FromJson<IntroDialogue>(data.text):null;
            if(Dialogue==null||Dialogue.cues==null){Debug.LogError("Missing intro dialogue");completed?.Invoke();completed=null;return;}
            savedPosition=view.transform.position;savedRotation=view.transform.rotation;savedFov=view.fieldOfView;
            savedBackground=view.backgroundColor;savedAmbient=RenderSettings.ambientLight;
            savedFog=RenderSettings.fogColor;savedDensity=RenderSettings.fogDensity;savedSky=RenderSettings.skybox;
            RenderSettings.ambientLight=new Color(.10f,.13f,.19f);
            RenderSettings.fogColor=new Color(.018f,.027f,.045f);RenderSettings.fogDensity=.007f;
            view.backgroundColor=RenderSettings.fogColor;
            if(savedSky!=null)
            {
                cinematicSky=new Material(savedSky);cinematicSky.SetFloat("_Night",1);
                cinematicSky.SetColor("_Horizon",RenderSettings.fogColor);cinematicSky.SetColor("_Zenith",new Color(.004f,.007f,.018f));
                cinematicSky.SetVector("_SunDirection",Vector3.down);cinematicSky.SetVector("_MoonDirection",new Vector3(-.4f,.7f,.2f).normalized);
                RenderSettings.skybox=cinematicSky;
            }
            foreach(var light in owner.GetComponentsInChildren<Light>())if(light.type==LightType.Directional){sun=light;savedSunIntensity=light.intensity;light.intensity=.16f;break;}
            var hidden=new List<Renderer>(owner.player.GetComponentsInChildren<Renderer>(true));
            foreach(var loot in owner.GetComponentsInChildren<LootItem>())hidden.AddRange(loot.GetComponentsInChildren<Renderer>(true));
            playerRenderers=hidden.ToArray();rendererStates=new bool[playerRenderers.Length];
            for(int i=0;i<playerRenderers.Length;i++){rendererStates[i]=playerRenderers[i].enabled;playerRenderers[i].enabled=false;}
            if(voice==null){voice=Source(.95f);engine=Source(.28f,true);radio=Source(.08f,true);effects=Source(1f);}
            if(lab==null)lab=Source(.75f);
            lab.Stop();labSegment=-1;
            lab.clip=Resources.Load<AudioClip>("Intro/Sound/LabDistress");
            clips=new AudioClip[Dialogue.cues.Length];
            for(int i=0;i<clips.Length;i++)clips[i]=Resources.Load<AudioClip>("Intro/MissionVoice/"+Dialogue.cues[i].id);
            engine.clip=Resources.Load<AudioClip>("Intro/Sound/TransportDrone");if(engine.clip!=null)engine.Play();
            radio.clip=Resources.Load<AudioClip>("Intro/Sound/RadioStatic");if(radio.clip!=null)radio.Play();
            Elapsed=skipHeld=0;lineIndex=-1;ImpactShown=impactSoundPlayed=crashSoundPlayed=false;
            BuildSet();focused=Application.isFocused;Playing=true;
            inputArmedFrame=Time.frameCount+1; // The New Game click must not advance the first shot.
            Cursor.lockState=CursorLockMode.None;Cursor.visible=false;ApplyScene();
        }
        void BuildSet()
        {
            setRoot=new GameObject("Intro only - Raven Six flight set");
            var go=new GameObject("Airborne troop compartment");go.transform.SetParent(setRoot.transform,false);plane=go.transform;
            planeOrigin=new Vector3(0,round.Landscape.Height(0,-16)+46,-16);plane.position=planeOrigin;
            Aircraft=go.AddComponent<AircraftSet>();Aircraft.BuildFlight();
            eyes=new GameObject("Antlered watcher beneath canopy");eyes.transform.SetParent(setRoot.transform);
            watcher=eyes.AddComponent<IntroForestWatcher>();
            var boss=round.NightDirector.Config.hunterPrefab;
            watcher.Build(boss!=null?boss:Resources.Load<GameObject>("Creatures/BossNai"),Ground(38,-18,0),planeOrigin);
            eyePosition=watcher.EyePosition;
            projectile=new GameObject("Intro only volumetric fireball");projectile.transform.SetParent(setRoot.transform,false);
            cinematicFire=projectile.AddComponent<IntroFireball>();cinematicFire.Build();projectile.SetActive(false);
            blast=VisualOnly("Fireball/FireballImpact","Engine impact");blast.SetActive(false);
            BuildEngineFire();
        }
        void BuildEngineFire()
        {
            engineFire=new GameObject("Sustained engine fire and oily smoke");engineFire.transform.SetParent(setRoot.transform,false);
            foreach(var source in Resources.Load<GameObject>("Fireball/Fireball").GetComponentsInChildren<ParticleSystem>(true))
            {
                bool smoke=source.name=="Smoke Trail";if(!smoke&&source.name!="Flame Body")continue;
                var ps=Instantiate(source,engineFire.transform);ps.name=smoke?"Engine smoke column":"Fuel fire";
                ps.transform.localPosition=Vector3.up*(smoke?1.15f:.35f);ps.transform.localRotation=Quaternion.identity;ps.transform.localScale=Vector3.one;
                ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
                var main=ps.main;main.useUnscaledTime=true;main.loop=true;main.startLifetime=new ParticleSystem.MinMaxCurve(smoke?3f:.55f,smoke?5f:1.1f);
                main.startSize=new ParticleSystem.MinMaxCurve(smoke?2.6f:2.2f,smoke?4.6f:3.6f);main.maxParticles=180;
                main.startColor=smoke?new Color(.43f,.44f,.46f,.9f):new Color(1,1,1,.75f);
                var emission=ps.emission;emission.rateOverTime=smoke?16:28;
                var shape=ps.shape;shape.radius=smoke?.85f:.55f;
                var velocity=ps.velocityOverLifetime;velocity.enabled=true;velocity.space=ParticleSystemSimulationSpace.World;
                velocity.x=1.2f;velocity.y=smoke?2.1f:1.6f;velocity.z=-1.8f;
                var size=ps.sizeOverLifetime;size.enabled=true;size.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,.65f,1,smoke?2.2f:.2f));
            }
            var glow=engineFire.AddComponent<Light>();glow.color=new Color(1,.24f,.035f);glow.range=17;glow.intensity=5;
            engineFire.SetActive(false);
        }
        GameObject VisualOnly(string path,string name)
        {
            var prefab=Resources.Load<GameObject>(path);var go=prefab!=null?Instantiate(prefab):new GameObject(name);
            go.name=name;go.transform.SetParent(setRoot.transform,true);
            foreach(var b in go.GetComponentsInChildren<MonoBehaviour>())b.enabled=false;
            foreach(var c in go.GetComponentsInChildren<Collider>())c.enabled=false;
            foreach(var b in go.GetComponentsInChildren<Rigidbody>()){b.isKinematic=true;b.detectCollisions=false;}
            foreach(var ps in go.GetComponentsInChildren<ParticleSystem>()){var main=ps.main;main.useUnscaledTime=true;}
            return go;
        }
        void Update()
        {
            if(!Playing||!focused)return;
            if (Time.frameCount > inputArmedFrame && Input.GetMouseButtonDown(0))
            {
                if (GameplayInput.Mobile)
                {
                    float scale = IntroScale();
                    Vector3 mouse = Input.mousePosition;
                    if (SkipButton(Screen.width / scale).Contains(new Vector2(mouse.x, Screen.height - mouse.y) / scale))
                    {
                        Finish();
                        return;
                    }
                }
                AdvanceScene();
                return;
            }
            skipHeld=Input.GetKey(KeyCode.Escape)?skipHeld+Time.unscaledDeltaTime:0;
            if(skipHeld>=1){Finish();return;}Tick(Time.unscaledDeltaTime);
        }
        public void Tick(float dt)
        {
            if(!Playing||!focused||dt<=0||float.IsNaN(dt)||float.IsInfinity(dt))return;
            Elapsed=Mathf.Min(Duration,Elapsed+dt);int active=ActiveLine();
            if(active!=lineIndex){voice.Stop();lineIndex=active;if(active>=0&&clips[active]!=null&&Elapsed-Dialogue.cues[active].start<clips[active].length){voice.clip=clips[active];voice.time=Elapsed-Dialogue.cues[active].start;voice.Play();}}
            if(Elapsed>=84&&!impactSoundPlayed){impactSoundPlayed=true;PlayEffect("EngineStrike");}
            if(Elapsed>=97&&!crashSoundPlayed){crashSoundPlayed=true;PlayEffect("CrashRumble");}
            engine.volume=Elapsed<84?.28f:Elapsed<98?.38f:0;
            radio.volume=active>=0&&Dialogue.cues[active].speaker.Contains("/")?.12f:.025f;
            UpdateLabRecording(active);
            ApplyScene();if(Elapsed>=Duration)Finish();
        }
        void UpdateLabRecording(int active)
        {
            // One captured room across Emma's first two lines, including their gap.
            // The later distress loop replays an excerpt of that same recording.
            int segment=Elapsed>=14&&Elapsed<37?0:Elapsed>=120&&Elapsed<128?1:-1;
            if(segment!=labSegment)
            {
                lab.Stop();labSegment=segment;
                if(segment>=0&&lab.clip!=null)
                {
                    lab.time=Mathf.Min(Elapsed-(segment==0?14:120),lab.clip.length-.01f);
                    lab.Play();
                }
            }
            // Speech also ducks the room in the authored mix. Extra reduction here
            // keeps the short replay understandable despite its different phrasing.
            lab.volume=segment==1?.48f:active>=0?.75f:.95f;
        }
        public void AdvanceScene()
        {
            if(!Playing||!focused||SceneIndex>=sceneStarts.Length-1)return;
            float target=sceneStarts[SceneIndex+1];
            voice.Stop();effects.Stop();lab.Stop();labSegment=-1;lineIndex=-1;skipHeld=0;
            foreach(var effect in new[]{projectile,blast,engineFire})
            {
                foreach(var ps in effect.GetComponentsInChildren<ParticleSystem>(true))ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
                effect.SetActive(false);
            }
            // Seeking must not replay old explosions or the previous speaker's line.
            impactSoundPlayed=target>ImpactTime;crashSoundPlayed=target>97;ImpactShown=false;
            Elapsed=target;Tick(.00001f);
        }
        void PlayEffect(string id){var clip=Resources.Load<AudioClip>("Intro/Sound/"+id);if(clip!=null)effects.PlayOneShot(clip);}
        int ActiveLine(){for(int i=0;i<Dialogue.cues.Length;i++)if(Elapsed>=Dialogue.cues[i].start&&Elapsed<Dialogue.cues[i].end)return i;return -1;}
        Vector3 Ground(float x,float z,float height)=>new Vector3(x,round.Landscape.Height(x,z)+height,z);
        static float Ease(float a,float b,float t)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
        Vector3 PlanePosition(float t)=>planeOrigin+new Vector3(Mathf.Sin(t*.19f)*.15f,-Ease(85,98,t)*18,-20+20*Ease(0,64,t)+Mathf.Max(0,t-64)*.12f);
        Quaternion PlaneRotation(float t)=>Quaternion.Euler(Ease(85,98,t)*24,0,Mathf.Sin(t*.33f)*.45f-Ease(85,98,t)*26);
        public Vector3 ProjectilePoint(float t)
        {
            // Fixed world endpoints and constant speed. Predict the aircraft's engine
            // at impact once mathematically, rather than chasing its moving Transform.
            Vector3 hit=PlanePosition(ImpactTime)+PlaneRotation(ImpactTime)*ImpactLocal;
            return Vector3.Lerp(eyePosition,hit,Mathf.InverseLerp(LaunchTime,ImpactTime,t));
        }
        void ApplyScene()
        {
            float t=Elapsed;bool airborne=t<100;
            watcher.Sample(t,PlanePosition(t)+new Vector3(2.95f,2.75f,-2.8f));
            plane.gameObject.SetActive(airborne);eyes.SetActive(t>=61&&t<85);
            watcher.SyncAudio(t,ActiveLine()>=0);
            if(airborne)
            {
                plane.position=PlanePosition(t);plane.rotation=PlaneRotation(t);Aircraft.AnimateFlight(t,t>=84);
            }
            Vector3 p,look;float fov=59,roll=0;
            if(t<14){p=Vector3.Lerp(new Vector3(.1f,1.62f,-7),new Vector3(.15f,1.65f,-4.8f),Ease(0,14,t));look=new Vector3(0,1.45f,8);}
            else if(t<38){p=Vector3.Lerp(new Vector3(-.7f,1.45f,-2),new Vector3(-.45f,1.5f,-1.5f),Ease(14,38,t));look=new Vector3(2.5f,1.1f,2.5f);fov=52;}
            else if(t<55){p=new Vector3(.8f,1.45f,0);look=new Vector3(-2.5f,1.1f,2.5f);fov=53;}
            else if(t<64){p=Vector3.Lerp(new Vector3(.3f,1.7f,-2.4f),new Vector3(2.95f,2.75f,-2.4f),Ease(55,64,t));look=Vector3.Lerp(new Vector3(3.4f,2.65f,-2.4f),plane.InverseTransformPoint(eyePosition),Ease(61,64,t));}
            else if(t<86.5f)
            {
                p=new Vector3(2.95f,2.75f,-2.8f);
                look=t<LaunchTime?plane.InverseTransformPoint(eyePosition):plane.InverseTransformPoint(ProjectilePoint(t));
                fov=Mathf.Lerp(Mathf.Lerp(58,42,Ease(64,78,t)),68,Ease(LaunchTime,ImpactTime,t));
            }
            else if(t<100){p=new Vector3(.15f,1.1f,-2.3f);look=new Vector3(0,1.8f,7);roll=Mathf.Sin(t*5)*Ease(85,98,t)*9;fov=67;}
            else
            {
                if(t<119){p=Vector3.Lerp(Ground(-1,-2,.25f),Ground(-1,-2,1.45f),Ease(104,118,t));look=Ground(0,12,3);roll=Mathf.Lerp(28,0,Ease(104,118,t));}
                else if(t<130){p=Vector3.Lerp(Ground(-14,-10,4),Ground(-10,-7,3),Ease(119,130,t));look=Ground(0,22,8);fov=65;}
                else {p=Vector3.Lerp(Ground(0,-2,1.5f),Ground(0,0,1.65f),Ease(130,140,t));look=Ground(0,14,3.4f);fov=57;}
                view.transform.SetPositionAndRotation(p,Quaternion.LookRotation(look-p)*Quaternion.Euler(0,0,roll));view.fieldOfView=fov;
                projectile.SetActive(false);blast.SetActive(false);engineFire.SetActive(false);return;
            }
            float shake=t>=84?Mathf.Clamp01((t-84)/4)*.13f:.008f;p+=new Vector3(Mathf.Sin(t*37),Mathf.Sin(t*31),0)*shake;
            view.transform.SetPositionAndRotation(plane.TransformPoint(p),plane.rotation*Quaternion.LookRotation(look-p)*Quaternion.Euler(0,0,roll));view.fieldOfView=fov;
            if(t>=LaunchTime&&t<ImpactTime)
            {
                projectile.transform.position=ProjectilePoint(t);
                projectile.transform.rotation=Quaternion.LookRotation(ProjectilePoint(ImpactTime)-eyePosition);
                projectile.transform.localScale=Vector3.one*2.6f;cinematicFire.SetAge(t-LaunchTime);projectile.SetActive(true);
            }
            else projectile.SetActive(false);
            if(t>=84&&t<89)
            {
                blast.transform.position=plane.TransformPoint(ImpactLocal);blast.transform.localScale=Vector3.one*4.5f;
                if(!ImpactShown){ImpactShown=true;blast.SetActive(true);foreach(var ps in blast.GetComponentsInChildren<ParticleSystem>())ps.Play();}
            }
            else blast.SetActive(false);
            engineFire.transform.position=plane.TransformPoint(new Vector3(7,-.5f,.3f));
            if(t>=84&&!engineFire.activeSelf){engineFire.SetActive(true);foreach(var ps in engineFire.GetComponentsInChildren<ParticleSystem>())ps.Play();}
            if(t<84)engineFire.SetActive(false);
            if(t>=84)engineFire.GetComponent<Light>().intensity=4.5f+Mathf.Sin(t*23)*1.2f;
        }
        public void Finish(){if(!Playing)return;Playing=false;CompletedCount++;Restore();var callback=completed;completed=null;callback?.Invoke();}
        void Restore()
        {
            foreach(var source in new[]{voice,engine,radio,effects,lab})if(source!=null)source.Stop();labSegment=-1;if(rendererStates==null)return;
            if(view!=null){view.fieldOfView=savedFov;view.transform.SetPositionAndRotation(savedPosition,savedRotation);view.backgroundColor=savedBackground;}
            for(int i=0;i<playerRenderers.Length;i++)if(playerRenderers[i]!=null)playerRenderers[i].enabled=rendererStates[i];rendererStates=null;
            RenderSettings.ambientLight=savedAmbient;RenderSettings.fogColor=savedFog;RenderSettings.fogDensity=savedDensity;RenderSettings.skybox=savedSky;if(sun!=null)sun.intensity=savedSunIntensity;
            if(setRoot!=null){setRoot.SetActive(false);Destroy(setRoot);setRoot=null;}if(cinematicSky!=null){Destroy(cinematicSky);cinematicSky=null;}
        }
        void OnApplicationFocus(bool value)
        {
            if(watcher!=null)watcher.SetFocused(value);
            focused=value;if(!Playing)return;foreach(var source in new[]{voice,engine,radio,effects,lab})if(source!=null){if(value)source.UnPause();else source.Pause();}
            if(setRoot!=null)foreach(var ps in setRoot.GetComponentsInChildren<ParticleSystem>())if(value)ps.Play();else ps.Pause();
        }
        void OnDisable(){if(Playing)Finish();}
        void OnDestroy(){Restore();foreach(var source in new[]{voice,engine,radio,effects,lab})if(source!=null)Destroy(source);}
        void Fill(Rect rect,Color color){GUI.color=color;GUI.DrawTexture(rect,Texture2D.whiteTexture);GUI.color=Color.white;}
        static float IntroScale() => Mathf.Max(.1f, Mathf.Min(Screen.width / 1280f, Screen.height / 720f));
        static Rect SkipButton(float width) => new Rect(width - 210, 44, 174, 50);
        void OnGUI()
        {
            if(!Playing)return;
            if(subtitle==null)
            {
                var font=Resources.Load<Font>("Menu/NotoSerif-Regular");subtitle=new GUIStyle(GUI.skin.label){font=font,fontSize=28,alignment=TextAnchor.MiddleCenter,wordWrap=true};subtitle.normal.textColor=Color.white;
                speaker=new GUIStyle(subtitle){fontSize=14,fontStyle=FontStyle.Bold};speaker.normal.textColor=new Color(.7f,.75f,.76f);
                small=new GUIStyle(subtitle){fontSize=13,alignment=TextAnchor.MiddleRight};title=new GUIStyle(subtitle){font=Resources.Load<Font>("Menu/BebasNeue-Regular"),fontSize=64};
            }
            var matrix=GUI.matrix;var color=GUI.color;int depth=GUI.depth;GUI.depth=-1000;
            float scale=IntroScale();float w=Screen.width/scale,h=Screen.height/scale;GUI.matrix=Matrix4x4.Scale(Vector3.one*scale);
            try
            {
                float bar=Mathf.Max(126,h*.17f);Fill(new Rect(0,0,w,bar),Color.black);Fill(new Rect(0,h-bar,w,bar),Color.black);
                float fade=Mathf.Max(1-Ease(0,3,Elapsed),Ease(141,144,Elapsed));foreach(float cut in new[]{14f,38f,55f,86.5f,119f,130f})fade=Mathf.Max(fade,1-Mathf.Clamp01(Mathf.Abs(Elapsed-cut)/.4f));
                if(Elapsed>=98&&Elapsed<106)fade=1-Ease(103,106,Elapsed);
                if(Elapsed>=84&&Elapsed<84.35f)Fill(new Rect(0,bar,w,h-bar*2),new Color(1,.55f,.18f,(1-(Elapsed-84)/.35f)*.8f));
                Fill(new Rect(0,0,w,h),new Color(0,0,0,fade));
                string nextScene = GameplayInput.Mobile ? GameLanguage.Choose("TAP FOR NEXT SCENE", "CHẠM ĐỂ QUA CẢNH") : GameLanguage.Text("CLICK: NEXT SCENE");
                GUI.Label(new Rect(w-640,20,610,28),nextScene+"   "+(SceneIndex+1)+" / "+SceneCount,small);
                if (GameplayInput.Mobile)
                    GUI.Box(SkipButton(w), GameLanguage.Choose("Skip intro", "Bỏ qua intro"));
                else
                    GUI.Label(new Rect(w-640,49,610,28),GameLanguage.Text("HOLD ESC TO SKIP")+(skipHeld>0?"  "+Mathf.RoundToInt(skipHeld*100)+"%":""),small);
                if(Elapsed<12)GUI.Label(new Rect(50,h-bar-65,w-100,50),GameLanguage.Text("RAVEN 06  /  BLACKTHORN EXCLUSION ZONE  /  02:13 AM"),speaker);
                if(Elapsed>=138){GUI.Label(new Rect(40,h*.35f,w-80,90),"BLOODWOOD SURVIVAL",title);GUI.Label(new Rect(40,h*.49f,w-80,70),GameLanguage.Text("SURVIVE THE NIGHT. REACH B-17. FIND EMMA."),speaker);}
                int i=ActiveLine();if(i>=0)
                {
                    GUI.Label(new Rect(60,h-bar+7,w-120,25),GameLanguage.Text(Dialogue.cues[i].speaker),speaker);
                    string caption=GameLanguage.Choose(Dialogue.cues[i].text,Dialogue.cues[i].textVi);
                    subtitle.fontSize=28;
                    while(subtitle.fontSize>23&&subtitle.CalcHeight(new GUIContent(caption),w-130)>bar-38)subtitle.fontSize--;
                    GUI.Label(new Rect(65,h-bar+32,w-130,bar-38),caption,subtitle);
                }
            }
            finally{GUI.matrix=matrix;GUI.color=color;GUI.depth=depth;}
        }
    }
}
