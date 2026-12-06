using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace ForestSurvival
{
    public sealed partial class EmmaLabExpedition
    {
        [Header("Emma / Local LLM")]
        [SerializeField] string chatEndpoint = "http://127.0.0.1:8017/chat";
        [SerializeField, Range(20, 34)] int chatFontSize = 27;
        [Serializable] sealed class ChatTurn { public string role, content; }
        [Serializable] sealed class WorldSnapshot
        {
            public int relays, health_percent;
            public bool gate_open, inside, terminal_recovered, rescued;
            public string phase, boss, bearing;
        }
        [Serializable] sealed class ChatRequest { public string question; public ChatTurn[] history; public WorldSnapshot world; }
        [Serializable] sealed class ChatReply { public string en, vi, model, mode; }
        sealed class RadioLine { public string en, vi; public bool player, cached, generated; }
        readonly List<ChatTurn> conversation = new List<ChatTurn>();
        readonly List<RadioLine> transcript = new List<RadioLine>();
        Vector2 chatScroll;
        bool focusInput, scrollToEnd, signalFailed, generatedSubtitle;
        float requestStarted, previousTimeScale = 1;
        UnityWebRequest activeChat;
        GUIStyle chatBody, chatSmall, chatTitle, chatInput, chatButton;
        public bool ChatBusy => transmitting;
        public string LastGeneratedEnglish { get; private set; }
        public string LastGeneratedVietnamese { get; private set; }
        static readonly Color RadioTeal = new Color(.40f, .86f, .74f);
        static readonly Color RadioMuted = new Color(.58f, .66f, .65f);

        void RecordRadioLine(string english, string vietnamese, bool cached = false)
        {
            transcript.Add(new RadioLine { en=english, vi=vietnamese, cached=cached });
            TrimTranscript();
        }
        void TrimTranscript()
        {
            if(transcript.Count>60)transcript.RemoveAt(0);
            scrollToEnd=true;
        }
        public void OpenRadio()
        {
            if(Writing || Rescued)return;
            Writing=true;focusInput=true;scrollToEnd=true;
            previousTimeScale=Time.timeScale;Time.timeScale=0;
            Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
            if(transcript.Count==0)Guide();
        }
        public void CloseRadio()
        {
            if(!Writing)return;
            Writing=false;
            bool playing=round!=null&&round.Menu!=null&&round.Menu.IsPlaying;
            Time.timeScale=playing?previousTimeScale:0;
            Cursor.lockState=playing && !GameplayInput.Mobile ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible=!playing;
        }
        public void SendRadioQuestion(string input)
        {
            if(transmitting||string.IsNullOrWhiteSpace(input))return;
            input=input.Trim();if(input.Length>600)input=input.Substring(0,600);
            question="";focusInput=true;
            StartCoroutine(Transmit(input));
        }
        WorldSnapshot CaptureRadioWorld()
        {
            var director=round.NightDirector;
            return new WorldSnapshot { relays=RestoredRelays, gate_open=GateOpen, inside=Inside,
                terminal_recovered=TerminalRecovered, rescued=Rescued,
                health_percent=Mathf.Clamp(Mathf.RoundToInt(round.player.health),0,100),
                phase=director.CurrentPhase.ToString(), bearing=Inside ? null : Bearing(),
                boss=director.CurrentPhase==FirstNightDirector.Phase.Boss?(director.IsSpiderBoss?"spider":"antlered"):"unknown" };
        }
        IEnumerator Transmit(string input)
        {
            if(transmitting)yield break;
            transmitting=true;signalFailed=false;requestStarted=Time.realtimeSinceStartup;
            transcript.Add(new RadioLine {en=input,vi=input,player=true});TrimTranscript();
            // Only successful user/assistant pairs enter memory. A new mission creates a new component.
            var payload=new ChatRequest {question=input,history=conversation.ToArray(),world=CaptureRadioWorld()};
            using(var request=new UnityWebRequest(chatEndpoint,"POST"))
            {
                activeChat=request;
                request.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload)));
                request.downloadHandler=new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type","application/json");request.timeout=160;
                try
                {
                    yield return request.SendWebRequest();
                    ChatReply result=null;
                    if(request.result==UnityWebRequest.Result.Success)
                    {
                        try { result=JsonUtility.FromJson<ChatReply>(request.downloadHandler.text); }
                        catch(ArgumentException) { result=null; }
                    }
                    if(result!=null&&result.mode=="generated"&&!string.IsNullOrWhiteSpace(result.en)&&!string.IsNullOrWhiteSpace(result.vi))
                    {
                        LastGeneratedEnglish=result.en;LastGeneratedVietnamese=result.vi;LastIntent="generated";
                        conversation.Add(new ChatTurn {role="user",content=input});
                        conversation.Add(new ChatTurn {role="assistant",content=result.en});
                        while(conversation.Count>12)conversation.RemoveRange(0,2);
                        transcript.Add(new RadioLine {en=result.en,vi=result.vi,generated=true});TrimTranscript();
                        // Existing recordings cannot voice arbitrary generated text. Do not play a mismatched clip.
                        Reply(L(result.en,result.vi));
                        generatedSubtitle=true;
                    }
                    else
                    {
                        signalFailed=true;LastIntent="unavailable";
                        RecordRadioLine("Signal interference. Try transmitting again. Your saved mission guidance is below.",
                            "Tín hiệu đang nhiễu. Anh thử truyền tin lại nhé. Hướng dẫn nhiệm vụ đã lưu ở bên dưới.",true);
                        PlayCue(GuidanceKey(),true);
                        Debug.LogWarning("Emma chat unavailable: HTTP "+request.responseCode+" "+request.error);
                    }
                }
                finally {activeChat=null;transmitting=false;focusInput=true;}
            }
        }
        void DisposeRadioChat()
        {
            if(activeChat!=null)activeChat.Abort();
            if(Writing)CloseRadio();
        }
        void ChatStyles()
        {
            if(chatBody==null)
            {
                chatBody=new GUIStyle(GUI.skin.label){wordWrap=true,richText=false,padding=new RectOffset(0,0,0,0)};
                chatBody.normal.textColor=new Color(.91f,.94f,.91f);
                chatSmall=new GUIStyle(chatBody){fontSize=18};chatSmall.normal.textColor=RadioMuted;
                chatTitle=new GUIStyle(chatBody){fontSize=38,fontStyle=FontStyle.Bold};
                chatInput=new GUIStyle(GUI.skin.textArea){wordWrap=true,richText=false,padding=new RectOffset(14,14,12,12)};
                chatButton=new GUIStyle(GUI.skin.label){fontSize=21,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter};
                chatButton.normal.textColor=new Color(.88f,.95f,.92f);
            }
            chatBody.fontSize=chatFontSize;chatInput.fontSize=chatFontSize;
        }
        static void RadioRect(Rect r,Color color)
        {
            Color previous=GUI.color;GUI.color=color;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=previous;
        }
        bool RadioButton(Rect rect,string label)
        {
            bool hover=rect.Contains(Event.current.mousePosition)&&GUI.enabled;
            RadioRect(rect,hover?new Color(.13f,.29f,.25f):new Color(.075f,.13f,.125f));
            RadioRect(new Rect(rect.x,rect.yMax-2,rect.width,2),GUI.enabled?RadioTeal:new Color(.18f,.24f,.22f));
            return GUI.Button(rect,label,chatButton);
        }
        bool DrawRadio()
        {
            if(!Writing)return false;
            ChatStyles();var oldMatrix=GUI.matrix;var oldColor=GUI.color;int oldDepth=GUI.depth;
            // Reference canvas keeps body text approximately 22px at 720p and 32px at 1080p.
            float scale=Mathf.Min(Screen.width/1440f,Screen.height/900f);
            float canvasWidth=Screen.width/scale,canvasHeight=Screen.height/scale;
            GUI.matrix=Matrix4x4.TRS(Vector3.zero,Quaternion.identity,Vector3.one*scale);GUI.depth=-90;GUI.color=Color.white;
            try
            {
                RadioRect(new Rect(0,0,canvasWidth,canvasHeight),new Color(.005f,.009f,.012f,.85f));
                float w=Mathf.Min(1200,canvasWidth-64),h=Mathf.Min(816,canvasHeight-48);
                float x=(canvasWidth-w)/2,y=(canvasHeight-h)/2;
                GUI.BeginGroup(new Rect(x,y,w,h));
                RadioRect(new Rect(0,0,w,h),new Color(.035f,.055f,.059f,.99f));
                RadioRect(new Rect(0,0,w,4),RadioTeal);
                RadioRect(new Rect(0,4,5,h-4),new Color(.12f,.27f,.25f));
                GUI.Label(new Rect(32,22,w-220,27),L("BLACKTHORN  /  FIELD COMMUNICATIONS","BLACKTHORN  /  LIÊN LẠC HIỆN TRƯỜNG"),chatSmall);
                GUI.Label(new Rect(32,54,w-220,53),"DR. EMMA BALE",chatTitle);
                GUI.Label(new Rect(34,111,w-220,28),L("CHANNEL 04   /   B-17 ISOLATION WING","KÊNH 04   /   KHU CÁCH LY B-17"),chatSmall);
                if(RadioButton(new Rect(w-174,30,142,48),L("CLOSE  [Esc]","ĐÓNG  [Esc]"))){CloseRadio();GUI.EndGroup();return true;}
                for(int i=0;i<18;i++)
                {
                    float bar=8+Mathf.Abs(Mathf.Sin(Time.realtimeSinceStartup*(transmitting?7:2)+i*.8f))*30;
                    RadioRect(new Rect(w-171+i*7,123-bar,4,bar),signalFailed?new Color(.8f,.35f,.18f):RadioTeal);
                }
                RadioRect(new Rect(32,151,w-64,1),new Color(.17f,.27f,.26f));
                string status=transmitting?L("EMMA IS RESPONDING", "EMMA ĐANG TRẢ LỜI")+new string('.',1+(int)(Time.realtimeSinceStartup*2)%3)
                    :signalFailed?L("SIGNAL LOST  /  SAVED GUIDANCE","MẤT SÓNG  /  HƯỚNG DẪN ĐÃ LƯU")
                    :L("CONVERSATION  /  ENCRYPTED CHANNEL","HỘI THOẠI  /  KÊNH MÃ HÓA");
                GUI.Label(new Rect(32,164,w-64,32),status,chatSmall);
                Rect viewport=new Rect(32,204,w-64,h-402);
                float cw=viewport.width-24,total=12;
                foreach(var line in transcript)total+=LineHeight(line,cw)+18;
                if(scrollToEnd&&Event.current.type==EventType.Repaint){chatScroll.y=Mathf.Max(0,total-viewport.height);scrollToEnd=false;}
                chatScroll=GUI.BeginScrollView(viewport,chatScroll,new Rect(0,0,cw,Mathf.Max(viewport.height,total)));
                float top=4;
                foreach(var line in transcript)
                {
                    float lh=LineHeight(line,cw),left=line.player?64:0,bw=cw-64;
                    RadioRect(new Rect(left,top,bw,lh),line.player?new Color(.095f,.13f,.135f):new Color(.055f,.095f,.092f));
                    RadioRect(new Rect(left,top,3,lh),line.player?RadioMuted:line.cached?new Color(.85f,.55f,.25f):RadioTeal);
                    string speaker=line.player?"BALE":line.cached?L("EMMA / SAVED MESSAGE","EMMA / TIN ĐÃ LƯU"):line.generated?L("EMMA / LIVE","EMMA / TRỰC TIẾP"):L("EMMA / MISSION","EMMA / NHIỆM VỤ");
                    GUI.Label(new Rect(left+18,top+12,bw-36,26),speaker,chatSmall);
                    GUI.Label(new Rect(left+18,top+43,bw-36,lh-52),L(line.en,line.vi),chatBody);
                    top+=lh+18;
                }
                GUI.EndScrollView();
                float controls=h-181;
                string[] suggestions={L("Ask for directions","Hỏi hướng đi"),L("Are you okay?","Em ổn chứ?"),L("Help me survive","Giúp anh sống sót")};
                GUI.enabled=!transmitting;
                for(int i=0;i<3;i++)if(RadioButton(new Rect(32+i*(w-64)/3,controls,(w-82)/3,38),suggestions[i]))
                {
                    if(i==0)RequestDirections();
                    else question=suggestions[i];
                }
                GUI.enabled=true;
                var ev=Event.current;
                if(ev.type==EventType.KeyDown&&(ev.keyCode==KeyCode.Return||ev.keyCode==KeyCode.KeypadEnter)&&!ev.shift)
                {SendRadioQuestion(question);ev.Use();}
                GUI.SetNextControlName("EmmaChatDraft");
                question=GUI.TextArea(new Rect(32,controls+50,w-242,77),question,600,chatInput);
                if(focusInput&&Event.current.type==EventType.Repaint){GUI.FocusControl("EmmaChatDraft");focusInput=false;}
                GUI.enabled=!transmitting&&!string.IsNullOrWhiteSpace(question);
                if(RadioButton(new Rect(w-194,controls+50,162,77),L("TRANSMIT","GỬI TIN")))SendRadioQuestion(question);
                GUI.enabled=true;
                string footer=transmitting?L("Receiving transmission", "Đang nhận tín hiệu")+" · "+(Time.realtimeSinceStartup-requestStarted).ToString("F0")+" s"
                    :L("ENTER send   ·   SHIFT + ENTER new line   ·   Game paused while radio is open", "ENTER gửi   ·   SHIFT + ENTER xuống dòng   ·   Game tạm dừng khi mở bộ đàm");
                GUI.Label(new Rect(32,h-39,w-118,28),footer,chatSmall);
                GUI.Label(new Rect(w-96,h-39,72,28),question.Length+"/600",chatSmall);
                GUI.EndGroup();
            }
            finally {GUI.matrix=oldMatrix;GUI.color=oldColor;GUI.depth=oldDepth;GUI.enabled=true;}
            return true;
        }
        float LineHeight(RadioLine line,float width)=>56+chatBody.CalcHeight(new GUIContent(L(line.en,line.vi)),width-100);
    }
}
