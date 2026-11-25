using System;
using UnityEngine;

namespace ForestSurvival
{
    // The result page owns the paused world. Camera motion and dialogue use real time.
    [DefaultExecutionOrder(100)]
    public sealed class BloodwoodEnding : MonoBehaviour
    {
        static readonly string[] English = {
            "Emma: When the lab doors sealed, I stayed on the radio. I kept waiting for a response.",
            "Bale: I heard you. Come on, Em. You can tell me the rest on the way home.",
            "Rescue: Raven Six, we see you at the red light. Two survivors. Coming down now.",
            "Emma: You can tell Mom about the plane."
        };
        static readonly string[] Vietnamese = {
            "Emma: Lúc cửa phòng thí nghiệm khóa lại, em cứ ngồi bên bộ đàm. Em cứ chờ mãi xem có ai trả lời.",
            "Bale: Anh nghe thấy em rồi. Đi thôi, Em. Trên đường về em kể anh nghe tiếp nhé.",
            "Cứu hộ: Raven Sáu, đã thấy hai người bên đèn đỏ. Chúng tôi đang hạ cánh.",
            "Emma: Chuyện máy bay thì anh kể với mẹ nhé."
        };
        ForestRound round;
        Action complete;
        Camera lens;
        AudioSource speech, rotor;
        Transform lamp, surface;
        Light readingLight;
        GameObject actors;
        GameObject wardBale;
        int shot;
        float age, duration;
        GUIStyle caption;
        public int Shot => shot;

        public void Play(ForestRound owner, Action onComplete)
        {
            round=owner; complete=onComplete;
            lens=gameObject.AddComponent<Camera>();
            lens.CopyFrom(round.player.view);
            lens.depth=round.player.view.depth+10;
            lens.cullingMask &= ~(1<<2);
            lens.nearClipPlane=.06f;
            surface=round.Expedition.SurfaceDoor;
            actors=new GameObject("Survivors at the extraction light");
            actors.transform.SetParent(transform.parent,false);
            PlaceActor(round.Expedition.Lab.EmmaModel.gameObject, -.18f);
            var appearance=round.player.GetComponent<PlayerAppearance>();
            if(appearance!=null && appearance.Model!=null)
            {
                var exteriorBale=PlaceActor(appearance.Model,.78f);
                wardBale=Instantiate(exteriorBale,actors.transform.parent);
                wardBale.name="Bale in isolation ward";
                var lab=round.Expedition.Lab;
                wardBale.transform.SetPositionAndRotation(
                    lab.EmmaPosition+lab.transform.TransformDirection(new Vector3(-.28f,0,-1.8f)),
                    Quaternion.LookRotation(lab.transform.TransformDirection(new Vector3(.28f,0,1.8f))));
                wardBale.SetActive(false);
            }
            actors.SetActive(false);
            lamp=new GameObject("Extraction searchlight").transform;
            lamp.SetParent(actors.transform,false);
            var light=lamp.gameObject.AddComponent<Light>();
            light.type=LightType.Spot;light.range=22;light.spotAngle=46;light.intensity=1.35f;
            light.color=new Color(.85f,.90f,1f);
            readingLight=new GameObject("Isolation inspection light").AddComponent<Light>();
            readingLight.transform.SetParent(transform,false);
            readingLight.type=LightType.Point;readingLight.range=4;readingLight.intensity=.85f;
            readingLight.color=new Color(.63f,.86f,1);
            readingLight.transform.localPosition=new Vector3(-.55f,.45f,.7f);
            speech=gameObject.AddComponent<AudioSource>(); speech.playOnAwake=false;
            rotor=gameObject.AddComponent<AudioSource>();rotor.playOnAwake=false;rotor.loop=true;
            rotor.clip=Resources.Load<AudioClip>("BiologicalLab/Ending/Rotors");
            StartShot(0);
        }
        GameObject PlaceActor(GameObject original,float offset)
        {
            var actor=Instantiate(original,actors.transform);
            Vector3 p=surface.TransformPoint(new Vector3(offset,0,1.5f));
            if(UnityEngine.AI.NavMesh.SamplePosition(p,out var hit,2,ForestNavigation.HumanoidFilter))p=hit.position;
            actor.transform.SetPositionAndRotation(p,Quaternion.LookRotation(surface.forward));
            actor.SetActive(true);
            foreach(var part in actor.GetComponentsInChildren<Transform>(true))part.gameObject.layer=0;
            foreach(var mesh in actor.GetComponentsInChildren<Renderer>())mesh.enabled=true;
            return actor;
        }
        void StartShot(int index)
        {
            shot=index;age=0;
            if(wardBale!=null)wardBale.SetActive(shot==1);
            speech.Stop();
            speech.clip=Resources.Load<AudioClip>("BiologicalLab/Ending/Line"+(shot+1));
            duration=Mathf.Max(6,speech.clip!=null?speech.clip.length+1.6f:8);
            if(speech.clip!=null)speech.PlayDelayed(.4f);
            if(shot==2){actors.SetActive(true);readingLight.enabled=false;rotor.volume=.286f;if(rotor.clip!=null)rotor.Play();}
            if(shot==3){actors.SetActive(false);duration+=2.4f;}
            Frame();
        }
        void Update()
        {
            age+=Time.unscaledDeltaTime;
            if(age<duration && !(age>.45f && Input.GetMouseButtonDown(0)))return;
            if(shot<3){StartShot(shot+1);return;}
            lens.enabled=false;
            complete();
            Destroy(gameObject);
        }
        void LateUpdate(){Frame();}
        void Frame()
        {
            float t=Mathf.SmoothStep(0,1,Mathf.Clamp01(age/duration));
            Vector3 eye, focus;
            var lab=round.Expedition.Lab;
            if(shot==0){
                focus=lab.EmmaPosition+Vector3.up*1.44f;
                eye=focus+new Vector3(.32f-.14f*t,.09f,-1.50f+.22f*t);
            }else if(shot==1){
                eye=lab.EmmaPosition+lab.transform.TransformDirection(new Vector3(.64f,1.60f,.85f-.16f*t));
                focus=(wardBale!=null?wardBale.transform.position:lab.EmmaPosition-lab.transform.forward*1.8f)+Vector3.up*1.48f;
            }else{
                focus=surface.TransformPoint(new Vector3(0,1.2f,1.5f));
                eye=surface.TransformPoint(shot==2?new Vector3(1.5f-t*.65f,1.9f+.45f*t,5.4f):
                    Vector3.Lerp(new Vector3(1.2f,4,6),new Vector3(2,23,10),t));
                lamp.position=surface.TransformPoint(new Vector3(3-5*t,9,5));
                lamp.LookAt(focus);
                rotor.volume=shot==2?Mathf.Lerp(.286f,.546f,t):.546f*(1-t);
            }
            lens.fieldOfView=shot<2?46:55;
            lens.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(focus-eye));
        }
        void OnGUI()
        {
            if(lens==null||!lens.enabled)return;
            GUI.depth=-100;
            if(caption==null)caption=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,wordWrap=true,font=Resources.Load<Font>("Menu/NotoSerif-Regular")};
            caption.fontSize=Mathf.Clamp(Screen.height/32,16,34);caption.normal.textColor=Color.white;
            float w=Screen.width,h=Screen.height,bar=h*.16f;
            BloodwoodUI.Fill(new Rect(0,0,w,bar),Color.black);
            BloodwoodUI.Fill(new Rect(0,h-bar,w,bar),Color.black);
            float fade=Mathf.Max(1-age/.38f,1-(duration-age)/.45f);
            bool credits=shot==3 && age>duration-2.35f;
            if(credits)fade=Mathf.Clamp01((age-duration+2.35f)/.5f);
            BloodwoodUI.Fill(new Rect(0,0,w,h),new Color(0,0,0,Mathf.Clamp01(fade)));
            if(credits) GUI.Label(new Rect(0,h*.37f,w,h*.26f),"BLOODWOOD SURVIVAL\n"+GameLanguage.Choose("End","Hết"),caption);
            else GUI.Label(new Rect(w*.07f,h-bar,w*.86f,bar),GameLanguage.Choose(English[shot],Vietnamese[shot]),caption);
        }
        void OnDestroy(){if(actors!=null)Destroy(actors);if(wardBale!=null)Destroy(wardBale);}
    }
}
